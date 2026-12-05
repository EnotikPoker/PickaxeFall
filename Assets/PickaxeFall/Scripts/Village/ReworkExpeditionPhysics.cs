#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace PickaxeFall
{
    public static class ReworkExpeditionPhysics
    {
        public static IEnumerator Run(GameBalance balance)
        {
            var rows=new StringBuilder("mission,success,seconds,depth,progress,target\n");
            foreach(int id in new[]{0,1,2,3,20,21,22,23})
            {
                var scene=SceneManager.CreateScene("091-physics-"+id,new CreateSceneParameters(LocalPhysicsMode.Physics2D));
                var root=new GameObject("Expedition smoke");SceneManager.MoveGameObjectToScene(root,scene);var game=root.AddComponent<GameController>();game.InitializeSimulation(balance);game.BeginExpeditionSimulation(id,8127);
                while(game.Phase==RunPhase.Mining&&game.SessionSeconds<180)game.SimulateMiningStep();
                rows.AppendLine($"{id},{game.Expedition.success},{game.SessionSeconds:F2},{game.Depth},{game.Expedition.progress},{VillageCatalog.Missions[id].target}");
                Debug.Log("REWORK_PHYSICS "+id+" "+game.Expedition.success+" depth="+game.Depth+" progress="+game.Expedition.progress);
                Object.Destroy(root);yield return SceneManager.UnloadSceneAsync(scene);
            }
            string directory=System.Environment.GetEnvironmentVariable("PICKAXEFALL_REVIEW_DIR")??"/tmp";Directory.CreateDirectory(directory);File.WriteAllText(Path.Combine(directory,"expedition-091-smoke.csv"),rows.ToString());
            Debug.Log("PICKAXEFALL_REWORK_PHYSICS_DONE");Application.Quit(0);
        }
    }
}
#endif
