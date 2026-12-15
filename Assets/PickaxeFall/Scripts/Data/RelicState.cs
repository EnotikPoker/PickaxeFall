using System;
using UnityEngine;
namespace PickaxeFall
{
    [Serializable]
    public sealed class RelicState
    {
        public int[] ranks=new int[15], slots={-1,-1,-1};
        public int shards,misses,bonusTenths;
        public bool welcome;
        public static int Capacity(int level)=>level>=8?3:level>=5?2:level>=2?1:0;
        public RelicState Copy()
        {
            var c=(RelicState)MemberwiseClone();
            c.ranks=(int[])ranks.Clone();c.slots=(int[])slots.Clone();
            return c;
        }
        public void Validate(int level)
        {
            if(ranks?.Length!=15 || slots?.Length!=3 || shards<0 || misses<0 || misses>9 ||
               Array.Exists(ranks,x=>x<0||x>3))throw new InvalidOperationException("Invalid relic collection");
            for(int i=0;i<3;i++)
            {
                int id=slots[i];
                if(id==-1)continue;
                if(id<0||id>=15||i>=Capacity(level)||ranks[id]==0||Array.IndexOf(slots,id)!=i)
                    throw new InvalidOperationException("Invalid relic slot");
            }
        }
        public void Welcome(int level)
        {
            if(level<2||welcome)return;
            welcome=true;
            ranks[0]=Math.Max(1,ranks[0]);
        }
        public int Roll(MapId map,int seed,int x,int row,double chance,int collector,out int extra)
        {
            extra=0;
            var random=new System.Random(unchecked(seed^x*73856093^row*19349663^0x3921af));
            if(random.NextDouble()>=chance && ++misses<10)return -1;
            misses=0;
            int id=(int)map*5+random.Next(5);
            if(ranks[id]==0)ranks[id]=1;
            else
            {
                bonusTenths+=collector;
                extra=4+bonusTenths/10;bonusTenths%=10;shards+=extra;
            }
            return id;
        }
    }

    public sealed partial class EconomyService
    {
        public bool ChangeRelic(int id,bool upgrade)
        {
            if(id<0||id>=15)return false;
            var p=Profile.Copy();var r=p.relics;
            int rank=r.ranks[id];
            if(rank==0 || p.profileLevel<2)return false;
            if(upgrade)
            {
                int shards=rank==1?12:32, coins=rank==1?1500:6000;
                if(rank==3||p.profileLevel<(rank==1?3:10)||r.shards<shards||p.coins<coins)return false;
                p.coins-=coins;r.shards-=shards;r.ranks[id]++;
            }
            else
            {
                int slot=Array.IndexOf(r.slots,id);
                if(slot>=0)r.slots[slot]=-1;
                else
                {
                    slot=Array.IndexOf(r.slots,-1);
                    if(slot<0||slot>=RelicState.Capacity(p.profileLevel))return false;
                    r.slots[slot]=id;
                }
            }
            return Commit(p);
        }
    }
}
