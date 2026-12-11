using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace PickaxeFall
{
    public sealed partial class EconomyService
    {
        public bool TrySetVillageHints(bool enabled){var next=Profile.Copy();next.villageHints=enabled;return Commit(next);}
    }
    public sealed partial class GameHud
    {
        VisualElement villageGoalIcon;
        Label villageMiningGoal;
        void TickVillageMiningGoal()
        {
            var p=game.Economy.Profile;var v=p.village;
            bool show=v.goalBuilding>=0||v.goalRecipe>=0;Display(villageMiningGoal,show);
            if(!show)return;
            var cost=v.goalBuilding>=0?VillageCatalog.BuildCost(v,v.goalBuilding):VillageCatalog.Recipes[v.goalRecipe].cost;
            foreach(var kind in ResourceInventory.Materials)if(p.resources[(int)kind]<cost.raw[(int)kind])
            {villageMiningGoal.text=L.F("Для деревни: {0} · {1}/{2}",GameBalance.BlockName(kind),p.resources[(int)kind],cost.raw[(int)kind]);return;}
            villageMiningGoal.text=L.T("Сырьё собрано. Вернись к цели в деревне.");
        }
        int GuidedBuildingGoal()
        {
            var v=game.Economy.Profile.village;
            if(!v.started)return 0;
            if(v.buildings[1].level==0)return 1;
            if(v.buildings[3].level==0||v.buildings[3].recipe<0||!v.residents.Any(r=>r.recruited&&r.workplace==3))return 3;
            if(v.guideStep<5&&(v.harvest>0||v.goods[0]>0))return 5;
            if(v.pantry==0&&v.residents.Any(r=>r.recruited&&r.workplace>=0))return v.harvest>0||v.goods[0]>0?5:3;
            if(v.guideStep<5)return 3;
            if(v.chapter>6)return 11;
            foreach(var kind in VillageCatalog.ChapterBuildings(v.chapter))
                if(VillageCatalog.Level(v,kind)<VillageCatalog.ChapterBuildingLevel(v.chapter,kind))return (int)kind;
            return 11;
        }
        string GuidedGoalTitle()
        {
            var p=game.Economy.Profile;var v=p.village;
            if(!v.started)return L.T("Познакомься с жителями");
            int goal=GuidedBuildingGoal();
            if(goal==5)return L.T("Доставь еду работникам");
            if(goal==11)
            {
                int next=NextMission();
                return next>=0?L.T(VillageCatalog.Missions[next].title):!p.relics.introClaimed?L.T("Найди первую реликвию"):v.chapter<=6?L.T("Заверши главу поселения"):L.T("Собери реликвии для новых спусков");
            }
            var site=v.buildings[goal];
            if(site.level==0)return L.T("Восстанови: ")+L.T(VillageCatalog.Buildings[goal]);
            if(site.constructionUntil>0)return L.T("Строится: ")+L.T(VillageCatalog.Buildings[goal]);
            if(goal==3&&v.guideStep<5)return L.T("Подготовь первый урожай");
            return L.T("Улучши: ")+L.T(VillageCatalog.Buildings[goal]);
        }
        int NextMission()
        {
            var v=game.Economy.Profile.village;
            if(v.chapter>6)return -1;
            for(int i=(v.chapter-1)*4;i<v.chapter*4;i++)if(!v.missions[i])return i;
            return -1;
        }
        void FollowGuidedGoal()
        {
            var p=game.Economy.Profile;var v=p.village;
            if(!v.started){OpenVillageCommunity();return;}
            int building=GuidedBuildingGoal();
            if(building==11)
            {
                int mission=NextMission();
                if(mission>=0){OpenExpeditionBrief(mission,false);return;}
                if(!p.relics.introClaimed){OpenExpeditionBrief(0,false);return;}
                if(v.chapter<=6){OpenVillageCommunity();return;}
                OpenRelics();return;
            }
            villageMap.Focus(building);OpenGuidedBuilding(building);
        }
        void GuidedButton(VisualElement parent,string text,Sprite art,Action action,string name=null)
        {
            var button=Button(parent,text,action,"stone-button guided-action");
            if(name!=null)button.name=name;Icon(button,art,"guided-action-icon");
        }
        void OpenGuidedBuilding(int index)
        {
            var p=game.Economy.Profile;var v=p.village;var b=v.buildings[index];
            var card=VillagePanel(L.T(VillageCatalog.Buildings[index]));card.name="guided-building";
            Icon(card,VillageArt.Building(index,b.level),"guided-building-art");
            Text(card,L.T(BuildingPurpose[index]),"description");
            if(b.constructionUntil>0)
            {
                var status=Text(card,"","village-status");
                card.schedule.Execute(()=>{
                    var current=game.Economy.Profile.village.buildings[index];
                    status.text=L.F("Готово через {0} с",Math.Max(0,(current.constructionUntil-game.Platform.UtcMilliseconds+999)/1000));
                    if(current.constructionUntil==0)OpenGuidedBuilding(index);
                }).Every(1000);return;
            }
            if(b.level==0){GuidedConstruction(card,index);return;}
            if(index==0){GuidedButton(card,L.T("МОЯ ЦЕЛЬ"),UiArt.Icon("map"),FollowGuidedGoal);return;}
            if(index==5){GuidedFood(card);return;}
            bool producer=VillageCatalog.Recipes.Any(recipe=>(int)recipe.building==index);
            if(producer)
            {
                Text(card,FriendlyStatus(p,index),"village-status");
                if(index==3&&v.harvest>0)
                    GuidedButton(card,L.F("СОБРАТЬ УРОЖАЙ · {0}",v.harvest),VillageArt.Product(0),()=>VillageCommand(game.Economy.TryCollectHarvest,()=>OpenGuidedBuilding(5),"village-harvest"),"harvest-collect");
                else if(b.batchActive)
                    GuidedButton(card,L.T("ПОКА В ШАХТУ"),UiArt.Icon("mine"),()=>{CloseModal();SelectTab(HubTab.Mine);});
                else if(v.pantry==0&&index!=3)
                    GuidedButton(card,L.T("ДОСТАВИТЬ ЕДУ"),VillageArt.Product(0),()=>OpenGuidedBuilding(5));
                else if(b.recipe<0||!v.residents.Any(r=>r.recruited&&r.workplace==index))
                    GuidedButton(card,L.T("НАЧАТЬ ПРОИЗВОДСТВО"),VillageArt.Product(index==3?0:1),()=>OpenRecipeStep(index),"guided-production");
                else if(!b.batchActive&&b.recipe>=0&&!VillageSimulation.CanPay(p,VillageCatalog.Recipes[b.recipe].cost))
                    GuidedButton(card,L.T("НАЙТИ СЫРЬЁ"),UiArt.Icon("inventory"),()=>GuidedMissingCost(VillageCatalog.Recipes[b.recipe].cost,index,b.recipe));
                else
                    GuidedButton(card,L.T("ИЗМЕНИТЬ ПРОИЗВОДСТВО"),UiArt.Icon("settings"),()=>OpenRecipeStep(index));
            }
            else if(index==11)GuidedButton(card,L.T("ВЫБРАТЬ ЭКСПЕДИЦИЮ"),UiArt.Icon("mine"),OpenExpeditions);
            else if(index==4)GuidedButton(card,L.T("ПОСМОТРЕТЬ ЗАПАСЫ"),UiArt.Icon("inventory"),OpenVillageStorage);
            else if(index==10)GuidedButton(card,L.T("ЗАКАЗЫ ЖИТЕЛЕЙ"),UiArt.Icon("coin"),OpenVillageOrders);
            else GuidedButton(card,L.T("ЖИТЕЛИ"),VillageArt.Resident(0),OpenVillageResidents);
            if(b.level<3)Button(card,L.T("УЛУЧШИТЬ ЗДАНИЕ"),()=>OpenGuidedUpgrade(index),"stone-button compact-button");
            Button(card,L.T("ПОДРОБНОЕ УПРАВЛЕНИЕ"),()=>OpenFriendlyBuilding(index,false),"stone-button village-small");
        }
        void OpenGuidedUpgrade(int index)
        {
            var card=VillagePanel(L.T("Улучшить здание"));Icon(card,VillageArt.Building(index,game.Economy.Profile.village.buildings[index].level+1),"guided-building-art");GuidedConstruction(card,index);
        }
        void GuidedConstruction(VisualElement card,int index)
        {
            var p=game.Economy.Profile;var cost=VillageCatalog.BuildCost(p.village,index);
            if(VillageCatalog.BuildChapter(p.village,index)>p.village.chapter)
            {Text(card,L.F("Откроется в главе {0}",VillageCatalog.BuildChapter(p.village,index)),"village-status");GuidedButton(card,L.T("К ЗАДАНИЯМ ГЛАВЫ"),UiArt.Icon("map"),OpenExpeditions);return;}
            ShowVillageCost(card,cost);
            if(!VillageSimulation.CanPay(p,cost))
                GuidedButton(card,L.T("ЧЕГО НЕ ХВАТАЕТ?"),UiArt.Icon("inventory"),()=>GuidedMissingCost(cost,index,-1));
            else GuidedButton(card,L.T("СТРОИТЬ"),VillageArt.Building(index,p.village.buildings[index].level+1),()=>ConfirmVillageBuild(index),"guided-build");
        }
        void GuidedMissingCost(VillageCost cost,int building,int recipe)
        {
            var p=game.Economy.Profile;var card=VillagePanel(L.T("Ближайший шаг"));
            foreach(var kind in ResourceInventory.Materials)if(p.resources[(int)kind]<cost.raw[(int)kind])
            {
                Icon(card,PixelArt.ResourceIcon(kind),"guided-building-art");
                Text(card,GameBalance.BlockName(kind)+" · "+Exact(p.resources[(int)kind])+" / "+Exact(cost.raw[(int)kind]),"village-status");
                MapId map=Enum.GetValues(typeof(MapId)).Cast<MapId>().First(m=>MineralCatalog.InMap(kind,m));
                Text(card,WorldCatalog.Name(map)+" · "+MineralCatalog.Location(kind,map),"footnote");
                GuidedButton(card,L.T("ДОБЫТЬ В ШАХТЕ"),UiArt.Icon("mine"),()=>{
                    if(!game.Economy.TryPinVillageGoal(recipe<0?building:-1,recipe))return;
                    CloseModal();SelectTab(HubTab.Mine);
                    if(!WorldCatalog.Open(game.Economy.Profile,map))OpenMaps((int)map);
                    else if(game.CurrentMap!=map&&!game.SelectMap(map))Toast(L.T("Сначала используй выпавшую кирку, затем смени карту."));
                });return;
            }
            for(int i=0;i<11;i++)if(p.village.goods[i]<cost.goods[i])
            {
                int good=i;Icon(card,VillageArt.Product(i),"guided-building-art");Text(card,L.T(VillageCatalog.Goods[i])+" · "+Exact(p.village.goods[i])+" / "+Exact(cost.goods[i]),"village-status");
                int producer=Array.FindIndex(VillageCatalog.Recipes,d=>(int)d.output==good);
                if(producer>=0)GuidedButton(card,L.T("ИЗГОТОВИТЬ"),UiArt.Icon("village"),()=>OpenGuidedBuilding((int)VillageCatalog.Recipes[producer].building));
                return;
            }
            if(p.coins<cost.coins)
            {Icon(card,UiArt.Icon("coin"),"guided-building-art");Text(card,L.F("Нужно монет: {0}",cost.coins-p.coins),"description");GuidedButton(card,L.T("ПРОДАТЬ ДОБЫЧУ"),UiArt.Icon("inventory"),()=>{CloseModal();SelectTab(HubTab.Inventory);});}
            else {Text(card,L.T("Нужны знаки общины. Выполни задание или заказ."),"description");GuidedButton(card,L.T("ЭКСПЕДИЦИИ"),UiArt.Icon("mine"),OpenExpeditions);}
        }
        void GuidedFood(VisualElement card)
        {
            var v=game.Economy.Profile.village;
            var row=Box(card,"guided-food-row");Icon(row,VillageArt.Building(3,1),"village-detail-art");Text(row,"→","title");Icon(row,VillageArt.Product(0),"village-detail-art");Text(row,"→","title");Icon(row,VillageArt.Building(5,1),"village-detail-art");
            Text(card,L.F("Урожай {0} · на складе {1} · в кладовой {2}/{3}",v.harvest,v.goods[0],v.pantry,VillageCatalog.PantryCapacity(v)),"description");
            if(v.harvest>0)GuidedButton(card,L.T("СОБРАТЬ С ФЕРМЫ"),VillageArt.Product(0),()=>VillageCommand(game.Economy.TryCollectHarvest,()=>OpenGuidedBuilding(5),"village-harvest"));
            else if(v.goods[0]>0&&v.pantry<VillageCatalog.PantryCapacity(v))GuidedButton(card,L.T("ПЕРЕНЕСТИ В КЛАДОВУЮ"),VillageArt.Building(5,1),()=>VillageCommand(game.Economy.TryFillPantry,()=>OpenGuidedBuilding(5)),"village-pantry-fill");
            else if(v.pantry==VillageCatalog.PantryCapacity(v)){Text(card,L.T("Еды достаточно. Можно продолжать."),"village-status");GuidedButton(card,L.T("ДАЛЬШЕ"),UiArt.Icon("map"),FollowGuidedGoal);}
            else GuidedButton(card,L.T("ВЫРАСТИТЬ ЕДУ"),VillageArt.Building(3,1),()=>OpenGuidedBuilding(3));
        }
        void OpenRecipeStep(int building)
        {
            var p=game.Economy.Profile;var card=VillagePanel(L.T("1. Выбери изделие"));
            int count=0;
            for(int i=0;i<VillageCatalog.Recipes.Length;i++)
            {
                int id=i;var recipe=VillageCatalog.Recipes[i];if((int)recipe.building!=building||!VillageCatalog.RecipeAvailable(p,i))continue;
                count++;GuidedButton(card,L.T(recipe.title),VillageArt.Product((int)recipe.output),()=>OpenWorkerStep(building,id));
            }
            if(count==0)Text(card,L.T("Рецепты откроются с развитием деревни."),"description");
        }
        void OpenWorkerStep(int building,int recipe)
        {
            var v=game.Economy.Profile.village;var card=VillagePanel(L.T("2. Выбери работника"));
            for(int i=0;i<8;i++)
            {
                int worker=i;if(!v.residents[i].recruited)continue;
                var row=Box(card,"guided-worker");Icon(row,VillageArt.Resident(i),"village-resident-portrait");
                BoldText(row,L.T(VillageCatalog.ResidentNames[i]),"section-label");
                Text(row,v.residents[i].workplace<0?L.T("Свободен"):L.T(VillageCatalog.Buildings[v.residents[i].workplace]),"description");
                Button(row,L.T("ВЫБРАТЬ"),()=>ConfirmGuidedProduction(building,recipe,worker),"stone-button compact-button");
            }
        }
        void ConfirmGuidedProduction(int building,int recipe,int worker)
        {
            var d=VillageCatalog.Recipes[recipe];var card=VillagePanel(L.T("3. Начать работу"));Icon(card,VillageArt.Product((int)d.output),"guided-building-art");
            Text(card,L.T(d.title)+" · "+L.T(VillageCatalog.ResidentNames[worker]),"section-label");ShowVillageCost(card,d.cost);
            var v=game.Economy.Profile.village;
            if(v.residents[worker].workplace>=0&&v.residents[worker].workplace!=building)Text(card,L.T("Работник оставит прежнюю работу."),"footnote");
            Text(card,L.T("Производить до запаса 40. Уже оплаченная партия сохранится."),"footnote");
            GuidedButton(card,L.T("НАЧАТЬ"),UiArt.Icon("village"),()=>VillageCommand(()=>game.Economy.TryConfigureVillage(building,recipe,worker,40),()=>OpenGuidedBuilding(building),"village-worker"),"production-start");
        }
    }
}
