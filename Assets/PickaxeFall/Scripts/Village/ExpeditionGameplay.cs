using System;
using System.Linq;
using UnityEngine;

namespace PickaxeFall
{
    public partial class GameController
    {
        public ExpeditionRun Expedition { get; private set; }
        public RunPreparation Preparation { get; private set; } = new();
        public bool IsExpedition => Expedition != null;
        public ExpeditionDefinition ActiveExpeditionDefinition=>Expedition==null?null:ExpeditionPrototype.Definition(Expedition.mission,Expedition.layoutVersion);
        bool ExpeditionGoalReached()=>ActiveExpeditionDefinition.goal==ExpeditionGoal.Reach?Depth>=ActiveExpeditionDefinition.depth&&(Expedition.layoutVersion<2||Expedition.progress>=ActiveExpeditionDefinition.target):Expedition.progress>=ActiveExpeditionDefinition.target;
        bool expeditionSavePending;
        float expeditionRetryAt;
        void RetryExpeditionResult()
        {
            if(!expeditionSavePending || Time.unscaledTime<expeditionRetryAt)return;
            expeditionRetryAt=Time.unscaledTime+3;FinishRun();
        }
        void UpdateExpeditionOutcome()
        {
            if(Expedition==null||Expedition.abandoned)return;
            var def=ActiveExpeditionDefinition;
            Expedition.success=ExpeditionGoalReached();
        }
        public bool IsExpeditionTarget(BlockKind kind,int row,int x=0)
        {
            if(Expedition==null||Expedition.settled)return false;
            var d=ActiveExpeditionDefinition;
            if(Expedition.layoutVersion==2)return ExpeditionPrototype.Target(d,Seed,x,row,kind);
            if(Expedition.layoutVersion==1)return ExpeditionTerrain091.Target(d,x,row,kind);
            return d.goal switch {
                ExpeditionGoal.Recover=>row==d.depth&&kind==BlockKind.Chest,
                ExpeditionGoal.Samples=>kind==d.sample&&row>=d.depth-5&&row<=d.depth+3,
                ExpeditionGoal.ClearRoom=>row>=d.depth-3&&row<=d.depth+3,
                _=>row==d.depth };
        }
        public bool IsExpeditionSample(MineBlock block)
        {
            if(Expedition==null)return false;
            var def=ActiveExpeditionDefinition;
            return def.goal==ExpeditionGoal.Samples&&block.Kind==def.sample&&IsExpeditionTarget(block.Kind,block.Row,block.Column);
        }
        public string ExpeditionObjective
        {
            get
            {
                if(Expedition==null)return "";
                var d=ActiveExpeditionDefinition;
                if(Expedition.settled)return EndDescription;
                if(Expedition.layoutVersion==2&&d.goal==ExpeditionGoal.Reach)return L.F("Метки: {0} / {1} · цель {2} м",Expedition.progress,d.target,d.depth);
                return d.goal==ExpeditionGoal.Reach?L.F("Цель: {0} м",d.depth):L.F(d.goal==ExpeditionGoal.Samples?"Образцы: {0} / {1}":"Цель: {0} / {1}",Expedition.progress,d.target);
            }
        }
        public string ExpeditionUnavailable(int mission)
        {
            var p=Economy.Profile;
#if PICKAXEFALL_DEVTOOLS
            if(DeveloperUnlocked&&DeveloperBypassExpeditions&&mission>=0&&mission<24)return null;
#endif
            if(mission<0||mission>=24||!p.village.started||p.profileLevel<2)return L.T("Сначала открой поселение.");
            var def=VillageCatalog.Missions[mission];
            if(def.chapter>p.village.chapter)return L.T("Эта глава ещё не открыта.");
            if(!WorldCatalog.Open(p,def.map))return L.T("Сначала построй путь на нужную карту.");
            if(mission%4!=0&&!p.village.missions[mission-1])return L.T("Сначала заверши предыдущее задание главы.");
            return null;
        }
        public bool StartExpedition(int mission,bool challenge=false)
        {
            if(!CanTrade)return false;
            string reason=ExpeditionUnavailable(mission);
            if(challenge&&Economy.Profile.village.chapter<7
#if PICKAXEFALL_DEVTOOLS
                &&!(DeveloperUnlocked&&DeveloperBypassExpeditions)
#endif
                )reason=L.T("Испытания откроются после восстановления деревни.");
            if(reason!=null){hud?.Toast(reason);return false;}
            if(!RememberDeparture())return false;
            NewRun();
            Expedition=new ExpeditionRun {mission=mission,challenge=challenge,layoutVersion=ExpeditionPrototype.Enabled(mission)?2:1};
            var def=ActiveExpeditionDefinition;
            restoredBalance=Instantiate(originalBalance);balance=restoredBalance;balance.map=def.map;
            if(challenge)balance.lavaWearPerSecond*=1.35f;
            // These are old, crumbling room walls, not the harder masonry in
            // the endless mine. A fixed tool must be able to clear its own goal.
            if(def.goal==ExpeditionGoal.ClearRoom)balance.Block(BlockKind.Cobblestone).health=Math.Min(balance.Block(BlockKind.Cobblestone).health,balance.pickaxes[def.tier].damage);
            World.SetBalance(balance);World.ResetWorld(Seed);selectedTier=def.tier;
            Pickaxe.Equip(selectedTier);Pickaxe.gameObject.SetActive(true);Phase=RunPhase.Equipped;
            Audio?.SetMap(CurrentMap);cameraFollow?.SetMap();cameraFollow?.ResetView();
            Notify();return true;
        }
        bool CommitStartedRun()
        {
            if(IsSimulation)return true;
            var next=Economy.Profile.Copy();
            if(!Economy.TryPrepareRun(next,out var prepared))return false;
            Preparation=prepared;
            // All tools are still at their launch pose. Re-equip after the frozen
            // preparation is known, then capture exactly the state being committed.
            foreach(var tool in tools)if(tool.IsAlive)tool.Equip(selectedTier,tool.ToolIndex,(tool.ToolIndex-(RunToolCount-1)*.5f)*1.4f);
            foreach(var tool in tools)if(tool.gameObject.activeSelf&&tool.ToolIndex<RunToolCount)tool.Launch();
            if(!IsExpedition)next.departure=new PendingDeparture();
            next.run=CaptureRun();
            if(Economy.TryCommitRunStart(next))return true;
            Preparation=new();return false;
        }
        void TickExpedition()
        {
            if(Expedition==null||Expedition.settled||Phase!=RunPhase.Mining||WorldFrozen)return;
            var d=ActiveExpeditionDefinition;
            if(Expedition.layoutVersion==2&&d.goal==ExpeditionGoal.Reach)VisitExpeditionMarkers();
            bool success=ExpeditionGoalReached();
            // A finite mission never becomes a second endless mine. If the goal
            // was missed, the bottom ends the attempt with the mined loot intact.
            if(success || Depth>d.depth+14)
            {Expedition.success=success;FinishRun();}
        }
        void RecordExpeditionBlock(MineBlock block)
        {
            if(Expedition==null||Expedition.settled)return;
            var d=ActiveExpeditionDefinition;
            bool count=Expedition.layoutVersion==2?ExpeditionPrototype.Target(d,Seed,block.Column,block.Row,block.Kind):Expedition.layoutVersion==1?ExpeditionTerrain091.Target(d,block.Column,block.Row,block.Kind):d.goal switch {
                ExpeditionGoal.Recover => block.Row==d.depth && (block.Kind==BlockKind.Chest||block.Kind==BlockKind.MinecartChest),
                ExpeditionGoal.Samples => block.Kind==d.sample,
                ExpeditionGoal.ClearRoom => block.Row>=d.depth-3 && block.Row<=d.depth+3,
                _=>false };
            if(count)Expedition.progress=Math.Min(d.target,Expedition.progress+1);
        }
        bool SettleExpedition()=>Expedition==null||Economy.TrySettleExpedition(Expedition,Clock.Ticks);
#if BALANCE_LAB || UNITY_EDITOR || DEVELOPMENT_BUILD
        public void BeginExpeditionSimulation(int mission,int seed,bool challenge=false)
        {
            var p=Economy.Profile;p.profileLevel=5;p.village.started=true;p.village.chapter=7;
            p.bridgeStone=1000;p.bridgeIron=50;p.portalObsidian=10;Array.Fill(p.village.missions,true);
            Phase=RunPhase.Ready;
            if(!StartExpedition(mission,challenge))throw new InvalidOperationException("Simulation mission did not open.");
            Seed=seed;World.ResetWorld(seed);forcedTeam=forcedRescue=0;StartDrop(1);
        }
#endif
        public void AbandonRun()
        {
            if(Phase!=RunPhase.Mining)return;
            if(Expedition!=null){Expedition.abandoned=true;Expedition.success=false;}
            FinishRun();
        }
    }
}
