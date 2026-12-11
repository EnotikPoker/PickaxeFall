using UnityEngine;
namespace PickaxeFall
{
    public partial class GameController
    {
        public bool PrototypeWorld {get;private set;}=true;
#if PICKAXEFALL_DEVTOOLS
        [System.NonSerialized] public bool DeveloperSideCache;
#endif
    }
    public partial class MiningWorld
    {
        bool sideCache;int cacheX,cacheRow,cacheShape;
        void ResetSideCache(int seed)
        {
            var rng=new System.Random(unchecked(seed^0x21ca731));
            sideCache=game.PrototypeWorld&&rng.NextDouble()<.15;
#if PICKAXEFALL_DEVTOOLS
            sideCache|=game.DeveloperSideCache;
#endif
            cacheX=(rng.Next(2)==0?-1:1)*6;cacheRow=rng.Next(24,36);cacheShape=rng.Next(3);
            if(!sideCache)return;
            // Do not overwrite any authored structure or lake.
            if(generator.TryStructure(cacheRow/64,out _)||generator.TryFeature(cacheRow/64,out _,out _,out _)){sideCache=false;return;}
            for(int row=cacheRow-3;row<=cacheRow+3;row++)for(int x=cacheX-3;x<=cacheX+3;x++)
            {var c=generator.Sample(x,row);if(c.exists&&(c.kind==BlockKind.Lava||c.kind==BlockKind.Water)){sideCache=false;return;}}
        }
        bool TrySideCache(int x,int row,out MineGenerator.Cell cell)
        {
            cell=default;if(!sideCache||game.IsExpedition)return false;
            int dx=x-cacheX,dy=row-cacheRow;
            if(Mathf.Abs(dx)>2||dy< -2||dy>2)return false;
            var terrain=balance.TerrainAt(row);
            if(dx==0&&dy==0)cell=new MineGenerator.Cell(BlockKind.Chest,0,false,false);
            else if(dy==2||Mathf.Abs(dx)==2&&Mathf.Sign(dx)==Mathf.Sign(cacheX))cell=new MineGenerator.Cell(terrain,0,false,false);
            else if(cacheShape==1&&dy==1&&Mathf.Abs(dx)==1)cell=new MineGenerator.Cell(BlockKind.Tnt,0,false,false);
            else if(cacheShape==2&&dy==-2&&Mathf.Abs(dx)==1)cell=new MineGenerator.Cell(terrain,0,false,false);
            return true;
        }
    }
}
