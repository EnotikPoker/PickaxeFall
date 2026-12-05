#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace PickaxeFall
{
    public sealed class RuntimeVillageChecks:MonoBehaviour
    {
        int checks;
        VisualElement root;
        void OnEnable()=>Application.logMessageReceived+=Log;
        void OnDisable()=>Application.logMessageReceived-=Log;
        void Log(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error)Application.Quit(1);}
        void Check(bool ok,string message){checks++;if(!ok)throw new Exception("Village runtime: "+message);}
        void Press(string name)
        {
            var button=root.Q<Button>(name);Check(button!=null&&button.enabledInHierarchy,"available button "+name);
            using var submit=NavigationSubmitEvent.GetPooled();submit.target=button;button.SendEvent(submit);
        }
        IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(Application.temporaryCachePath,"village-090-"+name+".png"));
            yield return null;
        }
        IEnumerator Start()
        {
            yield return null;
            var game=GetComponent<GameController>();root=GetComponent<UIDocument>().rootVisualElement;
            game.Settings.SetTutorialSeen(true);game.Settings.SetTutorialHints(int.MaxValue);game.NewRun();
            var bank=game.Economy;bank.Profile.profileLevel=2;bank.Profile.coins=100000;
            foreach(var kind in ResourceInventory.Materials)bank.Profile.resources[(int)kind]=10000;
            long now=game.Platform.UtcMilliseconds;bank.VillageTime=()=>now;
            Check(game.SelectHubTab(HubTab.Village),"fourth tab opens");yield return null;yield return null;
            var square=root.Q<Button>("village-building-0");
            RuntimeInputLightingChecks.TouchEvent(square,0,TouchPhase.Began);RuntimeInputLightingChecks.TouchEvent(square,0,TouchPhase.Ended);
            yield return null;Check(root.Q("village-start")!=null,"real pointer taps open square");
            Press("village-start");for(int i=0;i<4;i++){yield return null;Press("village-guide-next");}
            Check(bank.Profile.village.started,"village opened through UI");
            yield return Capture("first-lights");
            var map=root.Q("village-map");var center=map.worldBound.center;
            RuntimeInputLightingChecks.TouchEvent(square,0,TouchPhase.Began,center);
            RuntimeInputLightingChecks.TouchEvent(square,0,TouchPhase.Moved,center+new Vector2(80,40));
            RuntimeInputLightingChecks.TouchEvent(square,0,TouchPhase.Ended,center+new Vector2(80,40));
            Check(root.Q("village-start")==null,"pan does not reopen a building");
            // Multiple movement events must keep the gesture alive after a
            // house's Clickable transfers pointer capture to the viewport.
            var canvas=map[0];var offsetBefore=canvas.style.translate.value;
            RuntimeInputLightingChecks.TouchEvent(square,0,TouchPhase.Began,center);
            RuntimeInputLightingChecks.TouchEvent(square,0,TouchPhase.Moved,center+new Vector2(30,0));
            var afterFirst=canvas.style.translate.value;
            RuntimeInputLightingChecks.TouchEvent(square,0,TouchPhase.Moved,center+new Vector2(60,0));
            var afterSecond=canvas.style.translate.value;
            Check(afterFirst.x.value!=offsetBefore.x.value&&afterSecond.x.value!=afterFirst.x.value,"pan continues after pointer capture changes: "+offsetBefore.x.value+" / "+afterFirst.x.value+" / "+afterSecond.x.value);
            RuntimeInputLightingChecks.TouchEvent(square,0,TouchPhase.Ended,center+new Vector2(60,0));
            var scaleBefore=canvas.style.scale.value.value.x;
            RuntimeInputLightingChecks.TouchEvent(map,0,TouchPhase.Began,center-new Vector2(40,0));
            RuntimeInputLightingChecks.TouchEvent(map,1,TouchPhase.Began,center+new Vector2(40,0));
            RuntimeInputLightingChecks.TouchEvent(map,1,TouchPhase.Moved,center+new Vector2(100,0));
            Check(canvas.style.scale.value.value.x>scaleBefore,"two-finger pinch changes zoom");
            RuntimeInputLightingChecks.TouchEvent(map,1,TouchPhase.Ended,center+new Vector2(100,0));
            RuntimeInputLightingChecks.TouchEvent(map,0,TouchPhase.Ended,center-new Vector2(40,0));
            yield return null;
            RuntimeInputLightingChecks.TouchEvent(square,0,TouchPhase.Began);RuntimeInputLightingChecks.TouchEvent(square,0,TouchPhase.Ended);
            yield return null;Check(root.Q("village-residents")!=null,"house taps work after a pinch");Press("village-close");
            Check(bank.TryBuildVillage(3),"farm starts");now+=10000;bank.AdvanceVillage();
            Check(bank.TryAssignResident(1,3)&&bank.TryVillageRecipe(3,0,96),"farm has useful work");
            now+=3600000;bank.AdvanceVillage();Check(bank.Profile.village.harvest>0,"offline harvest produced");
            Check(bank.TryCollectHarvest()&&bank.TryFillPantry(),"harvest collected and pantry filled");
            Press("village-community");Press("village-residents");yield return null;
            Check(root.Query(className:"village-resident-row").ToList().Count==8,"eight residents have stories");Press("village-close");
            Check(bank.TryPinVillageGoal(1,-1),"building reserve selected");game.SelectHubTab(HubTab.Inventory);yield return null;
            Press("sell-surplus");yield return null;Check(root.Q("confirm-sell-surplus")!=null,"surplus modal accepts village goal");
            Press("confirm-sell-surplus");yield return null;
            Check(bank.Profile.resources[(int)BlockKind.Stone]>=VillageCatalog.BuildCost(bank.Profile.village,1).raw[(int)BlockKind.Stone],"reserved stone kept");
            game.SelectHubTab(HubTab.Village);
            // Prepare a late-game presentation fixture without touching a real profile.
            var v=bank.Profile.village;v.chapter=7;v.signs=1000;v.reputation=1000;
            foreach(var b in v.buildings)b.level=3;
            foreach(var r in v.residents)r.recruited=true;
            Array.Fill(v.missions,true);Array.Fill(v.blueprints,true);Array.Fill(v.goods,20L);
            bank.Profile.bridgeStone=1000;bank.Profile.bridgeIron=50;bank.Profile.portalObsidian=10;
            Check(bank.TryVillageDecoration(),"decoration purchase");yield return new WaitForSecondsRealtime(1.1f);
            yield return Capture("restored");
            foreach(string language in new[]{"en","ru"})
            {
                game.ChangeLanguage(language);yield return null;Press("settings-close");game.SelectHubTab(HubTab.Village);
                foreach(string menu in new[]{"village-community","village-storage","village-food","village-expeditions","village-preparation"})
                {
                    Press(menu);yield return null;
                    if(language=="en")root.Query<TextElement>().ForEach(t=>Check(!System.Text.RegularExpressions.Regex.IsMatch(t.text??"","[А-Яа-яЁё]"),"English village: "+t.text));
                    Press("village-close");
                }
            }
            Check(bank.TryPrepareSlot(0,0)&&bank.TryPrepareSlot(1,1),"supply slots configured");
            long wraps=bank.Profile.village.goods[8],insulation=bank.Profile.village.goods[9];
            int record=game.BestDepth;
            Check(game.StartExpedition(0),"story mission opens without roulette");Press("cancel-expedition");
            Check(game.Phase==RunPhase.Ready&&bank.Profile.village.goods[8]==wraps,"cancel before launch spends no supplies");
            Check(game.StartExpedition(0),"mission can be chosen again");game.Drop();game.TogglePause();
            Check(bank.Profile.village.goods[8]==wraps-1&&bank.Profile.village.goods[9]==insulation-1,"supplies charged exactly once");
            Check(game.Preparation.wraps&&game.Preparation.insulation&&game.Pickaxe.MaxDurability==Mathf.CeilToInt(game.Balance.pickaxes[1].durability*1.1f),"supplies affect fixed tool");
            var pending=typeof(GameController).GetField("expeditionSavePending",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            pending.SetValue(game,true);int beforeRetry=game.Clock.Ticks;game.TogglePause();game.SimulateMiningStep();
            Check(game.Paused&&game.WorldFrozen&&game.Clock.Ticks==beforeRetry,"pending reward save cannot be resumed or advanced");pending.SetValue(game,false);
            var saved=new ProfileStore(game.ProfileDirectory).Load();
            Check(saved.run.expeditionMode&&saved.run.expedition.mission==0&&saved.run.preparation.wraps,"cold disk checkpoint includes objective and supplies");
            game.RestoreRun(saved.run);
            Check(game.IsExpedition&&game.Paused&&bank.Profile.village.goods[8]==wraps-1,"restore keeps expedition and does not charge again");
            game.AbandonRun();yield return new WaitForSecondsRealtime(1);
            Check(game.Phase==RunPhase.Finished&&game.BestDepth==record,"abandon retains ordinary record");
            game.NewRun();Check(game.StartExpedition(2),"sample mission opens");game.Drop();
            var sample=VillageCatalog.Missions[2];long sampleStock=game.Inventory[sample.sample];
            game.World.DebugSetCell(0,sample.depth,sample.sample).DestroyBlock(game.SelectedTool);
            Check(game.Expedition.progress==1&&game.Inventory[sample.sample]==sampleStock,"quest specimens count toward objective instead of tradeable loot");
            game.AbandonRun();yield return new WaitForSecondsRealtime(1);game.NewRun();game.SelectHubTab(HubTab.Village);
            Debug.Log("PICKAXEFALL_VILLAGE_RUNTIME_OK: "+checks+" checks; map input, economy, RU/EN menus, supplies, expedition checkpoint and abandon.");Application.Quit(0);
        }
    }
}
#endif
