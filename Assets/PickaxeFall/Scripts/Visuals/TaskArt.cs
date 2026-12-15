using UnityEngine;
namespace PickaxeFall
{
    public static partial class PixelArt
    {
        static readonly Sprite[] TaskSprites = new Sprite[20];

        // Keep the illustration lookup in one place for the journal and the artist export.
        public static Sprite TaskIcon(DailyGoal goal)
        {
            int id=(int)goal;
            if(TaskSprites[id])return TaskSprites[id];
            string path="Journal/Task_"+goal;
            Sprite custom=Resources.Load<Sprite>(path);
            if(custom)return TaskSprites[id]=custom;
            return TaskSprites[id]=goal switch
            {
                DailyGoal.MineBlocks=>Pickaxe(1),
                DailyGoal.MineOre=>ResourceIcon(BlockKind.Copper),
                DailyGoal.MineResource=>ResourceIcon(BlockKind.Iron),
                DailyGoal.FinishRuns=>SlateIcons.Get("flag"),
                DailyGoal.ReachDepth=>SlateIcons.Get("down"),
                DailyGoal.SellCoins=>ResourceIcon(BlockKind.Gold),
                DailyGoal.Repair=>Block(BlockKind.Workbench,0),
                DailyGoal.Detonate=>Block(BlockKind.Tnt,0),
                DailyGoal.Chest=>Chest(),
                DailyGoal.Structure=>Block(BlockKind.MossyCobblestone,0),
                DailyGoal.Obsidian=>ResourceIcon(BlockKind.Obsidian),
                DailyGoal.Seal=>Block(BlockKind.Spawner,0),
                DailyGoal.Travel=>SlateIcons.Get("map"),
                DailyGoal.Dash=>SlateIcons.Get("arrow"),
                DailyGoal.Plunge=>Relic(6),
                DailyGoal.Strong=>SlateIcons.Get("spark"),
                DailyGoal.Variety=>ResourceIcon(BlockKind.Amethyst),
                DailyGoal.Value=>ResourceIcon(BlockKind.Diamond),
                DailyGoal.Equipped=>Relic(0),
                _=>ResourceIcon(BlockKind.Deepstone)
            };
        }
    }
}
