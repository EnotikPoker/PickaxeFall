using System;
namespace PickaxeFall
{
    // JsonUtility cannot represent nullable inline records reliably.
    [Serializable] public sealed class PendingDeparture
    {
        public bool selected;
        public int tier,seed;
        public MapId map;
        public PendingDeparture Copy()=>(PendingDeparture)MemberwiseClone();
        public void Validate()
        {
            if(selected&&(tier<0||tier>4||seed<0||!Enum.IsDefined(typeof(MapId),map)))throw new InvalidOperationException("Invalid pending departure.");
        }
    }
    public partial class GameController
    {
        bool RememberDeparture()
        {
            if(IsSimulation||IsExpedition||Phase!=RunPhase.Equipped)return true;
            var next=Economy.Profile.Copy();next.departure=new PendingDeparture{selected=true,tier=selectedTier,seed=Seed,map=CurrentMap};bool saved=Economy.TryCommitRunStart(next);if(!saved)hud?.Toast(Economy.LastError);return saved;
        }
        public bool RestoreDeparture()
        {
            var saved=Economy.Profile.departure.Copy();
            if(!saved.selected)return false;
            Economy.Profile.selectedMap=saved.map;NewRun();Seed=saved.seed;World.ResetWorld(Seed);selectedTier=saved.tier;
            RunUpgrades=new RunUpgrades(Economy.Profile,Economy.Config);Pickaxe.Equip(selectedTier);Pickaxe.gameObject.SetActive(true);Phase=RunPhase.Equipped;Notify();SaveProgress();return true;
        }
        public void ReturnFromExpedition(){if(!RestoreDeparture())NewRun();SelectHubTab(HubTab.Village);}
    }
}
