using System;

namespace PickaxeFall
{
    public sealed partial class EconomyService
    {
        public bool TrySettleExpedition(ExpeditionRun run,int ticks,int[] relicRewards=null,int relicChests=0,int relicTrials=0)
        {
            if(run==null||run.settled)return true;
            run.Validate();
            var next=Profile.Copy();var v=next.village;var def=VillageCatalog.Missions[run.mission];
            if(run.success)
            {
                bool first=!v.missions[def.id];
                if(first)
                {
                    v.missions[def.id]=true;
                    v.reputation=checked(v.reputation+VillageCatalog.ReputationReward(def.chapter));
                    v.signs=checked(v.signs+VillageCatalog.SignsReward(def.chapter));
                    next.coins=checked(next.coins+40*def.chapter);
                }
                else if(run.challenge){v.reputation=checked(v.reputation+2);v.signs=checked(v.signs+1);}
                if(v.missionBestTicks[def.id]==0||ticks<v.missionBestTicks[def.id])v.missionBestTicks[def.id]=ticks;
            }
            if(relicRewards!=null)ApplyRelicRewards(next,relicRewards,relicChests,relicTrials);
            if(run.success&&run.mission==0&&!next.relics.introClaimed){next.relics.Grant(0,1);next.relics.introClaimed=true;}
            // Clearing the checkpoint and granting the reward are one write.
            // A retry or a restored pre-write checkpoint cannot grant it twice.
            next.run=null;
            if(!Commit(next))return false;
            run.settled=true;return true;
        }
        public bool TryPrepareRun(PlayerProfile next,out RunPreparation preparation)
        {
            preparation=new RunPreparation();
            foreach(int item in next.village.loadout)
            {
                if(item<0)continue;
                if(!next.village.blueprints[item] || next.village.goods[item+8]<=0)
                {LastError=L.T("Выбранный припас закончился. Измени подготовку.");return false;}
                next.village.goods[item+8]--;
                if(item==0)preparation.wraps=true;else if(item==1)preparation.insulation=true;else preparation.meal=true;
            }
            return true;
        }
        internal bool TryCommitRunStart(PlayerProfile next)=>Commit(next);
    }
}
