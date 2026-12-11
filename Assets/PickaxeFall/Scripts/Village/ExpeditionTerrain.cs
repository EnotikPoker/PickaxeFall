namespace PickaxeFall
{
    // Compatibility entry points for the 0.9.1 verification tools.
    public static class ExpeditionTerrain
    {
        public static MineGenerator.Cell Sample(ExpeditionDefinition d,int seed,int x,int row,bool challenge)
            =>ExpeditionTerrain091.Sample(d,seed,x,row,challenge);
        public static bool Target(ExpeditionDefinition d,int x,int row,BlockKind kind)
            =>ExpeditionTerrain091.Target(d,x,row,kind);
    }
}
