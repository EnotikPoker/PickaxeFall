using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
namespace PickaxeFall
{
    public sealed partial class GameHud
    {
        static readonly string[] BuildingPurpose={"Здесь жители выбирают, что восстановить дальше.","В этом доме живут работники деревни.","Ещё один дом для новых жителей.","Выращивает продукты для работников и походных рационов.","Хранит изготовленные изделия.","Хранит еду для работников и готовит рационы.","Заготавливает древесину для строительства.","Делает строительные детали из добытой породы.","Переплавляет руду в слитки и заготовки.","Изготавливает инструменты, стекло и припасы.","Обменивает изделия на монеты и знаки общины.","Здесь готовятся экспедиции и исследовательские приборы."};
        void OpenFriendlyBuilding(int index,bool settings)
        {
            openedVillageBuilding=index;var p=game.Economy.Profile;var v=p.village;var b=v.buildings[index];
            var card=VillagePanel(L.T(VillageCatalog.Buildings[index]));
            var summary=Box(card,"building-summary");Icon(summary,VillageArt.Building(index,b.level),"village-detail-art");
            Text(summary,L.T(BuildingPurpose[index]),"description");
            var tabs=Box(card,"village-detail-tabs");Button(tabs,L.T("РАБОТА"),()=>OpenFriendlyBuilding(index,false),"stone-button village-small");
            Button(tabs,L.T("УЛУЧШЕНИЕ"),()=>OpenBuildingUpgrade(index),"stone-button village-small");
            if(b.constructionUntil>0)
            {
                var status=Text(card,"","village-status");
                card.schedule.Execute(()=>{if(card.panel==null)return;var site=game.Economy.Profile.village.buildings[index];status.text=L.F("Строится · осталось {0} с",Math.Max(0,(site.constructionUntil-game.Platform.UtcMilliseconds+999)/1000));if(site.constructionUntil==0)OpenFriendlyBuilding(index,false);}).Every(500);return;
            }
            if(b.level==0)
            {
                Text(card,L.T("Пока здесь руины. Восстанови здание, чтобы начать работу."),"description");ShowVillageCost(card,VillageCatalog.BuildCost(v,index));
                var reason=VillageCatalog.BuildChapter(v,index)>v.chapter?L.F("Откроется в главе {0}",VillageCatalog.BuildChapter(v,index)):!VillageSimulation.CanPay(p,VillageCatalog.BuildCost(v,index))?L.T("Собери недостающие материалы."):null;
                if(reason!=null)Text(card,reason,"village-status");
                var build=Button(card,L.T("ВОССТАНОВИТЬ"),()=>ConfirmVillageBuild(index),"stone-button primary");build.name="village-build-"+index;build.SetEnabled(reason==null);return;
            }
            if(index==0){OpenVillageCommunity();return;}
            if(index is 1 or 2)
            {Text(card,L.F("Мест для жителей: {0}",b.level==3?4:b.level),"village-status");Button(card,L.T("ПОСМОТРЕТЬ ЖИТЕЛЕЙ"),OpenVillageResidents,"stone-button primary");return;}
            if(index==4){Button(card,L.T("ОТКРЫТЬ СКЛАД"),OpenVillageStorage,"stone-button primary");return;}
            if(index==10){Button(card,L.T("ПОСМОТРЕТЬ ЗАКАЗЫ"),OpenVillageOrders,"stone-button primary");return;}
            if(index==11)Button(card,L.T("ЭКСПЕДИЦИИ"),OpenExpeditions,"stone-button compact-button");
            if(index==3&&v.harvest>0)Button(card,L.F("СОБРАТЬ УРОЖАЙ · {0}",v.harvest),()=>VillageCommand(game.Economy.TryCollectHarvest,()=>OpenFriendlyBuilding(index,false),"village-harvest"),"stone-button primary").name="harvest-collect";
            if(index==5)Button(card,L.T("ПОПОЛНИТЬ КЛАДОВУЮ"),OpenVillageFood,"stone-button compact-button");
            var live=Text(card,"","village-status");var track=Box(card,"production-progress");var fill=Box(track,"production-progress-fill");
            void UpdateStatus()
            {
                if(card.panel==null)return;var current=game.Economy.Profile;var site=current.village.buildings[index];
                live.text=FriendlyStatus(current,index);
                fill.style.width=Length.Percent(site.batchActive?100f*(1-(float)(site.workRemaining/VillageCatalog.Recipes[site.batchRecipe].seconds)):0);
            }
            UpdateStatus();card.schedule.Execute(UpdateStatus).Every(1000);
            int[] recipes=Enumerable.Range(0,VillageCatalog.Recipes.Length).Where(i=>(int)VillageCatalog.Recipes[i].building==index&&VillageCatalog.RecipeAvailable(p,i)).ToArray();
            int[] workers=Enumerable.Range(0,8).Where(i=>v.residents[i].recruited).ToArray();
            if(recipes.Length==0){Text(card,L.T("Новые рецепты откроются с развитием деревни."),"description");return;}
            if(b.recipe>=0&&!settings)
            {
                var def=VillageCatalog.Recipes[b.recipe];Icon(card,VillageArt.Product((int)def.output),"village-good-icon");
                BoldText(card,L.T(def.title)+L.F(" · запас до {0}",b.target),"section-label");
                var assigned=workers.Where(i=>v.residents[i].workplace==index).ToArray();
                Text(card,assigned.Length==0?L.T("Работник не назначен"):string.Join(", ",assigned.Select(i=>L.T(VillageCatalog.ResidentNames[i]))),"description");
                if(assigned.Length==0)Button(card,L.T("НАЗНАЧИТЬ РАБОТНИКА"),()=>OpenFriendlyBuilding(index,true),"stone-button primary").name="assign-workers";
                else if(v.pantry==0)Button(card,L.T("ПРОВЕРИТЬ ЕДУ"),OpenVillageFood,"stone-button primary");
                else if(!siteCanPay())Button(card,L.T("ПОСМОТРЕТЬ СЫРЬЁ"),()=>OpenFriendlyBuilding(index,true),"stone-button primary");
                Button(card,L.T("НАСТРОЙКИ ПРОИЗВОДСТВА"),()=>OpenFriendlyBuilding(index,true),"stone-button compact-button");
                if(b.target==0)Button(card,L.T("ПРОДОЛЖИТЬ РАБОТУ"),()=>VillageCommand(()=>game.Economy.TryVillageRecipe(index,b.recipe,40),()=>OpenFriendlyBuilding(index,false)),"stone-button primary");
                bool siteCanPay()=>b.batchActive||VillageSimulation.CanPay(p,def.cost);
                return;
            }
            BoldText(card,L.T("1. Что изготовить?"),"section-label");
            var recipeField=new DropdownField(recipes.Select(i=>L.T(VillageCatalog.Recipes[i].title)).ToList(),Math.Max(0,Array.IndexOf(recipes,b.recipe))){name="production-recipe"};card.Add(recipeField);
            var costBox=Box(card,"production-selected-cost");void Cost(){costBox.Clear();ShowVillageCost(costBox,VillageCatalog.Recipes[recipes[recipeField.index]].cost);}Cost();recipeField.RegisterValueChangedCallback(_=>Cost());
            BoldText(card,L.T("2. Кто будет работать?"),"section-label");
            if(workers.Length==0){Button(card,L.T("ПРИГЛАСИТЬ ЖИТЕЛЯ"),OpenVillageResidents,"stone-button primary");return;}
            int assignedIndex=Array.FindIndex(workers,i=>v.residents[i].workplace==index);
            var workerField=new DropdownField(workers.Select(i=>L.T(VillageCatalog.ResidentNames[i])+" · "+L.T(VillageCatalog.Professions[i])+(v.residents[i].workplace>=0&&v.residents[i].workplace!=index?" · "+L.T(VillageCatalog.MapLabels[v.residents[i].workplace]):"")).ToList(),Math.Max(0,assignedIndex)){name="production-worker"};card.Add(workerField);
            Text(card,L.T("Назначенный сюда житель покинет прежнюю работу. Уже начатая партия сохранится."),"footnote");
            var advanced=new Foldout{text=L.T("Нужный запас и остановка"),value=false};card.Add(advanced);
            var target=new IntegerField(L.T("Изготовить до запаса")){value=Math.Max(1,b.target),name="village-production-target"};advanced.Add(target);
            if(b.recipe>=0)Button(advanced,L.T("НЕ НАЧИНАТЬ НОВЫЕ ПАРТИИ"),()=>VillageCommand(()=>game.Economy.TryVillageRecipe(index,b.recipe,0),()=>OpenFriendlyBuilding(index,false)),"stone-button compact-button");
            Button(card,L.T("3. НАЧАТЬ РАБОТУ"),()=>VillageCommand(()=>game.Economy.TryConfigureVillage(index,recipes[recipeField.index],workers[workerField.index],Math.Clamp(target.value,1,10000)),()=>OpenFriendlyBuilding(index,false),"village-worker"),"stone-button primary").name="production-start";
        }
        static string FriendlyStatus(PlayerProfile p,int index)
        {
            var v=p.village;var b=v.buildings[index];
            if(b.recipe<0)return L.T("Выбери изделие и работника.");
            var def=VillageCatalog.Recipes[b.batchActive?b.batchRecipe:b.recipe];
            if(!v.residents.Any(r=>r.recruited&&r.workplace==index))return L.T("Нужен работник.");
            if(v.pantry==0&&!v.residents.Any(r=>r.recruited&&r.workplace==index&&(r.mealRemaining>0||index==3&&r.farmGrace>0)))return L.T("Закончилась еда. Пополни кладовую.");
            if(b.batchActive)return L.F("Работает · осталось {0} с",Math.Ceiling(b.workRemaining));
            long stock=def.output==VillageGood.Food?v.harvest:v.goods[(int)def.output];
            if(b.target==0)return L.T("Новые партии остановлены.");
            if(stock>=b.target)return L.T("Нужный запас готов.");
            long cap=def.output==VillageGood.Food?VillageCatalog.HarvestCapacity(v):VillageCatalog.StorageCapacity(v);
            if(cap-stock<def.count)return L.T("Нет места. Собери урожай или освободи склад.");
            foreach(var kind in ResourceInventory.Materials)if(p.resources[(int)kind]<def.cost.raw[(int)kind])return L.F("Не хватает: {0} ×{1}",GameBalance.BlockName(kind),def.cost.raw[(int)kind]-p.resources[(int)kind]);
            for(int i=0;i<11;i++)if(v.goods[i]<def.cost.goods[i])return L.F("Не хватает: {0} ×{1}",L.T(VillageCatalog.Goods[i]),def.cost.goods[i]-v.goods[i]);
            return L.T("Ожидает свободного сырья. Проверь закреплённые цели.");
        }
    }
}
