using System;
using System.Collections.Generic;
using UnityEngine;

namespace PickaxeFall
{
    public partial class GameController
    {
        public RunRelics ActiveRelics {get;private set;} = new();
        readonly int[] pendingRelics = new int[3];
        readonly HashSet<int> relicSources = new();
        int relicChests,relicTrials;
        bool relicsSettled;
        public bool IntroRelicReward {get;private set;}
        public int PendingRelic(int id)=>pendingRelics[id];
        void ResetRunRelics()
        {
            ActiveRelics=RunRelics.Freeze(Economy.Profile.relics);
            Array.Clear(pendingRelics,0,pendingRelics.Length);relicSources.Clear();
            relicChests=relicTrials=0;relicsSettled=false;IntroRelicReward=false;
        }
        void RestoreRunRelics(RunSnapshot saved)
        {
            ActiveRelics=saved.relics.Copy();Array.Copy(saved.pendingRelics,pendingRelics,3);
            relicSources.Clear();foreach(int source in saved.relicSources)relicSources.Add(source);
            relicChests=saved.relicChests;relicTrials=saved.relicTrials;relicsSettled=false;
        }
        public int PreviewRelic(int x,int row,bool trial)=>RelicCatalog.Roll(Seed,x,row,trial);
        void FindRelic(int x,int row,bool trial)
        {
            // World changes and this source ledger are captured in the same checkpoint.
            int key=checked(row*256+(x+64)*2+(trial?1:0));
            if(!relicSources.Add(key))return;
            if(trial)relicTrials++;else relicChests++;
            int id=PreviewRelic(x,row,trial);if(id<0)return;
            pendingRelics[id]=checked(pendingRelics[id]+1);dirty=true;
            if(!IsSimulation)hud?.Toast(L.F("РЕЛИКВИЯ: {0}",L.T(RelicCatalog.Names[id])));
        }
        bool SettleRunRewards()
        {
            if(relicsSettled)return true;
            bool intro=Expedition!=null&&Expedition.success&&Expedition.mission==0&&!Economy.Profile.relics.introClaimed;
            bool saved=Expedition!=null
                ?Economy.TrySettleExpedition(Expedition,Clock.Ticks,pendingRelics,relicChests,relicTrials)
                :Economy.TrySettleRelics(pendingRelics,relicChests,relicTrials);
            if(saved){relicsSettled=true;IntroRelicReward=intro;}
            return saved;
        }
        public bool EquipRelic(int slot,int id)
        {
            if(!CanTrade)return false;
            bool ok=Economy.TryEquipRelic(slot,id);
            if(ok){ResetRunRelics();Notify();}else hud?.Toast(Economy.LastError);
            return ok;
        }
        public bool UpgradeRelic(int id)
        {
            if(!CanTrade)return false;
            bool ok=Economy.TryUpgradeRelic(id);
            if(ok){ResetRunRelics();Audio?.Ui(UiSound.Skill);Notify();}else hud?.Toast(Economy.LastError);
            return ok;
        }
    }
}
