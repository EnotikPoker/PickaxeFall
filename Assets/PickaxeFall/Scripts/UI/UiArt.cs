using System.Collections.Generic;
using UnityEngine;
namespace PickaxeFall
{
    public static class UiArt
    {
        static readonly Dictionary<string,Sprite> cache=new();
        public static Sprite Icon(string key)
        {
            if(cache.TryGetValue(key,out var sprite))return sprite;
            if(key=="mine")return PixelArt.Pickaxe(3);
            var pixels=new Color32[32*32];Color32 edge=new(37,44,44,255),light=new(238,231,201,255),accent=new(224,175,59,255);
            void Box(int x,int y,int w,int h,Color32 c){for(int yy=y;yy<y+h;yy++)for(int xx=x;xx<x+w;xx++)if(xx>=0&&xx<32&&yy>=0&&yy<32)pixels[yy*32+xx]=c;}
            if(key=="coin"){for(int y=3;y<29;y++)for(int x=3;x<29;x++)if((x-16)*(x-16)+(y-16)*(y-16)<165)pixels[y*32+x]=accent;Box(13,9,6,14,edge);Box(8,19,4,5,light);}
            else if(key=="inventory"){Box(6,5,21,21,edge);Box(9,8,15,16,new Color32(155,102,61,255));Box(11,24,11,5,light);Box(11,10,11,6,light);}
            else if(key=="shop"){Box(4,5,24,7,edge);Box(7,12,4,16,light);Box(21,12,4,16,light);Box(8,24,16,5,accent);Box(13,8,6,10,accent);}
            else if(key=="village"){Box(7,5,19,17,light);Box(14,5,6,10,edge);for(int y=0;y<10;y++)Box(3+y,20+y,27-2*y,1,new Color32(175,99,68,255));}
            else if(key=="settings")
            {
                Box(7,7,18,18,light);Box(12,3,8,26,light);Box(3,12,26,8,light);Box(11,11,10,10,edge);Box(14,14,4,4,light);
            }
            else if(key=="map"){Box(4,5,24,23,light);Box(11,5,2,23,edge);Box(20,5,2,23,edge);Box(16,13,9,3,accent);Box(19,10,3,9,accent);}
            else {Box(11,17,11,11,light);Box(6,4,22,10,light);Box(10,4,14,3,accent);}
            var texture=new Texture2D(32,32,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};texture.SetPixels32(pixels);texture.Apply();
            return cache[key]=Sprite.Create(texture,new Rect(0,0,32,32),new Vector2(.5f,.5f),32);
        }
    }
}
