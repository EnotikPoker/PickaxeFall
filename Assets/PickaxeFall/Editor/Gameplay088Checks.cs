using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PickaxeFall.Editor
{
    public static class Gameplay088Checks
    {
        static void Check(bool condition,string message)
        {
            if(!condition)throw new InvalidOperationException("0.8.8: "+message);
        }

        static void CheckMechanism(GameController game,int seed,MineGenerator.Room room)
        {
            game.BeginSimulation(3,seed,new int[Progression.KeyCount],0,0);
            var tool=game.SelectedTool;
            var world=game.World;
            world.Stream(room.row);
            int dx=room.type==0?2-room.r:room.type==2?-2:-1;
            var key=world.CellAt(room.X(dx),room.row+(room.type==0?-1:0));
            var chest=world.CellAt(room.X(room.type==0?1-room.r:room.type==2?-2:room.r-1),
                room.row+(room.type==0?-1:2));
            Check(key&&chest&&!chest.GetComponent<BoxCollider2D>().enabled,"locked chest");
            Check(!key.DestroyBlock(tool,DamageOrigin.Explosion),"blast cannot skip the puzzle");
            Check(key.DestroyBlock(tool),"trigger");
            if(room.type==0)Check(chest.IsBroken,"minecart released");
            else
            {
                Check(chest.GetComponent<BoxCollider2D>().enabled,"chest unlock");
                Check(chest.DestroyBlock(tool),"collect unlocked loot");
            }
            Check(game.Benefits.Chests==1,"one treasure per puzzle");
        }

        public static void Validate()
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameBalance>("Assets/PickaxeFall/Data/DefaultBalance.asset");
            var config=UnityEngine.Object.Instantiate(asset);
            var obj=new GameObject("0.8.8 validation");
            var previous=Physics2D.simulationMode;
            float originalTimeScale=Time.timeScale;
            try
            {
                Physics2D.simulationMode=SimulationMode2D.Script;
                var game=obj.AddComponent<GameController>();
                game.InitializeSimulation(config);
                var fixture=Environment.GetEnvironmentVariable("PICKAXEFALL_FREEZE_FIXTURE");
                if(!string.IsNullOrEmpty(fixture))
                {
                    var p=ProfileStore.Parse(File.ReadAllText(fixture));
                    game.RestoreRun(p.run);game.TogglePause();
                    var t=game.SelectedTool;
                    int hits=t.TotalStrikes;
                    var start=t.Body.position;
                    for(int i=0;i<600&&game.Phase==RunPhase.Mining&&hits==t.TotalStrikes;i++)
                        {
                            game.SimulateMiningStep();
                        }
                    Debug.Log($"RECOVERY_088 start={start} end={t.Body.position} strikes={t.TotalStrikes-hits}");
                    Check(t.TotalStrikes>hits,"frozen pickaxe must hit again");
                }
                game.BeginSimulation(3,8127,new int[Progression.KeyCount],0,0);
                var source=game.SelectedTool;
                game.World.DebugSetCell(0,10,BlockKind.Spawner).DestroyBlock(source);
                Check(game.World.StartTrial(),"start seals");
                for(int i=0;i<3;i++)
                {
                    var state=game.World.ActiveTrial;
                    Check(state.seals&&state.hits==i,"seal counter");
                    for(int n=0;n<170&&!SealTrial.Inside(state);n++)game.World.AdvanceTrial(1f/60);
                    Check(game.World.TapTrial(),"seal hit");
                    if(i==0){game.RestoreRun(game.CaptureRun());game.TogglePause();}
                }
                Check(game.World.ActiveTrial.won&&game.Benefits.Trials==1,"reward");
                game.World.AdvanceTrial(1);
                int durability=source.Durability;
                game.World.DebugSetCell(1,10,BlockKind.Spawner).DestroyBlock(source);
                game.World.StartTrial();game.World.TapTrial();
                Check(!game.World.ActiveTrial.won&&source.Durability==durability-Mathf.CeilToInt(source.MaxDurability*.3f),"one miss");
                var items=new RelicState();
                for(int i=0;i<10;i++)Check((items.Roll(MapId.Mine,123,i,48,0,0,out _)>=0)==(i==9),"pity counter");
                var profile=new PlayerProfile{profileLevel=8};
                profile.relics.Welcome(8);profile.relics.slots[0]=0;
                var bank=new EconomyService(profile){JournalTime=()=>1000000000};
                bank.RefreshDailyTasks();var journal=profile.journal;
                foreach(var task in journal.tasks)task.progress=task.target;
                Check(bank.DailyChest(journal.day)&&!bank.DailyChest(journal.day),"bonus once");
                Check(ProfileStore.Parse(ProfileStore.Serialize(bank.Profile)).relics.slots[0]==0,"equipment save");
                int[] found=new int[7];
                for(int map=0;map<3;map++)
                {
                    config.map=(MapId)map;
                    for(int seed=1;seed<=96;seed++)
                    {
                        var generator=new MineGenerator(config,seed);
                        for(int y=20;y<192;y++)
                        {
                            for(int column=-config.worldWidth/2;column<=config.worldWidth/2;column++){var room=generator.RoomAt(column,y);
                            if(room==null||room.row!=y||room.x!=column)continue;
                            if(found[room.type]++==0 && room.type is 0 or 2 or 4)CheckMechanism(game,seed,room);
                            }
                            for(int x=-7;x<=7;x++)if(generator.TryLakeCell(x,y,out var k))
                                Check(map!=2||k!=(byte)BlockKind.Water,"water in nether");
                        }
                    }
                }
                Check(Array.TrueForAll(found,n=>n>0),"all structures present "+string.Join(",",found));
                Debug.Log("PICKAXEFALL_088_OK: "+string.Join(",",found));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(obj);
                UnityEngine.Object.DestroyImmediate(config);
                Physics2D.simulationMode=previous;
                Time.timeScale=originalTimeScale;
            }
        }
    }
}
