using UnityEngine;
namespace PickaxeFall
{
    public static partial class PixelArt
    {
        static readonly Sprite[] RelicSprites=new Sprite[15];
        // Sixteen-pixel masks, painted in two shades and outlined at export scale.
        static readonly string[] Runes={
            "7E 42 3C 42 3C 42 3C 7E","0C 0E FF FF 0E 0C 00 00","66 66 66 66 66 7E 3C 18",
            "66 FF FF FF 7E 3C 18 00","18 5A 3C FF FF 3C 5A 18","FF 42 24 18 18 24 7E FF",
            "7E 3C 7E 3C 7E 3C 18 18","18 5A 3C E7 E7 3C 5A 18","07 0F 1A 3E 74 68 40 80",
            "3C 7E DB 99 99 DB 7E 3C","08 1C 56 7E EF E7 66 3C","18 5A 24 FF FF 24 5A 18",
            "81 C3 7E 18 18 3C 18 3C","3C 42 81 99 A5 42 24 18","18 3C 76 DB 5A 3C 18 10"};
        public static Sprite Relic(int id)
        {
            if(RelicSprites[id])return RelicSprites[id];
            var custom=Resources.Load<Sprite>("Relics/Relic_"+id.ToString("00"));
            if(custom)return RelicSprites[id]=custom;
            var pixels=new Color[16*16];
            Color c=Color.HSVToRGB(Mathf.Repeat(.49f+id*.135f,1),.7f,1);
            var lines=Runes[id].Split(' ');
            for(int y=0;y<8;y++)for(int x=0;x<8;x++)
            {
                if((System.Convert.ToByte(lines[y],16)&(128>>x))==0)continue;
                int index=(11-y)*16+x+4;
                for(int d=-1;d<=1;d++)for(int q=-1;q<=1;q++)
                    if(pixels[index+d+q*16].a==0)pixels[index+d+q*16]=new Color32(27,22,44,255);
                pixels[index]=Color.Lerp(c,Color.white,(float)(14-x-y)/24);
                if(y>4)pixels[index]=Color.Lerp(c,Color.black,.26f);
            }
            return RelicSprites[id]=Make(16,16,pixels);
        }
    }
}
