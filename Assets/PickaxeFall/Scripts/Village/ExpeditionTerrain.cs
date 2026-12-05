using System;
using UnityEngine;
namespace PickaxeFall
{
    public static partial class ExpeditionTerrain
    {
        static uint Hash(int seed,int x,int y){unchecked{uint n=(uint)(seed^x*73856093^y*19349663);n^=n>>13;n*=1274126177;n^=n>>16;return n;}}
        public static bool Target(ExpeditionDefinition d,int x,int row,BlockKind kind)
        {
            if(d.goal==ExpeditionGoal.Recover)return x==0&&row==d.depth&&kind==BlockKind.Chest;
            if(d.goal==ExpeditionGoal.Reach)return row==d.depth&&Math.Abs(x)<=3;
            if(row<d.depth-3||row>d.depth+6||Math.Abs(x)>7)return false;
            return d.goal==ExpeditionGoal.Samples?kind==d.sample:kind==BlockKind.Cobblestone;
        }
        public static MineGenerator.Cell Sample(ExpeditionDefinition d,int seed,int x,int row,bool challenge)
        {
            if(row<0||row>d.depth+16)return default;
            int theme=(d.chapter-1+d.id%4)%6;uint hash=Hash(seed,x,row);
            BlockKind host=d.map==MapId.Desert?BlockKind.Sandstone:d.map==MapId.Nether?BlockKind.Netherrack:BlockKind.Stone;
            if(row<3)host=d.map==MapId.Mine?BlockKind.Dirt:d.map==MapId.Desert?BlockKind.Sand:BlockKind.Netherrack;
            // A linked shaft bends gradually; the final chamber converges toward its goal.
            float bend=Mathf.Sin(row*(theme==0?.14f:.1f)+(seed%11)*.13f)*Mathf.Min(2.4f,d.chapter*.45f);
            if(row>d.depth-12)bend*=Mathf.Clamp01((d.depth-row)/12f);
            float width=theme==1?2.3f:theme==3?3.5f:2.8f;
            float wall=width+.45f*Mathf.Sin(row*.47f+x*.9f);
            bool tunnel=Mathf.Abs(x-bend)<wall;
            bool gallery=theme==2&&row%19>=11&&row%19<=15&&Math.Abs(x)<8;
            bool pocket=Mathf.Pow((x-6*Mathf.Sin(row*.08f))/3.1f,2)+Mathf.Pow((row%23-13)/3.7f,2)<1;
            bool air=tunnel||gallery||pocket;
            // Irregular shelves inside the shaft, rather than repeated full-width rows.
            int interval=Math.Max(5,10-d.chapter);int n=row/interval;int shelf=n==0?4:n*interval+2;
            int lip=(n%2==0?1:-1);
            if(row>2&&row<d.depth-6&&row>=shelf&&row<=shelf+(Math.Abs(x)%2)&&Math.Abs(x-bend)<wall&&lip*(x-bend)>-1.6f)air=false;
            // A side route has optional treasure and hazards. Standard controls remain unchanged.
            if(Math.Abs(x)>=5&&Math.Abs(x)<=7&&row>10&&row<d.depth-8&&row%24>=8&&row%24<=15)air=true;
            if(theme==2&&row%19==16&&Math.Abs(x)>=4&&Math.Abs(x)<=7)return Cell(BlockKind.Timber);
            if(theme==2&&row%19==15&&x==6)return Cell(BlockKind.MinecartChest);
            if(row==d.depth-11&&x==6)return Cell(BlockKind.Chest);
            if(row>12&&Math.Abs(x)>=5&&Math.Abs(x)<=7&&row%24==15)
                return Cell(d.map==MapId.Nether||theme==4||challenge?BlockKind.Lava:theme==3?BlockKind.Water:host);
            if(row>d.depth-9&&row<d.depth-4&&Math.Abs(x)<=5)air=true;
            if(d.goal==ExpeditionGoal.Recover&&x==0&&row==d.depth)return Cell(BlockKind.Chest);
            if(d.goal==ExpeditionGoal.Samples&&Math.Abs(x)<=7&&row>=d.depth-3&&row<=d.depth+6)
            {
                // Connected, uneven deposit with more than the required specimen count.
                if(row>=d.depth-2+Math.Abs(x)/3)return Cell(d.sample);
                return default;
            }
            if(d.goal==ExpeditionGoal.ClearRoom&&Math.Abs(x)<=7&&row>=d.depth-3&&row<=d.depth+6)
            {
                if(row>=d.depth-2+Math.Abs(x)/3&&(hash%7!=0||x==0))return Cell(BlockKind.Cobblestone);
                return default;
            }
            if(d.goal==ExpeditionGoal.Recover&&row==d.depth+1&&Math.Abs(x)<=4)return Cell(host);
            if(air)return default;
            if(Math.Abs(x)>=3&&row>7&&hash%71==0)return Cell(BlockKind.Tnt);
            if(d.map==MapId.Nether&&Math.Abs(x)>=5&&hash%37==0)return Cell(BlockKind.Lava);
            if(hash%13<2&&row>5)host=d.sample;
            return Cell(host);
            MineGenerator.Cell Cell(BlockKind kind)=>new(kind,(int)(hash%4),false,row==0);
        }
    }
}
