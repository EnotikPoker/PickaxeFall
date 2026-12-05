using System;
using System.Linq;

namespace PickaxeFall
{
    public sealed class VillageCost
    {
        public long coins, signs;
        public readonly long[] raw = new long[ResourceInventory.SlotCount], goods = new long[11];
        public VillageCost Raw(BlockKind kind, long count) { raw[(int)kind] += count; return this; }
        public VillageCost Good(VillageGood kind, long count) { goods[(int)kind] += count; return this; }
    }
    public sealed class VillageRecipe
    {
        public readonly string title;
        public readonly VillageBuilding building;
        public readonly VillageGood output;
        public readonly int count, seconds, level, chapter;
        public readonly VillageCost cost;
        public VillageRecipe(string title, VillageBuilding building, VillageGood output, int count, int seconds, int level, int chapter, VillageCost cost)
        { this.title = title; this.building = building; this.output = output; this.count = count; this.seconds = seconds; this.level = level; this.chapter = chapter; this.cost = cost; }
    }
    public sealed class ExpeditionDefinition
    {
        public int id, chapter, tier, depth, target;
        public string title, story;
        public MapId map;
        public ExpeditionGoal goal;
        public BlockKind sample;
    }
    // Definitions are separate from simulation and saved progress. Values here
    // are the only authored rules used by the UI, player and balance workers.
    public static class VillageCatalog
    {
        public static readonly string[] Buildings = { "Площадь общины", "Дом у колодца", "Дом у ручья", "Ферма", "Склад", "Кухня и кладовая", "Дом лесника", "Каменная мастерская", "Кузница", "Ремесленная мастерская", "Торговая площадь", "Дом исследователя" };
        public static readonly string[] MapLabels = { "Площадь", "Дом I", "Дом II", "Ферма", "Склад", "Кухня", "Лесник", "Камень", "Кузница", "Ремесло", "Рынок", "Архив" };
        public static readonly string[] Goods = { "Продукты", "Древесина", "Строительные детали", "Железные слитки", "Медные заготовки", "Стекло", "Инструменты", "Точные детали", "Усиленные обмотки", "Термозащита", "Походный рацион" };
        public static readonly string[] Chapters = { "Первые огни", "Свой дом", "Работа металла", "Дорога через пески", "Жаркая работа", "Живая община", "Поселение восстановлено" };
        public static readonly int[] BuildingChapter = { 1, 1, 2, 1, 1, 3, 2, 2, 3, 3, 4, 1 };
        public static readonly string[] ResidentNames = { "Илья", "Марта", "Тимофей", "Вера", "Борис", "Ника", "Лев", "Ася" };
        public static readonly string[] Professions = { "Строитель", "Фермер", "Лесник", "Каменщица", "Кузнец", "Повар", "Мастер", "Исследователь" };
        public static readonly int[] ResidentChapter = { 1, 1, 2, 2, 3, 4, 5, 6 }, ResidentMission = { -1, -1, 4, 6, 8, 12, 16, 20 };
        public static readonly int[] ResidentSigns = { 0, 0, 6, 8, 12, 16, 20, 24 };
        public static readonly VillageBuilding[] Specialty = { VillageBuilding.Workshop, VillageBuilding.Farm, VillageBuilding.Forester, VillageBuilding.Mason, VillageBuilding.Forge, VillageBuilding.Kitchen, VillageBuilding.Workshop, VillageBuilding.Explorer };
        public static readonly string[] ResidentStories = {
            "Илья нашёл эту поляну первым. Теперь мечтает снова услышать здесь голоса.",
            "Марта привезла семена из старого сада. Говорит, хорошая земля не должна пустовать.",
            "Тимофей знает каждую тропу в лесу. Ему нужен дом, а деревне — древесина.",
            "Вера оставила инструменты в обвалившейся выработке. Помоги вернуть их — и она останется.",
            "Борис узнаёт старую кузницу по звону наковальни. Осталось вернуть ей огонь.",
            "Ника собирает рецепты в потрёпанной тетради. Для большой кухни в ней ещё много места.",
            "Лев умеет работать с хрупким стеклом и редкими камнями. Его ящик затерялся под землёй.",
            "Ася искала историю этого поселения. Теперь хочет написать её продолжение вместе с вами." };
        public static readonly long[] ReputationGates = { 0, 40, 120, 260, 480, 800 };
        public static readonly long[] GoodValue = { 5, 4, 18, 70, 55, 35, 180, 450, 160, 250, 100 };
        public static readonly VillageRecipe[] Recipes = {
            new("Урожай",VillageBuilding.Farm,VillageGood.Food,8,600,1,1,new()),
            new("Заготовка древесины",VillageBuilding.Forester,VillageGood.Timber,6,300,1,2,new()),
            new("Каменные детали",VillageBuilding.Mason,VillageGood.Masonry,4,240,1,2,new VillageCost().Raw(BlockKind.Stone,12)),
            new("Железные слитки",VillageBuilding.Forge,VillageGood.IronBar,2,240,1,3,new VillageCost().Raw(BlockKind.Iron,6).Raw(BlockKind.Coal,2)),
            new("Медные заготовки",VillageBuilding.Forge,VillageGood.CopperPart,2,300,1,3,new VillageCost().Raw(BlockKind.Copper,8).Raw(BlockKind.Coal,2)),
            new("Стекло",VillageBuilding.Workshop,VillageGood.Glass,3,360,2,4,new VillageCost().Raw(BlockKind.Sand,12).Raw(BlockKind.Coal,2)),
            new("Рабочие инструменты",VillageBuilding.Workshop,VillageGood.Tools,2,480,1,3,new VillageCost().Good(VillageGood.Timber,4).Good(VillageGood.IronBar,2).Good(VillageGood.CopperPart,2)),
            new("Точные детали",VillageBuilding.Workshop,VillageGood.FineParts,2,720,3,5,new VillageCost().Good(VillageGood.Glass,2).Good(VillageGood.IronBar,2).Raw(BlockKind.Quartz,4).Raw(BlockKind.Amethyst,1)),
            new("Усиленные обмотки",VillageBuilding.Workshop,VillageGood.Wraps,1,360,1,3,new VillageCost().Good(VillageGood.Timber,3).Good(VillageGood.CopperPart,1)),
            new("Термозащита",VillageBuilding.Workshop,VillageGood.Insulation,1,540,2,4,new VillageCost().Good(VillageGood.Glass,2).Good(VillageGood.Masonry,2).Raw(BlockKind.SmokyQuartz,1)),
            new("Походный рацион",VillageBuilding.Kitchen,VillageGood.TravelMeal,2,300,1,3,new VillageCost().Good(VillageGood.Food,6).Good(VillageGood.Timber,1)),
            new("Песчаниковые детали",VillageBuilding.Mason,VillageGood.Masonry,8,300,2,4,new VillageCost().Raw(BlockKind.Sandstone,15).Raw(BlockKind.Malachite,1)),
            new("Огнеупорные детали",VillageBuilding.Mason,VillageGood.Masonry,12,360,3,5,new VillageCost().Raw(BlockKind.Basalt,12).Raw(BlockKind.Sulfur,2)),
            new("Оптические приборы",VillageBuilding.Explorer,VillageGood.FineParts,3,900,2,5,new VillageCost().Good(VillageGood.Glass,4).Good(VillageGood.Tools,1).Raw(BlockKind.FireOpal,1))
        };
        public static readonly ExpeditionDefinition[] Missions = CreateMissions();
        public static int Level(VillageState v, VillageBuilding kind) => v.buildings[(int)kind].level;
        public static int Housing(VillageState v) => Math.Max(2, Beds(Level(v,VillageBuilding.Home)) + Beds(Level(v,VillageBuilding.SecondHome)));
        static int Beds(int level) => level == 0 ? 0 : level == 1 ? 1 : level == 2 ? 2 : 4;
        public static long PantryCapacity(VillageState v) => new long[] { 18, 36, 240, 576 }[Level(v,VillageBuilding.Kitchen)];
        public static long StorageCapacity(VillageState v) => new long[] { 24, 80, 240, 720 }[Level(v,VillageBuilding.Warehouse)];
        public static long HarvestCapacity(VillageState v) => new long[] { 0, 96, 288, 576 }[Level(v,VillageBuilding.Farm)];
        public static int Workplaces(VillageState v, int building) => v.buildings[building].level >= 3 ? 2 : 1;
        public static bool RecipeAvailable(PlayerProfile p, int index) => index >= 0 && index < Recipes.Length && Recipes[index].chapter <= p.village.chapter && Level(p.village,Recipes[index].building) >= Recipes[index].level &&
            (Recipes[index].chapter < 4 || WorldCatalog.Open(p,MapId.Desert)) && (Recipes[index].chapter < 5 || WorldCatalog.Open(p,MapId.Nether)) &&
            (Recipes[index].output < VillageGood.Wraps || p.village.blueprints[(int)Recipes[index].output-(int)VillageGood.Wraps]);
        public static VillageCost BuildCost(VillageState v, int index)
        {
            int level = v.buildings[index].level + 1, chapter = BuildingChapter[index];
            int n = level * level;
            var cost = new VillageCost { coins = index is 1 or 3 && level == 1 ? 0 : (long)(35 + index * 12) * n * Math.Max(1,chapter-1) };
            cost.Raw(BlockKind.Stone,(20+index*4)*n).Raw(BlockKind.Dirt,8*n);
            bool bootstrapForester=index==(int)VillageBuilding.Forester&&level==1;
            if(!bootstrapForester)cost.Good(VillageGood.Timber,(index < 5 ? 3 : 6)*n);
            if (!bootstrapForester && ((chapter >= 2 && index != (int)VillageBuilding.Mason) || level >= 2)) cost.Good(VillageGood.Masonry,4*n);
            if ((chapter >= 3 && index != (int)VillageBuilding.Forge) || level >= 3) cost.Raw(BlockKind.Iron,4*n).Good(VillageGood.IronBar,2*n);
            if (chapter >= 4) cost.Raw(BlockKind.Sandstone,30*n).Raw(BlockKind.Turquoise,2*n).Good(VillageGood.Glass,2*n);
            if (chapter >= 5) cost.Raw(BlockKind.Basalt,25*n).Raw(BlockKind.Cinnabar,2*n).Good(VillageGood.FineParts,2*n);
            if(level>=2 && BuildChapter(v,index)>=3 && index!=(int)VillageBuilding.Workshop && index!=(int)VillageBuilding.Forge)
                cost.Good(VillageGood.Tools,level==2?2:6);
            if(level==3 && BuildChapter(v,index)>=5)
            {
                cost.Raw(BlockKind.Basalt,12+index).Raw(BlockKind.Sulfur,2);
                if(index!=(int)VillageBuilding.Workshop && index!=(int)VillageBuilding.Explorer)
                    cost.Good(VillageGood.FineParts,4);
            }
            return cost;
        }
        public static int BuildChapter(VillageState v,int index) => Math.Max(BuildingChapter[index], v.buildings[index].level == 0 ? 1 : v.buildings[index].level == 1 ? (index is 1 or 2 ? 2 : 3) : (index==(int)VillageBuilding.Home?3:5));
        // Restoration gets progressively more demanding without adding long
        // construction timers. Later chapters use the earlier production chains.
        public static VillageBuilding[] ChapterBuildings(int chapter) => chapter switch {
            1 => new[]{VillageBuilding.Home,VillageBuilding.Farm,VillageBuilding.Warehouse},
            2 => new[]{VillageBuilding.Forester,VillageBuilding.Mason,VillageBuilding.Home,VillageBuilding.SecondHome},
            3 => new[]{VillageBuilding.Forge,VillageBuilding.Workshop,VillageBuilding.Kitchen,VillageBuilding.Farm,VillageBuilding.Warehouse,VillageBuilding.Mason,VillageBuilding.Home},
            4 => new[]{VillageBuilding.Market,VillageBuilding.Forge,VillageBuilding.Workshop,VillageBuilding.Kitchen},
            5 => new[]{VillageBuilding.Explorer,VillageBuilding.Home,VillageBuilding.SecondHome,VillageBuilding.Forester,VillageBuilding.Warehouse},
            _ => Enum.GetValues(typeof(VillageBuilding)).Cast<VillageBuilding>().ToArray() };
        public static int ChapterBuildingLevel(int chapter,VillageBuilding building) => chapter switch {
            2 when building is VillageBuilding.Home or VillageBuilding.SecondHome => 2,
            3 when building==VillageBuilding.Home => 3,
            3 when building is VillageBuilding.Farm or VillageBuilding.Warehouse or VillageBuilding.Mason => 2,
            4 when building!=VillageBuilding.Market => 2,
            5 when building!=VillageBuilding.Explorer => 3,
            6 => 3,
            _=>1 };
        public static long ReputationReward(int chapter) => new long[]{8,12,18,25,35,50}[chapter-1];
        public static long SignsReward(int chapter) => new long[]{2,3,4,5,6,8}[chapter-1];
        static ExpeditionDefinition[] CreateMissions()
        {
            string[][] titles = {
                new[]{"Старая тропа","Ящик с семенами","Первые образцы","Погреб под площадью"},
                new[]{"Лесная выработка","Потерянный топор","Камень для домов","Мастерская Веры"},
                new[]{"Дорога к наковальне","Кузнечные мехи","Железная проба","Завал у горна"},
                new[]{"Засыпанный колодец","Тетрадь Ники","Песчаная проба","Подземный склад"},
                new[]{"Горячий проход","Ящик мастера","Базальтовая проба","Сломанный прибор"},
                new[]{"Следы исследователя","Знак старой общины","Последние образцы","Свет под площадью"}
            };
            return Enumerable.Range(0,24).Select(id => {
                int chapter=id/4+1, type=id%4;
                return new ExpeditionDefinition { id=id,chapter=chapter,title=titles[chapter-1][type],goal=(ExpeditionGoal)type,
                    tier=new[]{1,1,3,3,4,4}[chapter-1],map=chapter<=3||chapter==6?MapId.Mine:chapter==4?MapId.Desert:MapId.Nether,
                    depth=new[]{12,20,30,38,45,55}[chapter-1]+type*3,target=type==2?8+chapter*2:type==3?8+chapter:1,
                    sample=new[]{BlockKind.Coal,BlockKind.Stone,BlockKind.Iron,BlockKind.Copper,BlockKind.Basalt,BlockKind.Amethyst}[chapter-1],
                    story=type switch {0=>"Найди проход к старым постройкам.",1=>"Верни оставленные здесь вещи. Они пригодятся в деревне.",2=>"Собери образцы, чтобы мастер мог начать работу.",_=>"Разбери отмеченный завал и открой дорогу дальше."} };
            }).ToArray();
        }
    }
}
