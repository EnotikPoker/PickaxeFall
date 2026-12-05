#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
namespace PickaxeFall
{
    // Focused release smoke: the new navigation, preservation and scene boundary.
    public sealed class RuntimeRework091:MonoBehaviour
    {
        void OnEnable()=>Application.logMessageReceived+=Log;
        void OnDisable()=>Application.logMessageReceived-=Log;
        void Log(string message,string trace,LogType type){if(type==LogType.Exception||type==LogType.Error){Debug.LogWarning("REWORK_FAILURE: "+message);Application.Quit(1);}}
        static void Check(bool ok,string message){if(!ok)throw new Exception("0.9.1: "+message);Debug.Log("REWORK_CHECK "+message);}
        void Press(string name){var b=GetComponent<UIDocument>().rootVisualElement.Q<Button>(name);if(b?.userData is Action action)action();else throw new Exception("Missing command "+name);}
        IEnumerator Capture(string name)
        {
            yield return new WaitForSecondsRealtime(.35f);yield return new WaitForEndOfFrame();
            string directory=Environment.GetEnvironmentVariable("PICKAXEFALL_REVIEW_DIR")??"/tmp";Directory.CreateDirectory(directory);ScreenCapture.CaptureScreenshot(Path.Combine(directory,"091-"+name+".png"));yield return null;
        }
        IEnumerator Start()
        {
            yield return null;var g=GetComponent<GameController>();
            if(Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--physics-only")){yield return ReworkExpeditionPhysics.Run(g.ShopBalance);yield break;}g.Settings.SetTutorialSeen(true);g.Settings.SetTutorialHints(int.MaxValue);
            var p=g.Economy.Profile;p.profileLevel=3;p.coins=25000;p.bridgeStone=1000;p.bridgeIron=50;p.portalObsidian=10;
            Array.Fill(p.resources,0);foreach(var kind in ResourceInventory.Materials)p.resources[(int)kind]=1000;
            var old=p.Copy();old.version=10;old.village.guideStep=0;
            var migrated=ProfileStore.Parse(JsonUtility.ToJson(old));
            Check(migrated.version==11&&migrated.coins==p.coins&&migrated.village.guideStep==5&&!migrated.departure.selected,"v10 profile migration preserves progress");
            Check(g.Economy.TryStartVillage(),"start village");
            Check(Resources.Load<AudioClip>("Audio/Music/Village")&&Resources.Load<AudioClip>("Audio/Sfx/village-build/village-build"),"village audio imported");
            yield return Capture("hub");
            g.Spin();g.AdvanceRoulette(3);int tier=g.Pickaxe.Tier;Check(g.Economy.Profile.departure.selected,"roulette draw persisted");
            g.SelectHubTab(HubTab.Village);
            float limit=Time.realtimeSinceStartup+15;while(!g.VillageCamera&&Time.realtimeSinceStartup<limit)yield return null;
            Check(g.VillageCamera&&g.VillageCamera.enabled&&Camera.main==null,"village has its own camera and hides mine");
            Check(UnityEngine.SceneManagement.SceneManager.GetSceneByName("Village").isLoaded,"authored village scene loaded");
            yield return Capture("village");
            Press("village-next-goal");yield return Capture("building");Press("village-close");
            g.Economy.Profile.village.buildings[3].level=1;
            Check(g.Economy.TryConfigureVillage(3,0,1,40),"recipe and worker configured together");
            long at=g.Economy.Profile.village.processedAt;VillageSimulation.Advance(g.Economy.Profile,at+50000,g.Economy.VillageReservation());
            Check(g.Economy.Profile.village.buildings[3].batchActive,"production running");
            var restored=ProfileStore.Parse(ProfileStore.Serialize(g.Economy.Profile));Check(restored.village.buildings[3].batchActive&&restored.departure.tier==tier,"production and draw survive save roundtrip");
            Press("village-expeditions");yield return Capture("expeditions");g.GetComponent<UIDocument>().rootVisualElement.Q<Button>("village-close").userData.AsAction()();
            Check(g.StartExpedition(0),"expedition available while ordinary draw waits");g.SelectHubTab(HubTab.Mine);g.Drop();
            Check(g.Phase==RunPhase.Mining&&g.Expedition.layoutVersion==1,"new expedition starts");
            var snap=g.CaptureRun();snap.Validate();Check(snap.version==8,"expedition checkpoint version");
            yield return Capture("expedition");if(g.Phase==RunPhase.Mining)g.AbandonRun();yield return new WaitForSecondsRealtime(1.2f);g.ReturnFromExpedition();
            Check(g.Phase==RunPhase.Equipped&&!g.IsExpedition&&g.Pickaxe.Tier==tier,"original draw restored after expedition");
            yield return Capture("return");
            // Every new mission has a bounded and concrete objective.
            foreach(var d in VillageCatalog.Missions)
            {
                int marked=0,chests=0;for(int row=0;row<=d.depth+16;row++)for(int x=-12;x<=12;x++)
                {var c=ExpeditionTerrain.Sample(d,8127,x,row,false);if(c.exists&&ExpeditionTerrain.Target(d,x,row,c.kind)){marked++;if(c.kind==BlockKind.Chest)chests++;}}
                if(d.goal!=ExpeditionGoal.Reach)Check(marked>=d.target,"target cells mission "+d.id);
                if(d.goal==ExpeditionGoal.Recover)Check(chests==1,"single objective chest "+d.id);
            }
            g.NewRun();g.ChangeLanguage("en");Press("settings-close");g.SelectHubTab(HubTab.Village);yield return Capture("village-en");
            Debug.Log("PICKAXEFALL_REWORK091_OK");Application.Quit(0);
        }
    }
    static class ReworkAction {public static Action AsAction(this object value)=>(Action)value;}
}
#endif
