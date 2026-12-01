#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace PickaxeFall
{
    public static class RuntimeVillageResume
    {
        static void Check(bool ok,string message){if(!ok)throw new Exception("Village cold resume: "+message);}
        public static IEnumerator Run(GameController game)
        {
            var bank=game.Economy;
            if(game.TestMode=="savewrite")
            {
                bank.Profile.profileLevel=2;bank.Profile.coins=4321;
                Check(bank.TryStartVillage(),"start village fixture");
                var v=bank.Profile.village;v.missions[0]=true;v.blueprints[0]=v.blueprints[1]=true;
                v.goods[8]=v.goods[9]=3;
                Check(bank.TryPrepareSlot(0,0)&&bank.TryPrepareSlot(1,1),"select supplies");
                Check(game.StartExpedition(1),"choose recovery expedition");game.Drop();game.SimulateMiningStep();game.TogglePause();
                var saved=new ProfileStore(game.ProfileDirectory).Load();
                Check(saved.run.expeditionMode&&saved.run.expedition.mission==1&&saved.village.goods[8]==2&&saved.village.goods[9]==2,"atomic expedition start checkpoint");
                Debug.Log("PICKAXEFALL_VILLAGE_COLD_WRITE_OK");Application.Quit(0);yield break;
            }
            if(game.TestMode=="savefinished")
            {
                Check(game.Phase==RunPhase.Ready&&!game.IsExpedition&&bank.Profile.run==null,"completed expedition does not resurrect");
                Check(bank.Profile.village.missions[1]&&bank.Profile.coins==4361&&bank.Profile.village.goods[8]==2&&bank.Profile.village.goods[9]==2,"reward and consumed supplies survive third process");
                Debug.Log("PICKAXEFALL_VILLAGE_COLD_FINISHED_OK");Application.Quit(0);yield break;
            }
            Check(game.Phase==RunPhase.Mining&&game.Paused&&game.IsExpedition&&game.Expedition.mission==1,"cold startup restores paused objective");
            Check(game.Preparation.wraps&&game.Preparation.insulation&&bank.Profile.village.goods[8]==2&&bank.Profile.village.goods[9]==2,"cold startup does not consume supplies again");
            Check(game.Pickaxe.MaxDurability==Mathf.CeilToInt(game.PreviewDurability(1)*1.1f),"frozen preparation affects restored tool");
            game.TogglePause();var def=VillageCatalog.Missions[1];
            game.World.DebugSetCell(0,def.depth,BlockKind.Chest).DestroyBlock(game.SelectedTool);game.SimulateMiningStep();
            yield return new WaitForSeconds(1);
            Check(game.Phase==RunPhase.Finished&&game.Expedition.settled&&game.Expedition.success,"restored objective settles normally");
            var result=new ProfileStore(game.ProfileDirectory).Load();
            Check(result.run==null&&result.village.missions[1]&&result.coins==4361,"reward and retired checkpoint are durable");
            game.FinishRun();Check(bank.Profile.coins==4361,"duplicate finish does not duplicate reward");
            Debug.Log("PICKAXEFALL_VILLAGE_COLD_READ_OK");Application.Quit(0);
        }
    }
}
#endif
