#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PickaxeFall
{
    public sealed class RuntimeExpeditionAudit:MonoBehaviour
    {
        void OnEnable()=>Application.logMessageReceived+=Log;
        void OnDisable()=>Application.logMessageReceived-=Log;
        void Log(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error)Application.Quit(1);}
        IEnumerator Start()
        {
            yield return null;
            var balance=GetComponent<GameController>().ShopBalance;
            var report=new StringBuilder("mission,seed,goal,success,depth,progress,target,seconds,blocks,value\n");
            int successes=0,total=0;
            Physics2D.simulationMode=SimulationMode2D.Script;
            foreach(var mission in VillageCatalog.Missions)
            foreach(int seed in new[]{8127,19241,57383})
            {
                var scene=SceneManager.CreateScene("Village audit "+mission.id+" "+seed,new CreateSceneParameters(LocalPhysicsMode.Physics2D));
                var root=new GameObject("Village expedition audit");SceneManager.MoveGameObjectToScene(root,scene);
                try
                {
                    var game=root.AddComponent<GameController>();game.InitializeSimulation(balance);
                    game.BeginExpeditionSimulation(mission.id,seed);
                    while(game.Phase==RunPhase.Mining && game.SessionSeconds<180)game.SimulateMiningStep();
                    bool success=game.Expedition.success;total++;if(success)successes++;
                    report.AppendLine(FormattableString.Invariant($"{mission.id},{seed},{mission.goal},{success},{game.Depth},{game.Expedition.progress},{mission.target},{game.SessionSeconds:F2},{game.BlocksBroken},{game.PotentialSaleValue}"));
                }
                finally{Destroy(root);}
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            string path=Array.Find(Environment.GetCommandLineArgs(),a=>a.StartsWith("--audit-output="))?.Substring(15)??Path.Combine(Application.temporaryCachePath,"expedition-physics.csv");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));File.WriteAllText(path,report.ToString());
            Debug.Log($"PICKAXEFALL_EXPEDITION_AUDIT: {successes}/{total} fixed-tool attempts, no upgrades, no abilities; CSV: {path}");Application.Quit(successes==total?0:2);
        }
    }
}
#endif
