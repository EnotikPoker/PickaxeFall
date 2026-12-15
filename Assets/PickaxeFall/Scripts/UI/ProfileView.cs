using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace PickaxeFall
{
    public sealed partial class GameHud
    {
        Button profileButton;
        int notifiedProfileLevel;
        void CommitProfile(Func<bool> operation,Action success=null,UiSound cue=UiSound.Tap)
        {
            if(!game.CanTrade)return;
            if(!operation()){game.Audio?.Play("error");Toast(game.Economy.LastError);return;}
            game.Audio?.Ui(cue);Refresh();success?.Invoke();
        }
        void TickProfile()
        {
            var p=game.Economy.Profile;
            Display(profileButton,game.CanTrade);
            profileButton.text=L.T("УР. ")+p.profileLevel;
            bool ready=game.Economy.CanLevelUp(out _);
            profileButton.EnableInClassList("level-ready",ready);
            if(p.resetNotice&&game.ReadyToPresent&&!ModalOpen)
            {
                var card=OpenModal(L.T("Новый старт · ")+GameVersion.Name);
                Text(card,L.T("В этой версии прогресс всех игроков начинается заново: появились уровни профиля, новые условия открытия навыков и строительство карт. Старое сохранение оставлено в резервной копии. Настройки сохранены."),"description");
                Button(card,L.T("НАЧАТЬ НОВОЕ ПРИКЛЮЧЕНИЕ"),()=>{
                    if(!game.Economy.TryAcknowledgeReset()){Toast(game.Economy.LastError);return;}
                    CloseModal();Refresh();
                },"stone-button primary").name="acknowledge-season-reset";
            }
            if(ready&&game.CanTrade&&!p.resetNotice&&notifiedProfileLevel!=p.profileLevel)
            {notifiedProfileLevel=p.profileLevel;Toast(L.T("ДОСТУПЕН УРОВЕНЬ ПРОФИЛЯ ")+(p.profileLevel+1));}
        }
        void OpenProfile()
        {
            if(!game.CanTrade)return;
            var p=game.Economy.Profile;var card=OpenModal(L.T("Профиль"));card.AddToClassList("profile-dialog");
            var banner=Box(card,"profile-banner");
            BoldText(banner,p.profileLevel.ToString(),"profile-rank");
            var headline=Box(banner,"profile-headline");
            BoldText(headline,L.T("УРОВЕНЬ ")+p.profileLevel,"profile-heading");
            Text(headline,p.profileLevel<10?L.T("Следующая ступень — ")+(p.profileLevel+1):L.T("Все ветви доступны"),"skill-summary");
            if(p.profileLevel<10)
            {
                int gate=p.profileLevel-1,done=0,total=1;long coins=ProfileRules.LevelCoins[gate];
                if(gate>=4){total++;if(DeepProgression.Total(p)>=ProfileRules.Blocks[gate])done++;}
                foreach(var material in ResourceInventory.Materials){int i=(int)material;if(ProfileRules.MiningRequirements[gate][i]>0){total++;if(p.lifetimeMined[i]>=ProfileRules.MiningRequirements[gate][i])done++;}}
                foreach(var r in ProfileRules.Skills[gate]){total++;if(r.Met(p))done++;}
                if(p.coins>=coins)done++;
                var progressRow=Box(card,"profile-progress-label");
                BoldText(progressRow,L.T("УСЛОВИЯ"),"section-label");Text(progressRow,done+" / "+total,"skill-summary");
                var track=Box(card,"profile-progress-track");Box(track,"profile-progress-fill").style.width=Length.Percent(100f*done/total);
                BoldText(card,L.T("ДОБЫЧА ЗА ВСЁ ВРЕМЯ"),"profile-section");
                if(gate>=4)Text(card,L.P("Всего блоков ","Total blocks ")+Short(DeepProgression.Total(p))+" / "+Short(ProfileRules.Blocks[gate]),"skill-summary");
                var materials=Box(card,"profile-requirements");
                foreach(var material in ResourceInventory.Materials)
                {
                    int i=(int)material;long required=ProfileRules.MiningRequirements[gate][i];if(required==0)continue;
                    var tile=Box(materials,"profile-resource");
                    Icon(tile,PixelArt.ResourceIcon(material),"profile-resource-icon");
                    var words=Box(tile,"profile-resource-copy");Text(words,GameBalance.BlockName(material),"profile-resource-name");
                    BoldText(words,Short(p.lifetimeMined[i])+" / "+Short(required),p.lifetimeMined[i]>=required?"profile-resource-count cost-enough":"profile-resource-count cost-short");
                }
                Text(card,L.T("Материалы не расходуются."),"profile-note");
                BoldText(card,L.T("ПРОКАЧКА"),"profile-section");
                foreach(var r in ProfileRules.Skills[gate])
                {
                    int current=0;for(int t=0;t<(r.AnyTier?5:1);t++)current=Math.Max(current,p.Level(new(r.Kind,t)));
                    var requirement=r;
                    var row=Button(card,"",()=>JumpToSkill(new(requirement.Kind)),"profile-skill-row");row.name="profile-requirement-"+r.Kind;
                    Text(row,Progression.Title(r.Kind)+(r.AnyTier?L.T(" · любой тип"):""),"profile-skill-name");
                    BoldText(row,current+" / "+r.Level,r.Met(p)?"profile-skill-count cost-enough":"profile-skill-count cost-short");
                }
                var price=Box(card,"profile-coin-row");Text(price,L.T("МОНЕТЫ"),"profile-section");
                BoldText(price,Short(p.coins)+" / "+Exact(coins),p.coins>=coins?"profile-skill-count cost-enough":"profile-skill-count cost-short");
                var unlocks=new Foldout {text=L.T("Откроется на уровне ")+(p.profileLevel+1),value=false};unlocks.AddToClassList("profile-unlocks");card.Add(unlocks);
                var chips=Box(unlocks,"profile-unlock-chips");
                for(int i=10;i<Progression.RevealCount;i++)if(ProfileRules.RequiredLevel(i)==p.profileLevel+1)
                    Text(chips,i==25?L.T("Рывок"):i==26?L.T("Пробой"):Progression.Title(ProfileRules.RevealKey(i).Kind),"profile-unlock-chip");
                bool can=game.Economy.CanLevelUp(out _);
                var buy=Button(card,L.T("ПОВЫСИТЬ ДО ")+(p.profileLevel+1),()=>CommitProfile(game.Economy.TryLevelUp,()=>{OpenProfile();Celebrate(L.T("УРОВЕНЬ ")+game.Economy.Profile.profileLevel);},UiSound.Profile),"stone-button compact-button "+(can?"buy-ready":"buy-blocked"),UiSound.None);
                buy.name="profile-level-up";buy.SetEnabled(can);
            }
            else Text(card,L.T("Максимальный уровень профиля. Продолжай улучшать навыки и готовить новые маршруты."),"description");
            var footer=Box(card,"dialog-footer");
            Button(footer,L.T("СТАТИСТИКА"),OpenMiningStatistics,"stone-button compact-button").name="profile-statistics";
            if(game.Platform?.IsGooglePlay==true)Button(footer,L.T("ДОСТИЖЕНИЯ"),OpenAchievements,"stone-button compact-button").name="profile-achievements";
            Button(footer,L.T("ЗАКРЫТЬ"),()=>CloseModal(),"stone-button compact-button");
        }
        void OpenMiningStatistics()
        {
            OpenJournal(2);
        }
        void RecipeLine(VisualElement parent,BlockKind kind,long have,long need)
        {
            var row=Box(parent,"recipe-item profile-material");
            Icon(row,PixelArt.ResourceIcon(kind),"recipe-icon");
            BoldText(row,GameBalance.BlockName(kind)+" · "+Exact(have)+(need>0?" / "+Exact(need):""),need==0||have>=need?"recipe-amount cost-enough":"recipe-amount cost-short");
        }
        void RecipeChip(VisualElement parent, BlockKind kind, long have, long need)
        {
            var row = Box(parent, "recipe-item recipe-chip");
            row.name = "recipe-" + kind;
            row.userData = kind;
            row.tooltip = GameBalance.BlockName(kind) + " · " + WorldCatalog.FoundIn(kind);
            Icon(row, PixelArt.ResourceIcon(kind), "recipe-icon");
            var copy = Box(row, "recipe-copy");
            Text(copy, GameBalance.BlockName(kind), "recipe-name");
            BoldText(copy, Exact(have) + " / " + Exact(need),
                have >= need ? "recipe-amount cost-enough" : "recipe-amount cost-short").name = "required-" + kind;
        }
        void JumpToSkill(UpgradeKey key)
        {
            CloseModal();CurrentTab=HubTab.Shop;shopTier=key.Tier;
            affordableOnly=false;
            shopCategory=key.Kind<=UpgradeKind.Durability?0:
                key.Kind is UpgradeKind.TreasureHunter or UpgradeKind.Archaeologist or UpgradeKind.Collector?4:
                key.Kind is UpgradeKind.Fortune or UpgradeKind.TntFind or UpgradeKind.Careful or UpgradeKind.ImpactPower or UpgradeKind.Shrapnel or UpgradeKind.EarthDigger or UpgradeKind.Geologist or UpgradeKind.GoldRush or UpgradeKind.Prospector or UpgradeKind.Sapper or UpgradeKind.Drill or UpgradeKind.FirstStrike?1:
                key.Kind is >=UpgradeKind.EnergyCapacity and <=UpgradeKind.PlungeDepth or UpgradeKind.Steering or UpgradeKind.Tailwind or UpgradeKind.Precision?3:2;
            RebuildShop();Refresh();
            root.schedule.Execute(()=>root.Q<ScrollView>("shop-page-scroll")?.ScrollTo(root.Q("upgrade-"+key.Kind+"-"+key.Tier))).ExecuteLater(50);
        }
        void PinGoal(GoalKind kind,int index=0)=>CommitProfile(()=>game.Economy.TrySetGoal(kind,index),()=>Toast(L.T("ЦЕЛЬ СОХРАНЕНА · ")+game.Economy.GoalTitle));

    }
}
