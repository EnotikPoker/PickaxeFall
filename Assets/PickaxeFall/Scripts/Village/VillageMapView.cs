using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PickaxeFall
{
    public sealed class VillageMapView : IDisposable
    {
        static readonly Vector2Int[] plots={new(8,9),new(3,3),new(13,3),new(3,9),new(8,15),new(18,9),new(8,3),new(3,15),new(13,9),new(18,3),new(13,15),new(18,15)};
        readonly VisualElement viewport,canvas,decoration;
        readonly Func<VillageState> state;
        readonly Action<int> openBuilding;
        int pressedBuilding=-1;
        readonly Button[] buildings=new Button[12];
        readonly VisualElement[] portraits=new VisualElement[8];
        readonly int[] shownLevels=new int[12];
        readonly float[] revealUntil=new float[12];
        readonly Dictionary<int,Vector2> pointers=new();
        Vector2 offset,startPoint,lastPoint;
        float zoom=.5f,pinchDistance;
        bool dragged,disposed;
        readonly IVisualElementScheduledItem animation;
        public VillageMapView(VisualElement parent,Func<VillageState> state,Action<int> open)
        {
            this.state=state;openBuilding=open;viewport=new VisualElement{name="village-map"};viewport.AddToClassList("village-map");parent.Add(viewport);
            canvas=new VisualElement();canvas.AddToClassList("village-canvas");viewport.Add(canvas);
            for(int y=0;y<21;y++)for(int x=0;x<21;x++)
            {
                var tile=Image(VillageArt.Tile(x==8||y==9||y==15||y==3),"village-tile");var p=Iso(x,y);Place(tile,p.x-64,p.y-32,128,64);canvas.Add(tile);
            }
            var items=new List<(int order,int building,Vector2 position)>();
            for(int i=0;i<12;i++)items.Add((plots[i].x+plots[i].y,i,Iso(plots[i].x,plots[i].y)));
            for(int i=0;i<43;i++)
            {int x=i%21,y=i/21==0?0:20;items.Add((x+y,-1,Iso(x,y)));}
            items.Sort((a,b)=>a.order.CompareTo(b.order));
            foreach(var item in items)
            {
                if(item.building<0){var tree=Image(VillageArt.Tree,"village-tree");Place(tree,item.position.x-42,item.position.y-110,84,126);canvas.Add(tree);continue;}
                int id=item.building;
                var button=new Button{name="village-building-"+id};
                // The map owns pointer capture for both panning and house taps.
                // Button's implicit capture bypasses ancestor movement handlers.
                button.clickable=null;
                button.RegisterCallback<NavigationSubmitEvent>(e=>{open(id);e.StopPropagation();});button.AddToClassList("village-building");button.tooltip=L.T(VillageCatalog.Buildings[id]);
                var image=Image(VillageArt.Building(id,0),"village-building-art");button.Add(image);
                var name=new Label(L.T(VillageCatalog.MapLabels[id]));name.AddToClassList("village-building-name");button.Add(name);
                var status=new Label("");status.AddToClassList("village-building-state");button.Add(status);
                Place(button,item.position.x-100,item.position.y-210,200,246);canvas.Add(button);buildings[id]=button;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                button.userData=(Action)(()=>open(id));
#endif
            }
            decoration=Image(VillageArt.Decoration(1),"village-tree");var square=Iso(8,10);Place(decoration,square.x-48,square.y-80,96,96);canvas.Add(decoration);
            for(int i=0;i<8;i++){portraits[i]=Image(VillageArt.Resident(i),"village-person");canvas.Add(portraits[i]);}
            viewport.RegisterCallback<PointerDownEvent>(Down,TrickleDown.TrickleDown);
            viewport.RegisterCallback<PointerMoveEvent>(Move,TrickleDown.TrickleDown);
            viewport.RegisterCallback<PointerUpEvent>(Up,TrickleDown.TrickleDown);
            viewport.RegisterCallback<PointerCancelEvent>(Cancel,TrickleDown.TrickleDown);
            viewport.RegisterCallback<PointerCaptureOutEvent>(e=>{if(e.target==viewport)pointers.Remove(e.pointerId);});
            viewport.RegisterCallback<DetachFromPanelEvent>(e=>pointers.Clear());
            viewport.RegisterCallback<WheelEvent>(Wheel);
            viewport.RegisterCallback<GeometryChangedEvent>(Layout);
            animation=viewport.schedule.Execute(Animate).Every(140);
            Refresh();
        }
        static VisualElement Image(Sprite sprite,string style)
        {var element=new VisualElement{pickingMode=PickingMode.Ignore};element.AddToClassList(style);element.style.backgroundImage=Background.FromSprite(sprite);return element;}
        static Vector2 Iso(float x,float y)=>new(1380+(x-y)*64,170+(x+y)*32);
        static void Place(VisualElement item,float x,float y,float w,float h)
        {item.style.left=x;item.style.top=y;item.style.width=w;item.style.height=h;}
        void Layout(GeometryChangedEvent e){if(!dragged)ResetView();}
        public void ResetView()
        {
            zoom=Mathf.Clamp(Mathf.Min(viewport.contentRect.width/2200,viewport.contentRect.height/1300),.3f,1f);
            offset=new Vector2(viewport.contentRect.width/2-1450*zoom,viewport.contentRect.height/2-730*zoom);Apply();
        }
        void Down(PointerDownEvent e)
        {
            if(pointers.Count==0)
            {
                dragged=false;startPoint=lastPoint=e.position;pressedBuilding=-1;
                if(e.target is VisualElement target)
                    for(int i=0;i<buildings.Length;i++)if(target==buildings[i]||buildings[i].Contains(target)){pressedBuilding=i;break;}
            }
            pointers[e.pointerId]=e.position;
            if(pointers.Count==2){dragged=true;pressedBuilding=-1;pinchDistance=Distance();}
            viewport.CapturePointer(e.pointerId);e.StopPropagation();
        }
        float Distance(){var a=new List<Vector2>(pointers.Values);return a.Count>=2?Vector2.Distance(a[0],a[1]):0;}
        void Move(PointerMoveEvent e)
        {
            if(!pointers.ContainsKey(e.pointerId))return;
            pointers[e.pointerId]=e.position;
            if(pointers.Count>=2){float distance=Distance();if(pinchDistance>1)ZoomAt(distance/pinchDistance,viewport.WorldToLocal(e.position));pinchDistance=distance;dragged=true;}
            else
            {
                if(Vector2.Distance(startPoint,e.position)>10)dragged=true;
                if(dragged){offset+=(Vector2)e.position-lastPoint;Apply();}
                lastPoint=e.position;
            }
            if(dragged){viewport.CapturePointer(e.pointerId);e.StopPropagation();}
        }
        void Up(PointerUpEvent e)
        {
            bool tracked=pointers.Remove(e.pointerId);
            int tapped=tracked&&!dragged&&pointers.Count==0?pressedBuilding:-1;
            if(viewport.HasPointerCapture(e.pointerId))viewport.ReleasePointer(e.pointerId);
            e.StopPropagation();
            if(pointers.Count==1){foreach(var point in pointers.Values)startPoint=lastPoint=point;}
            else if(pointers.Count==0){pressedBuilding=-1;viewport.schedule.Execute(()=>dragged=false);}
            if(tapped>=0&&buildings[tapped].worldBound.Contains((Vector2)e.position))openBuilding(tapped);
        }
        void Cancel(PointerCancelEvent e){foreach(int id in new List<int>(pointers.Keys))if(viewport.HasPointerCapture(id))viewport.ReleasePointer(id);pointers.Clear();dragged=true;}
        void Wheel(WheelEvent e){ZoomAt(e.delta.y>0?.9f:1.1f,viewport.WorldToLocal(e.mousePosition));e.StopPropagation();}
        void ZoomAt(float multiplier,Vector2 anchor)
        {float next=Mathf.Clamp(zoom*multiplier,.3f,1.5f);offset=anchor-(anchor-offset)*(next/zoom);zoom=next;Apply();}
        void Apply()
        {
            offset.x=Mathf.Clamp(offset.x,-2800*zoom+80,viewport.contentRect.width-80);
            offset.y=Mathf.Clamp(offset.y,-1750*zoom+80,viewport.contentRect.height-80);
            canvas.style.transformOrigin=new TransformOrigin(0,0,0);canvas.style.scale=new Scale(new Vector3(zoom,zoom,1));canvas.style.translate=new Translate(offset.x,offset.y,0);
        }
        public void Refresh()
        {
            var v=state();decoration.style.display=v.decoration>0?DisplayStyle.Flex:DisplayStyle.None;
            if(v.decoration>0)decoration.style.backgroundImage=Background.FromSprite(VillageArt.Decoration(v.decoration));
            for(int i=0;i<12;i++)
            {
                var b=v.buildings[i];if(b.level>shownLevels[i])revealUntil[i]=Time.unscaledTime+.6f;shownLevels[i]=b.level;buildings[i].Q(className:"village-building-art").style.backgroundImage=Background.FromSprite(VillageArt.Building(i,b.level));
                buildings[i].Q<Label>(className:"village-building-state").text=b.constructionUntil>0?L.T("СТРОИМ"):b.level==0?L.T("РУИНЫ"):L.T("УР. ")+b.level;
                if(i==3&&b.level>0&&v.harvest>0)buildings[i].Q<Label>(className:"village-building-state").text=L.F("УРОЖАЙ {0}",v.harvest);
                buildings[i].EnableInClassList("village-locked",VillageCatalog.BuildingChapter[i]>v.chapter);
            }
        }
        void Animate()
        {
            if(disposed||viewport.panel==null||viewport.worldBound.width<=0||viewport.worldBound.height<=0)return;
            var v=state();for(int i=0;i<12;i++)
            {
                if(i<12)
                {
                    var b=v.buildings[i];float size=1+Mathf.Max(0,revealUntil[i]-Time.unscaledTime)*.15f;
                    buildings[i].Q(className:"village-building-art").style.scale=new Scale(new Vector3(size,size,1));
                    if(b.constructionUntil>0)buildings[i].Q(className:"village-building-art").style.translate=new Translate(0,Mathf.Sin(Time.unscaledTime*7)*3,0);
                    else buildings[i].Q(className:"village-building-art").style.translate=new Translate(0,0,0);
                }
                if(i>=8)continue;
                portraits[i].style.display=v.residents[i].recruited?DisplayStyle.Flex:DisplayStyle.None;
                float t=Time.unscaledTime*.14f+i*.8f;
                int work=v.residents[i].workplace;
                Vector2 home=work>=0?plots[work]:new Vector2(8,9);
                Vector2 p=Iso(home.x+Mathf.Sin(t)*.5f,home.y+1+Mathf.Cos(t*.7f)*.5f);
                Place(portraits[i],p.x-15,p.y-38,30,40);
                portraits[i].style.backgroundImage=Background.FromSprite(VillageArt.Resident(i,(int)(Time.unscaledTime*3)%2));
            }
        }
        public void Dispose(){disposed=true;animation.Pause();pointers.Clear();}
    }
}
