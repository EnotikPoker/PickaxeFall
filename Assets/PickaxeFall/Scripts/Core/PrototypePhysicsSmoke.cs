#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace PickaxeFall
{
    public static class PrototypePhysicsSmoke
    {
        public static IEnumerator Run(GameBalance balance)
        {
            var csv=new StringBuilder("mission,seed,active_control,success,seconds,depth,progress,target\n");
            bool tutorial=System.Array.Exists(System.Environment.GetCommandLineArgs(),a=>a=="--prototype-tutorial");
            foreach(int id in ExpeditionPrototype.Missions)foreach(int seed in new[]{1,8127,123})
            {
                if(tutorial&&id!=0)continue;
                var scene=SceneManager.CreateScene("Prototype physics",new CreateSceneParameters(LocalPhysicsMode.Physics2D));
                var root=new GameObject("Prototype physics");SceneManager.MoveGameObjectToScene(root,scene);
                var game=root.AddComponent<GameController>();game.InitializeSimulation(balance);
                game.Economy.Profile.dashUnlocked=game.Economy.Profile.plungeUnlocked=id!=0;
                game.BeginExpeditionSimulation(id,seed);float next=0;
                while(game.Phase==RunPhase.Mining&&game.SessionSeconds<90)
                {
                    game.SimulateMiningStep(g=>{
                        if(g.SessionSeconds<next||id==0)return;next=g.SessionSeconds+.4f;
                        var d=g.ActiveExpeditionDefinition;Vector2 target=new(0,-d.depth-.5f);
                        if(d.goal==ExpeditionGoal.Recover)target.x=ExpeditionPrototype.GoalX(d,g.Seed);
                        if(d.goal==ExpeditionGoal.Samples||d.goal==ExpeditionGoal.ClearRoom)
                        {
                            float distance=float.MaxValue;
                            foreach(var b in g.World.LoadedBlocks)if(g.IsExpeditionTarget(b.Kind,b.Row,b.Column))
                            {float at=Vector2.Distance(b.transform.position,g.Pickaxe.Body.position);if(at<distance){distance=at;target=b.transform.position;}}
                        }
                        if(g.Depth<d.depth-10)target=new Vector2(ExpeditionPrototype.Center(g.Seed,Mathf.Max(0,g.Depth/8)+1), -Mathf.Min(d.depth-9,g.Depth+5));
                        Vector2 delta=target-g.Pickaxe.Body.position;
                        if(Mathf.Abs(delta.x)<=1.4f&&delta.y<=1.5f)return; // Let gravity descend; save energy for steering.
                        Vector2 direction=Mathf.Abs(delta.x)>1.4f?new Vector2(Mathf.Sign(delta.x),0):Vector2.up;
                        g.TryUseAbility(AbilityKind.Dash,direction);
                    });
                }
                csv.AppendLine($"{id},{seed},{id!=0},{game.Expedition.success},{game.SessionSeconds:F2},{game.Depth},{game.Expedition.progress},{game.ActiveExpeditionDefinition.target}");
                Debug.Log("PROTOTYPE_PHYSICS "+id+"/"+seed+" success="+game.Expedition.success+" time="+game.SessionSeconds+" progress="+game.Expedition.progress);
                Object.Destroy(root);yield return SceneManager.UnloadSceneAsync(scene);
            }
            string directory=System.Environment.GetEnvironmentVariable("PICKAXEFALL_REVIEW_DIR")??"/tmp";Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory,tutorial?"tutorial-physics.csv":"prototype-physics.csv"),csv.ToString());
            Debug.Log("PICKAXEFALL_PROTOTYPE_PHYSICS_DONE");Application.Quit(0);
        }
    }
}
#endif
