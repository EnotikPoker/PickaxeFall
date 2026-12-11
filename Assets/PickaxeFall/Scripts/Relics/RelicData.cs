using System;
using System.Linq;
using UnityEngine;

namespace PickaxeFall
{
    // Slots 3–11 are reserved for the full release. Prototype IDs never change.
    [Serializable]
    public sealed class RelicState
    {
        public int[] levels = new int[12], copies = new int[12];
        public int[] equipped = { -1, -1, -1 };
        public bool introClaimed;
        public long eligibleChests, trials, found;
        public RelicState Copy() => new() {
            levels=(int[])levels.Clone(), copies=(int[])copies.Clone(), equipped=(int[])equipped.Clone(),
            introClaimed=introClaimed, eligibleChests=eligibleChests, trials=trials, found=found
        };
        public void Validate()
        {
            if(levels?.Length!=12 || copies?.Length!=12 || equipped?.Length!=3 ||
               eligibleChests<0 || trials<0 || found<0) throw new InvalidOperationException("Invalid relic inventory.");
            for(int i=0;i<12;i++)
                if(levels[i]<0 || levels[i]>3 || copies[i]<0 || levels[i]==0&&copies[i]!=0)
                    throw new InvalidOperationException("Invalid relic progression.");
            foreach(int id in equipped)
                if(id < -1 || id>=RelicCatalog.Count || id>=0&&levels[id]==0)
                    throw new InvalidOperationException("Unowned relic equipped.");
            if(equipped.Where(i=>i>=0).Distinct().Count()!=equipped.Count(i=>i>=0))
                throw new InvalidOperationException("Duplicate equipped relic.");
        }
        public void Grant(int id,int count)
        {
            if(id<0 || id>=RelicCatalog.Count || count<=0) throw new ArgumentOutOfRangeException();
            found=checked(found+count);
            if(levels[id]==0){levels[id]=1;count--;}
            copies[id]=checked(copies[id]+count);
        }
    }

    [Serializable]
    public sealed class RunRelics
    {
        public int[] levels = new int[3];
        public float bounce=1,damage=1,dashSpeed=1,dashCost=1,finderRange,regeneration=1;
        public RunRelics Copy(){var copy=(RunRelics)MemberwiseClone();copy.levels=(int[])levels.Clone();return copy;}
        public static RunRelics Freeze(RelicState inventory)
        {
            var result=new RunRelics();
            foreach(int id in inventory.equipped)if(id>=0)result.levels[id]=inventory.levels[id];
            var tuning=RelicCatalog.Tuning;
            if(result.levels[0]>0){result.bounce=1+tuning.bounce[result.levels[0]-1];result.damage=1-tuning.bouncePenalty;}
            if(result.levels[1]>0){result.dashSpeed=1+tuning.dash[result.levels[1]-1];result.dashCost=1+tuning.dashCostPenalty;}
            if(result.levels[2]>0){result.finderRange=tuning.finder[result.levels[2]-1];result.regeneration=1-tuning.finderPenalty;}
            return result;
        }
        public void Validate()
        {
            if(!RelicTuning.Finite(bounce)||bounce<1||bounce>1.5f||!RelicTuning.Finite(damage)||damage<.5f||damage>1||!RelicTuning.Finite(dashSpeed)||dashSpeed<1||dashSpeed>1.5f||!RelicTuning.Finite(dashCost)||dashCost<1||dashCost>1.5f||!RelicTuning.Finite(regeneration)||regeneration<.5f||regeneration>1||!RelicTuning.Finite(finderRange)||finderRange<0||finderRange>50||levels?.Length!=3 || levels.Any(n=>n<0||n>3))throw new InvalidOperationException("Invalid run relics.");
        }
        public float Bounce=>bounce;
        public float Damage=>damage;
        public float DashSpeed=>dashSpeed;
        public float DashCost=>dashCost;
        public float FinderRange=>finderRange;
        public float Regeneration=>regeneration;
    }

    public static class RelicCatalog
    {
        public const int Count=3;
        public static readonly RelicTuning Tuning=RelicTuning.Load();
        public static readonly string[] Names={"Пружинный сердечник","Направляющая","Линза искателя"};
        public static string Description(int id,int level)
        {
            level=Math.Clamp(level,1,3);
            return id switch {
                0=>L.F("Отскок +{0}% · урон −{1}%",Mathf.RoundToInt(Tuning.bounce[level-1]*100),Mathf.RoundToInt(Tuning.bouncePenalty*100)),
                1=>L.F("Скорость рывка +{0}% · его цена энергией +{1}%",Mathf.RoundToInt(Tuning.dash[level-1]*100),Mathf.RoundToInt(Tuning.dashCostPenalty*100)),
                _=>L.F("Указывает сундуки до {0} м · восстановление энергии −{1}%",Tuning.finder[level-1],Mathf.RoundToInt(Tuning.finderPenalty*100))
            };
        }
        public static int CopiesRequired(int level)=>level>=1&&level<3?Tuning.copies[level-1]:0;
        public static long CoinsRequired(int level)=>level>=1&&level<3?Tuning.coins[level-1]:0;
        public static BlockKind Material(int level)=>level==1?BlockKind.Iron:BlockKind.Gold;
        public static int MaterialCount(int level)=>Tuning.materials[level-1];
        public static int Roll(int seed,int x,int row,bool trial)
        {
            var rng=new System.Random(unchecked(seed^x*73856093^row*19349663^0x107ad31));
            if(!trial&&rng.NextDouble()>=Tuning.chestChance)return -1;
            return rng.Next(Count);
        }
    }

    public sealed partial class EconomyService
    {
        public bool TryEquipRelic(int slot,int id)
        {
            if(slot<0||slot>=3||id < -1||id>=RelicCatalog.Count)return false;
            var next=Profile.Copy();var r=next.relics;
            if(id>=0&&r.levels[id]==0){LastError=L.T("Сначала найди эту реликвию.");return false;}
            // Moving an equipped item never duplicates it.
            if(id>=0)for(int i=0;i<3;i++)if(r.equipped[i]==id)r.equipped[i]=-1;
            r.equipped[slot]=id;return Commit(next);
        }
        public bool TryUpgradeRelic(int id)
        {
            if(id<0||id>=RelicCatalog.Count)return false;
            var next=Profile.Copy();var r=next.relics;int level=r.levels[id];
            if(level<1||level>=3){LastError=L.T("Эту реликвию пока нельзя улучшить.");return false;}
            int copies=RelicCatalog.CopiesRequired(level),amount=RelicCatalog.MaterialCount(level);
            long coins=RelicCatalog.CoinsRequired(level);var material=RelicCatalog.Material(level);
            if(r.copies[id]<copies||next.coins<coins||next.resources[(int)material]<amount)
            {LastError=L.T("Не хватает экземпляров, монет или материалов.");return false;}
            r.copies[id]-=copies;r.levels[id]++;next.coins-=coins;next.resources[(int)material]-=amount;
            return Commit(next);
        }
        internal bool TrySettleRelics(int[] pending,long chests,long trials)
        {
            var next=Profile.Copy();ApplyRelicRewards(next,pending,chests,trials);next.run=null;return Commit(next);
        }
        internal static void ApplyRelicRewards(PlayerProfile next,int[] pending,long chests,long trials)
        {
            for(int i=0;i<RelicCatalog.Count;i++)if(pending[i]>0)next.relics.Grant(i,pending[i]);
            next.relics.eligibleChests=checked(next.relics.eligibleChests+chests);
            next.relics.trials=checked(next.relics.trials+trials);
        }
    }
}
