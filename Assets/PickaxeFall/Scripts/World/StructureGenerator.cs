using System.Collections.Generic;
using UnityEngine;
namespace PickaxeFall
{
    public sealed partial class MineGenerator
    {
        public sealed class Room
        {
            public int x,row,type,mirror,r;
            public readonly Dictionary<Vector2Int,byte> cells=new();
            public int X(int dx)=>x+dx*mirror;
            public int Offset(int column)=>(column-x)*mirror;
            public void Put(int dx,int dy,BlockKind kind)=>cells[new(X(dx),row+dy)]=(byte)kind;
            public void Build()
            {
                var wall=type switch{0=>BlockKind.Timber,1=>BlockKind.Deepstone,2 or 3=>BlockKind.Sandstone,
                    6=>BlockKind.Cobblestone,_=>BlockKind.NetherBrick};
                for(int i=-r;i<=r;i++)for(int j=-3;j<=3;j++)
                {
                    bool side=Mathf.Abs(i)==r;
                    if(type==3&&Mathf.Abs(i)+Mathf.Abs(j)>r+1)continue;
                    bool solid=j==3||side||j== -3&&i!=0||type==3&&Mathf.Abs(i)+Mathf.Abs(j)==r+1;
                    cells[new(X(i),row+j)]=solid?(byte)wall:Air;
                }
                switch(type)
                {
                    case 0:
                        for(int i=1-r;i<r;i++)Put(i,(i+r-1)*3/(2*r-1),BlockKind.Rail);
                        Put(1-r,-1,BlockKind.MinecartChest);Put(2-r,-1,BlockKind.Timber);
                        break;
                    case 1:
                        for(int i=-2;i<=2;i++){Put(i,0,BlockKind.Obsidian);Put(i,2,BlockKind.Cobblestone);}
                        Put(-1,1,BlockKind.UpgradeWorkbench);Put(1,1,BlockKind.Chest);
                        break;
                    case 2:
                        for(int i=-2;i<=2;i++)Put(i,-1,BlockKind.Sandstone);
                        Put(-2,0,BlockKind.Timber);Put(2,0,BlockKind.Timber);
                        Put(-2,2,BlockKind.Chest);Put(2,2,BlockKind.Chest);
                        break;
                    case 3:
                        Put(0,0,BlockKind.Amethyst);
                        for(int i=1-r;i<r;i++)Put(i,Mathf.Abs(i)==r-1?1:2,i%2==0?BlockKind.Garnet:BlockKind.SmokyQuartz);
                        break;
                    case 4:
                        for(int i=-r;i<=0;i++)Put(i,0,BlockKind.Basalt);
                        for(int i=1-r;i<0;i++)Put(i,-1,BlockKind.Lava);
                        Put(0,-1,BlockKind.NetherBrick);Put(-1,0,BlockKind.Timber);
                        Put(r-1,2,BlockKind.Chest);break;
                    case 5:
                        for(int i=-2;i<=2;i+=2){Put(i,2,BlockKind.NetherBrick);Put(i,1,BlockKind.FireOpal);}
                        break;
                    case 6:Put(0,2,BlockKind.Chest);break;
                }
            }
        }
        bool BenchFits(int x,int y)
        {
            int r=Mathf.CeilToInt(balance.workbenchSpacing);
            for(int i=-r;i<=r;i++)for(int j=-r;j<=r;j++)
                if(i*i+j*j<balance.workbenchSpacing*balance.workbenchSpacing&&IsWorkbench(x+i,y+j))return false;
            return y>=balance.workbenchMinimumDepth;
        }
        readonly Dictionary<int,List<Room>> rooms=new();
        public Room RoomAt(int x,int row)
        {
            if(balance.rulesVersion<4||row<20)return null;
            int band=row/64;
            if(!rooms.TryGetValue(band,out var list))
            {
                list=new List<Room>();rooms[band]=list;
                var rng=new System.Random((int)Hash(0,band,0x41b902));
                for(int index=0;index<2;index++)
                {
                    if(rng.NextDouble()>=(index==0?.25:.15))continue;
                    int type=index==0?2*(int)balance.map+rng.Next(2):6;
                    for(int attempt=0;attempt<6;attempt++)
                    {
                        int radius=index==0?rng.Next(4,7):2;
                        int limit=balance.worldWidth/2-radius-1;
                        if(limit<1)break;
                        var candidate=new Room{type=type,r=radius,mirror=rng.Next(2)==0?1:-1,
                            x=index==0?rng.Next(-limit,limit+1):Mathf.Min(limit,6)*(rng.Next(2)==0?1:-1),
                            row=band*64+rng.Next(band==0?23:5,60)};
                        if(type==3 && candidate.row<90 || type==5 && candidate.row<35)continue;
                        if(type==1 && !BenchFits(candidate.X(-1),candidate.row+1))continue;
                        candidate.Build();
                        bool blocked=false;
                        foreach(var p in candidate.cells.Keys)
                        {
                            if(TryLakeCell(p.x,p.y,out _)||TryStructureCell(p.x,p.y,out _)||
                               list.Exists(other=>other.cells.ContainsKey(p))){blocked=true;break;}
                        }
                        if(!blocked){list.Add(candidate);break;}
                    }
                }
            }
            foreach(var room in list)if(room.cells.ContainsKey(new(x,row)))return room;
            return null;
        }
    }
}
