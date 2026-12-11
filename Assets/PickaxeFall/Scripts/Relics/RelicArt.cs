using UnityEngine;
namespace PickaxeFall
{
    public static class RelicArt
    {
        static readonly Sprite[] sprites=new Sprite[3];
        public static Sprite Icon(int id)
        {
            if(sprites[id])return sprites[id];
            const int size=32;var pixels=new Color32[size*size];
            Color32 dark=new(35,47,50,255),gold=new(229,183,70,255),light=new(248,230,167,255),blue=new(83,189,207,255);
            void Rect(int x,int y,int w,int h,Color32 color)
            {for(int yy=y;yy<y+h;yy++)for(int xx=x;xx<x+w;xx++)if(xx>=0&&xx<size&&yy>=0&&yy<size)pixels[yy*size+xx]=color;}
            if(id==0)
            {
                Rect(7,3,18,26,dark);Rect(9,5,14,4,gold);Rect(9,23,14,4,gold);
                for(int y=10;y<=20;y+=4){Rect(10,y,12,2,light);Rect(y%8==2?10:20,y,2,4,blue);}
            }
            else if(id==1)
            {
                Rect(4,8,24,16,dark);Rect(6,10,20,12,gold);Rect(8,12,16,8,blue);
                for(int x=11;x<24;x+=5)Rect(x,10,2,12,light);Rect(25,14,5,4,light);
            }
            else
            {
                for(int y=3;y<29;y++)for(int x=3;x<29;x++)
                {int d=(x-16)*(x-16)+(y-16)*(y-16);if(d<156)pixels[y*size+x]=d>100?gold:blue;}
                Rect(10,18,4,5,light);Rect(20,3,4,8,dark);
            }
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};texture.SetPixels32(pixels);texture.Apply();
            return sprites[id]=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),size);
        }
    }
}
