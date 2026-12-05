using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace PickaxeFall
{
    public sealed partial class GameHud
    {
        VisualElement villageView;
        VillageMapView villageMap;
        Label villageSummary,villageChapter,villageNotice;
        float villageUiAt;
        int openedVillageBuilding=-1;
        void BuildVillageView(VisualElement parent)
        {
            villageView=Box(parent,"village-page");villageView.name="village-page";
            var top=Box(villageView,"village-top");
            villageChapter=BoldText(top,"","village-heading");villageSummary=Text(top,"","village-summary");
            var actions=Box(top,"village-actions");
            Button(actions,L.T("ОБЩИНА"),OpenVillageCommunity,"stone-button village-small").name="village-community";
            Button(actions,L.T("ИЗДЕЛИЯ"),OpenVillageStorage,"stone-button village-small").name="village-storage";
            Button(actions,L.T("СНАБЖЕНИЕ"),OpenVillageFood,"stone-button village-small").name="village-food";
            villageNotice=Text(top,"","village-notice");
            villageMap=new VillageMapView(villageView,()=>game.Economy.Profile.village,OpenVillageBuilding);
            var bottom=Box(villageView,"village-actions");
            Button(bottom,L.T("ОБЩИЙ ВИД"),villageMap.ResetView,"stone-button village-small");
            Button(bottom,L.T("ЭКСПЕДИЦИИ"),OpenExpeditions,"stone-button village-small").name="village-expeditions";
            Button(bottom,L.T("ПРИПАСЫ"),OpenPreparation,"stone-button village-small").name="village-preparation";
        }
        bool VillageCommand(Func<bool> command,Action success=null)
        {
            if(!game.VillageAction(command))return false;
            villageMap.Refresh();RefreshVillageSummary();success?.Invoke();return true;
        }
        void RefreshVillageSummary()
        {
            if(villageView==null)return;
            var p=game.Economy.Profile;var v=p.village;
            villageChapter.text=game.Economy.VillageOpen?L.T(VillageCatalog.Chapters[v.chapter-1]):L.T("Деревня · уровень профиля 2");
            villageSummary.text=L.F("Репутация {0} · Знаки {1}\nПайки {2} / {3} · Жители {4} / {5}",v.reputation,v.signs,v.pantry,VillageCatalog.PantryCapacity(v),v.residents.Count(r=>r.recruited),VillageCatalog.Housing(v));
            villageNotice.text=!game.Economy.VillageOpen?L.T("Откроется на втором уровне профиля."):!v.started?L.T("Нажми на площадь, чтобы встретить первых жителей."):v.pantry==0?L.T("Пайки закончились. Проверь ферму и кладовую."):L.T("Нажми на дом. Карту можно двигать и приближать.");
        }
        void TickVillageView()
        {
            if(CurrentTab!=HubTab.Village||Time.unscaledTime<villageUiAt)return;
            villageUiAt=Time.unscaledTime+1;RefreshVillageSummary();villageMap?.Refresh();
        }
        VisualElement VillagePanel(string title,Action back=null)
        {
            var card=OpenModal(title);card.AddToClassList("village-dialog");
            var top=Box(card,"village-actions");
            Button(top,L.T("ЗАКРЫТЬ"),()=>{openedVillageBuilding=-1;CloseModal();},"stone-button village-small").name="village-close";
            if(back!=null)Button(top,L.T("НАЗАД"),back,"stone-button village-small");
            return card;
        }
        void OpenVillageCommunity()
        {
            if(!game.CanTrade)return;
            var p=game.Economy.Profile;var v=p.village;var card=VillagePanel(L.T("Площадь общины"));
            if(!game.Economy.VillageOpen){Text(card,L.T("Деревня откроется на втором уровне профиля."),"description");return;}
            if(!v.started)
            {
                Text(card,L.T("У старой шахты осталось поселение. Здесь можно снова зажечь огни. Илья и Марта уже ждут на площади."),"description");
                Text(card,L.T("Шахта даёт сырьё. Жители делают изделия. Экспедиции открывают новые возможности. Начни с дома и фермы."),"description");
                Button(card,L.T("ВОССТАНОВИТЬ ПОСЕЛЕНИЕ"),()=>VillageCommand(game.Economy.TryStartVillage,()=>OpenVillageGuide(0)),"stone-button primary").name="village-start";return;
            }
            BoldText(card,L.F("Глава {0} · {1}",Math.Min(6,v.chapter),L.T(VillageCatalog.Chapters[v.chapter-1])),"section-label");
            if(v.hasOfflineReport)Text(card,L.F("Пока тебя не было: изготовлено {0}, потрачено пайков {1}.",v.offlineProduced,v.offlineMeals),"description");
            if(v.chapter<=6)
            {
                int done=Enumerable.Range((v.chapter-1)*4,4).Count(i=>v.missions[i]);
                Text(card,L.F("Экспедиции главы: {0} / 4\nРепутация: {1} / {2}",done,v.reputation,VillageCatalog.ReputationGates[v.chapter-1]),"description");
                foreach(var building in VillageCatalog.ChapterBuildings(v.chapter))
                    Text(card,(VillageCatalog.Level(v,building)>=VillageCatalog.ChapterBuildingLevel(v.chapter,building)?"✓ ":"○ ")+L.T(VillageCatalog.Buildings[(int)building])+L.F(" · ур. {0}",VillageCatalog.ChapterBuildingLevel(v.chapter,building)),"description");
                Button(card,L.T("ЗАВЕРШИТЬ ГЛАВУ"),()=>VillageCommand(game.Economy.TryAdvanceVillageChapter,()=>{Celebrate(L.T("ДЕРЕВНЯ РАСТЁТ"));OpenVillageCommunity();}),"stone-button primary").name="village-chapter-complete";
            }
            else
            {
                Text(card,L.T("Все огни зажжены. Жители дома. Теперь можно браться за трудные экспедиции и украшать площадь."),"description");
                Button(card,L.T("УКРАСИТЬ ПЛОЩАДЬ"),()=>VillageCommand(game.Economy.TryVillageDecoration,OpenVillageCommunity),"stone-button compact-button");
            }
            Button(card,L.T("УЛУЧШИТЬ ПЛОЩАДЬ"),()=>OpenVillageBuildingDetails(0),"stone-button compact-button");
            Button(card,L.T("КАК ВСЁ УСТРОЕНО"),()=>OpenVillageGuide(0),"stone-button compact-button");
            Button(card,L.T("ЖИТЕЛИ"),OpenVillageResidents,"stone-button compact-button").name="village-residents";
            Button(card,L.T("ТОРГОВЫЕ ЗАКАЗЫ"),OpenVillageOrders,"stone-button compact-button").name="village-orders";
            Button(card,L.T("ЭКСПЕДИЦИИ"),OpenExpeditions,"stone-button compact-button");
        }
        void OpenVillageGuide(int page)
        {
            var card=VillagePanel(L.T("Добро пожаловать в деревню"),OpenVillageCommunity);
            string[] headings={"Дом и ферма","Работа жителей","Запасы и дорога","Община"};
            string[] pages={
                "Начни с дома у колодца и фермы. Два первых жителя уже здесь. На ферме выбери урожай и назначь Марту: своё дело она делает быстрее.",
                "Жители работают, пока ты в шахте или вне игры. Они едят только во время работы. Урожай нужно собрать на склад, а продукты — перенести в кладовую. Без еды работа остановится; ничего не пропадёт.",
                "Выбери рецепт и нужный запас. Мастерская будет повторять партии, пока хватает сырья и места. Уже начатая партия не потеряется при смене работника. Припасы для спуска откроются позже.",
                "В каждой главе четыре экспедиции и несколько построек. За помощь жители дают знаки и репутацию. Знаки нужны для новых жителей и чертежей. Заказы можно менять бесплатно, у них нет срока."};
            BoldText(card,L.T(headings[page]),"section-label");Text(card,L.T(pages[page]),"description");
            Button(card,page<3?L.T("ДАЛЬШЕ"):L.T("В ДЕРЕВНЮ"),()=>{if(page<3)OpenVillageGuide(page+1);else CloseModal();},"stone-button primary").name="village-guide-next";
        }
        void OpenVillageBuilding(int index)
        {
            if(!game.Economy.Profile.village.started||index==0){OpenVillageCommunity();return;}
            OpenVillageBuildingDetails(index);
        }
        void OpenVillageBuildingDetails(int index)
        {
            openedVillageBuilding=index;
            var p=game.Economy.Profile;var v=p.village;var b=v.buildings[index];
            var card=VillagePanel(L.T(VillageCatalog.Buildings[index]));
            Icon(card,VillageArt.Building(index,b.level),"village-detail-art");
            Text(card,L.F("Уровень {0} / 3",b.level),"section-label");
            var live=Text(card,"","description");
            void UpdateStatus(){var current=game.Economy.Profile.village.buildings[index];if(card.panel!=null)live.text=VillageSimulation.Status(game.Economy.Profile,index,game.Economy.VillageReservation())+(current.batchActive?L.F(" · осталось работы: {0} с",Math.Ceiling(current.workRemaining)):"");}
            card.schedule.Execute(UpdateStatus).Every(1000);UpdateStatus();
            if(index==3)Button(card,L.T("СОБРАТЬ УРОЖАЙ"),()=>VillageCommand(game.Economy.TryCollectHarvest,()=>OpenVillageBuildingDetails(index)),"stone-button compact-button").name="harvest-collect";
            if(index is 1 or 2){Text(card,L.T("Дома дают места для жителей. На третьем уровне здесь помещается четверо."),"description");Button(card,L.T("ЖИТЕЛИ"),OpenVillageResidents,"stone-button compact-button");}
            if(index==4)Button(card,L.T("ОТКРЫТЬ СКЛАД"),OpenVillageStorage,"stone-button compact-button");
            if(index==5)Button(card,L.T("ПОПОЛНИТЬ ПАЙКИ"),()=>VillageCommand(game.Economy.TryFillPantry,()=>OpenVillageBuildingDetails(index)),"stone-button compact-button");
            if(index==10)Button(card,L.T("ЗАКАЗЫ"),OpenVillageOrders,"stone-button compact-button");
            if(index==11){Button(card,L.T("ЭКСПЕДИЦИИ"),OpenExpeditions,"stone-button compact-button");Button(card,L.T("ЧЕРТЕЖИ И ПРИПАСЫ"),OpenPreparation,"stone-button compact-button");}
            if(b.level>0&&VillageCatalog.Recipes.Any(r=>(int)r.building==index))
            {
                Button(card,L.T("НАЗНАЧИТЬ РАБОТНИКА"),()=>OpenWorkers(index),"stone-button compact-button").name="assign-workers";
                Text(card,L.T("Выбери поручение. Производство повторяется до нужного запаса. Своё дело житель делает на 25% быстрее."),"description");
                for(int n=0;n<VillageCatalog.Recipes.Length;n++)
                {
                    int recipe=n;var def=VillageCatalog.Recipes[n];if((int)def.building!=index)continue;
                    var row=Box(card,"village-recipe-row");
                    Icon(row,VillageArt.Product((int)def.output),"village-good-icon");BoldText(row,L.T(def.title)+$" ×{def.count}","skill-summary");
                    Text(row,L.F("{0} мин работы",Progression.Number(def.seconds/60d)),"description");
                    ShowVillageCost(row,def.cost);
                    var select=Button(row,b.recipe==n?L.T("ВЫБРАНО"):L.T("ПОРУЧИТЬ"),()=>VillageCommand(()=>game.Economy.TryVillageRecipe(index,recipe,b.target),()=>OpenVillageBuildingDetails(index)),"stone-button compact-button");
                    select.name="village-recipe-"+n;select.SetEnabled(VillageCatalog.RecipeAvailable(p,n));
                    Button(row,L.T("СБЕРЕЧЬ СЫРЬЁ"),()=>VillageCommand(()=>game.Economy.TryPinVillageGoal(-1,recipe)),"stone-button village-small");
                }
                if(b.recipe>=0)
                {
                    var target=new IntegerField(L.T("Нужный запас")){value=b.target,name="village-production-target"};card.Add(target);
                    Button(card,L.T("СОХРАНИТЬ ЗАПАС"),()=>VillageCommand(()=>game.Economy.TryVillageRecipe(index,b.recipe,Math.Clamp(target.value,0,10000)),()=>OpenVillageBuildingDetails(index)),"stone-button compact-button");
                    Text(card,L.T("0 — не начинать новые партии. Уже начатая партия сохранится."),"footnote");
                }
            }
            if(b.level<3&&b.constructionUntil==0)
            {
                Text(card,L.F("Следующий уровень · нужна глава {0}",VillageCatalog.BuildChapter(v,index)),"section-label");
                var cost=VillageCatalog.BuildCost(v,index);ShowVillageCost(card,cost);
                var build=Button(card,b.level==0?L.T("ВОССТАНОВИТЬ"):L.T("УЛУЧШИТЬ ПОСТРОЙКУ"),()=>ConfirmVillageBuild(index),"stone-button primary");build.name="village-build-"+index;
                void BuildAvailability(){var current=game.Economy.Profile;var site=current.village.buildings[index];build.SetEnabled(site.constructionUntil==0&&site.level<3&&VillageCatalog.BuildChapter(current.village,index)<=current.village.chapter&&VillageSimulation.CanPay(current,VillageCatalog.BuildCost(current.village,index)));}
                BuildAvailability();card.schedule.Execute(BuildAvailability).Every(1000);
                Button(card,L.T("СБЕРЕЧЬ НА ПОСТРОЙКУ"),()=>VillageCommand(()=>game.Economy.TryPinVillageGoal(index,-1)),"stone-button compact-button");
            }
        }
        void ConfirmVillageBuild(int index)
        {
            var card=VillagePanel(L.T("Начать строительство?"),()=>OpenVillageBuildingDetails(index));
            ShowVillageCost(card,VillageCatalog.BuildCost(game.Economy.Profile.village,index));
            Text(card,L.T("Материалы будут потрачены. Стройка займёт 10 секунд и продолжится после выхода."),"description");
            Button(card,L.T("СТРОИТЬ"),()=>VillageCommand(()=>game.Economy.TryBuildVillage(index),()=>{CloseModal();Celebrate(L.T("СТРОЙКА НАЧАЛАСЬ"));}),"stone-button primary").name="village-build-confirm";
        }
        void ShowVillageCost(VisualElement parent,VillageCost cost)
        {
            var container=Box(parent,"village-current-cost");
            var lastRaw=new long[cost.raw.Length];var lastGoods=new long[cost.goods.Length];
            long lastCoins=-1,lastSigns=-1;bool drawn=false;
            void DrawCost()
            {
                var p=game.Economy.Profile;
                bool changed=!drawn || cost.coins>0&&lastCoins!=p.coins || cost.signs>0&&lastSigns!=p.village.signs;
                for(int i=0;i<lastRaw.Length;i++)if(cost.raw[i]>0&&lastRaw[i]!=p.resources[i])changed=true;
                for(int i=0;i<lastGoods.Length;i++)if(cost.goods[i]>0&&lastGoods[i]!=p.village.goods[i])changed=true;
                if(!changed)return;
                drawn=true;lastCoins=p.coins;lastSigns=p.village.signs;
                Array.Copy(p.resources,lastRaw,lastRaw.Length);Array.Copy(p.village.goods,lastGoods,lastGoods.Length);
                container.Clear();


                if(cost.coins>0)BoldText(container,L.F("{0} / {1} мон.",p.coins,cost.coins),p.coins>=cost.coins?"cost-enough description":"cost-short description");
                if(cost.signs>0)Text(container,L.F("Знаки: {0} / {1}",p.village.signs,cost.signs),"description");
                var grid=Box(container,"recipe-materials");
                foreach(var kind in ResourceInventory.Materials)if(cost.raw[(int)kind]>0)RecipeChip(grid,kind,p.resources[(int)kind],cost.raw[(int)kind]);
                for(int i=0;i<11;i++)if(cost.goods[i]>0)
                {
                    var row=Box(container,"village-good-cost");Icon(row,VillageArt.Product(i),"village-good-icon");
                    Text(row,L.T(VillageCatalog.Goods[i])+" · "+Exact(p.village.goods[i])+" / "+Exact(cost.goods[i]),p.village.goods[i]>=cost.goods[i]?"cost-enough description":"cost-short description");
                }
            }
            DrawCost();container.schedule.Execute(DrawCost).Every(1000);
        }
        void OpenWorkers(int building)
        {
            var card=VillagePanel(L.T("Кто будет работать?"),()=>OpenVillageBuilding(building));
            var v=game.Economy.Profile.village;
            for(int i=0;i<8;i++)
            {
                int resident=i;if(!v.residents[i].recruited)continue;
                var r=v.residents[i];var row=Box(card,"village-resident-row");Icon(row,VillageArt.Resident(i),"village-resident-portrait");
                BoldText(row,L.T(VillageCatalog.ResidentNames[i])+" · "+L.T(VillageCatalog.Professions[i]),"skill-summary");
                Text(row,r.workplace<0?L.T("Свободен"):L.T(VillageCatalog.Buildings[r.workplace]),"description");
                Button(row,r.workplace==building?L.T("ОСВОБОДИТЬ"):L.T("НАЗНАЧИТЬ"),()=>VillageCommand(()=>game.Economy.TryAssignResident(resident,r.workplace==building?-1:building),()=>OpenWorkers(building)),"stone-button compact-button").name="village-worker-"+i;
            }
        }
        void OpenVillageResidents()
        {
            var card=VillagePanel(L.T("Жители поселения"),OpenVillageCommunity);var v=game.Economy.Profile.village;
            for(int i=0;i<8;i++)
            {
                int resident=i;var row=Box(card,"village-resident-row");Icon(row,VillageArt.Resident(i),"village-resident-portrait");
                BoldText(row,L.T(VillageCatalog.ResidentNames[i])+" · "+L.T(VillageCatalog.Professions[i]),"section-label");
                Text(row,L.T(VillageCatalog.ResidentStories[i]),"description");
                Text(row,v.residents[i].recruited?L.T("УЖЕ С НАМИ"):L.F("Глава {0} · знаков {1}",VillageCatalog.ResidentChapter[i],VillageCatalog.ResidentSigns[i]),"description");
                if(!v.residents[i].recruited)Button(row,L.T("ПРИГЛАСИТЬ"),()=>VillageCommand(()=>game.Economy.TryRecruitResident(resident),OpenVillageResidents),"stone-button compact-button").name="village-recruit-"+i;
            }
        }
        void OpenVillageFood()
        {
            var card=VillagePanel(L.T("Снабжение деревни"));var v=game.Economy.Profile.village;
            Text(card,L.F("Пайки: {0} / {1}\nПродукты на складе: {2}\nУрожай на ферме: {3}",v.pantry,VillageCatalog.PantryCapacity(v),v.goods[0],v.harvest),"description");
            Text(card,L.T("Один паёк — 10 минут работы одного жителя. Если нет работы, еда не тратится. Фермер может продержаться без пайков 15 минут; после еды этот запас восстанавливается."),"description");
            Button(card,L.T("СОБРАТЬ УРОЖАЙ"),()=>VillageCommand(game.Economy.TryCollectHarvest,OpenVillageFood),"stone-button compact-button");
            Button(card,L.T("ПОПОЛНИТЬ КЛАДОВУЮ"),()=>VillageCommand(game.Economy.TryFillPantry,OpenVillageFood),"stone-button primary").name="village-pantry-fill";
            long count=Math.Min(4,Math.Max(0,VillageCatalog.PantryCapacity(v)-v.pantry));
            Button(card,L.F("ПАЙКИ: {0} · {1} МОН.",count,5*count),()=>VillageCommand(game.Economy.TryBuyEmergencyFood,OpenVillageFood),"stone-button compact-button").SetEnabled(count>0&&game.Wallet>=5*count);
            Text(card,L.T("Если еды нет, собери урожай или продай немного добычи. Бесплатные спуски доступны всегда."),"footnote");
        }
        void OpenVillageStorage()
        {
            var card=VillagePanel(L.T("Склад деревни"));var v=game.Economy.Profile.village;
            Text(card,L.F("Вместимость каждого вида: {0}",VillageCatalog.StorageCapacity(v)),"description");
            for(int i=0;i<11;i++){var row=Box(card,"village-good-cost");Icon(row,VillageArt.Product(i),"village-good-icon");BoldText(row,L.T(VillageCatalog.Goods[i])+" · "+Exact(v.goods[i]),"description");}
            Button(card,L.T("СНЯТЬ ЦЕЛЬ ДЕРЕВНИ"),()=>VillageCommand(()=>game.Economy.TryPinVillageGoal(-1,-1)),"stone-button compact-button");
        }
        void OpenVillageOrders()
        {
            var card=VillagePanel(L.T("Заказы общины"),OpenVillageCommunity);var v=game.Economy.Profile.village;
            Text(card,L.T("У заказов нет срока. Изделия обмениваются на монеты, знаки и репутацию. После сдачи появится новый заказ."),"description");
            for(int i=0;i<3;i++)
            {
                int slot=i;var order=v.orders[i];if(order==null)continue;
                var row=Box(card,"village-order");Icon(row,VillageArt.Product(order.good),"village-good-icon");
                BoldText(row,L.T(VillageCatalog.Goods[order.good])+" ×"+order.quantity,"section-label");
                Text(row,L.F("Монеты {0} · знаки {1} · репутация {2}",order.coins,order.signs,order.reputation),"description");
                var deliver=Button(row,L.T("СДАТЬ ЗАКАЗ"),()=>VillageCommand(()=>game.Economy.TryVillageOrder(slot,true),OpenVillageOrders),"stone-button compact-button");deliver.name="village-order-"+i;
                void Availability(){bool ready=game.Economy.Profile.village.goods[order.good]-game.Economy.VillageReservation().goods[order.good]>=order.quantity;deliver.SetEnabled(ready);deliver.EnableInClassList("buy-ready",ready);}
                Availability();row.schedule.Execute(Availability).Every(1000);
                Button(row,L.T("ОТКЛОНИТЬ"),()=>VillageCommand(()=>game.Economy.TryVillageOrder(slot,false),OpenVillageOrders),"stone-button village-small");
            }
        }
        void OpenPreparation()
        {
            var card=VillagePanel(L.T("Подготовка к спуску"));var v=game.Economy.Profile.village;
            Text(card,L.T("Два разных припаса. Срабатывают автоматически и тратятся при старте. При неудаче не возвращаются; продолжение сохранённого спуска не тратит новые."),"description");
            string[] effects={L.T("+10% максимальной прочности"),L.T("−20% урона лавы"),L.T("+10% восстановления энергии")};
            for(int slot=0;slot<2;slot++)
            {
                int s=slot;BoldText(card,L.F("Слот {0}",slot+1),"section-label");
                Button(card,L.T("БЕЗ ПРИПАСА"),()=>VillageCommand(()=>game.Economy.TryPrepareSlot(s,-1),OpenPreparation),"stone-button compact-button");
                for(int i=0;i<3;i++)
                {
                    int item=i;var row=Box(card,"village-recipe-row");Icon(row,VillageArt.Product(8+i),"village-good-icon");
                    Text(row,L.T(VillageCatalog.Goods[8+i])+" · "+effects[i]+" · "+L.F("В запасе: {0}",v.goods[8+i]),"description");
                    if(!v.blueprints[i])Button(row,L.F("ИЗУЧИТЬ · {0} ЗНАКОВ",new[]{6,12,8}[i]),()=>VillageCommand(()=>game.Economy.TryUnlockBlueprint(item),OpenPreparation),"stone-button compact-button");
                    else Button(row,v.loadout[slot]==i?L.T("ВЫБРАНО"):L.T("ВЗЯТЬ"),()=>VillageCommand(()=>game.Economy.TryPrepareSlot(s,item),OpenPreparation),"stone-button compact-button");
                }
            }
        }
        void ConfirmAbandonExpedition()
        {
            var card=VillagePanel(L.T("Завершить экспедицию?"));
            Text(card,L.T("Добыча останется в рюкзаке. Сюжетной награды не будет, а взятые припасы не вернутся."),"description");
            Button(card,L.T("ЗАВЕРШИТЬ ПОПЫТКУ"),()=>{CloseModal();game.AbandonRun();},"stone-button primary").name="confirm-abandon-expedition";
        }
        void OpenExpeditions()
        {
            var card=VillagePanel(L.T("Экспедиции"));var v=game.Economy.Profile.village;
            if(!v.started){Text(card,L.T("Сначала встреть жителей на площади."),"description");return;}
            Text(card,L.T("Кирка указана заранее. Её купленные улучшения действуют. Вход бесплатный; добыча остаётся даже при неудаче. Основное сырьё выгоднее добывать в обычной шахте."),"description");
            foreach(var def in VillageCatalog.Missions)
            {
                if(def.chapter>Math.Min(v.chapter,6))continue;
                int id=def.id;var row=Box(card,"village-order");
                Icon(row,PixelArt.Pickaxe(def.tier),"village-good-icon");
                BoldText(row,(v.missions[id]?"✓ ":"")+L.T(def.title),"section-label");
                Text(row,L.T(def.story),"description");
                Text(row,WorldCatalog.Name(def.map)+" · "+L.T(game.ShopBalance.pickaxes[def.tier].title)+" · "+def.depth+L.T(" м"),"description");
                Text(row,def.goal==ExpeditionGoal.Reach?L.F("Доберись до {0} м.",def.depth):def.goal==ExpeditionGoal.Recover?L.T("Открой контейнер в отмеченном слое."):def.goal==ExpeditionGoal.Samples?L.F("Добудь образцы: {0} ×{1}",GameBalance.BlockName(def.sample),def.target):L.F("Расчисти блоков в отмеченном слое: {0}",def.target),"description");
                if(def.goal==ExpeditionGoal.Samples)Text(row,L.T("Отмеченные образцы идут общине. Остальная добыча остаётся в рюкзаке."),"footnote");
                if(!v.missions[id])Text(row,L.F("Первая награда: {0} мон. · {1} знаков · {2} репутации",40*def.chapter,VillageCatalog.SignsReward(def.chapter),VillageCatalog.ReputationReward(def.chapter)),"cost-enough description");
                else Text(row,L.T("Сюжетная награда уже получена."),"footnote");
                if(v.missionBestTicks[id]>0)Text(row,L.F("Лучшее время: {0} с",Progression.Number(v.missionBestTicks[id]/60d)),"footnote");
                string reason=game.ExpeditionUnavailable(id);
                var start=Button(row,L.T("ОТПРАВИТЬСЯ"),()=>{if(game.StartExpedition(id)){CloseModal();SelectTab(HubTab.Mine);}},"stone-button compact-button");start.name="expedition-start-"+id;start.SetEnabled(reason==null&&game.Phase!=RunPhase.Equipped);
                if(reason!=null)Text(row,reason,"footnote");
                if(v.chapter>=7)Button(row,L.T("СЛОЖНОЕ ИСПЫТАНИЕ"),()=>{if(game.StartExpedition(id,true)){CloseModal();SelectTab(HubTab.Mine);}},"stone-button compact-button");
            }
            Button(card,L.T("ПОДГОТОВИТЬ ПРИПАСЫ"),OpenPreparation,"stone-button compact-button");
        }
    }
}
