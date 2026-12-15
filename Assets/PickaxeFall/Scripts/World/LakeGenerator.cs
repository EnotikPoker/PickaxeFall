using UnityEngine;
namespace PickaxeFall
{
    public sealed partial class MineGenerator
    {
        public int LakeShape(int band)=>(int)(Hash(1,band,0x112341)%6);
        bool Basin(int x,int row,out byte kind)
        {
            kind=Air;
            if(row<2)return false;
            int band=row/32;
            bool mine=balance.map==MapId.Mine;
            float waterChance=mine?(float)balance.waterLakeChance:(float)balance.Location.waterChance;
            float lavaChance=mine?(float)balance.lavaLakeChance:(float)balance.Location.lavaChance;
            double roll=UnitHash(0,band,0x17bce19);
            bool mixed=balance.map==MapId.Desert&&band==1 ||
                       mine&&roll>=waterChance+lavaChance&&roll<waterChance+lavaChance+balance.mixedLakeChance;
            if(!mixed&&roll>=waterChance+lavaChance)return false;
            bool water=!mixed&&balance.map!=MapId.Nether&&roll<waterChance;
            int cy=band*32+11+(int)(Hash(0,band,0x27ca912)%10);
            if(mine&&cy<(water?balance.waterMinimumDepth:balance.lavaMinimumDepth) ||
               balance.map==MapId.Desert&&!water&&cy<35)return false;
            int y=row-cy;
            if(y < -4||y>6)return false;
            int shape=LakeShape(band);
            int width=shape==2?4:6+(int)(Hash(2,band,0x112341)%6);
            int margin=Mathf.Max(0,balance.worldWidth/2-7);
            int cx=(int)(Hash(0,band,0x31c8ab2)%(uint)(margin*2+1))-margin;
            int col=x-cx+width/2;
            if(col< -1||col>width)return false;
            byte rock=(byte)balance.TerrainAt(row);
            int Depth(int i)
            {
                if(i<0||i>=width)return 0;
                int edge=Mathf.Min(i,width-i-1);
                int noise=(int)(Hash(i,band,0x36129)%2);
                return shape switch {
                    1=>1+Mathf.Min(4,Mathf.Min(i,2*(width-1-i)))+noise,
                    2=>edge==0?1+noise:5+noise,
                    4=>i==width/2?1:1+Mathf.Min(3,edge)+noise,
                    5 when i==width/2&&!mixed=>0,
                    _=>1+Mathf.Min(4,edge)+noise};
            }
            int depth=Depth(col);
            if(y>=0)
            {
                if(y<depth)kind=(byte)(water?BlockKind.Water:BlockKind.Lava);
                else if(y<=Mathf.Max(depth,Mathf.Max(Depth(col-1),Depth(col+1))-1))kind=rock;
                else return false;
                return true;
            }
            if(col<0||col>=width)return false;
            int height=1+(int)(Hash(col,band,0x71a4)%2)+(shape==3?2:0);
            if(mixed&&Mathf.Abs(x-cx)<=1)height=3;
            if(-y>height)return false;
            if(mixed&&y== -3&&Mathf.Abs(x-cx)<=1)kind=(byte)BlockKind.Water;
            return true;
        }
    }
}
