using System;
using UnityEngine;
namespace PickaxeFall
{
    [Serializable]
    public sealed class RelicTuning
    {
        public float chestChance=.03f, bouncePenalty=.08f, dashCostPenalty=.15f, finderPenalty=.08f;
        public float[] bounce={.15f,.2f,.25f},dash={.1f,.15f,.2f},finder={10,14,18};
        public int[] copies={2,5},coins={500,2000},materials={10,5};
        public static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        public void Validate()
        {
            if(!Finite(chestChance)||chestChance<0||chestChance>1||bounce?.Length!=3||dash?.Length!=3||finder?.Length!=3||copies?.Length!=2||coins?.Length!=2||materials?.Length!=2)
                throw new InvalidOperationException("Invalid relic tuning.");
            foreach(float value in bounce)if(!Finite(value)||value<0||value>.5f)throw new InvalidOperationException("Invalid rebound multiplier.");
            foreach(float value in dash)if(!Finite(value)||value<0||value>.5f)throw new InvalidOperationException("Invalid dash multiplier.");
            foreach(float value in finder)if(!Finite(value)||value<0||value>50)throw new InvalidOperationException("Invalid finder range.");
            if(!Finite(bouncePenalty)||bouncePenalty<0||bouncePenalty>.5f||!Finite(dashCostPenalty)||dashCostPenalty<0||dashCostPenalty>.5f||!Finite(finderPenalty)||finderPenalty<0||finderPenalty>.5f)throw new InvalidOperationException("Invalid relic drawback.");
            for(int i=0;i<2;i++)if(copies[i]<1||coins[i]<0||materials[i]<0)throw new InvalidOperationException("Invalid relic price.");
        }
        public static RelicTuning Load()
        {
            var asset=Resources.Load<TextAsset>("RelicPrototype");
            var value=asset?JsonUtility.FromJson<RelicTuning>(asset.text):new RelicTuning();value.Validate();return value;
        }
    }
}
