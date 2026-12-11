#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
namespace PickaxeFall
{
    // Focused prototype checks. Screenshots are evidence for review, not pixel assertions.
    public sealed class RuntimePrototypeChecks:MonoBehaviour
    {
        GameController game;
        static void Check(bool ok,string message)
        {if(!ok)throw new Exception("Prototype: "+message);Debug.Log("PROTOTYPE_CHECK "+message);}
        void OnEnable()=>Application.logMessageReceived+=Log;
        void OnDisable()=>Application.logMessageReceived-=Log;
        void Log(string message,string stack,LogType kind)
        {if(kind==LogType.Exception||kind==LogType.Error){Debug.LogWarning("PROTOTYPE_FAILURE "+message);Application.Quit(1);}}
        IEnumerator Capture(string label)
        {
            yield return new WaitForSecondsRealtime(.3f);yield return new WaitForEndOfFrame();
            string directory=Environment.GetEnvironmentVariable("PICKAXEFALL_REVIEW_DIR")??"/tmp";
            Directory.CreateDirectory(directory);ScreenCapture.CaptureScreenshot(Path.Combine(directory,label+".png"));yield return null;
        }
        void Press(string name)
        {
            var button=GetComponent<UIDocument>().rootVisualElement.Q<Button>(name);
            Check(button?.userData is Action,"button "+name);((Action)button.userData)();
        }
        void Contracts()
        {
            var old=new PlayerProfile{version=11,coins=1234};old.village.buildings[3].level=1;old.village.residents[1].recruited=true;
            var migrated=ProfileStore.Parse(JsonUtility.ToJson(old));
            Check(migrated.version==12&&migrated.coins==1234&&migrated.village.buildings[3].level==1&&migrated.village.residents[1].recruited,"v11 progress retained");
            var p=new PlayerProfile{coins=10000};p.resources[(int)BlockKind.Iron]=20;p.resources[(int)BlockKind.Gold]=20;p.relics.Grant(0,8);
            var bank=new EconomyService(p);
            Check(bank.TryUpgradeRelic(0)&&bank.Profile.relics.levels[0]==2&&bank.Profile.relics.copies[0]==5,"two copies buy second tier");
            Check(bank.TryUpgradeRelic(0)&&bank.Profile.relics.levels[0]==3&&bank.Profile.relics.copies[0]==0&&bank.Profile.coins==7500,"five copies buy third tier");
            Check(bank.TryEquipRelic(0,0)&&bank.TryEquipRelic(1,0)&&bank.Profile.relics.equipped[0]==-1,"one relic cannot occupy two slots");
            p.relics.Grant(1,3);var failing=new EconomyService(p,_=>throw new IOException());
            Check(!failing.TryUpgradeRelic(1)&&failing.Profile.relics.levels[1]==1&&failing.Profile.relics.copies[1]==2,"failed upgrade loses nothing");
            int layouts=0;
            foreach(int id in ExpeditionPrototype.Missions)for(int seed=1;seed<=16;seed++)
            {
                var d=ExpeditionPrototype.Definition(id,2);int targets=0;
                for(int row=0;row<d.depth+14;row++)for(int x=-12;x<=12;x++)
                {var c=ExpeditionPrototype.Sample(d,seed,x,row,false);if(c.exists&&ExpeditionPrototype.Target(d,seed,x,row,c.kind))targets++;}
                Check(d.goal==ExpeditionGoal.Reach||targets>=d.target,"target supply "+id+"/"+seed);
                if(d.goal==ExpeditionGoal.Recover)Check(targets==1,"unique mission container "+seed);
                for(int room=0;room<d.depth/8;room++)Check(Math.Abs(ExpeditionPrototype.Center(seed,room+1)-ExpeditionPrototype.Center(seed,room))<=2,"joined room throat");
                layouts++;
            }
            Check(layouts==64,"four missions across sixteen seeds");
        }
        IEnumerator Start()
        {
            yield return null;game=GetComponent<GameController>();game.Settings.SetTutorialSeen(true);game.Settings.SetTutorialHints(int.MaxValue);
            if(Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--prototype-physics")){yield return PrototypePhysicsSmoke.Run(game.ShopBalance);yield break;}
            Contracts();var p=game.Economy.Profile;p.profileLevel=2;p.coins=25000;foreach(var k in ResourceInventory.Materials)p.resources[(int)k]=1000;
            Check(game.Economy.TryStartVillage(),"village starts");
            yield return Capture("010-hub");game.SelectHubTab(HubTab.Village);
            float limit=Time.realtimeSinceStartup+15;while(game.VillageCamera==null&&Time.realtimeSinceStartup<limit)yield return null;
            yield return Capture("010-village");Press("village-next-goal");yield return Capture("010-guided-build");Press("village-close");
            game.Economy.Profile.village.buildings[1].level=1;game.Economy.Profile.village.buildings[3].level=1;
            Press("village-next-goal");Press("guided-production");yield return Capture("010-recipe");Press("village-close");
            game.Economy.Profile.relics.Grant(0,3);game.Economy.Profile.relics.Grant(1,1);game.Economy.Profile.relics.Grant(2,1);
            Check(game.EquipRelic(0,0)&&game.EquipRelic(1,1)&&game.EquipRelic(2,2),"all three relics equip");
            game.SelectHubTab(HubTab.Mine);Press("relic-slot-0");yield return Capture("010-relics");game.GetComponent<UIDocument>().rootVisualElement.Q<Button>("relic-done").userData.AsAction()();
            game.BeginProbeRun(4,8127,1);
            var frozen=game.ActiveRelics.Copy();game.Economy.Profile.relics.equipped[0]=-1;
            Check(game.ActiveRelics.Bounce==frozen.Bounce&&game.ActiveRelics.DashCost>1&&game.ActiveRelics.Regeneration<1,"run effects frozen");
            game.AwardTrial(0,30,game.Pickaxe);int reward=Enumerable.Range(0,3).Sum(game.PendingRelic);
            game.AwardTrial(0,30,game.Pickaxe);Check(reward==1&&Enumerable.Range(0,3).Sum(game.PendingRelic)==1,"source cannot duplicate relic");
            var saved=game.CaptureRun();var roundtrip=JsonUtility.FromJson<RunSnapshot>(JsonUtility.ToJson(saved));roundtrip.Validate();
            game.RestoreRun(roundtrip);Check(Enumerable.Range(0,3).Sum(game.PendingRelic)==1&&game.ActiveRelics.Bounce==frozen.Bounce,"checkpoint retains reward and effects");
            game.TogglePause();game.Pickaxe.Body.position=new Vector2(0,-90);game.Pickaxe.transform.position=new Vector3(0,-90,0);game.StepMiningWorld();
            Check(game.World.IsRowLoaded(90),"deep scene loaded");game.Pickaxe.DebugExhaust();
            Check(game.World.IsRowLoaded(90)&&game.EndReason==RunEndReason.Broken,"death retains deep rows");
            yield return new WaitForSecondsRealtime(1.2f);yield return Capture("010-deep-result");
            var committed=ProfileStore.Parse(ProfileStore.Serialize(game.Economy.Profile));Check(committed.run==null&&committed.relics.found==6,"relic reward settled once");
            game.NewRun();Check(game.StartExpedition(0),"new expedition starts");game.Drop();game.TogglePause();
            var oldRun=game.CaptureRun();oldRun.version=8;oldRun.expedition.layoutVersion=1;oldRun.relics=null;oldRun.pendingRelics=null;oldRun.relicSources=null;
            string legacyJson=JsonUtility.ToJson(oldRun);
            legacyJson=System.Text.RegularExpressions.Regex.Replace(legacyJson,"\"relics\":null,|\"pendingRelics\":null,|\"relicSources\":null,", "");
            oldRun=JsonUtility.FromJson<RunSnapshot>(legacyJson);
            game.RestoreRun(oldRun);Check(game.ActiveExpeditionDefinition.depth==12&&!game.PrototypeWorld,"legacy mission goal and terrain preserved");
            game.AbandonRun();yield return new WaitForSecondsRealtime(1.4f);game.NewRun();game.StartExpedition(0);game.Drop();
            yield return Capture("010-expedition");game.Expedition.progress=3;game.Pickaxe.Body.position=new Vector2(0,-28);game.Pickaxe.transform.position=new Vector3(0,-28,0);game.StepMiningWorld();game.FinishRun();
            Check(game.EndReason==RunEndReason.Returned&&game.Pickaxe.IsVisible,"success lifts intact tool");
            yield return new WaitForSecondsRealtime(1.5f);yield return Capture("010-success");
            Check(game.Economy.Profile.relics.introClaimed&&game.IntroRelicReward,"intro reward granted");
            game.ReturnFromExpedition();game.ChangeLanguage("en");Press("settings-close");yield return Capture("010-village-en");
            Debug.Log("PICKAXEFALL_PROTOTYPE010_OK");Application.Quit(0);
        }
    }
}
#endif
