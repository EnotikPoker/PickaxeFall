using System.Collections;
using UnityEngine;

namespace PickaxeFall
{
    public enum RunEndReason { Broken, Returned, Abandoned, MissedGoal }
    public partial class GameController
    {
        public RunEndReason EndReason {get;private set;}
        public string EndDescription
        {
            get {
                if(EndReason==RunEndReason.Returned)return L.T("Цель выполнена. Добыча доставлена.");
                if(EndReason==RunEndReason.Abandoned)return L.T("Ты вернулся раньше. Добыча сохранена.");
                if(!IsExpedition)return L.T("Кирка сломалась. Добыча в рюкзаке.");
                var d=ActiveExpeditionDefinition;
                string reason=EndReason==RunEndReason.MissedGoal?L.T("Цель осталась выше."):L.T("Кирка сломалась.");
                return reason+" "+(d.goal==ExpeditionGoal.Reach?L.F("Не хватило {0} м.",Mathf.Max(0,d.depth-Depth)):
                    d.goal==ExpeditionGoal.Recover?L.T("Отмеченный сундук не найден."):
                    L.F("Осталось собрать: {0}.",Mathf.Max(0,d.target-Expedition.progress)));
            }
        }
        IEnumerator LiftTools()
        {
            var starts=new Vector3[tools.Count];var ropes=new LineRenderer[tools.Count];
            var ropeMaterial=new Material(Shader.Find("Sprites/Default"));
            for(int i=0;i<tools.Count;i++)if(tools[i].IsAlive)
            {
                starts[i]=tools[i].transform.position;
                var obj=new GameObject("Return rope");obj.transform.SetParent(transform);
                var line=obj.AddComponent<LineRenderer>();line.sharedMaterial=ropeMaterial;
                line.startWidth=line.endWidth=.045f;line.startColor=line.endColor=new Color(.8f,.72f,.5f);
                line.sortingOrder=12;line.positionCount=2;ropes[i]=line;
            }
            float elapsed=0;
            while(elapsed<1.1f)
            {
                elapsed+=Time.deltaTime;float t=Mathf.Clamp01(elapsed/1.1f);
                for(int i=0;i<tools.Count;i++)if(ropes[i])
                {
                    var at=starts[i]+Vector3.up*(t*t*6);
                    tools[i].transform.position=at;ropes[i].SetPosition(0,at);ropes[i].SetPosition(1,starts[i]+Vector3.up*25);
                }
                yield return null;
            }
            for(int i=0;i<tools.Count;i++)if(ropes[i]){Destroy(ropes[i].gameObject);tools[i].gameObject.SetActive(false);}
            Destroy(ropeMaterial);
        }
    }
}
