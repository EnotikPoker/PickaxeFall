using System;
using System.Collections.Generic;
using UnityEngine;

namespace PickaxeFall
{
    // Original temporary pixel art, with stable resource names for artist swaps.
    // All sprites share a fixed canvas; no gameplay geometry is derived from art.
    public static class VillageArt
    {
        static readonly Dictionary<string,Sprite> cache=new();
        public static Sprite Building(int id,int level)=>Load("buildings/"+(VillageBuilding)id+"_"+level,()=>DrawBuilding(id,level));
        public static Sprite Product(int id)=>Load("goods/"+(VillageGood)id,()=>DrawGood(id));
        public static Sprite Resident(int id,int frame=0)=>Load("residents/resident_"+id+"_"+frame,()=>DrawResident(id,frame));
        public static Sprite Tile(bool path=false)=>Load(path?"terrain/path":"terrain/grass",()=>DrawTile(path));
        public static Sprite Tree=>Load("terrain/tree",DrawTree);
        public static Sprite Objective=>Load("expeditions/target",DrawObjective);
        public static Sprite Decoration(int level)=>Load("decorations/square_"+level,()=>DrawDecoration(level));
        static Sprite Load(string key,Func<Sprite> fallback)
        {
            if(cache.TryGetValue(key,out var sprite))return sprite;
            return cache[key]=Resources.Load<Sprite>("Village/"+key)??fallback();
        }
        static Sprite Sprite(int width,int height,Color32[] data)
        {
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            texture.SetPixels32(data);texture.Apply();return UnityEngine.Sprite.Create(texture,new Rect(0,0,width,height),new Vector2(.5f,0),32);
        }
        sealed class Canvas
        {
            public readonly int w,h;public readonly Color32[] p;
            public Canvas(int w,int h){this.w=w;this.h=h;p=new Color32[w*h];}
            public void Box(int x,int y,int width,int height,Color32 color)
            {for(int yy=Math.Max(0,y);yy<Math.Min(h,y+height);yy++)for(int xx=Math.Max(0,x);xx<Math.Min(w,x+width);xx++)p[yy*w+xx]=color;}
            public void Polygon(Color32 color,params Vector2[] points)
            {
                for(int y=0;y<h;y++)
                {
                    var intersections=new List<float>();
                    for(int i=0,j=points.Length-1;i<points.Length;j=i++)
                    {
                        var a=points[j];var b=points[i];
                        if((a.y<=y+.5f&&b.y>y+.5f)||(b.y<=y+.5f&&a.y>y+.5f))intersections.Add(a.x+(y+.5f-a.y)*(b.x-a.x)/(b.y-a.y));
                    }
                    intersections.Sort();for(int i=0;i+1<intersections.Count;i+=2)Box(Mathf.CeilToInt(intersections[i]),y,Mathf.CeilToInt(intersections[i+1])-Mathf.CeilToInt(intersections[i]),1,color);
                }
            }
            public Sprite Finish()=>Sprite(w,h,p);
        }
        static Vector2 P(int x,int y)=>new(x,y);
        static Sprite DrawBuilding(int id,int level)
        {
            var c=new Canvas(128,144);Color32 edge=new(46,49,40,255),stone=new(165,154,120,255),dark=new(103,94,71,255),wood=new(173,119,67,255);
            Color32 roof=id switch{3=>new(117,138,65,255),8=>new(93,105,119,255),9=>new(69,126,130,255),10=>new(163,91,71,255),11=>new(79,99,143,255),_=>new(144,86,60,255)};
            c.Polygon(new Color32(35,48,38,90),P(10,12),P(58,0),P(120,24),P(67,45));
            c.Polygon(edge,P(12,27),P(62,7),P(116,29),P(65,49));
            c.Polygon(stone,P(16,30),P(63,11),P(111,30),P(64,48));
            if(id==0)
            {
                c.Polygon(dark,P(30,35),P(64,20),P(96,35),P(64,50));c.Box(60,36,8,46,wood);c.Box(51,76,27,17,new Color32(80,136,96,255));
                c.Box(48,80,31,3,new Color32(214,192,115,255));if(level>=2){c.Box(26,44,6,23,wood);c.Box(92,44,6,23,wood);}return c.Finish();
            }
            if(id==3)
            {
                for(int n=0;n<5;n++)for(int m=0;m<4;m++)
                {int x=24+n*12-m*2,y=28+m*5+n*2;c.Box(x,y,10,3,new Color32(104,68,43,255));if(level>0)c.Box(x+2,y+2,4,5,new Color32(133,(byte)(155+m*10),62,255));}
                if(level==3){c.Polygon(new Color32(112,186,183,200),P(18,40),P(62,62),P(110,44),P(110,71),P(65,97),P(18,72));c.Box(61,39,3,55,edge);}return c.Finish();
            }
            if(level==0)
            {
                c.Polygon(dark,P(20,35),P(63,18),P(63,46),P(20,65));c.Polygon(wood,P(64,18),P(106,36),P(106,59),P(64,47));
                c.Box(34,27,12,16,dark);c.Box(79,45,18,8,stone);c.Polygon(roof,P(22,67),P(48,88),P(63,71),P(51,61));
                c.Box(54,27,6,25,edge);return c.Finish();
            }
            int top=level==3?96:82;
            // Walls and roof share the same four eaves; the front corner is lower,
            // not higher, than the side corners in this isometric projection.
            c.Polygon(edge,P(19,36),P(64,17),P(109,36),P(109,top),P(64,top+18),P(19,top));
            c.Polygon(stone,P(22,37),P(63,20),P(63,top-18),P(22,top-1));
            c.Polygon(dark,P(65,20),P(106,37),P(106,top-1),P(65,top-18));
            for(int y=44;y<top-12;y+=12){c.Box(24,y,32,1,new Color32(136,123,94,255));c.Box(74,y,29,1,new Color32(83,81,63,255));}
            c.Polygon(edge,P(12,top),P(64,top+39),P(116,top),P(64,top-24));
            c.Polygon(roof,P(16,top),P(63,top+34),P(63,top-19));
            c.Polygon(new Color32((byte)(roof.r*.72f),(byte)(roof.g*.72f),(byte)(roof.b*.72f),255),P(65,top+34),P(112,top),P(65,top-19));
            c.Box(35,32,14,24,edge);c.Box(38,33,9,20,wood);c.Box(44,40,2,2,new Color32(233,194,103,255));
            c.Box(81,43,14,17,edge);c.Box(84,46,8,11,new Color32(232,197,116,255));c.Box(87,46,2,11,wood);
            if(id==8||id==5){c.Box(86,top+4,11,22,edge);c.Box(89,top+6,7,21,dark);}
            if(id==10){c.Box(15,48,45,5,wood);c.Box(21,27,4,22,wood);c.Box(49,27,4,22,wood);c.Box(24,52,26,12,new Color32(183,70,64,255));}
            if(id==4){c.Box(82,20,19,12,wood);c.Box(82,24,19,2,edge);}
            if(id==6){c.Box(15,22,16,5,wood);c.Box(16,27,16,5,wood);}
            if(id==7){c.Box(85,22,18,8,stone);c.Box(91,30,17,8,stone);}
            if(id==9){c.Box(15,30,17,5,wood);c.Box(20,25,4,10,dark);}
            if(id==11){c.Box(63,top+32,3,14,wood);c.Box(66,top+37,13,6,new Color32(91,146,155,255));}
            if(level>=2){c.Box(23,39,8,3,new Color32(111,147,68,255));c.Box(29,42,3,4,new Color32(218,154,97,255));}
            return c.Finish();
        }
        static Sprite DrawGood(int id)
        {
            var c=new Canvas(32,32);Color32 edge=new(46,44,38,255);
            Color32[] colors={new(170,186,75,255),new(167,108,65,255),new(161,160,136,255),new(186,195,199,255),new(210,135,81,255),new(124,196,202,255),new(160,169,174,255),new(167,128,203,255),new(206,190,132,255),new(139,163,181,255),new(204,160,91,255)};
            c.Polygon(edge,P(4,9),P(17,3),P(29,10),P(28,22),P(15,28),P(4,22));
            c.Polygon(colors[id],P(6,11),P(16,6),P(26,12),P(26,21),P(16,25),P(6,20));c.Box(10,18,11,3,new Color32(243,229,182,255));
            if(id==0){c.Box(13,20,3,8,new Color32(92,140,57,255));c.Box(17,17,5,6,new Color32(203,97,53,255));}
            if(id==6){c.Box(14,7,4,18,new Color32(103,66,40,255));c.Box(8,21,17,5,colors[id]);}
            return c.Finish();
        }
        static Sprite DrawResident(int id,int frame)
        {
            var c=new Canvas(24,32);Color32 skin=new(222,176,130,255),edge=new(48,44,38,255);
            Color32[] shirt={new(157,117,69,255),new(118,151,79,255),new(75,118,84,255),new(159,108,84,255),new(103,112,128,255),new(211,193,145,255),new(83,139,147,255),new(109,105,161,255)};
            c.Box(7,4,4,9,edge);c.Box(14,4+(frame%2),4,9,edge);c.Box(5,11,15,10,shirt[id]);c.Box(3,12,3,8,skin);c.Box(20,12,3,8,skin);
            c.Box(7,21,11,10,edge);c.Box(8,21,9,7,skin);c.Box(8,27,9,3,new Color32(91,64,44,255));c.Box(10,24,2,2,edge);c.Box(15,24,2,2,edge);
            return c.Finish();
        }
        static Sprite DrawTile(bool path)
        {
            var c=new Canvas(64,32);c.Polygon(path?new Color32(173,153,102,255):new Color32(91,133,76,255),P(0,16),P(32,0),P(64,16),P(32,32));
            var random=new System.Random(path?19:31);for(int i=0;i<35;i++){int x=random.Next(5,59),y=random.Next(3,29);if(Math.Abs(x-32)/2+Math.Abs(y-16)<14)c.Box(x,y,2,1,path?new Color32(189,172,119,255):new Color32(112,151,86,255));}return c.Finish();
        }
        static Sprite DrawObjective()
        {
            var c=new Canvas(32,32);Color32 gold=new(246,213,122,230);
            foreach(int x in new[]{0,26})foreach(int y in new[]{0,26})
            {c.Box(x,y==0?0:30,6,2,gold);c.Box(x==0?0:30,y,2,6,gold);}
            return c.Finish();
        }
        static Sprite DrawDecoration(int level)
        {
            var c=new Canvas(64,64);Color32 wood=new(114,77,47,255),gold=new(234,197,97,255);
            c.Box(10,8,4,43,wood);c.Box(51,8,4,43,wood);c.Box(14,48,38,3,wood);
            for(int i=0;i<5;i++)c.Polygon(i%2==0?gold:new Color32(167,82,73,255),P(16+i*7,48),P(21+i*7,48),P(18+i*7,39-level*2));
            if(level>=2){c.Box(6,5,12,8,new Color32(122,145,67,255));c.Box(48,5,12,8,new Color32(122,145,67,255));c.Box(9,12,6,5,gold);}
            if(level>=3){c.Box(25,6,16,5,wood);c.Box(28,11,10,14,gold);c.Box(31,25,4,5,gold);}
            return c.Finish();
        }
        static Sprite DrawTree()
        {
            var c=new Canvas(48,72);c.Box(21,4,6,27,new Color32(99,69,43,255));
            c.Polygon(new Color32(43,83,55,255),P(2,25),P(23,70),P(46,27),P(38,20),P(10,20));
            c.Polygon(new Color32(66,112,63,255),P(7,30),P(22,63),P(24,26));return c.Finish();
        }
    }
}
