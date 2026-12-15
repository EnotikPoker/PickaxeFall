using System;
using System.Collections.Generic;
using System.Linq;

namespace PickaxeFall
{
    [Serializable]
    public sealed class DeepJournal
    {
        public int[] history=new int[20],seconds=new int[20],milestones=new int[3];
        public int cursor,visited;
        public bool changed,bonus;
        public DeepJournal Copy()
        {
            var c=(DeepJournal)MemberwiseClone();
            c.history=(int[])history.Clone();c.seconds=(int[])seconds.Clone();
            c.milestones=(int[])milestones.Clone();return c;
        }
        public void Finish(int blocks,int time)
        {
            history[cursor]=blocks;seconds[cursor]=Math.Max(12,time+8);cursor=(cursor+1)%20;
        }
        public static int Next(int passed)=>passed switch{
            <100=>passed+25,<200=>passed+50,_=>passed+100};
        public static int Completed(ProfileJournal j)=>j.tasks.Count(t=>t.progress>=t.target);
        public static DailyTask Create(PlayerProfile p,DailyGoal goal)
        {
            int l=p.profileLevel;
            var h=p.journal.deep;
            int estimate=300+l*300;
            int volume=h.seconds.Sum()<90?estimate:Math.Clamp(1800*h.history.Sum()/h.seconds.Sum(),estimate/2,estimate*3);
            int depth=Math.Max(8,p.mapRecords.Max()*3/4);
            int n=goal switch {
                DailyGoal.MineBlocks=>volume,DailyGoal.MineOre=>volume/9,DailyGoal.MineResource=>volume/4,
                DailyGoal.FinishRuns=>Math.Clamp(1500*Math.Max(1,h.seconds.Count(v=>v>0))/Math.Max(120,h.seconds.Sum()),5,38),
                DailyGoal.ReachDepth=>depth,DailyGoal.SellCoins=>volume*2,DailyGoal.Repair=>1+l/2,
                DailyGoal.Detonate=>2+l,DailyGoal.Chest=>1,DailyGoal.Structure=>1,DailyGoal.Obsidian=>2,
                DailyGoal.Seal=>1,DailyGoal.Travel=>2,DailyGoal.Dash=>6+l*3,DailyGoal.Plunge=>8+l*4,
                DailyGoal.Strong=>volume/6,DailyGoal.Variety=>Math.Min(8,2+l),
                DailyGoal.Value=>Math.Max(40,(int)Math.Min(50000,p.journal.bestRunValue*2/3)),
                DailyGoal.Equipped=>4+l,_=>1};
            return new DailyTask{goal=goal,target=Math.Max(1,n),resource=BlockKind.Stone,reward=(goal>=DailyGoal.Chest&&goal<=DailyGoal.Seal?125:70)*l};
        }
        public static DailyTask Choose(PlayerProfile p,Random random,List<DailyTask> used)
        {
            var options=new List<DailyGoal>{DailyGoal.MineBlocks,DailyGoal.MineOre,DailyGoal.MineResource,DailyGoal.FinishRuns,DailyGoal.ReachDepth,DailyGoal.SellCoins,DailyGoal.Strong,DailyGoal.Variety,DailyGoal.Value};
            if(p.profileLevel>=2)options.AddRange(new[]{DailyGoal.Repair,DailyGoal.Detonate});
            if(p.profileLevel>=4&&!used.Exists(t=>t.goal>=DailyGoal.Chest&&t.goal<=DailyGoal.Seal))
            {
                options.AddRange(new[]{DailyGoal.Chest,DailyGoal.Structure,DailyGoal.Seal});
                if(p.discovered[(int)BlockKind.Obsidian])options.Add(DailyGoal.Obsidian);
            }
            if(WorldCatalog.Open(p,MapId.Desert))options.Add(DailyGoal.Travel);
            if(p.dashUnlocked)options.Add(DailyGoal.Dash);
            if(p.plungeUnlocked)options.Add(DailyGoal.Plunge);
            if(p.profileLevel>=2 && Array.Exists(p.relics.ranks,v=>v>0))options.Add(DailyGoal.Equipped);
            if(p.mapRecords[0]>=75)options.Add(DailyGoal.Deep);
            options.RemoveAll(g=>used.Exists(t=>t.goal==g));
            return Create(p,options[random.Next(options.Count)]);
        }
        static readonly string[] Ru={"Используй верстаки","Взорви динамит","Открой сундуки","Исследуй постройку","Добудь обсидиан","Сломай три печати","Посети разные карты","Разрушь блоки рывком","Пробей блоки","Нанеси сильные удары","Виды добычи за спуск","Ценность добычи за спуск","Спуски с реликвией","Достигни нижнего слоя"};
        static readonly string[] En={"Use workbenches","Detonate TNT","Open chests","Explore a structure","Mine obsidian","Break three seals","Visit different worlds","Dash through blocks","Plunge through blocks","Land strong hits","Materials in one run","Value in one run","Runs with a relic","Reach the bottom layer"};
        public static string Title(DailyGoal g)=>L.P(Ru[(int)g-6],En[(int)g-6]);
    }
    public sealed partial class EconomyService
    {
        public bool ExchangeDaily(int index,long day)
        {
            RefreshDailyTasks();
            var p=Profile.Copy();var j=p.journal;
            if(day!=j.day||j.deep.changed||index<0||index>=j.tasks.Length||j.tasks[index].progress>=j.tasks[index].target)return false;
            j.tasks[index]=DeepJournal.Choose(p,new Random((int)day^8993),new List<DailyTask>(j.tasks));
            j.deep.changed=true;return Commit(p);
        }
        public bool DailyChest(long day)
        {
            RefreshDailyTasks();
            var p=Profile.Copy();var j=p.journal;
            if(day!=j.day||j.deep.bonus||DeepJournal.Completed(j)<4)return false;
            j.deep.bonus=true;
            p.coins+=250*p.profileLevel;
            if(p.profileLevel>=2)p.relics.shards+=2;
            return Commit(p);
        }
        public bool Milestone(int map,int target)
        {
            var p=Profile.Copy();
            if(target!=DeepJournal.Next(p.journal.deep.milestones[map])||p.mapRecords[map]<target)return false;
            p.journal.deep.milestones[map]=target;p.coins+=target*5L;p.relics.shards+=1+target/200;
            return Commit(p);
        }
    }
}
