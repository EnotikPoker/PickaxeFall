using UnityEngine;

namespace PickaxeFall
{
    public partial class GameController
    {
        float villageTickAt, villageSaveAt;bool villageLevelsKnown;readonly int[] villageLevels=new int[12];
        readonly long[] villageLastRaw=new long[ResourceInventory.SlotCount];
        public void InitializeVillage()
        {
            if(IsSimulation)return;
            Economy.VillageTime=()=>Platform.UtcMilliseconds;
            if(Economy.Profile.village.started)
            {
                var report=VillageSimulation.Advance(Economy.Profile,Platform.UtcMilliseconds,Economy.VillageReservation());
                if(report.seconds>=60)
                {
                    var v=Economy.Profile.village;v.hasOfflineReport=true;
                    v.offlineProduced=report.produced;v.offlineMeals=report.meals;
                }
            }
        }
        void TickVillage()
        {
            if(Time.unscaledTime<villageTickAt)return;
            villageTickAt=Time.unscaledTime+1;
            Economy.AdvanceVillage();
            for(int i=0;i<12;i++){int level=Economy.Profile.village.buildings[i].level;if(villageLevelsKnown&&level>villageLevels[i]&&VillageVisible)Audio?.Play(level>1?"village-upgrade":"village-complete");villageLevels[i]=level;}villageLevelsKnown=true;
            bool rawChanged=false;
            for(int i=0;i<villageLastRaw.Length;i++)
            {if(villageLastRaw[i]!=Economy.Profile.resources[i])rawChanged=true;villageLastRaw[i]=Economy.Profile.resources[i];}
            if(rawChanged&&CanTrade)Notify();
            if(Economy.Profile.village.started&&Time.unscaledTime>=villageSaveAt)
            {villageSaveAt=Time.unscaledTime+15;SaveProgress();}
        }
        public bool VillageAction(System.Func<bool> action)
        {
            if(!CanTrade)return false;
            bool success=action();if(!success)Audio?.Play("error");
            if(!success)hud?.Toast(Economy.LastError);Notify();return success;
        }
    }
}
