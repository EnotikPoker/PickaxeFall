using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
namespace PickaxeFall.Editor
{
    public static class Release088
    {
        public static void Check()
        {
            Gameplay088Checks.Validate();
            ProjectTools.ValidateBalance();
            GooglePlayReleaseChecks.Validate();
            Export();
        }
        const string PaceKey="PickaxeFall.CheckPace";
        // Use Play mode so OnCollisionEnter2D and OnCollisionStay2D are delivered.
        // Batch entry point, omit -quit. The callback exits after the last sample.
        public static void CheckPace()
        {
            if(!Application.isBatchMode)throw new InvalidOperationException("Run from Unity batch mode.");
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            SessionState.SetBool(PaceKey,true);
            EditorApplication.EnterPlaymode();
        }
        [InitializeOnLoadMethod]
        static void RegisterPace()
        {
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(PaceKey,false))return;
                SessionState.EraseBool(PaceKey);
                try
                {
                    Gameplay088Checks.Validate();
                    ProbeStarterProfiles();
                    EditorApplication.Exit(0);
                }
                catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
            };
        }

        // A short, repeatable economy probe. Buy the two required upgrades on a wooden
        // pickaxe and sell only surplus. Allow eight seconds between consecutive runs.
        static void ProbeStarterProfiles()
        {
            var template=AssetDatabase.LoadAssetAtPath<GameBalance>("Assets/PickaxeFall/Data/DefaultBalance.asset");
            var previous=Physics2D.simulationMode;
            var gravity=Physics2D.gravity;
            try
            {
                Physics2D.simulationMode=SimulationMode2D.Script;
                foreach(int seed in new[]{8127,19073,40211,73417,120011})
                {
                    var config=UnityEngine.Object.Instantiate(template);
                    var root=new GameObject("Starter profile probe");
                    try
                    {
                        var game=root.AddComponent<GameController>();
                        game.InitializeSimulation(config);
                        var bank=new EconomyService(new PlayerProfile(),config:config.progression);
                        var rng=new System.Random(seed);
                        float elapsed=0;
                        int runs=0;
                        while(!bank.CanLevelUp(out _)&&elapsed<1200)
                        {
                            game.BeginSimulation(config.Roll(rng),rng.Next(),bank.Profile.upgrades,0,0,false,false);
                            for(int step=0;step<36000&&game.Phase==RunPhase.Mining;step++)
                                BalanceLab.LabWorker.Step(game);
                            if(game.Phase==RunPhase.Mining)throw new InvalidOperationException("Run exceeded ten minutes");
                            elapsed+=game.SessionSeconds+8;
                            runs++;
                            foreach(var kind in ResourceInventory.Materials)
                            {
                                int i=(int)kind;
                                if(game.OreCounts[i]>0)bank.Collect(kind,game.OreCounts[i]);
                                bank.Profile.lifetimeMined[i]=game.Economy.Profile.lifetimeMined[i];
                            }
                            for(int purchase=0;purchase<=6;purchase++)
                            {
                                var damage=new UpgradeKey(UpgradeKind.Damage);
                                var wear=new UpgradeKey(UpgradeKind.Durability);
                                var key=bank.Profile.Level(damage)<=bank.Profile.Level(wear)?damage:wear;
                                if(bank.Profile.Level(key)>=3){bank.TrySellAll();break;}
                                var cost=Progression.Cost(key,bank.Profile.Level(key)+1,bank.Config);
                                foreach(var kind in ResourceInventory.Materials)
                                {
                                    int i=(int)kind;
                                    long surplus=bank.Profile.resources[i]-cost.Resources[i];
                                    if(surplus>0)bank.TrySell(kind,surplus);
                                }
                                if(!bank.TryBuy(key))break;
                            }
                        }
                        if(!bank.TryLevelUp())throw new InvalidOperationException("Starter level: "+bank.LastError);
                        Debug.Log($"PACE_088 seed={seed} runs={runs} seconds={elapsed:F1}");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(root);
                        UnityEngine.Object.DestroyImmediate(config);
                    }
                }
            }
            finally
            {
                Physics2D.simulationMode=previous;
                Physics2D.gravity=gravity;
            }
        }

        // Export rendered source pixels. The files are artist references, outside Resources.
        public static void Export()
        {
            string root=Path.GetFullPath("Builds/Art088");
            Directory.CreateDirectory(root);
            var legend=new StringBuilder("PickaxeFall 0.8.8\nPNG с прозрачностью, без сглаживания. Сохрани имена и пропорции.\n");
            void Save(Sprite sprite,string file,string description)
            {
                if(!sprite)throw new InvalidOperationException(file);
                var rect=sprite.rect;
                int width=(int)rect.width,height=(int)rect.height;
                Texture2D texture=sprite.texture;
                // All imported and procedural pixel textures are readable.
                Texture2D copy=new Texture2D(width,height,TextureFormat.RGBA32,false);
                copy.SetPixels(texture.GetPixels((int)rect.x,(int)rect.y,width,height));
                copy.Apply();
                string path=Path.Combine(root,file+".png");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path,copy.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(copy);
                legend.AppendLine(file+" · "+width+"×"+height+" · "+description);
            }
            legend.AppendLine("\nРеликвии. Каждую можно перерисовать отдельно. Порядок карт — шахта, пустыня, ад.");
            for(int i=0;i<15;i++)Save(PixelArt.Relic(i),"Relics/Relic_"+i.ToString("00"),RelicCatalog.Name(i)+" — "+RelicCatalog.Effect(i,1));
            legend.AppendLine("\nЗадания. Это текущие значки из игры. Их можно заменить авторскими иллюстрациями.");
            string[] goals={"Разрушить блоки","Собрать руду","Собрать материал","Завершить спуски","Достичь глубины","Продать ресурсы"};
            foreach(DailyGoal g in Enum.GetValues(typeof(DailyGoal)))
                Save(PixelArt.TaskIcon(g),"Journal/Task_"+g,(int)g<6?goals[(int)g]:DeepJournal.Title(g));
            legend.AppendLine("\nОбъекты. Сундук в игре разрезается на две части по высоте крышки.");
            foreach(var k in new[]{BlockKind.Chest,BlockKind.MinecartChest,BlockKind.Spawner,BlockKind.Rail,BlockKind.Timber,BlockKind.NetherBrick})
                Save(PixelArt.WorldBlock(k,0,BlockKind.Stone,false),"Objects/"+k,GameBalance.BlockName(k));
            File.WriteAllText(Path.Combine(root,"README.txt"),legend.ToString());
            Debug.Log("PICKAXEFALL_ART_OK: "+root);
        }
    }
}
