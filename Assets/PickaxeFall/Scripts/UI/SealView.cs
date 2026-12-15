using UnityEngine;
using UnityEngine.UIElements;

namespace PickaxeFall
{
    sealed class SealDial : VisualElement
    {
        public SpawnerState State;
        public SealDial()
        {
            pickingMode=PickingMode.Ignore;
            style.position=Position.Absolute;
            style.top=style.left=style.right=style.bottom=0;
            generateVisualContent+=Draw;
        }
        void Draw(MeshGenerationContext ctx)
        {
            if(State==null||contentRect.width<=0||contentRect.height<=0)return;
            var painter=ctx.painter2D;
            float radius=Mathf.Min(contentRect.width,contentRect.height)*.43f;
            Vector2 Point(float a)=>contentRect.center+ImpactGate.Rotate(Vector2.right*radius,a);
            void Arc(float a,float size,float thick,Color color)
            {
                painter.strokeColor=color;painter.lineWidth=thick;
                painter.BeginPath();painter.MoveTo(Point(a));
                for(int i=1;i<=64;i++)painter.LineTo(Point(a+size*i/64));
                painter.Stroke();
            }
            Arc(0,360,22,new Color32(28,24,44,255));
            Arc(0,360,14,new Color32(75,70,100,255));
            float width=SealTrial.Width(State.hits)*State.width;
            Arc(State.target-width/2,width,18,new Color32(48,244,183,255));
            for(int i=0;i<3;i++)
                Arc(253+i*15,9,10,i<State.hits?new Color32(172,113,243,255):new Color32(238,230,252,255));
            Arc(State.angle-3,6,26,new Color32(255,209,71,255));
            Arc(State.angle-1,2,20,Color.white);
        }
    }

    public sealed partial class GameHud
    {
        SealDial dial,trainingDial;
        Label trainingHint;
        int sealFrame=-1;
        void HitSpawner()
        {
            if(game.World.ActiveTrial?.seals==true)
            {
                if(sealFrame==Time.frameCount)return;
                sealFrame=Time.frameCount;
            }
            if(game.World.TapTrial())game.Audio?.MaterialHit(BlockKind.Stone);
        }
        void PracticeSeals()
        {
            var card=OpenModal(L.P("Три печати","Three seals"));
            var state=SealTrial.Practice();
            trainingHint=Text(card,L.P("Нажми, когда огонёк попадёт в зелёную трещину","Tap when the spark enters the green crack"),"description");
            var target=Box(card,"stone-button spawner-target");
            Icon(target,PixelArt.Block(BlockKind.Spawner,0),"spawner-image");
            var ring=new SealDial{State=state};
            trainingDial=ring;target.Add(ring);
            target.RegisterCallback<PointerDownEvent>(e=>{
                e.StopPropagation();
                if(!SealTrial.Inside(state)){game.Audio?.Play("error");return;}
                game.Audio?.Play("break");
                if(++state.hits==3){DrawSettings();return;}
                trainingHint.text=state.hits+" / 3";SealTrial.SetTarget(state);
            });
            ring.schedule.Execute(()=>{if(ring.panel!=null&&!game.SystemSuspended){SealTrial.Move(state,Time.unscaledDeltaTime);ring.MarkDirtyRepaint();}}).Every(1);
            Button(card,L.P("НАЗАД","BACK"),DrawSettings,"stone-button secondary");
        }
    }
}
