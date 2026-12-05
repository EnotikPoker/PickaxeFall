using System;
using System.Linq;

namespace PickaxeFall
{
    public readonly struct VillageAdvanceReport
    {
        public readonly long produced, meals;
        public readonly double seconds;
        public VillageAdvanceReport(long produced,long meals,double seconds) { this.produced=produced;this.meals=meals;this.seconds=seconds; }
    }
    // Event-driven, deterministic work simulation. Rendering and wall-clock reads
    // are outside this class. All callers advance before changing assignments.
    public static class VillageSimulation
    {
        const double Epsilon = .000001;
        public static VillageAdvanceReport Advance(PlayerProfile profile,long now,VillageCost reserved=null)
        {
            var v=profile.village;
            if(!v.started || now<=v.processedAt)return default;
            double remaining=(now-v.processedAt)/1000.0, elapsed=remaining;
            long before=v.produced, meals=v.mealsUsed;
            double at=v.processedAt;
            var speeds=new double[12];
            while(remaining>Epsilon)
            {
                Array.Clear(speeds,0,speeds.Length);
                double next=remaining;
                for(int i=0;i<12;i++)
                {
                    var b=v.buildings[i];
                    if(b.constructionUntil>0)
                    {
                        if(b.constructionUntil<=at+Epsilon){b.constructionUntil=0;b.level++;}
                        else next=Math.Min(next,(b.constructionUntil-at)/1000.0);
                    }
                }
                for(int i=0;i<12;i++)
                {
                    var b=v.buildings[i];
                    if(b.level==0 || b.constructionUntil>0 || b.recipe<0)continue;
                    int recipe=b.batchActive?b.batchRecipe:b.recipe;
                    var def=VillageCatalog.Recipes[recipe];
                    if(def.building!=(VillageBuilding)i)continue;
                    long stock=def.output==VillageGood.Food?v.harvest:v.goods[(int)def.output];
                    long cap=def.output==VillageGood.Food?VillageCatalog.HarvestCapacity(v):VillageCatalog.StorageCapacity(v);
                    long reservedOutput=v.buildings.Where(other=>other.batchActive&&VillageCatalog.Recipes[other.batchRecipe].output==def.output).Sum(other=>(long)VillageCatalog.Recipes[other.batchRecipe].count);
                    if(!b.batchActive && (stock+reservedOutput>=b.target || cap-stock-reservedOutput<def.count || !VillageCatalog.RecipeAvailable(profile,recipe)))continue;
                    if(!b.batchActive && !CanPay(profile,def.cost,ProductionReservation(profile,reserved,recipe)))continue;
                    bool hasWorker=v.residents.Any(r=>r.recruited && r.workplace==i && (r.mealRemaining>Epsilon || v.pantry>0 || i==(int)VillageBuilding.Farm && r.farmGrace>Epsilon));
                    if(!hasWorker)continue;
                    if(!b.batchActive)
                    {
                        Pay(profile,def.cost);b.batchActive=true;b.batchRecipe=recipe;b.workRemaining=def.seconds;
                    }
                    foreach(var r in v.residents.Select((state,id)=>(state,id)))
                    {
                        var worker=r.state;if(!worker.recruited || worker.workplace!=i)continue;
                        if(worker.mealRemaining<=Epsilon && v.pantry>0)
                        {v.pantry--;v.mealsUsed++;worker.mealRemaining=600;worker.farmGrace=900;}
                        bool fed=worker.mealRemaining>Epsilon;
                        if(!fed && (i!=(int)VillageBuilding.Farm || worker.farmGrace<=Epsilon))continue;
                        next=Math.Min(next,fed?worker.mealRemaining:worker.farmGrace);
                        speeds[i]+=(VillageCatalog.Specialty[r.id]==(VillageBuilding)i?1.25:1)*(1+.15*(b.level-1));
                    }
                    if(speeds[i]>0)next=Math.Min(next,b.workRemaining/speeds[i]);
                }
                if(next<=Epsilon)next=Math.Min(remaining,.00001);
                for(int i=0;i<12;i++)
                {
                    if(speeds[i]<=0)continue;
                    var b=v.buildings[i];b.workRemaining=Math.Max(0,b.workRemaining-next*speeds[i]);
                    foreach(var r in v.residents)
                    {
                        if(!r.recruited || r.workplace!=i)continue;
                        if(r.mealRemaining>Epsilon)r.mealRemaining=Math.Max(0,r.mealRemaining-next);
                        else if(i==(int)VillageBuilding.Farm)r.farmGrace=Math.Max(0,r.farmGrace-next);
                    }
                    if(b.workRemaining<=Epsilon)
                    {
                        var def=VillageCatalog.Recipes[b.batchRecipe];
                        // Capacity is reserved by an active batch. Only one building
                        // completes at a time in stable ID order; no output is lost.
                        if(def.output==VillageGood.Food)v.harvest=checked(v.harvest+def.count);
                        else v.goods[(int)def.output]=checked(v.goods[(int)def.output]+def.count);
                        v.produced=ProfileJournal.Add(v.produced,def.count);b.batchActive=false;b.batchRecipe=-1;
                    }
                }
                remaining=Math.Max(0,remaining-next);at+=next*1000;
                // With no running work and no construction, the entire quiet tail
                // can be skipped, regardless of how long the player was away.
            }
            for(int i=0;i<12;i++)if(v.buildings[i].constructionUntil>0 && v.buildings[i].constructionUntil<=now)
            {v.buildings[i].constructionUntil=0;v.buildings[i].level++;}
            if(v.guideStep==0&&v.buildings[1].level>0)v.guideStep=1;
            if(v.guideStep==1&&v.buildings[3].level>0)v.guideStep=2;
            if(v.guideStep==2&&v.buildings[3].recipe>=0&&v.residents.Any(r=>r.recruited&&r.workplace==3))v.guideStep=3;
            v.processedAt=now;
            return new VillageAdvanceReport(v.produced-before,v.mealsUsed-meals,elapsed);
        }
        // A pinned recipe protects its ingredients from other workshops, but
        // must be allowed to spend its own share of the reservation.
        static VillageCost ProductionReservation(PlayerProfile p,VillageCost total,int recipe)
        {
            if(total==null || p.village.goalRecipe!=recipe)return total;
            var own=VillageCatalog.Recipes[recipe].cost;
            var other=new VillageCost {coins=Math.Max(0,total.coins-own.coins),signs=Math.Max(0,total.signs-own.signs)};
            for(int i=0;i<other.raw.Length;i++)other.raw[i]=Math.Max(0,total.raw[i]-own.raw[i]);
            for(int i=0;i<other.goods.Length;i++)other.goods[i]=Math.Max(0,total.goods[i]-own.goods[i]);
            return other;
        }
        public static bool CanPay(PlayerProfile p,VillageCost cost,VillageCost reserved=null)
        {
            if(p.coins<cost.coins || p.village.signs<cost.signs)return false;
            for(int i=0;i<cost.raw.Length;i++)if(p.resources[i]-Math.Min(p.resources[i],reserved?.raw[i]??0)<cost.raw[i])return false;
            for(int i=0;i<cost.goods.Length;i++)if(p.village.goods[i]-Math.Min(p.village.goods[i],reserved?.goods[i]??0)<cost.goods[i])return false;
            return true;
        }
        public static void Pay(PlayerProfile p,VillageCost cost)
        {
            checked
            {
                p.coins-=cost.coins;p.village.signs-=cost.signs;
                for(int i=0;i<cost.raw.Length;i++)p.resources[i]-=cost.raw[i];
                for(int i=0;i<cost.goods.Length;i++)p.village.goods[i]-=cost.goods[i];
            }
        }
        public static string Status(PlayerProfile p,int index,VillageCost reserve=null)
        {
            var b=p.village.buildings[index];
            if(b.constructionUntil>0)return L.T("Идёт строительство");
            if(b.level==0)return L.T("Пока в руинах");
            if(!p.village.residents.Any(r=>r.recruited&&r.workplace==index))return L.T("Нет работника");
            if(b.batchActive)return L.T(p.village.pantry>0||p.village.residents.Any(r=>r.workplace==index&&(r.mealRemaining>0||index==3&&r.farmGrace>0))?"Работаем":"Нет еды");
            if(b.recipe<0)return L.T("Выбери поручение");
            var def=VillageCatalog.Recipes[b.recipe];
            if(!VillageCatalog.RecipeAvailable(p,b.recipe))return L.T("Рецепт пока недоступен");
            long stock=def.output==VillageGood.Food?p.village.harvest:p.village.goods[(int)def.output];
            if(stock>=b.target)return L.T("Нужный запас готов");
            long cap=def.output==VillageGood.Food?VillageCatalog.HarvestCapacity(p.village):VillageCatalog.StorageCapacity(p.village);
            if(stock+def.count>cap)return L.T("Склад заполнен");
            return L.T(CanPay(p,def.cost,ProductionReservation(p,reserve,b.recipe))?"Нет еды":"Нет свободного сырья");
        }
    }
}
