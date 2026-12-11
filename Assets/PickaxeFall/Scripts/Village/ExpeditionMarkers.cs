using UnityEngine;

namespace PickaxeFall
{
    public partial class GameController
    {
        void VisitExpeditionMarkers()
        {
            for(int i=0;i<3;i++)
            {
                if((Expedition.markers&(1<<i))!=0)continue;
                var cell=ExpeditionPrototype.Checkpoint(Seed,i);
                var at=new Vector2(cell.x,-cell.y-.5f);
                foreach(var tool in tools)if(tool.IsAlive&&Vector2.Distance(tool.Body.position,at)<2.4f)
                {Expedition.markers|=1<<i;Expedition.progress++;dirty=true;break;}
            }
        }
    }
    public sealed class ExpeditionMarkers:MonoBehaviour
    {
        GameController game;LineRenderer[] rings;Material ink;
        public void Initialize(GameController controller)
        {
            game=controller;ink=new Material(Shader.Find("Sprites/Default"));rings=new LineRenderer[3];
            for(int i=0;i<3;i++)
            {
                var obj=new GameObject("Route marker");obj.transform.SetParent(transform);
                var line=obj.AddComponent<LineRenderer>();line.sharedMaterial=ink;line.loop=true;
                line.positionCount=4;line.startWidth=line.endWidth=.09f;line.sortingOrder=8;rings[i]=line;
            }
        }
        void LateUpdate()
        {
            bool show=game.IsExpedition&&game.Expedition.layoutVersion==2&&game.ActiveExpeditionDefinition.goal==ExpeditionGoal.Reach&&game.Phase==RunPhase.Mining;
            for(int i=0;i<3;i++)
            {
                rings[i].enabled=show;if(!show)continue;
                var cell=ExpeditionPrototype.Checkpoint(game.Seed,i);Vector3 at=new(cell.x,-cell.y-.5f,-1);
                Color color=(game.Expedition.markers&(1<<i))!=0?new Color(.4f,1,.5f):new Color(1,.83f,.3f);
                rings[i].startColor=rings[i].endColor=color;
                for(int p=0;p<4;p++){float a=(45+p*90)*Mathf.Deg2Rad;rings[i].SetPosition(p,at+new Vector3(Mathf.Cos(a),Mathf.Sin(a))*1.15f);}
            }
        }
        void OnDestroy(){if(ink)Destroy(ink);}
    }
}
