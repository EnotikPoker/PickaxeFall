using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
namespace PickaxeFall
{
    // One world space for art, picking and camera; UI Toolkit only receives gestures.
    public sealed class VillageMapView:IDisposable
    {
        static readonly Vector2Int[] plots={new(0,0),new(-5,0),new(-3,-5),new(4,-4),new(3,3),new(0,-5),new(-7,3),new(6,1),new(6,5),new(1,7),new(-4,5),new(-6,-5)};
        readonly VisualElement viewport;
        readonly Func<VillageState> state;
        readonly Action<int> openBuilding;
        readonly Dictionary<int,Vector2> pointers=new();
        readonly SpriteRenderer[] buildings=new SpriteRenderer[12],people=new SpriteRenderer[8];
        readonly Label[] badges=new Label[12];
        readonly IVisualElementScheduledItem animation;
        Camera camera;Transform world;SpriteRenderer decoration;Vector2 center,lastPoint,startPoint,pinchCenter;float size=12,minimum=12,initial=10,pinchDistance;
        int pressed=-1,selected=-1;bool dragged,disposed;
        public VillageMapView(VisualElement parent,Func<VillageState> state,Action<int> open)
        {
            this.state=state;openBuilding=open;viewport=new VisualElement{name="village-map"};viewport.AddToClassList("village-map");parent.Add(viewport);
            for(int i=0;i<12;i++){badges[i]=new Label{pickingMode=PickingMode.Ignore};badges[i].AddToClassList("village-world-badge");viewport.Add(badges[i]);}
            viewport.RegisterCallback<PointerDownEvent>(Down,TrickleDown.TrickleDown);viewport.RegisterCallback<PointerMoveEvent>(Move,TrickleDown.TrickleDown);
            viewport.RegisterCallback<PointerUpEvent>(Up,TrickleDown.TrickleDown);viewport.RegisterCallback<PointerCancelEvent>(_=>Cancel());
            viewport.RegisterCallback<PointerCaptureOutEvent>(e=>{if(e.target==viewport)pointers.Remove(e.pointerId);});
            viewport.RegisterCallback<DetachFromPanelEvent>(_=>Cancel());viewport.RegisterCallback<WheelEvent>(Wheel);
            viewport.RegisterCallback<GeometryChangedEvent>(_=>{if(camera){UpdateViewport();ResetView();}});
            animation=viewport.schedule.Execute(Animate).Every(100);
        }
        static Vector2 Iso(float x,float y)=>new((x-y)*.95f,-(x+y)*.48f);
        SpriteRenderer Add(Sprite art,Vector2 at,float scale=1)
        {
            var obj=new GameObject("Village sprite");obj.layer=30;obj.transform.SetParent(world,false);obj.transform.localPosition=at;obj.transform.localScale=Vector3.one*scale;
            var renderer=obj.AddComponent<SpriteRenderer>();renderer.sprite=art;renderer.sortingOrder=Order(at.y);return renderer;
        }
        static int Order(float y)=>1000-Mathf.RoundToInt(y*100);
        public void Attach(Camera view,Scene scene)
        {
            if(world)return;camera=view;var root=new GameObject("Village world");SceneManager.MoveGameObjectToScene(root,scene);world=root.transform;
            var random=new System.Random(9101);
            // Surrounding land extends well past every allowed camera position.
            for(int y=-22;y<=22;y++)for(int x=-22;x<=22;x++)
            {
                bool path=false;foreach(var plot in plots)if(OnPath(x,y,plot)){path=true;break;}
                var tile=Add(VillageArt.Tile(path),Iso(x,y));tile.sortingOrder=-10000;
                if(!path&&x*x+y*y>95&&random.NextDouble()<.19)
                    Add(VillageArt.Tree,Iso(x+(float)random.NextDouble()*.6f,y+(float)random.NextDouble()*.6f),1+(float)random.NextDouble()*.3f);
            }
            for(int i=0;i<12;i++)buildings[i]=Add(VillageArt.Building(i,state().buildings[i].level),Iso(plots[i].x,plots[i].y),.88f);
            decoration=Add(VillageArt.Decoration(1),Iso(-1,1));
            for(int i=0;i<8;i++)people[i]=Add(VillageArt.Resident(i),Vector2.zero,.85f);
            UpdateViewport();ResetView();Refresh();
        }
        static bool OnPath(int x,int y,Vector2Int end)
        {
            // Each entrance joins the central square, avoiding a regular street grid.
            int elbow=end.x/2;
            return y==end.y&&Between(x,end.x,elbow)||x==elbow&&Between(y,end.y,0)||y==0&&Between(x,elbow,0);
        }
        static bool Between(int value,int a,int b)=>value>=Math.Min(a,b)&&value<=Math.Max(a,b);
        void UpdateViewport()
        {
            var all=viewport.panel?.visualTree.worldBound??default;var rect=viewport.worldBound;
            if(all.width<=0||rect.width<=0||rect.height<=0)return;
            camera.rect=new Rect(rect.x/all.width,1-rect.yMax/all.height,rect.width/all.width,rect.height/all.height);
            minimum=Mathf.Clamp(11.5f/Mathf.Max(.35f,rect.width/rect.height),8.5f,17f);initial=minimum/1.35f;
        }
        public void ResetView(){if(!camera)return;center=Iso(0,1);size=initial;Apply();}
        public void Focus(int building){if(building<0||building>=12)return;selected=building;center=Iso(plots[building].x,plots[building].y);size=Math.Min(size,initial*.7f);Apply();}
        Vector2 WorldAt(Vector2 point)
        {
            var rect=viewport.contentRect;return center+new Vector2((point.x/rect.width-.5f)*2*size*rect.width/rect.height,(.5f-point.y/rect.height)*2*size);
        }
        void Down(PointerDownEvent e)
        {
            if(!camera)return;var point=viewport.WorldToLocal(e.position);
            if(pointers.Count==0){dragged=false;startPoint=lastPoint=point;pressed=Pick(WorldAt(point));}
            pointers[e.pointerId]=point;
            if(pointers.Count==2){dragged=true;pressed=-1;Pinch(out pinchDistance,out pinchCenter);}
            viewport.CapturePointer(e.pointerId);e.StopPropagation();
        }
        void Pinch(out float distance,out Vector2 middle)
        {
            var points=new List<Vector2>(pointers.Values);distance=points.Count<2?0:Vector2.Distance(points[0],points[1]);middle=points.Count<2?Vector2.zero:(points[0]+points[1])*.5f;
        }
        void Move(PointerMoveEvent e)
        {
            if(!pointers.ContainsKey(e.pointerId))return;var point=viewport.WorldToLocal(e.position);pointers[e.pointerId]=point;
            if(pointers.Count>=2)
            {
                Pinch(out float distance,out Vector2 middle);var anchor=WorldAt(pinchCenter);
                if(pinchDistance>1)size=Mathf.Clamp(size*pinchDistance/Mathf.Max(1,distance),initial/3,minimum);
                center+=anchor-WorldAt(middle);pinchDistance=distance;pinchCenter=middle;dragged=true;Apply();
            }
            else
            {
                if(Vector2.Distance(startPoint,point)>12)dragged=true;
                if(dragged){Vector2 delta=point-lastPoint;center+=new Vector2(-delta.x,delta.y)*(2*size/Mathf.Max(1,viewport.contentRect.height));Apply();}
                lastPoint=point;
            }
            e.StopPropagation();
        }
        void Up(PointerUpEvent e)
        {
            bool tracked=pointers.Remove(e.pointerId);int tapped=tracked&&!dragged&&pointers.Count==0?pressed:-1;
            if(viewport.HasPointerCapture(e.pointerId))viewport.ReleasePointer(e.pointerId);
            if(pointers.Count==1)foreach(var p in pointers.Values)startPoint=lastPoint=p;
            if(tapped>=0){selected=tapped;openBuilding(tapped);}e.StopPropagation();
        }
        int Pick(Vector2 at)
        {
            int result=-1,order=int.MinValue;
            for(int i=0;i<12;i++)if(buildings[i]&&buildings[i].bounds.Contains(new Vector3(at.x,at.y,0))&&buildings[i].sortingOrder>=order){result=i;order=buildings[i].sortingOrder;}
            return result;
        }
        void Wheel(WheelEvent e)
        {
            if(!camera)return;var point=viewport.WorldToLocal(e.mousePosition);var anchor=WorldAt(point);
            size=Mathf.Clamp(size*Mathf.Exp(e.delta.y*.025f),initial/3,minimum);center+=anchor-WorldAt(point);Apply();e.StopPropagation();
        }
        void Apply()
        {
            float width=size*viewport.contentRect.width/Mathf.Max(1,viewport.contentRect.height);
            center.x=Mathf.Clamp(center.x,-Mathf.Max(0,30-width),Mathf.Max(0,30-width));center.y=Mathf.Clamp(center.y,-Mathf.Max(0,19-size),Mathf.Max(0,19-size));
            camera.orthographicSize=size;camera.transform.position=new Vector3(center.x,center.y,-10);
        }
        void Cancel(){foreach(int id in new List<int>(pointers.Keys))if(viewport.HasPointerCapture(id))viewport.ReleasePointer(id);pointers.Clear();dragged=true;}
        public void Refresh()
        {
            if(!world)return;var v=state();decoration.enabled=v.decoration>0;if(decoration.enabled)decoration.sprite=VillageArt.Decoration(v.decoration);
            for(int i=0;i<12;i++)
            {
                buildings[i].sprite=VillageArt.Building(i,v.buildings[i].level);buildings[i].color=VillageCatalog.BuildingChapter[i]>v.chapter?new Color(.65f,.7f,.65f):Color.white;
                var b=v.buildings[i];badges[i].text=i==selected?L.T(VillageCatalog.MapLabels[i]):b.constructionUntil>0?"…":i==3&&v.harvest>0?"+":"";
            }
        }
        void Animate()
        {
            if(disposed||!camera||!camera.enabled||!world)return;var v=state();
            for(int i=0;i<8;i++)
            {
                people[i].enabled=v.residents[i].recruited;if(!people[i].enabled)continue;
                int work=v.residents[i].workplace;var home=work>=0?plots[work]:plots[0];float t=Time.unscaledTime*.24f+i;
                var p=Iso(home.x+Mathf.Sin(t)*1.1f,home.y+1+Mathf.Cos(t*.7f)*.7f);people[i].transform.localPosition=p;people[i].sortingOrder=Order(p.y)+1;people[i].sprite=VillageArt.Resident(i,(int)(Time.unscaledTime*3)%2);
            }
            for(int i=0;i<12;i++)
            {
                Vector3 p=camera.WorldToViewportPoint(buildings[i].transform.position);badges[i].style.left=p.x*viewport.contentRect.width-70;badges[i].style.top=(1-p.y)*viewport.contentRect.height;badges[i].style.display=string.IsNullOrEmpty(badges[i].text)?DisplayStyle.None:DisplayStyle.Flex;
            }
        }
        public void Dispose(){disposed=true;animation.Pause();Cancel();if(world)UnityEngine.Object.Destroy(world.gameObject);}
    }
}
