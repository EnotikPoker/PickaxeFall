using UnityEngine;

namespace PickaxeFall
{
    public static partial class PixelArt
    {
        static readonly Sprite[,] damaged = new Sprite[5, 3];
        public static Sprite Worn(int tier, int stage)
        {
            if (stage == 0) return Pickaxe(tier);
            if (damaged[tier, stage-1]) return damaged[tier, stage-1];
            var source = Pickaxe(tier).texture;
            var pixels = source.GetPixels();
            int size = source.width;
            // Work on a copy. Collision and the selection silhouette stay unchanged.
            for (int y=0;y<size;y++)
            for (int x=0;x<size;x++)
            {
                int i=y*size+x;
                if (pixels[i].a<.5f) continue;
                int u=x*32/size, v=y*32/size;
                int jag=(u+v)/3%2;
                bool fissure = u==16+jag && v>19;
                if(stage>=2) fissure |= v==14+jag && u>20 || v==10+jag && u<14;
                if(stage>=3) fissure |= u==23-jag && v>16 || u==9+jag && v>20 || v==5+jag && u<9;
                if(fissure) pixels[i]=new Color32(44,23,29,255);
                if(stage>=2 && (u+v>40 && Mathf.Abs(u-16)<stage-1 ||
                    stage==3 && (u>28 && v<=14 || u<10 && v>27))) pixels[i]=Color.clear;
            }
            return damaged[tier,stage-1]=Make(size,size,pixels);
        }
    }
}
