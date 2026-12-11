using System;
using UnityEngine;

namespace PickaxeFall
{
    public static class ExpeditionPrototype
    {
        public static readonly int[] Missions={0,5,14,19};
        static readonly ExpeditionDefinition[] definitions=new ExpeditionDefinition[24];
        public static bool Enabled(int id)=>Array.IndexOf(Missions,id)>=0;
        public static ExpeditionDefinition Definition(int id,int revision)
        {
            var old=VillageCatalog.Missions[id];
            if(revision<2||!Enabled(id))return old;
            return definitions[id]??=new ExpeditionDefinition {
                id=id,chapter=old.chapter,tier=old.tier,map=old.map,goal=old.goal,sample=old.sample,
                title=old.title,story=old.story,
                depth=id==0?28:id==5?42:id==14?58:70,
                target=id==0?3:id==5?1:id==14?8:9
            };
        }
        public static int Center(int seed,int room)
        {
            // Authored room joins move by at most two cells. The route is reproducible per attempt.
            uint state=unchecked((uint)seed)^0x523af1;int at=0;
            for(int i=1;i<=room;i++){state=unchecked(state*1664525+1013904223);at=Math.Clamp(at+((int)((state>>16)%3)-1)*2,-4,4);}
            return at;
        }
        public static Vector2Int Checkpoint(int seed,int index)=>new(Center(seed,index+1),8*(index+1)-3);
        public static int GoalX(ExpeditionDefinition d,int seed)=>d.goal==ExpeditionGoal.Recover?(seed%2==0?6:-6):0;
        public static bool Target(ExpeditionDefinition d,int seed,int x,int row,BlockKind kind)
        {
            if(d.goal==ExpeditionGoal.Recover)return x==GoalX(d,seed)&&row==d.depth&&kind==BlockKind.Chest;
            if(d.goal==ExpeditionGoal.Samples)return kind==d.sample&&row>=d.depth-6&&row<=d.depth+2&&Math.Abs(x)<=7;
            if(d.goal==ExpeditionGoal.ClearRoom)return kind==BlockKind.Cobblestone&&row==d.depth&&Math.Abs(x)<=5;
            return false;
        }
        public static MineGenerator.Cell Sample(ExpeditionDefinition d,int seed,int x,int row,bool challenge)
        {
            if(row<0||row>d.depth+14)return default;
            uint hash=unchecked((uint)(seed^x*73856093^row*19349663));hash^=hash>>13;
            var host=d.map==MapId.Desert?BlockKind.Sandstone:d.map==MapId.Nether?BlockKind.Basalt:BlockKind.Stone;
            if(row<3)host=d.map==MapId.Desert?BlockKind.Sand:d.map==MapId.Nether?BlockKind.Netherrack:BlockKind.Dirt;
            int room=row/8,local=row%8,center=Center(seed,room),next=Center(seed,room+1);
            // Three reusable shapes: chamber, offset ledge and a narrower joining throat.
            int shape=(room+Math.Abs(seed%3))%3;
            int half=shape==0?(local<=1?2:local<=4?4:3):shape==1?(local<2?3:local<5?4:2):(local==0?2:local<5?3:2);
            bool air=Math.Abs(x-center)<=half;
            if(local>=6)
            {
                int door=Math.Clamp(next,center-half+1,center+half-1);
                air=Math.Abs(x-door)<=1;
                if(d.id==0&&local==6&&Math.Abs(x-door)<=1)return Cell(BlockKind.Coal);
                if(local==7&&Math.Abs(x-door)==2&&room>0)return Cell(host);
            }
            // A small ore ledge remains within reach of the main shaft.
            if(row>8&&local==4&&x==center+(room%2==0?half:-half))return Cell(d.sample);
            if(row>=d.depth-9)
            {
                air=Math.Abs(x)<=7;
                if(d.goal==ExpeditionGoal.Recover)
                {
                    int gx=GoalX(d,seed);
                    if(row==d.depth&&x==gx)return Cell(BlockKind.Chest);
                    if(row==d.depth+1&&Math.Abs(x-gx)<=1)return Cell(host);
                    // A shelf protects the side cache from being completed by falling down the middle.
                    if(row==d.depth-2&&Math.Abs(x-gx)<=1)return Cell(host);
                }
                if(d.goal==ExpeditionGoal.Samples&&row>=d.depth-6&&row<=d.depth+2)
                {
                    foreach(int cx in new[]{-5,0,5})
                        if(Math.Abs(x-cx)<=1&&row>=d.depth-4+Math.Abs(cx)/2&&row<=d.depth-3+Math.Abs(cx)/2)return Cell(d.sample);
                }
                if(d.goal==ExpeditionGoal.ClearRoom)
                {
                    if(row==d.depth&&(Math.Abs(x+4)<=1||Math.Abs(x)<=1||Math.Abs(x-4)<=1))return Cell(BlockKind.Cobblestone);
                    if(row==d.depth-4&&Math.Abs(x)==4)return Cell(BlockKind.Tnt);
                    if(row==d.depth-1&&Math.Abs(x)==7)return Cell(BlockKind.Lava);
                }
                if(row>=d.depth+4&&row<=d.depth+6&&Math.Abs(x)<=7)return Cell(BlockKind.Cobblestone);
            }
            if(!air)return Cell(host);
            if(d.map==MapId.Desert&&row>15&&local==5&&Math.Abs(x-center)==half)return Cell(BlockKind.Water);
            if(d.map==MapId.Nether&&row>15&&local==5&&Math.Abs(x-center)==half)return Cell(BlockKind.Lava);
            if(challenge&&row>10&&local==5&&Math.Abs(x-center)==half)return Cell(BlockKind.Lava);
            return default;
            MineGenerator.Cell Cell(BlockKind kind)=>new(kind,(int)(hash%4),false,row==0);
        }
    }
}
