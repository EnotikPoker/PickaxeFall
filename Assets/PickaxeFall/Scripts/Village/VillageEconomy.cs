using System;
using System.Linq;

namespace PickaxeFall
{
    public sealed partial class EconomyService
    {
        public Func<long> VillageTime { get; set; }
        public bool HasTradeGoal => Profile.goalKind!=GoalKind.None || Profile.village.goalBuilding>=0 || Profile.village.goalRecipe>=0;
        public string VillageGoalTitle => Profile.village.goalBuilding>=0?L.T(VillageCatalog.Buildings[Profile.village.goalBuilding]):Profile.village.goalRecipe>=0?L.T(VillageCatalog.Recipes[Profile.village.goalRecipe].title):L.T("Цель не выбрана");
        public bool VillageOpen => Profile.profileLevel>=2;
        public void AdvanceVillage()
        {
            if(VillageTime!=null)VillageSimulation.Advance(Profile,VillageTime(),VillageReservation());
        }
        bool VillageTransaction(Func<PlayerProfile,string> operation)
        {
            if(!VillageOpen){LastError=L.T("Деревня откроется на втором уровне профиля.");return false;}
            var next=Profile.Copy();
            if(VillageTime!=null)VillageSimulation.Advance(next,VillageTime(),VillageReservation());
            string error=operation(next);
            if(error!=null){LastError=L.T(error);return false;}
            var guide=next.village;
            if(guide.guideStep==0&&guide.buildings[1].level>0)guide.guideStep=1;
            if(guide.guideStep==1&&guide.buildings[3].level>0)guide.guideStep=2;
            if(guide.guideStep==2&&guide.buildings[3].recipe>=0&&guide.residents.Any(r=>r.recruited&&r.workplace==3))guide.guideStep=3;
            return Commit(next);
        }
        public bool TryVillageGuide(bool repeat)=>VillageTransaction(p=>{p.village.guideStep=repeat?0:5;return null;});
        public bool TryStartVillage()=>VillageTransaction(p=>{
            var v=p.village;if(v.started)return "Поселение уже открыто.";
            v.started=true;v.processedAt=Math.Max(0,VillageTime?.Invoke()??DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            v.buildings[0].level=1;v.buildings[4].level=1;
            v.residents[0].recruited=v.residents[1].recruited=true;
            v.goods[(int)VillageGood.Timber]=40;v.goods[(int)VillageGood.Masonry]=20;v.pantry=18;
            for(int i=0;i<3;i++)v.orders[i]=MakeVillageOrder(p,i,0);return null;
        });
        public bool TryBuildVillage(int index)=>VillageTransaction(p=>{
            var v=p.village;if(!v.started||index<0||index>=12)return "Неизвестная постройка.";
            var b=v.buildings[index];if(b.level>=3 || b.constructionUntil>0)return "Эта стройка пока недоступна.";
            if(VillageCatalog.BuildChapter(v,index)>v.chapter)return "Продолжи историю поселения.";
            var cost=VillageCatalog.BuildCost(v,index);if(!VillageSimulation.CanPay(p,cost))return "Не хватает материалов для стройки.";
            VillageSimulation.Pay(p,cost);b.constructionUntil=checked(v.processedAt+10000);
            if(v.goalBuilding==index)v.goalBuilding=-1;return null;
        });
        public bool TryAssignResident(int resident,int building)=>VillageTransaction(p=>{
            var v=p.village;if(resident<0||resident>=8||!v.residents[resident].recruited||building< -1||building>=12)return "Некорректное назначение.";
            if(building>=0)
            {
                if(v.buildings[building].level==0 || !VillageCatalog.Recipes.Any(r=>(int)r.building==building))return "Здесь пока нет работы.";
                if(v.residents.Count(r=>r.recruited&&r.workplace==building)>=VillageCatalog.Workplaces(v,building) && v.residents[resident].workplace!=building)return "Все рабочие места заняты.";
            }
            v.residents[resident].workplace=building;return null;
        });
        public bool TryRecruitResident(int resident)=>VillageTransaction(p=>{
            var v=p.village;if(resident<2||resident>=8||v.residents[resident].recruited)return "Этот житель уже с вами.";
            if(v.chapter<VillageCatalog.ResidentChapter[resident]||!v.missions[VillageCatalog.ResidentMission[resident]])return "Сначала помоги этому жителю в экспедиции.";
            if(v.residents.Count(r=>r.recruited)>=VillageCatalog.Housing(v))return "Нужны свободные места в домах.";
            if(v.signs<VillageCatalog.ResidentSigns[resident])return "Не хватает знаков общины.";
            v.signs-=VillageCatalog.ResidentSigns[resident];v.residents[resident].recruited=true;return null;
        });
        public bool TryVillageRecipe(int building,int recipe,int target)=>VillageTransaction(p=>{
            if(building<0||building>=12||recipe<0||recipe>=VillageCatalog.Recipes.Length||target<0||target>10000)return "Некорректное поручение.";
            if((int)VillageCatalog.Recipes[recipe].building!=building||!VillageCatalog.RecipeAvailable(p,recipe))return "Рецепт пока недоступен.";
            var b=p.village.buildings[building];b.recipe=recipe;b.target=target;return null;
        });
        public bool TryConfigureVillage(int building,int recipe,int resident,int target)=>VillageTransaction(p=>{
            var v=p.village;
            if(building<0||building>=12||recipe<0||recipe>=VillageCatalog.Recipes.Length||target<1||target>10000||resident<0||resident>=8)return "Некорректное поручение.";
            if((int)VillageCatalog.Recipes[recipe].building!=building||!VillageCatalog.RecipeAvailable(p,recipe))return "Рецепт пока недоступен.";
            if(!v.residents[resident].recruited)return "Сначала пригласи жителя.";
            int[] workers=Enumerable.Range(0,8).Where(i=>v.residents[i].recruited&&v.residents[i].workplace==building).ToArray();
            if(!workers.Contains(resident)&&workers.Length>=VillageCatalog.Workplaces(v,building))
                v.residents[workers[0]].workplace=-1;
            v.residents[resident].workplace=building;v.buildings[building].recipe=recipe;v.buildings[building].target=target;return null;
        });
        public bool TryCollectHarvest()=>VillageTransaction(p=>{
            var v=p.village;long count=Math.Min(v.harvest,Math.Max(0,VillageCatalog.StorageCapacity(v)-v.goods[0]));
            if(count<=0)return "Урожай пока не готов или склад полон.";v.harvest-=count;v.goods[0]+=count;if(v.guideStep==3)v.guideStep=4;return null;
        });
        public bool TryFillPantry()=>VillageTransaction(p=>{
            var v=p.village;long count=Math.Min(v.goods[0],Math.Max(0,VillageCatalog.PantryCapacity(v)-v.pantry));
            if(count<=0)return "Нет продуктов или кладовая уже полна.";v.goods[0]-=count;v.pantry+=count;if(v.guideStep==4)v.guideStep=5;return null;
        });
        public bool TryBuyEmergencyFood()=>VillageTransaction(p=>{
            var v=p.village;long count=Math.Min(4,Math.Max(0,VillageCatalog.PantryCapacity(v)-v.pantry));
            if(count==0)return "Кладовая уже полна.";if(p.coins<5*count)return "Не хватает монет";p.coins-=5*count;v.pantry+=count;return null;
        });
        public VillageCost VillageReservation()
        {
            var v=Profile.village;var result=new VillageCost();
            var raw=ReservationCost();result.coins=raw.Coins;Array.Copy(raw.Resources,result.raw,result.raw.Length);
            if(v.goalBuilding>=0&&v.buildings[v.goalBuilding].level<3)
            {var cost=VillageCatalog.BuildCost(v,v.goalBuilding);AddCost(result,cost);}
            if(v.goalRecipe>=0)AddCost(result,VillageCatalog.Recipes[v.goalRecipe].cost);
            return result;
        }
        static void AddCost(VillageCost total,VillageCost cost)
        {
            total.coins=checked(total.coins+cost.coins);total.signs=checked(total.signs+cost.signs);
            for(int i=0;i<total.raw.Length;i++)total.raw[i]=checked(total.raw[i]+cost.raw[i]);
            for(int i=0;i<total.goods.Length;i++)total.goods[i]=checked(total.goods[i]+cost.goods[i]);
        }
        public bool TryPinVillageGoal(int building,int recipe)=>VillageTransaction(p=>{
            if(building< -1||building>=12||recipe< -1||recipe>=VillageCatalog.Recipes.Length)return "Неизвестная цель.";
            p.village.goalBuilding=building;p.village.goalRecipe=recipe;return null;
        });
        public bool TryUnlockBlueprint(int index)=>VillageTransaction(p=>{
            var v=p.village;if(index<0||index>=3||v.blueprints[index])return "Чертёж уже изучен.";
            if(v.chapter<(index==1?4:3))return "Чертёж откроется позже.";
            long price=new[]{6,12,8}[index];if(v.signs<price)return "Не хватает знаков общины.";
            v.signs-=price;v.blueprints[index]=true;return null;
        });
        public bool TryPrepareSlot(int slot,int item)=>VillageTransaction(p=>{
            if(slot<0||slot>1||item< -1||item>2)return "Неизвестный припас.";
            if(item>=0 && (!p.village.blueprints[item]||p.village.goods[8+item]==0))return "Сначала изготовь припас.";
            if(item==2&&!p.dashUnlocked&&!p.plungeUnlocked)return "Рацион пригодится после открытия приёмов.";
            if(item>=0 && p.village.loadout[1-slot]==item)return "Этот припас уже выбран.";
            p.village.loadout[slot]=item;return null;
        });
        public bool TryAdvanceVillageChapter()=>VillageTransaction(p=>{
            var v=p.village;if(v.chapter>6)return "Поселение уже восстановлено.";
            if(!Enumerable.Range((v.chapter-1)*4,4).All(i=>v.missions[i]))return "Заверши четыре экспедиции главы.";
            if(v.reputation<VillageCatalog.ReputationGates[v.chapter-1])return "Общине нужно больше репутации.";
            if(VillageCatalog.ChapterBuildings(v.chapter).Any(b=>VillageCatalog.Level(v,b)<VillageCatalog.ChapterBuildingLevel(v.chapter,b)))return "Восстанови постройки этой главы.";
            if(v.chapter==6&&v.residents.Any(r=>!r.recruited))return "Пригласи всех восьмерых жителей.";
            v.chapter++;v.signs=checked(v.signs+4);return null;
        });
        public bool TryVillageOrder(int slot,bool deliver)=>VillageTransaction(p=>{
            var v=p.village;if(!v.started||slot<0||slot>=3)return "Неизвестный заказ.";
            var order=v.orders[slot];if(order==null)return "Заказ недоступен.";
            if(deliver)
            {
                var reserve=VillageReservation();
                if(v.goods[order.good]-reserve.goods[order.good]<order.quantity)return "Не хватает свободных изделий.";
                v.goods[order.good]-=order.quantity;p.coins=checked(p.coins+order.coins);v.signs=checked(v.signs+order.signs);v.reputation=checked(v.reputation+order.reputation);v.ordersCompleted++;
            }
            v.orders[slot]=MakeVillageOrder(p,slot,checked(order.serial+1));return null;
        });
        public static VillageOrder MakeVillageOrder(PlayerProfile p,int slot,int serial)
        {
            // Offers never require a product whose producer is still in ruins.
            var choices=Enumerable.Range(0,VillageCatalog.Recipes.Length).Where(i=>VillageCatalog.RecipeAvailable(p,i)&&VillageCatalog.Recipes[i].output<VillageGood.Wraps).ToArray();
            int good=choices.Length==0?(int)VillageGood.Food:(int)VillageCatalog.Recipes[choices[(serial+slot)%choices.Length]].output;
            int quantity=(slot+1)*(2+Math.Min(5,p.village.chapter));
            long value=VillageCatalog.GoodValue[good]*quantity;
            return new VillageOrder {serial=serial,good=good,quantity=quantity,coins=value*11/10,reputation=(slot+1)*2,signs=slot+1};
        }
        public bool TryVillageDecoration()=>VillageTransaction(p=>{
            var v=p.village;if(v.chapter<7)return "Сначала восстанови поселение.";
            if(v.decoration>=3)return "Все украшения уже установлены.";
            int price=20*(v.decoration+1);if(v.signs<price)return "Не хватает знаков общины.";v.signs-=price;v.decoration++;return null;
        });
    }
}
