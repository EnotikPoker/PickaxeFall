using System;
using System.Linq;

namespace PickaxeFall
{
    // Stable IDs. Village products deliberately do not share BlockKind slots.
    public enum VillageGood { Food, Timber, Masonry, IronBar, CopperPart, Glass, Tools, FineParts, Wraps, Insulation, TravelMeal }
    public enum VillageBuilding { Square, Home, SecondHome, Farm, Warehouse, Kitchen, Forester, Mason, Forge, Workshop, Market, Explorer }
    public enum ExpeditionGoal { Reach, Recover, Samples, ClearRoom }

    [Serializable] public sealed class BuildingState
    {
        public int level, recipe = -1, target = 40;
        public long constructionUntil;
        public double workRemaining;
        public bool batchActive;
        public int batchRecipe = -1;
        public BuildingState Copy() => (BuildingState)MemberwiseClone();
    }
    [Serializable] public sealed class ResidentState
    {
        public bool recruited;
        public int workplace = -1;
        public double mealRemaining, farmGrace = 900;
        public ResidentState Copy() => (ResidentState)MemberwiseClone();
    }
    [Serializable] public sealed class VillageOrder
    {
        public int serial, good, quantity = 1;
        public long coins, reputation, signs;
        public VillageOrder Copy() => (VillageOrder)MemberwiseClone();
    }
    [Serializable] public sealed class VillageState
    {
        public bool started;
        public int guideStep, chapter = 1, goalBuilding = -1, goalRecipe = -1, decoration;
        public long reputation, signs, pantry, harvest, processedAt, produced, mealsUsed, ordersCompleted;
        public long[] goods = new long[11];
        public BuildingState[] buildings = Enumerable.Range(0, 12).Select(_ => new BuildingState()).ToArray();
        public ResidentState[] residents = Enumerable.Range(0, 8).Select(_ => new ResidentState()).ToArray();
        public bool[] missions = new bool[24], blueprints = new bool[3];
        public int[] missionBestTicks = new int[24];
        public VillageOrder[] orders = Enumerable.Range(0,3).Select(_ => new VillageOrder()).ToArray();
        public int[] loadout = { -1, -1 };
        public bool hasOfflineReport;
        public long offlineProduced, offlineMeals;
        public VillageState Copy()
        {
            var next = (VillageState)MemberwiseClone();
            next.goods = (long[])goods.Clone(); next.missions = (bool[])missions.Clone();
            next.blueprints = (bool[])blueprints.Clone(); next.missionBestTicks = (int[])missionBestTicks.Clone(); next.loadout = (int[])loadout.Clone();
            next.buildings = Array.ConvertAll(buildings, b => b.Copy());
            next.residents = Array.ConvertAll(residents, r => r.Copy());
            next.orders = Array.ConvertAll(orders, o => o?.Copy()); return next;
        }
        public void Validate()
        {
            if (guideStep<0||guideStep>5||chapter < 1 || chapter > 7 || reputation < 0 || signs < 0 || pantry < 0 || harvest < 0 || processedAt < 0 || produced < 0 || mealsUsed < 0 || ordersCompleted < 0 || offlineProduced < 0 || offlineMeals < 0 || decoration < 0 || decoration > 3 ||
                goods?.Length != 11 || buildings?.Length != 12 || residents?.Length != 8 || missions?.Length != 24 || blueprints?.Length != 3 || missionBestTicks?.Length != 24 || orders?.Length != 3 || loadout?.Length != 2 ||
                goalBuilding < -1 || goalBuilding > 11 || goalRecipe < -1 || goalRecipe >= VillageCatalog.Recipes.Length)
                throw new InvalidOperationException("Invalid village state.");
            if (goods.Any(n => n < 0) || missionBestTicks.Any(n => n < 0)) throw new InvalidOperationException("Negative village inventory.");
            for(int index=0;index<buildings.Length;index++)
            {
                var b=buildings[index];
                if (b == null || b.level < 0 || b.level > 3 || b.constructionUntil < 0 || !Finite(b.workRemaining) || b.workRemaining < 0 || b.target < 0 || b.target > 10000 || b.recipe < -1 || b.recipe >= VillageCatalog.Recipes.Length ||
                    b.batchActive && (b.batchRecipe < 0 || b.batchRecipe >= VillageCatalog.Recipes.Length)) throw new InvalidOperationException("Invalid village building.");
                if(b.recipe>=0 && (int)VillageCatalog.Recipes[b.recipe].building!=index ||
                    b.batchActive && ((int)VillageCatalog.Recipes[b.batchRecipe].building!=index || b.workRemaining>VillageCatalog.Recipes[b.batchRecipe].seconds+.001) ||
                    b.constructionUntil>0 && b.level==3)
                    throw new InvalidOperationException("Inconsistent village job.");
            }
            foreach (var r in residents)
                if (r == null || r.workplace < -1 || r.workplace >= 12 || !Finite(r.mealRemaining) || r.mealRemaining < 0 || r.mealRemaining > 600.001 || !Finite(r.farmGrace) || r.farmGrace < 0 || r.farmGrace > 900.001)
                    throw new InvalidOperationException("Invalid villager.");
            for(int index=0;index<buildings.Length;index++)
                if(residents.Count(r=>r.recruited&&r.workplace==index)>VillageCatalog.Workplaces(this,index))throw new InvalidOperationException("Too many assigned workers.");
            if(residents.Any(r=>!r.recruited&&r.workplace>=0))throw new InvalidOperationException("Unrecruited worker assigned.");
            foreach (var o in orders)
                if (o != null && (o.serial < 0 || o.good < 0 || o.good > 10 || o.quantity < 1 || o.quantity > 10000 || o.coins < 0 || o.reputation < 0 || o.signs < 0)) throw new InvalidOperationException("Invalid village order.");
            foreach (int item in loadout) if (item < -1 || item > 2) throw new InvalidOperationException("Invalid preparation.");
            if (loadout[0] >= 0 && loadout[0] == loadout[1]) throw new InvalidOperationException("Duplicate preparation.");
        }
        static bool Finite(double n) => !double.IsNaN(n) && !double.IsInfinity(n);
    }
    [Serializable] public sealed class RunPreparation
    {
        public bool wraps, insulation, meal;
        public float Durability => wraps ? 1.1f : 1;
        public float Lava => insulation ? .8f : 1;
        public float Energy => meal ? 1.1f : 1;
    }
    [Serializable] public sealed class ExpeditionRun
    {
        public int mission, progress, layoutVersion, markers;
        public bool challenge, success, settled, abandoned;
        public string endReason;
        public void Validate()
        {
            if (markers<0||markers>7||layoutVersion<0 || layoutVersion>2 || mission < 0 || mission >= 24 || progress < 0 || progress > 100000 || success && abandoned) throw new InvalidOperationException("Invalid expedition.");
        }
    }
}
