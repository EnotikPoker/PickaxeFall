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
            var goal=Box(top,"village-goal-banner");
            villageGoalIcon=Icon(goal,VillageArt.Building(1,1),"village-goal-icon");
            villageNotice=Text(goal,"","village-notice");
            GuidedButton(top,L.T("ПРОДОЛЖИТЬ"),UiArt.Icon("map"),FollowVillageGoal,"village-next-goal");
            var actions=Box(top,"village-actions");
            Button(actions,L.T("УПРАВЛЕНИЕ"),OpenVillageCommunity,"stone-button village-small").name="village-community";
            Button(actions,L.T("ЭКСПЕДИЦИИ"),OpenExpeditions,"stone-button village-small").name="village-expeditions";
            villageMap=new VillageMapView(villageView,()=>game.Economy.Profile.village,OpenVillageBuilding);
            Button(villageView,L.T("ОБЩИЙ ВИД"),villageMap.ResetView,"stone-button map-reset");
            if(game.VillageCamera)villageMap.Attach(game.VillageCamera,game.VillageCamera.gameObject.scene);
        }
        void FollowVillageGoal()
        {
            if(game.Economy.Profile.villageHints){FollowGuidedGoal();return;}
            var v=game.Economy.Profile.village;
            if(!v.started){OpenVillageCommunity();return;}
            if(v.guideStep<5){FollowVillageGuide();return;}
            foreach(var kind in VillageCatalog.ChapterBuildings(Math.Min(v.chapter,6)))
                if(VillageCatalog.Level(v,kind)<VillageCatalog.ChapterBuildingLevel(Math.Min(v.chapter,6),kind)){villageMap.Focus((int)kind);OpenVillageBuildingDetails((int)kind);return;}
            OpenExpeditions();
        }
        bool VillageCommand(Func<bool> command,Action success=null, string sound="village-tap")
        {
            if(!game.VillageAction(command))return false;
            game.Audio?.Play(sound);villageMap.Refresh();RefreshVillageSummary();success?.Invoke();return true;
        }
        void RefreshVillageSummary()
        {
            if(villageView==null)return;
            var p=game.Economy.Profile;var v=p.village;
            villageChapter.text=game.Economy.VillageOpen?L.T(VillageCatalog.Chapters[v.chapter-1]):L.T("Деревня · уровень профиля 2");
            villageSummary.text=L.F("Репутация {0} · Знаки {1} · Еда {2}/{3} · Жители {4}/{5}",v.reputation,v.signs,v.pantry,VillageCatalog.PantryCapacity(v),v.residents.Count(r=>r.recruited),VillageCatalog.Housing(v));
            Display(villageSummary,!p.villageHints);
            if(villageGoalIcon!=null){int goal=GuidedBuildingGoal();villageGoalIcon.style.backgroundImage=Background.FromSprite(goal==11?RelicArt.Icon(0):VillageArt.Building(goal,Math.Max(1,v.buildings[goal].level)));}
            villageNotice.text=v.started&&v.guideStep<5?L.T(VillageGuideSteps[v.guideStep]):!game.Economy.VillageOpen?L.T("Откроется на втором уровне профиля."):!v.started?L.T("Нажми на площадь, чтобы встретить первых жителей."):v.pantry==0?L.T("Пайки закончились. Проверь ферму и кладовую."):L.T("Нажми на дом. Карту можно двигать и приближать.");
            if(p.villageHints)villageNotice.text=GuidedGoalTitle();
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
            var p=game.Economy.Profile;var v=p.village;var card=VillagePanel(L.T("Управление деревней"));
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
            Button(card,L.T("УЛУЧШИТЬ ПЛОЩАДЬ"),()=>OpenBuildingUpgrade(0),"stone-button compact-button");
            Button(card,L.T("КАК ВСЁ УСТРОЕНО"),()=>OpenVillageGuide(0),"stone-button compact-button");
            Button(card,L.T("СКЛАД ИЗДЕЛИЙ"),OpenVillageStorage,"stone-button compact-button").name="village-storage";
            Button(card,L.T("ЕДА И КЛАДОВАЯ"),OpenVillageFood,"stone-button compact-button").name="village-food";
            Button(card,L.T("ПРИПАСЫ"),OpenPreparation,"stone-button compact-button").name="village-preparation";
            Button(card,L.T("ЖИТЕЛИ"),OpenVillageResidents,"stone-button compact-button").name="village-residents";
            Button(card,L.T("ТОРГОВЫЕ ЗАКАЗЫ"),OpenVillageOrders,"stone-button compact-button").name="village-orders";
            Button(card,L.T("ЭКСПЕДИЦИИ"),OpenExpeditions,"stone-button compact-button");
        }
        static readonly string[] VillageGuideSteps={"Восстанови дом у колодца.","Восстанови ферму.","Выбери урожай и назначь работника на ферму.","Дождись урожая и собери его на склад.","Перенеси продукты в кладовую."};
        void OpenVillageGuide(int page)
        {
            if(game.Economy.TrySetVillageHints(true)){FollowGuidedGoal();return;}
            var v=game.Economy.Profile.village;
            if(v.guideStep>=5){game.Economy.TryVillageGuide(true);v=game.Economy.Profile.village;}
            var card=VillagePanel(L.T("Первые шаги в деревне"));
            BoldText(card,L.F("Шаг {0} из 5",v.guideStep+1),"section-label");Text(card,L.T(VillageGuideSteps[v.guideStep]),"description");
            Button(card,L.T("ПОКАЗАТЬ"),FollowVillageGuide,"stone-button primary").name="village-guide-next";
            Button(card,L.T("ПРОПУСТИТЬ ОБУЧЕНИЕ"),()=>VillageCommand(()=>game.Economy.TryVillageGuide(false),()=>CloseModal()),"stone-button compact-button");
        }
        void FollowVillageGuide()
        {
            var v=game.Economy.Profile.village;CloseModal();
            if(v.guideStep==4){OpenVillageFood();return;}
            int building=v.guideStep==0?1:3;villageMap.Focus(building);OpenVillageBuildingDetails(building);
        }
        void OpenVillageBuilding(int index)
        {
            if(!game.Economy.Profile.village.started||index==0){OpenVillageCommunity();return;}
            OpenVillageBuildingDetails(index);
        }
        void OpenVillageBuildingDetails(int index){if(game.Economy.Profile.villageHints)OpenGuidedBuilding(index);else OpenFriendlyBuilding(index,false);}
        void OpenBuildingUpgrade(int index)
        {
            var p=game.Economy.Profile;var v=p.village;var b=v.buildings[index];
            var card=VillagePanel(L.T(VillageCatalog.Buildings[index]),()=>OpenVillageBuildingDetails(index));
            if(b.level<3&&b.constructionUntil==0)
            {
                Text(card,L.F("Следующий уровень · нужна глава {0}",VillageCatalog.BuildChapter(v,index)),"section-label");
                var cost=VillageCatalog.BuildCost(v,index);ShowVillageCost(card,cost);
                var build=Button(card,b.level==0?L.T("ВОССТАНОВИТЬ"):L.T("УЛУЧШИТЬ ПОСТРОЙКУ"),()=>ConfirmVillageBuild(index),"stone-button primary");build.name="village-build-"+index;
                void BuildAvailability(){var current=game.Economy.Profile;var site=current.village.buildings[index];build.SetEnabled(site.constructionUntil==0&&site.level<3&&VillageCatalog.BuildChapter(current.village,index)<=current.village.chapter&&VillageSimulation.CanPay(current,VillageCatalog.BuildCost(current.village,index)));}
                BuildAvailability();card.schedule.Execute(BuildAvailability).Every(1000);
                Button(card,L.T("СБЕРЕЧЬ НА ПОСТРОЙКУ"),()=>VillageCommand(()=>game.Economy.TryPinVillageGoal(index,-1)),"stone-button compact-button");
            }
            else Text(card,L.T(b.level==3?"Постройка полностью улучшена.":"Строительство уже идёт."),"description");
        }
        void ConfirmVillageBuild(int index)
        {
            var card=VillagePanel(L.T("Начать строительство?"),()=>OpenVillageBuildingDetails(index));
            ShowVillageCost(card,VillageCatalog.BuildCost(game.Economy.Profile.village,index));
            Text(card,L.T("Материалы будут потрачены. Стройка займёт 10 секунд и продолжится после выхода."),"description");
            Button(card,L.T("СТРОИТЬ"),()=>VillageCommand(()=>game.Economy.TryBuildVillage(index),()=>{CloseModal();game.Audio?.Play("village-build");Celebrate(L.T("СТРОЙКА НАЧАЛАСЬ"));}),"stone-button primary").name="village-build-confirm";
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
        int expeditionChapter;
        void OpenExpeditions()
        {
            var p=game.Economy.Profile;var v=p.village;
            var card=VillagePanel(L.T("Экспедиции"));
            if(!v.started){Text(card,L.T("Сначала встреть жителей на площади."),"description");Button(card,L.T("НА ПЛОЩАДЬ"),OpenVillageCommunity,"stone-button primary");return;}
            if(expeditionChapter==0)expeditionChapter=Math.Min(v.chapter,6);
            var chapters=Box(card,"village-actions");
            for(int chapter=1;chapter<=6;chapter++)
            {
                int choice=chapter;var button=Button(chapters,chapter.ToString(),()=>{expeditionChapter=choice;OpenExpeditions();},"stone-button village-small"+(chapter==expeditionChapter?" active":""));
                button.SetEnabled(chapter<=v.chapter);
            }
            BoldText(card,L.T(VillageCatalog.Chapters[expeditionChapter-1]),"section-label");
            Text(card,L.T("Вход бесплатный. Кирка указана заранее; её улучшения действуют. Выпавшая в рулетке кирка будет ждать возвращения."),"footnote");
            foreach(var def in VillageCatalog.Missions.Where(d=>d.chapter==expeditionChapter))
            {
                int id=def.id;var row=Box(card,"village-order");Icon(row,PixelArt.Pickaxe(def.tier),"village-good-icon");
                BoldText(row,(v.missions[id]?"✓ ":"")+L.T(def.title),"section-label");
                string goal=def.goal==ExpeditionGoal.Reach?L.F("Доберись до {0} м.",def.depth):def.goal==ExpeditionGoal.Recover?L.T("Найди и разбей отмеченный сундук."):def.goal==ExpeditionGoal.Samples?L.F("Собери образцы: {0} ×{1}",GameBalance.BlockName(def.sample),def.target):L.F("Разбери отмеченный завал: {0} блоков",def.target);
                Text(row,goal,"description");Text(row,WorldCatalog.Name(def.map)+" · "+L.T(game.ShopBalance.pickaxes[def.tier].title),"footnote");
                string reason=game.ExpeditionUnavailable(id);
                if(reason!=null){Text(row,reason,"village-status");Button(row,L.T("КАК ОТКРЫТЬ"),()=>ResolveExpedition(id),"stone-button compact-button");}
                else
                {
                    var start=Button(row,v.missions[id]?L.T("ПОВТОРИТЬ"):L.T("ПОДГОТОВИТЬСЯ"),()=>OpenExpeditionBrief(id,false),"stone-button primary");start.name="expedition-start-"+id;
                    if(v.chapter>=7)Button(row,L.T("СЛОЖНОЕ ИСПЫТАНИЕ"),()=>OpenExpeditionBrief(id,true),"stone-button compact-button");
                }
            }
        }
        void ResolveExpedition(int id)
        {
            var p=game.Economy.Profile;var d=ExpeditionPrototype.Definition(id,2);
            if(!p.village.started){OpenVillageCommunity();return;}
            if(d.chapter>p.village.chapter){OpenVillageCommunity();return;}
            if(!WorldCatalog.Open(p,d.map)){CloseModal();SelectTab(HubTab.Mine);OpenMaps((int)d.map);return;}
            if(id%4!=0&&!p.village.missions[id-1]){OpenExpeditionBrief(id-1,false);return;}
            OpenPreparation();
        }
        void OpenExpeditionBrief(int id,bool challenge)
        {
            var d=ExpeditionPrototype.Definition(id,2);var v=game.Economy.Profile.village;var card=VillagePanel(L.T(d.title),OpenExpeditions);
            Icon(card,PixelArt.Pickaxe(d.tier),"village-detail-art");
            Text(card,L.T(d.story),"description");Text(card,WorldCatalog.Name(d.map)+" · "+L.T(game.ShopBalance.pickaxes[d.tier].title),"section-label");
            if(ExpeditionPrototype.Enabled(id)&&id!=0&&!purchasedDash()){
                Text(card,L.T("Рекомендуется рывок. Без него добраться до боковой цели будет трудно."),"village-status");
                Button(card,L.T("ОТКРЫТЬ РЫВОК"),()=>{CloseModal();SelectTab(HubTab.Shop);},"stone-button compact-button");
            }
            bool purchasedDash()=>game.Economy.Profile.dashUnlocked;
            Text(card,id==0?L.T("Пройди три светящиеся метки и доберись до выхода."):d.goal==ExpeditionGoal.Reach?L.F("Доберись до {0} м.",d.depth):d.goal==ExpeditionGoal.Recover?L.T("Разбей отмеченный сундук в конце пещеры."):d.goal==ExpeditionGoal.Samples?L.F("Образцы для общины: {0} ×{1}",GameBalance.BlockName(d.sample),d.target):L.F("Блоков в отмеченном завале: {0}",d.target),"description");
            if(!v.missions[id])Text(card,L.F("Награда: {0} мон. · {1} знаков · {2} репутации",40*d.chapter,VillageCatalog.SignsReward(d.chapter),VillageCatalog.ReputationReward(d.chapter)),"cost-enough description");
            else Text(card,L.T("Награда за первое прохождение уже получена."),"footnote");
            Text(card,L.T("Обычная добыча остаётся при неудаче. Отмеченные образцы передаются общине. Припасы расходуются только в начале спуска."),"footnote");
            string reason=game.ExpeditionUnavailable(id);
            if(reason!=null)Text(card,reason,"village-status");
            Button(card,L.T("ВЫБРАТЬ ПРИПАСЫ"),OpenPreparation,"stone-button compact-button");
            var start=Button(card,L.T("В ЭКСПЕДИЦИЮ"),()=>{if(game.StartExpedition(id,challenge)){CloseModal();SelectTab(HubTab.Mine);}},"stone-button primary");start.name="expedition-confirm-"+id;start.SetEnabled(reason==null);
        }
    }
}
