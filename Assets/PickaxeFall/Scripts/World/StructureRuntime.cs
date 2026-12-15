using UnityEngine;
namespace PickaxeFall
{
    public partial class MiningWorld
    {
        bool Broken(int x,int y)=>changes.TryGetValue(new Vector2Int(x,y),out var cell)&&cell.broken;
        void RemoveFixture(int x,int y)
        {
            var b=EnsureCell(x,y);
            if(b)b.RetireTrial();
        }
        // Rooms derive their state from the same persistent cell changes as mining.
        public bool CanOpenFixture(MineBlock block,DamageOrigin origin)
        {
            if(block.Kind==BlockKind.Chest||block.Kind==BlockKind.MinecartChest)return ChestAccessible(block);
            if(origin!=DamageOrigin.Explosion&&origin!=DamageOrigin.Shrapnel)return true;
            if(block.Kind!=BlockKind.Timber&&block.Kind!=BlockKind.Amethyst&&block.Kind!=BlockKind.FireOpal)return true;
            var room=generator.RoomAt(block.Column,block.Row);
            if(room==null)return true;
            int x=room.Offset(block.Column),y=block.Row-room.row;
            // Only a pickaxe can release the brake, choose a support or open the sluice.
            return room.type switch
            {
                0=>x!=2-room.r||y!=-1,
                2=>Mathf.Abs(x)!=2||y!=0,
                3=>x!=0||y!=0,
                4=>x!=-1||y!=0,
                5=>y!=1||Mathf.Abs(x)>2||x%2!=0,
                _=>true
            };
        }
        bool ChestAccessible(MineBlock chest)
        {
            var room=generator.RoomAt(chest.Column,chest.Row);
            if(room==null)return true;
            return room.type switch{
                0=>Broken(room.X(2-room.r),room.row-1),
                2=>Broken(chest.Column,room.row),
                4=>Broken(room.X(-1),room.row),
                _=>true};
        }
        void Operate(MineBlock block,FallingPickaxe source,DamageOrigin origin)
        {
            var room=generator.RoomAt(block.Column,block.Row);
            if(room==null||!source||origin==DamageOrigin.Explosion||origin==DamageOrigin.Shrapnel)return;
            int dx=room.Offset(block.Column),dy=block.Row-room.row;
            var x=room.x;var row=room.row;
            switch(room.type)
            {
                case 0 when dx==2-room.r && dy==-1:
                    var cart=EnsureCell(room.X(1-room.r),row-1);
                    if(!cart)return;
                    RemoveFixture(cart.Column,cart.Row);

                    game.AwardTreasure(room.X(1-room.r),row-1,source,false,true,.2);
                    break;
                case 2 when Mathf.Abs(dx)==2 && dy==0:
                    if(Broken(room.X(-dx),row))break;
                    RemoveFixture(room.X(-dx),row+2);
                    EnsureCell(room.X(dx),row+2)?.UnlockChest();
                    for(int i=-2;i<=2;i++)RemoveFixture(room.X(i),row-1);
                    break;
                case 3 when dx==0&&dy==0:
                    for(int i=1-room.r;i<room.r;i++){
                        var gem=EnsureCell(room.X(i),row+(Mathf.Abs(i)==room.r-1?1:2));
                        if(gem&&Progression.IsOre(gem.Kind))gem.DestroyBlock(source,DamageOrigin.Shrapnel);
                    }
                    game.AwardTreasure(x,row,source,false,false,.2);
                    break;
                case 4 when dx==-1 && dy==0:
                    EnsureCell(room.X(room.r-1),row+2)?.UnlockChest();
                    break;
                case 5 when dy==1&&Mathf.Abs(dx)<=2&&dx%2==0:
                    if(Broken(x-2,row+1)&&Broken(x,row+1)&&Broken(x+2,row+1))
                        game.AwardTreasure(x,row,source,false,false,.2);
                    break;
            }
        }
    }
}
