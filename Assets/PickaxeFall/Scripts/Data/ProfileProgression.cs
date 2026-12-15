using System;

namespace PickaxeFall
{
    public enum GoalKind { None, Upgrade, Ability, Bridge, Portal }
    public readonly struct SkillRequirement
    {
        public readonly UpgradeKind Kind;
        public readonly int Level;
        public readonly bool AnyTier;
        public SkillRequirement(UpgradeKind kind,int level,bool anyTier=false){Kind=kind;Level=level;AnyTier=anyTier;}
        public bool Met(PlayerProfile p){for(int t=0;t<(AnyTier?5:1);t++)if(p.Level(new(Kind,t))>=Level)return true;return false;}
    }
    public static class ProfileRules
    {
        public static readonly long[] LevelCoins={250,1200,6000,18000,30000,50000,80000,125000,200000};
        public static readonly long[][] MiningRequirements={
            Materials(110,300,30,0,0,0,0),Materials(0,1800,160,60,15,0,0),
            DesertGate(),NetherGate(),Materials(),Materials(),Materials(),Materials(),Materials()};
        public static readonly SkillRequirement[][] Skills={
            new[]{new SkillRequirement(UpgradeKind.Damage,3,true),new SkillRequirement(UpgradeKind.Durability,3,true)},
            new[]{new SkillRequirement(UpgradeKind.Fortune,3),new SkillRequirement(UpgradeKind.DoubleBench,3)},
            new[]{new SkillRequirement(UpgradeKind.Careful,5),new SkillRequirement(UpgradeKind.Fortune,5)},
            new[]{new SkillRequirement(UpgradeKind.DoubleBlast,5),new SkillRequirement(UpgradeKind.ImpactPower,3),new SkillRequirement(UpgradeKind.TeamChance,3)},
            Gate(UpgradeKind.Fortune,8,UpgradeKind.EarthDigger,5),
            Gate(UpgradeKind.Geologist,3,UpgradeKind.Prospector,3),
            Gate(UpgradeKind.Steering,4,UpgradeKind.Geologist,5),
            Gate(UpgradeKind.Sapper,5,UpgradeKind.Drill,4),
            Gate(UpgradeKind.Archaeologist,5,UpgradeKind.Mechanic,5)};
        static SkillRequirement[] Gate(UpgradeKind a,int x,UpgradeKind b,int y)=>new SkillRequirement[]{new(a,x),new(b,y)};
        public static readonly int[] Blocks={0,0,0,0,20000,35000,55000,80000,120000};
        static long[] DesertGate(){var a=Materials(0,3500,0,250,100,20,0);a[(int)BlockKind.Sandstone]=1000;a[(int)BlockKind.Malachite]=35;a[(int)BlockKind.Turquoise]=12;return a;}
        static long[] NetherGate(){var a=Materials(0,8000,1400,450,200,75,3);a[(int)BlockKind.DarkQuartzite]=500;a[(int)BlockKind.Netherrack]=1200;a[(int)BlockKind.Basalt]=400;a[(int)BlockKind.Quartz]=50;a[(int)BlockKind.Sulfur]=20;a[(int)BlockKind.Cinnabar]=10;return a;}
        static long[] Materials(params long[] counts){var a=new long[ResourceInventory.SlotCount];Array.Copy(counts,a,counts.Length);return a;}
        public static UpgradeKey Key(int index)=>index<5?new(UpgradeKind.Damage,index):index<10?new(UpgradeKind.Durability,index-5):new((UpgradeKind)(index-8));
        public static int RequiredLevel(int index)=>index switch{
            <10=>1,25=>2,26=>3,27=>3,28=>4,29=>3,30=>2,
            10 or 14 or 18 or 21=>2,
            16 or 19 or 22=>3,
            15 or 17 or 23 or 11=>4,
            31 or 32 or 33=>6,34 or 35 or 36=>7,37 or 38=>8,39 or 40=>9,41 or 42=>10,_=>5};
        public static UpgradeKey RevealKey(int index)=>Key(index>=27?index-2:index);
        public static bool Revealed(PlayerProfile p,int index)=>index<10 || p.revealed[index];
        public static bool ValidGoal(GoalKind kind,int index)=>kind switch {GoalKind.None or GoalKind.Bridge or GoalKind.Portal=>index==0,GoalKind.Upgrade=>index>=0&&index<Progression.KeyCount,GoalKind.Ability=>index==0||index==1,_=>false};
        public static bool Complete(PlayerProfile p,GoalKind kind)=>kind==GoalKind.Bridge?p.bridgeStone==1000&&p.bridgeIron==50:kind==GoalKind.Portal&&p.portalObsidian==10;
    }

    public sealed partial class EconomyService
    {
        public bool SkillAvailable(int index,out string reason)
        {
            reason=null;
            if(index<0||index>=Progression.RevealCount){reason=L.T("Неизвестный навык");return false;}
            int required=ProfileRules.RequiredLevel(index);
            if(Profile.profileLevel<required){reason=L.T("Нужен уровень профиля ")+required;return false;}
            if(!ProfileRules.Revealed(Profile,index)){reason=L.T("Нажми на замок, чтобы открыть ветвь бесплатно");return false;}
            return true;
        }
        public bool TryReveal(int index)
        {
            if(index<10 || index>=Progression.RevealCount || Profile.profileLevel<ProfileRules.RequiredLevel(index) || Profile.revealed[index]){LastError=L.T("Ветвь ещё недоступна или уже открыта.");return false;}
            var next=Profile.Copy();next.revealed[index]=true;return Commit(next);
        }
        public bool CanLevelUp(out string reason)
        {
            reason=null;if(Profile.profileLevel>=10){reason=L.T("Максимальный уровень профиля");return false;}
            int i=Profile.profileLevel-1;
            if(i>=4 && DeepProgression.Total(Profile)<ProfileRules.Blocks[i]){reason=L.P("Добудь больше блоков","Mine more blocks");return false;}
            foreach(var r in ProfileRules.Skills[i])if(!r.Met(Profile)){reason=L.T("Нужен навык «")+Progression.Title(r.Kind)+L.T("» уровня ")+r.Level;return false;}
            foreach(var kind in ResourceInventory.Materials)if(Profile.lifetimeMined[(int)kind]<ProfileRules.MiningRequirements[i][(int)kind]){reason=L.T("Недостаточно добыто: ")+GameBalance.BlockName(kind);return false;}
            if(Profile.coins<ProfileRules.LevelCoins[i]){reason=L.T("Не хватает монет");return false;}return true;
        }
        public bool TryLevelUp()
        {
            if(!CanLevelUp(out string reason)){LastError=reason;return false;}
            var next=Profile.Copy();next.coins-=ProfileRules.LevelCoins[next.profileLevel-1];next.profileLevel++;next.relics.Welcome(next.profileLevel);return Commit(next);
        }
        public void RecordMined(BlockKind kind)
        {
            kind=ResourceInventory.DropKind(kind);if(!ResourceInventory.IsResource(kind))return;
            RefreshDailyTasks();
            Profile.journal.Record(DailyGoal.MineBlocks);
            Profile.journal.Record(DailyGoal.MineResource, 1, kind);
            if (Progression.IsOre(kind)) Profile.journal.Record(DailyGoal.MineOre);
            Profile.lifetimeMined[(int)kind]=checked(Profile.lifetimeMined[(int)kind]+1);
        }
        public bool TrySetGoal(GoalKind kind,int index=0)
        {
            if(!ProfileRules.ValidGoal(kind,index)){LastError=L.T("Некорректная цель");return false;}
            var next=Profile.Copy();next.goalKind=kind;next.goalIndex=index;AdvanceGoal(next);return Commit(next);
        }
        static void AdvanceGoal(PlayerProfile p)
        {
            if(p.goalKind==GoalKind.Upgrade && p.Level(ProfileRules.Key(p.goalIndex))>=Progression.MaxLevel(ProfileRules.Key(p.goalIndex).Kind) ||
               p.goalKind==GoalKind.Ability && (p.goalIndex==0?p.dashUnlocked:p.plungeUnlocked) || ProfileRules.Complete(p,p.goalKind))
            {p.goalKind=GoalKind.None;p.goalIndex=0;}
        }
        public UpgradeCost GoalCost()=>GoalCost(Profile);
        UpgradeCost GoalCost(PlayerProfile p)
        {
            if(p.goalKind==GoalKind.Upgrade){var key=ProfileRules.Key(p.goalIndex);int n=p.Level(key)+1;return n<=Progression.MaxLevel(key.Kind)?Progression.Cost(key,n,Config):new();}
            if(p.goalKind==GoalKind.Ability)return (p.goalIndex==0?p.dashUnlocked:p.plungeUnlocked)?new():Progression.AbilityCost((AbilityKind)p.goalIndex,Config);
            var cost=new UpgradeCost();
            if(p.goalKind==GoalKind.Bridge){cost.Resources[(int)BlockKind.Stone]=1000-p.bridgeStone;cost.Resources[(int)BlockKind.Iron]=50-p.bridgeIron;}
            if(p.goalKind==GoalKind.Portal)cost.Resources[(int)BlockKind.Obsidian]=10-p.portalObsidian;
            return cost;
        }
        public string GoalTitle=>Profile.goalKind switch{
            GoalKind.Upgrade=>Progression.Title(ProfileRules.Key(Profile.goalIndex).Kind)+(Profile.goalIndex<10?" · "+new[]{L.T("дерево"),L.T("камень"),L.T("золото"),L.T("железо"),L.T("алмаз")}[ProfileRules.Key(Profile.goalIndex).Tier]:"")+L.T(" · ур. ")+(Profile.Level(ProfileRules.Key(Profile.goalIndex))+1),
            GoalKind.Ability=>Profile.goalIndex==0?L.T("Покупка рывка"):L.T("Покупка пробоя"),GoalKind.Bridge=>L.T("Мост в пустыню"),GoalKind.Portal=>L.T("Портал в ад"),_=>L.T("Цель не выбрана")};
        public int ReserveSteps {get;set;}=3;
        public UpgradeCost ReservationCost()
        {
            if(Profile.goalKind!=GoalKind.Upgrade)return GoalCost();
            var key=ProfileRules.Key(Profile.goalIndex);int first=Profile.Level(key)+1,max=Progression.MaxLevel(key.Kind);
            int last=ReserveSteps==0?max:Math.Min(max,first+ReserveSteps-1);var total=new UpgradeCost();
            checked {for(int n=first;n<=last;n++){var cost=Progression.Cost(key,n,Config);total.Coins+=cost.Coins;for(int i=0;i<total.Resources.Length;i++)total.Resources[i]+=cost.Resources[i];}}
            return total;
        }
        public long Reserved(BlockKind kind)=>Math.Min(Profile.resources[(int)kind],ReservationCost().Resources[(int)kind]);
        public long[] SurplusQuote(out long value)
        {
            value=0;var quantities=new long[ResourceInventory.SlotCount];var cost=ReservationCost();
            foreach(var kind in ResourceInventory.Materials){int i=(int)kind;quantities[i]=Math.Max(0,Profile.resources[i]-cost.Resources[i]);value=checked(value+checked(quantities[i]*Price(i)));}
            return quantities;
        }
        public bool TrySellSurplus()
        {
            if(Profile.goalKind==GoalKind.None){LastError=L.T("Сначала выбери цель.");return false;}
            try{
                var amounts=SurplusQuote(out long value);if(value==0){LastError=L.T("Лишних ресурсов пока нет.");return false;}
                RefreshDailyTasks();
                var next=Profile.Copy();next.coins=checked(next.coins+value);RecordSale(next,value);
                foreach(var kind in ResourceInventory.Materials)next.resources[(int)kind]-=amounts[(int)kind];return Commit(next);
            }catch(OverflowException){LastError=L.T("Слишком большая сумма.");return false;}
        }
        public long[] ConstructionQuote(GoalKind kind)
        {
            var p=Profile.Copy();p.goalKind=kind;p.goalIndex=0;var cost=GoalCost(p);var amounts=new long[ResourceInventory.SlotCount];
            if(kind!=GoalKind.Bridge&&kind!=GoalKind.Portal)return amounts;
            foreach(var material in ResourceInventory.Materials)amounts[(int)material]=Math.Min(p.resources[(int)material],cost.Resources[(int)material]);return amounts;
        }
        public bool TryContribute(GoalKind kind)
        {
            var amounts=ConstructionQuote(kind);long total=0;foreach(long amount in amounts)total+=amount;
            if(total==0){LastError=L.T("Нет материалов для строительства.");return false;}
            var next=Profile.Copy();foreach(var material in ResourceInventory.Materials)next.resources[(int)material]-=amounts[(int)material];
            if(kind==GoalKind.Bridge){next.bridgeStone+=(int)amounts[(int)BlockKind.Stone];next.bridgeIron+=(int)amounts[(int)BlockKind.Iron];}
            else next.portalObsidian+=(int)amounts[(int)BlockKind.Obsidian];
            AdvanceGoal(next);return Commit(next);
        }
    }
}
namespace PickaxeFall
{
    public sealed partial class EconomyService
    {
        public bool TryAcknowledgeReset(){var next=Profile.Copy();next.resetNotice=false;return Commit(next);}
    }
}
