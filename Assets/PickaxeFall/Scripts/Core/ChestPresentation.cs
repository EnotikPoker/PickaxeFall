using System;
using System.Collections.Generic;
using UnityEngine;
namespace PickaxeFall
{
    [Serializable] public sealed class ChestPresentation
    {
        public int[] kinds,counts;
        public int relic=-1,shards,coins;
        public bool trial,cart;
        public int railStart,railEnd,railRow;
        public ChestPresentation(LootStack[] loot,int relic,int shards,bool trial,bool cart)
        {
            kinds=Array.ConvertAll(loot,v=>(int)v.kind);
            counts=Array.ConvertAll(loot,v=>v.count);
            this.relic=relic;this.shards=shards;this.trial=trial;this.cart=cart;
        }
    }
    public partial class GameController
    {
        public readonly List<ChestPresentation> Rewards=new();
        public bool Presenting=>Rewards.Count>0;
        public void Present(ChestPresentation reward)
        {
            if(IsSimulation)return;
            Rewards.Add(reward);hud?.CancelGesture();
            RefreshTimeScale();
            dirty=true;nextSave=0;
        }
        public void ContinueChest()
        {
            if(!Presenting)return;
            Rewards.RemoveAt(0);RefreshTimeScale();hud?.CancelGesture();SaveProgress();
        }
    }
}
