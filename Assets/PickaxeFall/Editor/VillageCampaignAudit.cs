using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PickaxeFall.Editor
{
    // Dependency and production audit, not a prediction of a human playthrough.
    // External mining inputs are counted explicitly instead of being presented
    // as free income. Native expedition feasibility has a separate physics audit.
    public static class VillageCampaignAudit
    {
        sealed class Campaign
        {
            public readonly EconomyService bank;
            public readonly long[] mined=new long[ResourceInventory.SlotCount];
            public long now=1800000000000, miningCoins;
            public int steps;
            public readonly StringBuilder report=new("chapter,production_minutes,mining_coins,raw_blocks,orders,residents\n");
            public Campaign()
            {
                bank=new EconomyService(new PlayerProfile {profileLevel=2}){VillageTime=()=>now};
                Require(bank.TryStartVillage(),"start");
            }
            void Require(bool ok,string label)
            {if(!ok)throw new InvalidOperationException("Village campaign: "+label+"; "+bank.LastError);}
            void Tick()
            {
                if(++steps>100000)throw new InvalidOperationException("Village campaign exceeded bounded event budget.");
                now+=60000;bank.AdvanceVillage();
                if(bank.Profile.village.harvest>0)bank.TryCollectHarvest();
                if(bank.Profile.village.goods[0]>0)bank.TryFillPantry();
                if(bank.Profile.village.pantry==0){Fund(20);bank.TryBuyEmergencyFood();}
            }
            void Fund(long coins)
            {
                long need=Math.Max(0,coins-bank.Profile.coins);miningCoins+=need;bank.Profile.coins+=need;
            }
            void Raw(VillageCost cost)
            {
                for(int i=0;i<mined.Length;i++)
                {long need=Math.Max(0,cost.raw[i]-bank.Profile.resources[i]);mined[i]+=need;bank.Profile.resources[i]+=need;}
                Fund(cost.coins);
            }
            void Cost(VillageCost cost,int depth=0)
            {
                if(depth>32)throw new InvalidOperationException("Village recipe dependency cycle.");
                for(int attempt=0;attempt<100;attempt++)
                {
                    for(int i=0;i<cost.goods.Length;i++)if(cost.goods[i]>0)Good((VillageGood)i,cost.goods[i],depth+1);
                    Raw(cost);
                    if(VillageSimulation.CanPay(bank.Profile,cost))return;
                }
                throw new InvalidOperationException("Could not stage all construction inputs.");
            }
            public void Build(VillageBuilding building,int level)
            {
                int index=(int)building;
                while(bank.Profile.village.buildings[index].level<level)
                {
                    var v=bank.Profile.village;
                    if(VillageCatalog.BuildChapter(v,index)>v.chapter)throw new InvalidOperationException("Required building is chapter-locked: "+building+" in "+v.chapter);
                    Cost(VillageCatalog.BuildCost(v,index));Require(bank.TryBuildVillage(index),"build "+building);Tick();
                }
            }
            public void Good(VillageGood good,long quantity,int depth=0)
            {
                if(depth>32)throw new InvalidOperationException("Village dependency cycle at "+good);
                if(quantity>VillageCatalog.StorageCapacity(bank.Profile.village))throw new InvalidOperationException("Recipe exceeds current storage: "+good+" "+quantity);
                while(bank.Profile.village.goods[(int)good]<quantity)
                {
                    if(good==VillageGood.Food)
                    {
                        if(bank.Profile.village.harvest>0)bank.TryCollectHarvest();
                        else Tick();
                        continue;
                    }
                    int recipe=Array.FindIndex(VillageCatalog.Recipes,r=>r.output==good&&r.chapter<=bank.Profile.village.chapter&&VillageCatalog.Level(bank.Profile.village,r.building)>=r.level);
                    if(recipe<0)
                    {
                        recipe=Array.FindIndex(VillageCatalog.Recipes,r=>r.output==good&&r.chapter<=bank.Profile.village.chapter);
                        if(recipe<0)throw new InvalidOperationException("No reachable producer for "+good+" in chapter "+bank.Profile.village.chapter);
                        var producer=VillageCatalog.Recipes[recipe];Build(producer.building,producer.level);
                    }
                    var def=VillageCatalog.Recipes[recipe];Cost(def.cost,depth+1);
                    // Reserve exactly the external inputs for this batch; this
                    // serial route deliberately makes no optimal scheduling claim.
                    Require(bank.TryVillageRecipe((int)def.building,recipe,(int)quantity),"recipe "+good);
                    Require(bank.TryAssignResident(0,(int)def.building),"worker "+good);
                    int budget=0;long before=bank.Profile.village.goods[(int)good];
                    while(bank.Profile.village.goods[(int)good]==before)
                    {if(++budget>180)throw new InvalidOperationException("Production deadlock: "+good);Tick();}
                    Require(bank.TryVillageRecipe((int)def.building,recipe,0),"stop at target");
                    Require(bank.TryAssignResident(0,-1),"release worker");
                }
            }
            void ReputationAndSigns(long rep,long signs)
            {
                while(bank.Profile.village.reputation<rep||bank.Profile.village.signs<signs)
                {
                    // Farm orders are always available. Rotating offers is free;
                    // it must not grant rewards or consume the player's products.
                    int budget=0;
                    while(bank.Profile.village.orders[2].good!=(int)VillageGood.Food)
                    {if(++budget>100)throw new InvalidOperationException("No reachable basic order.");Require(bank.TryVillageOrder(2,false),"rotate order");}
                    var order=bank.Profile.village.orders[2];Good(VillageGood.Food,order.quantity);
                    Require(bank.TryVillageOrder(2,true),"deliver order");
                }
            }
            public void Run()
            {
                Build(VillageBuilding.Home,1);Build(VillageBuilding.Farm,1);
                Require(bank.TryVillageRecipe(3,0,96)&&bank.TryAssignResident(1,3),"farm setup");
                for(int chapter=1;chapter<=6;chapter++)
                {
                    if(chapter==4){bank.Profile.bridgeStone=1000;bank.Profile.bridgeIron=50;mined[(int)BlockKind.Stone]+=1000;mined[(int)BlockKind.Iron]+=50;}
                    if(chapter==5){bank.Profile.portalObsidian=10;mined[(int)BlockKind.Obsidian]+=10;}
                    foreach(var building in VillageCatalog.ChapterBuildings(chapter))Build(building,VillageCatalog.ChapterBuildingLevel(chapter,building));
                    // Physics is checked independently; here story rewards are
                    // supplied exactly once to check the economic dependency path.
                    for(int i=(chapter-1)*4;i<chapter*4;i++)
                    {
                        bank.Profile.village.missions[i]=true;bank.Profile.village.reputation+=VillageCatalog.ReputationReward(chapter);
                        bank.Profile.village.signs+=VillageCatalog.SignsReward(chapter);bank.Profile.coins+=40*chapter;
                    }
                    for(int i=2;i<8;i++)if(!bank.Profile.village.residents[i].recruited&&VillageCatalog.ResidentChapter[i]<=chapter)
                    {
                        ReputationAndSigns(0,VillageCatalog.ResidentSigns[i]);
                        Require(bank.TryRecruitResident(i),"recruit "+i);
                    }
                    ReputationAndSigns(VillageCatalog.ReputationGates[chapter-1],0);
                    Require(bank.TryAdvanceVillageChapter(),"chapter "+chapter);
                    var v=bank.Profile.village;
                    report.AppendLine($"{chapter},{(now-1800000000000)/60000},{miningCoins},{mined.Sum()},{v.ordersCompleted},{v.residents.Count(r=>r.recruited)}");
                }
                Require(bank.Profile.village.chapter==7,"campaign ends");
                bank.Profile.Validate();
            }
        }
        public static void Run()
        {
            var audit=new Campaign();audit.Run();Directory.CreateDirectory("Builds/Release090");
            File.WriteAllText("Builds/Release090/village-campaign-dependencies.csv",audit.report.ToString());
            var resources=new StringBuilder("resource,required_from_mining\n");
            foreach(var kind in ResourceInventory.Materials)resources.AppendLine(kind+","+audit.mined[(int)kind]);
            File.WriteAllText("Builds/Release090/village-campaign-inputs.csv",resources.ToString());
            Debug.Log("PICKAXEFALL_VILLAGE_CAMPAIGN_OK: six chapters, all building requirements, 8 residents, no recipe deadlock. Production-only minutes: "+(audit.now-1800000000000)/60000+"; external mining coins: "+audit.miningCoins+". Not an active-play duration estimate.");
        }
    }
}
