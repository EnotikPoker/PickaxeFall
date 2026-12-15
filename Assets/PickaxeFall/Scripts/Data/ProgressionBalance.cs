using System;

namespace PickaxeFall
{
    // Serialized into the balance asset, lab manifest and unfinished run. No mutable
    // global configuration: each simulation and resumed run owns its rules.
    [Serializable]
    public sealed class ProgressionBalance
    {
        public ProgressionBalance(){ExpandSlots();}
        public int energyChargeModel = 1;
        public bool worldRecipes=true;
        public void ExpandSlots()
        {
            basePrices=Extend(basePrices,new[]{200,300,350,10});growth=Extend(growth,new[]{1.35,1.35,1.40,1.16});chanceSteps=Extend(chanceSteps,new[]{0.0,0.0,.02,.02});recipeMultipliers=Extend(recipeMultipliers,new[]{1f,1f,1f,.35f});
            basePrices=Append(basePrices,new[]{450,500,450,700,700,750,1100,1100,1500,1500,2100,2100});
            growth=Append(growth,new[]{1.28,1.28,1.28,1.30,1.3,1.3,1.31,1.31,1.32,1.32,1.33,1.33});
            chanceSteps=Append(chanceSteps,new[]{.015,.025,.02,.012,.015,.04,.015,.05,.02,.008,.025,.04});
            recipeMultipliers=Append(recipeMultipliers,new[]{1f,1f,1f,1.2f,1.2f,1.2f,1.4f,1.4f,1.6f,1.6f,2f,2f});
            if(sellPrices.Length==21){Array.Resize(ref sellPrices,ResourceInventory.SlotCount);foreach(var k in ResourceInventory.Materials)if((int)k>=23)sellPrices[(int)k]=WorldCatalog.Price(k);}
            teamMaterials=ExpandRows(teamMaterials);plungeMaterials=ExpandRows(plungeMaterials);
        }
        static T[] Append<T>(T[] data,T[] tail)
        {
            if(data?.Length!=21)return data;
            Array.Resize(ref data,33);
            Array.Copy(tail,0,data,21,12);
            return data;
        }
        static T[] Extend<T>(T[] source,T[] tail){if(source==null || source.Length!=17)return source;var result=new T[21];Array.Copy(source,result,17);Array.Copy(tail,0,result,17,tail.Length);return result;}
        static int[] ExpandRows(int[] source){if(source.Length!=63)return source;var target=new int[3*ResourceInventory.SlotCount];for(int row=0;row<3;row++)Array.Copy(source,row*21,target,row*ResourceInventory.SlotCount,21);return target;}
        public int[] damageSteps = { 1, 2, 3, 4, 8 }, durabilitySteps = { 3, 6, 9, 14, 32 };
        public float energyCapacity = 60, capacityStep = 8, energyRegen = 3, regenStep = .12f, efficiencyStep = .01f;
        public float dashCost = 30, plungeCost = 45, dashSpeed = 10, dashSpeedStep = .6f;
        public int impactStep = 1, shrapnelStep = 1;
        public long[] sellPrices = { 1, 2, 5, 10, 22, 45, 120, 3, 0, 0, 240, 16, 12, 30, 0, 0, 0, 0, 0, 0, 60 };
        public double[] tierPrices = { 1, 1.4, 2.3, 3.4, 5 };
        public int[] basePrices = { 30, 25, 10, 10, 250, 8, 12, 12, 6, 12, 40, 25, 30, 60, 250, 60, 55 };
        public double[] growth = { 1.28, 1.26, 1.3, 1.35, 1, 1.19, 1.32, 1.32, 1.18, 1.18, 1.28, 1.15, 1.5, 2.5, 1, 1.55, 1.45 };
        public double[] chanceSteps = { 0, 0, .02, .005, 0, .005, .01, .01, .005, .005, 0, 0, 0, 0, 0, 0, 0 };
        public long[] teamCoins = { 250, 1000, 4000 }, plungeCoins = { 250, 1200, 5000 }, unlockCoins = { 200, 350 };
        public int[] unlockStone = { 20, 30 }, unlockOre = { 10, 6 };
        public int[] teamMaterials = { 0, 8, 8, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 20, 10, 8, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 20, 10, 4, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
        public int[] plungeMaterials = { 0, 12, 6, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 30, 12, 8, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 20, 10, 4, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
        public int dirtDamage=8,dirtOther=6,stoneDamage=4,stoneOther=3,stageOre=2,tierOre=1;
        public int[] oreGates={6,11,16,21};
        public float[] recipeMultipliers={1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1};
        public float recipeScale = 1, dirtGrowth = 1.12f, stoneGrowth = 1.18f, oreGrowth = 1.15f, tierOreGrowth = 1.20f;
        public static ProgressionBalance Legacy() => new() { worldRecipes=false,energyChargeModel=0, energyRegen=2,regenStep=.04f,plungeCost=60 };
        public void Validate()
        {
            ExpandSlots();
            if(energyChargeModel<0||energyChargeModel>1)throw new InvalidOperationException("Unknown energy charge model.");
            if(recipeMultipliers?.Length!=Progression.KindCount || teamMaterials?.Length!=3*ResourceInventory.SlotCount || plungeMaterials?.Length!=3*ResourceInventory.SlotCount || oreGates?.Length!=4 || damageSteps?.Length!=5 || durabilitySteps?.Length!=5 || tierPrices?.Length!=5 || basePrices?.Length!=Progression.KindCount || growth?.Length!=Progression.KindCount || chanceSteps?.Length!=Progression.KindCount || sellPrices?.Length!=ResourceInventory.SlotCount || teamCoins?.Length!=3 || plungeCoins?.Length!=3 || unlockCoins?.Length!=2 || unlockStone?.Length!=2 || unlockOre?.Length!=2)throw new InvalidOperationException(L.T("Неполная конфигурация прогрессии."));
            foreach(float value in new[] {energyCapacity,capacityStep,energyRegen,regenStep,efficiencyStep,dashCost,plungeCost,dashSpeed,dashSpeedStep,recipeScale,dirtGrowth,stoneGrowth,oreGrowth,tierOreGrowth})if(float.IsNaN(value)||float.IsInfinity(value)||value<0)throw new InvalidOperationException(L.T("Некорректная конфигурация прогрессии."));
            if(energyCapacity<=0 || energyRegen<=0 || dashCost<=0 || plungeCost<=0 || efficiencyStep*Progression.MaxLevel(UpgradeKind.EnergyEfficiency)>=1 || recipeScale<=0)throw new InvalidOperationException(L.T("Некорректная энергия или рецепт."));
            if(energyChargeModel==1 && 3*plungeCost*(1-efficiencyStep*Progression.MaxLevel(UpgradeKind.EnergyEfficiency))<energyCapacity+capacityStep*5)throw new InvalidOperationException("Three uses must exceed the original capacity levels.");
            for(int i=0;i<5;i++)if(damageSteps[i]<1 || durabilitySteps[i]<1 || tierPrices[i]<=0 || double.IsNaN(tierPrices[i]) || double.IsInfinity(tierPrices[i]))throw new InvalidOperationException(L.T("Некорректная прибавка кирки."));
            for(int i=0;i<Progression.KindCount;i++)if(basePrices[i]<1 || growth[i]<1 || double.IsNaN(growth[i]) || double.IsInfinity(growth[i]) || chanceSteps[i]<0 || double.IsNaN(chanceSteps[i]) || double.IsInfinity(chanceSteps[i]) || chanceSteps[i]*Progression.MaxLevel((UpgradeKind)i)>1)throw new InvalidOperationException(L.T("Некорректная цена или вероятность."));
            foreach(float scale in recipeMultipliers)if(scale<=0||float.IsNaN(scale)||float.IsInfinity(scale))throw new InvalidOperationException(L.T("Некорректный множитель рецепта."));
            foreach(int count in teamMaterials)if(count<0)throw new InvalidOperationException(L.T("Отрицательный рецепт."));
            foreach(int count in plungeMaterials)if(count<0)throw new InvalidOperationException(L.T("Отрицательный рецепт."));
            foreach(long price in sellPrices)if(price<0)throw new InvalidOperationException(L.T("Отрицательная цена."));
            foreach(long price in teamCoins)if(price<=0)throw new InvalidOperationException(L.T("Некорректная цена отряда."));
            foreach(long price in plungeCoins)if(price<=0)throw new InvalidOperationException(L.T("Некорректная цена пробоя."));
        }
    }
}
