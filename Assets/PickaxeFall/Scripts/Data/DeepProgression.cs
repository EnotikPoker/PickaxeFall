namespace PickaxeFall
{
    static class DeepProgression
    {
        static readonly string[] Ru={"Геолог","Золотая лихорадка","Старатель","Манёвренность","Попутный ветер","Точный пробой","Сапёр","Обсидиановый бур","Археолог","Мастер ремонта","Коллекционер","Первый удар"};
        static readonly string[] En={"Geologist","Gold rush","Prospector","Steering","Tailwind","Precision plunge","Sapper","Obsidian drill","Archaeologist","Master mechanic","Collector","First strike"};
        static readonly string[] Help={"Шанс добыть ещё одну редкую руду.","Золото продаётся дороже.","Шанс добыть ещё одну обычную руду.","Увеличивает угол поворота при удержании.","Продлевает боковой рывок.","Сохраняет боковую скорость при пробое.","Шанс добыть ещё одну руду при взрыве.","Больше урона обсидиану.","Повышает исходный шанс реликвии в сундуке.","Верстак даёт защиту от износа. Она не складывается.","Больше осколков за дубликаты.","Первые пять ударов каждой кирки сильнее."};
        static readonly string[] HelpEn={"Chance for extra rare ore.","Sell gold for more.","Chance for extra common ore.","Turn further while holding.","Longer sideways dashes.","Keep sideways speed when plunging.","Chance for extra ore from explosions.","More damage to obsidian.","Relative increase to chest relic odds.","Workbenches grant a wear shield. Does not stack.","More shards from duplicates.","Boost the first five hits of each pickaxe."};
        public static string Name(UpgradeKind kind,bool help=false)
        {
            int i=(int)kind-21;
            return help?L.P(Help[i],HelpEn[i]):L.P(Ru[i],En[i]);
        }
        public static bool Rare(BlockKind k)=>k is BlockKind.Diamond or BlockKind.Emerald or BlockKind.Amethyst or BlockKind.AmethystCluster or BlockKind.Garnet or BlockKind.SmokyQuartz or BlockKind.FireOpal or BlockKind.AncientDebris or BlockKind.SoulCrystal;
        public static long Total(PlayerProfile p)
        {
            long sum=0;
            foreach(long n in p.lifetimeMined)sum=ProfileJournal.Add(sum,n);
            return sum;
        }
    }
}
