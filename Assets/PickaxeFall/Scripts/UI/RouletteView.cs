using UnityEngine;
using UnityEngine.UIElements;

namespace PickaxeFall
{
    public sealed partial class GameHud
    {
        internal const int FinalStep=24;
        const int Pitch=242;
        VisualElement reel, rail, frame, pointer;
        Label winner, statsLine;
        readonly VisualElement[] strip=new VisualElement[7], falling=new VisualElement[5];

        internal static int[] CreateStrip(int tier)
        {
            // Decorative draws never touch the actual roll or per-run random streams.
            var random=new System.Random(System.Guid.NewGuid().GetHashCode());
            int[] items=new int[FinalStep+7];
            for(int i=0;i<items.Length;i++)
                do items[i]=random.Next(5);while(i>0&&items[i]==items[i-1]);
            for(int i=0;i<5;i++)items[i+1]=i;
            int[] order={0,2,4,3,1};
            for(int i=0;i<5;i++)items[FinalStep+1+i]=order[i]==tier?4:order[i]==4?tier:order[i];
            return items;
        }

        void BuildReel()
        {
            reel=Box(root,"reel");
            rail=Box(reel,"rail");
            // The rail is recycled as icons leave the viewport
            for(int i=0;i<strip.Length;i++)strip[i]=Icon(rail,PixelArt.Pickaxe(0),"reel-item");
            frame=Box(reel,"winner-frame");
            pointer=Glyph(reel,"down","reel-pointer");
            winner=BoldText(reel,"","winner-name");
            statsLine=BoldText(reel,"","winner-stats");
            for(int i=0;i<falling.Length;i++)falling[i]=Icon(reel,PixelArt.Pickaxe(0),"falling-tool");
            Display(reel,false);
        }

        internal int AnimateReel(int[] items,float time,int tier,int count)
        {
            float lift=Mathf.SmoothStep(0,1,Mathf.Clamp01(time/.4f));
            float t=Mathf.Clamp01((time-.4f)/1.85f);
            float position=FinalStep*(1-(1-t)*(1-t));
            int step=Mathf.RoundToInt(position);
            float show=Mathf.Clamp01((time-2.2f)/.14f);
            float drop=Mathf.SmoothStep(0,1,Mathf.Clamp01((time-2.75f)/.25f));
            float height=1080f*Screen.height/Mathf.Max(1,Screen.width);
            float startY=height-497-(Screen.safeArea.yMin*1080f/Mathf.Max(1,Screen.width));
            float center=Mathf.Lerp(startY,height*.5f,lift);
            float size=Mathf.Lerp(128,176,lift);
            reel.style.backgroundColor=new Color(0.03f,.06f,.14f,.58f*lift*(1-drop));
            rail.style.top=center-136;
            rail.style.opacity=1-drop;
            for(int i=0;i<strip.Length;i++)
            {
                var cell=strip[i];
                cell.style.backgroundImage=Background.FromSprite(PixelArt.Pickaxe(items[step+i]));
                cell.style.width=cell.style.height=size;
                cell.style.left=540+(step+i-3-position)*Mathf.Lerp(202,Pitch,lift)-size/2;
                cell.style.top=125-size/2;
                cell.style.opacity=i==3?1-show:1-show*.38f;
            }
            pointer.style.top=center-286;
            pointer.style.opacity=lift*(1-drop);
            frame.style.top=center-196;frame.style.opacity=show*(1-drop);
            winner.style.opacity=statsLine.style.opacity=show*(1-drop);
            winner.style.top=center-460;statsLine.style.top=center+310;
            if(show>0)
            {
                winner.text=L.F("{0} кирка",L.T(game.Balance.pickaxes[tier].title));
                statsLine.text=L.F("Урон {0} · Прочность {1}",Progression.Number(game.PreviewDamageHalfUnits(tier)*.5),game.PreviewDurability(tier));
            }
            var cam=Camera.main;
            float unit=height/(cam.orthographicSize*2);
            float scale=Mathf.Lerp(Mathf.Lerp(size,300,show),unit*PixelArt.PickaxeScale,drop);
            for(int i=0;i<falling.Length;i++)
            {
                var cell=falling[i];
                Display(cell,i<count&&show>0);
                if(i>=count || show<=0)continue;
                cell.style.backgroundImage=Background.FromSprite(PixelArt.Pickaxe(tier));
                cell.style.opacity=i==0?show:drop;
                cell.style.width=cell.style.height=scale;
                cell.style.left=540-scale/2+(i-(count-1)*.5f)*1.4f*unit*drop;
                cell.style.top=center-scale/2;
                cell.style.rotate=new Rotate(Angle.Degrees(12*drop));
            }
            return t>=1?FinalStep:time<.4f?-1:Mathf.Min(step,FinalStep-1);
        }
    }
}
