using UnityEngine;
using System;
namespace PickaxeFall
{
    [Serializable]
    public sealed class RelicEffects
    {
        public int[] ranks=new int[15],shield=new int[5];
        public int ore,stone,heavy,plunges;
        public float fireUntil,iceUsed,hasteUntil;
        public long seen;
        public bool revived;
        public RelicEffects() {}
        public RelicEffects(RelicState items)
        {
            foreach(int id in items.slots)if(id>=0)ranks[id]=items.ranks[id];
        }
        public float Boost(int id)=>ranks[id]==0?0:.75f+ranks[id]*.25f;
        public bool Has(int id)=>ranks[id]>0;
        public float WearScale=>1-(Has(2)?.08f:0)-(Has(12)?.2f:0)-(Has(13)?.15f:0);
        public float Bounce=>1+.2f*Boost(0)-(Has(8)?.1f:0);
        public float Regen(float now)=>(now<hasteUntil?2:1)*(1-(Has(5)?.1f:0)-(Has(11)?.1f:0));
        public float Price(AbilityKind kind)=>Has(kind==AbilityKind.Dash?1:6)?1.1f:1;
        public int Damage(FallingPickaxe tool,MineBlock block,GameController game,int raw)
        {
            float ratio=(float)tool.Durability/tool.MaxDurability;
            float scale=1+(Has(0)?-.05f:0)+.25f*Boost(12);
            if(Has(3)&&Progression.IsOre(block.Kind))scale-=.1f;
            if(Has(7))scale+=ratio>.7f?.25f*Boost(7):ratio<.3f?-.1f:0;
            if(game.Clock.Now<fireUntil)scale+=.4f*Boost(10);
            if(tool.TotalStrikes<5)scale+=.04f*game.RunUpgrades.Level(UpgradeKind.FirstStrike);
            if(block.Kind==BlockKind.Obsidian)scale+=.05f*game.RunUpgrades.Level(UpgradeKind.Drill);
            return Mathf.Max(1,Mathf.RoundToInt(raw*scale));
        }
        public int OreBonus(GameController game,MineBlock block,FallingPickaxe source,DamageOrigin origin)
        {
            if(origin==DamageOrigin.Shrapnel)return 0;
            int extra=game.RollEffect(origin==DamageOrigin.Explosion?UpgradeKind.Sapper:
                DeepProgression.Rare(block.Kind)?UpgradeKind.Geologist:UpgradeKind.Prospector)?1:0;
            long mask=1L<<(int)block.Kind;
            if((seen&mask)==0){seen|=mask;extra+=ranks[9];}
            if(Has(2)&&++ore%(6-ranks[2])==0)
            {
                foreach(var d in new[]{Vector2Int.down,Vector2Int.left,Vector2Int.right,Vector2Int.up})
                {
                    var n=game.World.CellAt(block.Column+d.x,block.Row+d.y);
                    if(n&&Progression.IsOre(n.Kind)){n.DestroyBlock(source,DamageOrigin.Shrapnel);break;}
                }
            }
            return extra;
        }
        public void Splash(GameController game,FallingPickaxe tool,int x,int row,float radius,int damage)
        {
            int n=Mathf.CeilToInt(radius);
            for(int i=-n;i<=n;i++)for(int j=-n;j<=n;j++)
            {
                if((i==0&&j==0)||i*i+j*j>radius*radius)continue;
                var b=game.World.CellAt(x+i,row+j);
                if(b&&ResourceInventory.IsMaterial(b.Kind))b.HitHalfUnits(damage,tool,DamageOrigin.Shrapnel);
            }
        }
    }
}
