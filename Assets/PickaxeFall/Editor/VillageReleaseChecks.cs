using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PickaxeFall.Editor
{
    public static class VillageReleaseChecks
    {
        public static void Validate()
        {
            int count=0;
            void Check(bool ok,string label){count++;if(!ok)throw new InvalidOperationException("Village: "+label);}
            long now=1800000000000;bool fail=false;
            var bank=new EconomyService(new PlayerProfile {profileLevel=2,coins=100000},p=>{if(fail)throw new IOException("fixture");}){VillageTime=()=>now};
            Check(bank.TryStartVillage(),"open village");Check(!bank.TryStartVillage(),"starter gift once");
            Check(bank.Profile.village.residents.Count(r=>r.recruited)==2&&bank.Profile.village.pantry==18,"two starters and supply");
            var saved=ProfileStore.Parse(ProfileStore.Serialize(bank.Profile));Check(saved.village.started&&saved.village.orders.Length==3,"state roundtrip");
            foreach(var kind in ResourceInventory.Materials)bank.Profile.resources[(int)kind]=100000;
            Check(bank.TryBuildVillage(3),"farm funded without farm products");long stone=bank.Profile.resources[1];
            Check(!bank.TryBuildVillage(3)&&bank.Profile.resources[1]==stone,"duplicate construction rejected");
            now+=9999;bank.AdvanceVillage();Check(bank.Profile.village.buildings[3].level==0,"build not early");
            now++;bank.AdvanceVillage();Check(bank.Profile.village.buildings[3].level==1,"ten second construction");
            Check(bank.TryAssignResident(1,3)&&bank.TryVillageRecipe(3,0,96),"farm assignment and recipe");
            var original=bank.Profile.Copy();var stepped=original.Copy();
            for(int i=1;i<=3600;i++)VillageSimulation.Advance(stepped,now+i*1000);
            var batched=original.Copy();VillageSimulation.Advance(batched,now+3600000);
            Check(JsonUtility.ToJson(stepped.village)==JsonUtility.ToJson(batched.village),"online and offline identical");
            Check(batched.village.harvest>0&&batched.village.pantry<18,"harvest consumes food");
            now+=3600000;bank.AdvanceVillage();long harvest=bank.Profile.village.harvest;
            Check(bank.TryCollectHarvest()&&bank.Profile.village.goods[0]==harvest&&bank.Profile.village.harvest==0,"manual harvest transfer");
            Check(bank.TryFillPantry()&&bank.Profile.village.pantry==VillageCatalog.PantryCapacity(bank.Profile.village),"manual pantry transfer");
            var noFood=original.Copy();noFood.village.pantry=0;noFood.village.residents[1].mealRemaining=0;
            VillageSimulation.Advance(noFood,now+86400000);Check(noFood.village.residents[1].farmGrace==0&&noFood.village.harvest==8,"finite farmer grace and no infinite meal loop");
            long produced=noFood.village.produced;VillageSimulation.Advance(noFood,now+86400000);Check(noFood.village.produced==produced,"timestamp cannot reward twice");
            VillageSimulation.Advance(noFood,now-1000);Check(noFood.village.produced==produced,"clock rollback ignored");
            var dormant=bank.Profile.Copy();foreach(var resident in dormant.village.residents)resident.workplace=-1;
            long food=dormant.village.pantry;VillageSimulation.Advance(dormant,now+365L*86400000);Check(dormant.village.pantry==food,"idle village does not eat for a year");
            var recipe=VillageCatalog.Recipes[2];var reserve=new VillageCost().Raw(BlockKind.Stone,100000);
            Check(!VillageSimulation.CanPay(bank.Profile,recipe.cost,reserve),"reserved mining materials unavailable to industry");
            // The chosen recipe can consume its own reserve, while another
            // producer of the same item must leave those ingredients untouched.
            var industry=original.Copy();industry.village.buildings[7].level=1;industry.village.buildings[7].recipe=2;industry.village.buildings[7].target=4;
            industry.village.chapter=2;industry.village.goalRecipe=2;industry.village.residents[0].workplace=7;
            industry.resources[(int)BlockKind.Stone]=12;industry.village.goods[2]=0;
            VillageSimulation.Advance(industry,industry.village.processedAt+1000,new VillageCost().Raw(BlockKind.Stone,12));
            Check(industry.village.buildings[7].batchActive&&industry.resources[(int)BlockKind.Stone]==0,"pinned recipe spends its own reserved ingredients");
            double remainingWork=industry.village.buildings[7].workRemaining;
            industry.village.residents[0].workplace=-1;
            VillageSimulation.Advance(industry,industry.village.processedAt+100000);
            Check(industry.village.buildings[7].workRemaining==remainingWork,"worker removal preserves prepaid batch");
            industry.village.residents[0].workplace=7;
            VillageSimulation.Advance(industry,industry.village.processedAt+300000);
            Check(industry.village.goods[2]==4&&industry.resources[(int)BlockKind.Stone]==0,"returning worker completes prepaid batch without paying twice");
            var capacity=original.Copy();capacity.village.chapter=7;capacity.bridgeStone=1000;capacity.bridgeIron=50;capacity.portalObsidian=10;
            foreach(var b in capacity.village.buildings)b.level=3;
            capacity.village.goods[(int)VillageGood.FineParts]=VillageCatalog.StorageCapacity(capacity.village)-3;
            capacity.village.goods[(int)VillageGood.Glass]=20;capacity.village.goods[(int)VillageGood.Tools]=20;capacity.village.goods[(int)VillageGood.IronBar]=20;
            capacity.resources[(int)BlockKind.Quartz]=20;capacity.resources[(int)BlockKind.Amethyst]=20;capacity.resources[(int)BlockKind.FireOpal]=20;
            capacity.village.buildings[9].recipe=7;capacity.village.buildings[9].target=10000;
            capacity.village.buildings[11].recipe=13;capacity.village.buildings[11].target=10000;
            capacity.village.residents[0].workplace=9;capacity.village.residents[1].workplace=11;
            VillageSimulation.Advance(capacity,capacity.village.processedAt+3600000);
            Check(capacity.village.goods[(int)VillageGood.FineParts]<=VillageCatalog.StorageCapacity(capacity.village),"concurrent producers reserve shared output capacity");
            Check(bank.TryPinVillageGoal(3,-1)&&bank.HasTradeGoal,"village goal enables surplus sale");
            long keep=bank.Reserved(BlockKind.Stone);Check(keep>0,"construction reserves mining materials");
            Check(bank.TrySetGoal(GoalKind.None)&&!bank.HasTradeGoal,"clear trade goal also clears village reservation");
            bank.Profile.village.pantry=0;long signs=bank.Profile.village.signs,coins=bank.Profile.coins;fail=true;
            Check(!bank.TryBuyEmergencyFood()&&bank.Profile.coins==coins&&bank.Profile.village.signs==signs,"save failure rolls back operation");fail=false;
            var legacy=bank.Profile.Copy();legacy.version=9;legacy.village=null;string json=JsonUtility.ToJson(legacy);
            var migrated=ProfileStore.Parse(json);Check(migrated.version==11&&migrated.coins==legacy.coins&&migrated.journal.day==legacy.journal.day&&!migrated.village.started,"v9 migration without reset");
            for(int chapter=1;chapter<=6;chapter++)
            {
                Check(VillageCatalog.Missions.Count(m=>m.chapter==chapter)==4,"four missions per chapter");
                foreach(var mission in VillageCatalog.Missions.Where(m=>m.chapter==chapter))
                {
                    Check(mission.id>=0&&mission.id<24&&mission.tier>=0&&mission.tier<=4&&mission.depth>=12,"mission envelope");
                    var first=ExpeditionWorld.Sample(mission,8127,0,mission.depth,false);
                    Check(first.exists,"reachable goal layer");
                    if(mission.goal==ExpeditionGoal.Recover)Check(first.kind==BlockKind.Chest,"recovery container covers work face");
                }
            }
            var rich=bank.Profile.village;rich.chapter=7;rich.reputation=10000;rich.signs=1000;
            foreach(var b in rich.buildings)b.level=3;Array.Fill(rich.blueprints,true);
            for(int i=0;i<8;i++)
            {
                rich.missions[VillageCatalog.ResidentMission[i]<0?0:VillageCatalog.ResidentMission[i]]=true;
                if(i>=2)Check(bank.TryRecruitResident(i),"recruit each named specialist");rich=bank.Profile.village;
            }
            Check(VillageCatalog.Housing(bank.Profile.village)==8,"eight beds");
            foreach(var goods in Enum.GetValues(typeof(VillageGood)).Cast<VillageGood>())
                Check(VillageCatalog.Recipes.Any(r=>r.output==goods),"every product has a source "+goods);
            for(int i=0;i<3;i++)
            {
                Check(bank.TryUnlockBlueprint(i)==false,"unlocked blueprint is not charged twice");
                bank.Profile.village.goods[8+i]=2;
            }
            Check(bank.TryPrepareSlot(0,0)&&bank.TryPrepareSlot(1,1),"two distinct supplies");
            Check(!bank.TryPrepareSlot(1,0),"duplicate supply prohibited");
            var next=bank.Profile.Copy();Check(bank.TryPrepareRun(next,out var preparation)&&preparation.wraps&&preparation.insulation&&next.village.goods[8]==1&&next.village.goods[9]==1,"supply consumption frozen at run start");
            Check(bank.Profile.village.goods[8]==2,"preparation staging does not mutate live inventory");
            for(int slot=0;slot<3;slot++)
            {
                var p=bank.Profile;p.village.orders[slot]=EconomyService.MakeVillageOrder(p,slot,12);var order=p.village.orders[slot];p.village.goods[order.good]=10000;
                long rep=p.village.reputation;Check(bank.TryVillageOrder(slot,true)&&bank.Profile.village.reputation==rep+order.reputation,"order transaction");
            }
            var settlement=new EconomyService(new PlayerProfile {profileLevel=2},p=>{if(fail)throw new IOException("fixture");});
            var attempt=new ExpeditionRun {mission=0,success=true};long beforeCoins=settlement.Profile.coins;
            fail=true;Check(!settlement.TrySettleExpedition(attempt,600)&&!attempt.settled&&!settlement.Profile.village.missions[0]&&settlement.Profile.coins==beforeCoins,"failed reward checkpoint changes nothing");
            fail=false;Check(settlement.TrySettleExpedition(attempt,600)&&attempt.settled&&settlement.Profile.village.missions[0],"story reward committed");
            beforeCoins=settlement.Profile.coins;long beforeRep=settlement.Profile.village.reputation;
            Check(settlement.TrySettleExpedition(attempt,600)&&settlement.Profile.coins==beforeCoins&&settlement.Profile.village.reputation==beforeRep,"repeated settlement command is idempotent");
            Check(settlement.TrySettleExpedition(new ExpeditionRun {mission=0,success=true},900)&&settlement.Profile.coins==beforeCoins&&settlement.Profile.village.reputation==beforeRep,"restored stale story checkpoint cannot duplicate reward");
            var foresterCost=VillageCatalog.BuildCost(new VillageState(),6);
            Check(foresterCost.goods.All(n=>n==0),"logging can always be recovered with mining materials");
            Debug.Log("PICKAXEFALL_VILLAGE_DATA_OK: "+count+" checks; UTC advancement, food, assignment, transactions, migration, preparation and content.");
        }
    }
}
