using System;

namespace PickaxeFall
{
    public static class ExpeditionWorld
    {
        public static MineGenerator.Cell Sample(ExpeditionDefinition m,int seed,int x,int row,bool challenge)=>LegacySample(m,seed,x,row,challenge);
        // Authored mission envelopes guarantee a reachable central work face;
        // small seeded cavities and side hazards vary the surrounding scenery.
        public static MineGenerator.Cell LegacySample(ExpeditionDefinition mission,int seed,int x,int row,bool challenge)
        {
            if(row<0||row>mission.depth+16)return default;
            bool deep=mission.map==MapId.Mine&&row>=75;
            BlockKind terrain=mission.map==MapId.Desert?BlockKind.Sandstone:mission.map==MapId.Nether?BlockKind.Netherrack:BlockKind.Stone;
            if(row<3)terrain=mission.map==MapId.Desert?BlockKind.Sand:mission.map==MapId.Nether?BlockKind.Netherrack:BlockKind.Dirt;
            int hash=unchecked(seed+x*73856093+row*19349663)&int.MaxValue;
            if(Math.Abs(x)>5&&row>4&&hash%9<2)return default;
            // Rock shelves alternate with open galleries. Mission difficulty is
            // authored for its fixed tool rather than borrowing an endless mine.
            bool goalBand=row>=mission.depth-5 && row<=mission.depth+3;
            if(row>2 && !goalBand && row%(challenge?2:3)!=0)return default;
            if(row>3 && row%3==0)terrain=mission.map==MapId.Desert?BlockKind.Sand:mission.map==MapId.Nether?BlockKind.Netherrack:BlockKind.Dirt;
            if(mission.goal==ExpeditionGoal.Samples && goalBand)terrain=mission.sample;
            if(mission.goal==ExpeditionGoal.Recover&&row==mission.depth)terrain=BlockKind.Chest;
            if(mission.goal==ExpeditionGoal.ClearRoom && goalBand)terrain=BlockKind.Cobblestone;
            if(row>7&&Math.Abs(x)>=4 && row%19==9)terrain=BlockKind.Tnt;
            if(row>12&&Math.Abs(x)>=5&&row%17==8)terrain=BlockKind.Lava;
            if(challenge&&row>10&&Math.Abs(x)>=3&&row%13==7)terrain=BlockKind.Lava;
            return new MineGenerator.Cell(terrain,hash%4,deep,row==0);
        }
    }
}
