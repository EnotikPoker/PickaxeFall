using System;

namespace PickaxeFall
{
    public static class MineralCatalog
    {
        public static bool Found(PlayerProfile profile, BlockKind kind) => profile.discovered[(int)kind] ||
            profile.resources[(int)kind] > 0 || profile.lifetimeMined[(int)kind] > 0;
        public static bool InMap(BlockKind kind, MapId map)
        {
            if (!ResourceInventory.IsResource(kind)) return false;
            if (kind == BlockKind.Obsidian) return map != MapId.Nether;
            if (kind == BlockKind.Copper || kind == BlockKind.Gold || kind == BlockKind.Amethyst) return map != MapId.Nether;
            if (kind >= BlockKind.Netherrack) return map == MapId.Nether;
            if (kind >= BlockKind.Sand && kind <= BlockKind.SmokyQuartz) return map == MapId.Desert;
            return map == MapId.Mine;
        }
        public static string Location(BlockKind kind, MapId map) => kind switch
        {
            BlockKind.Obsidian => L.T("Там, где вода встретилась с лавой."),
            BlockKind.Amethyst when map == MapId.Mine => L.T("В редких полых жеодах под землёй."),
            BlockKind.Dirt or BlockKind.Sand => L.T("У поверхности."),
            BlockKind.Stone => L.T("Каменный слой обычной шахты."),
            BlockKind.Deepstone or BlockKind.Emerald or BlockKind.Lapis or BlockKind.Redstone => L.T("Глубинносланцевый слой обычной шахты."),
            BlockKind.Sandstone or BlockKind.Copper or BlockKind.Malachite or BlockKind.Turquoise when map == MapId.Desert => L.T("Песчаниковый слой пустыни."),
            BlockKind.DarkQuartzite or BlockKind.Garnet or BlockKind.SmokyQuartz or BlockKind.Amethyst when map == MapId.Desert => L.T("Тёмный кварцит в глубине пустыни."),
            BlockKind.Gold when map == MapId.Desert => L.T("Оба каменных слоя пустыни; в тёмном кварците чаще."),
            BlockKind.Netherrack or BlockKind.Sulfur => L.T("Верхний слой ада, среди незерака."),
            BlockKind.Quartz => L.T("Незерак и базальт в аду."),
            BlockKind.Basalt or BlockKind.Cinnabar => L.T("Базальтовый слой ада."),
            BlockKind.FireOpal => L.T("Базальт и чернит в аду."),
            BlockKind.Blackstone or BlockKind.AncientDebris or BlockKind.SoulCrystal => L.T("Чернит в глубине ада."),
            _ => L.T("Жилы в обычной шахте; более ценные руды встречаются глубже.")
        };
        public static string Note(BlockKind kind) => kind switch
        {
            BlockKind.Dirt => L.T("В горсти земли есть крошки камня, остатки растений, вода и даже воздух."),
            BlockKind.Stone => L.T("Строишь мост в пустыню? Для него годится и камень из стен комнаты со спавнером."),
            BlockKind.Coal => L.T("Когда-то на месте угольных пластов росли болотные леса."),
            BlockKind.Copper => L.T("Медь так хорошо проводит ток, что из неё делают провода для домов."),
            BlockKind.Iron => L.T("Из железа и углерода делают сталь. Из неё получаются и рельсы, и вагонетки."),
            BlockKind.Gold => L.T("Внутри телефона есть немного золота. Оно защищает контакты от коррозии."),
            BlockKind.Diamond => L.T("Алмаз состоит из углерода, как и графит в карандаше. Разница в том, как соединены атомы."),
            BlockKind.Deepstone => L.T("Среди этих тёмных блоков прячутся изумруды и жилы красной пыли."),
            BlockKind.Emerald => L.T("Изумруд и голубой аквамарин — две разновидности одного минерала, берилла."),
            BlockKind.Lapis => L.T("Золотистые точки в лазурите часто оказываются крошечными кристаллами пирита."),
            BlockKind.Redstone => L.T("Коснись жилы, и она вспыхнет. Если свет доберётся до динамита, жди взрыва!"),
            BlockKind.Amethyst => L.T("Аметист — фиолетовый кварц. Иногда его кристаллы выстилают целую полость в камне."),
            BlockKind.Obsidian => L.T("Это вулканическое стекло. Оно образуется, когда лава остывает быстрее, чем успевают вырасти кристаллы."),
            BlockKind.Sand => L.T("Из чистого кварцевого песка делают стекло для окон."),
            BlockKind.Sandstone => L.T("Если присмотреться, в песчанике можно разглядеть отдельные песчинки."),
            BlockKind.DarkQuartzite => L.T("При сильном нагреве и давлении песчаник превращается в кварцит."),
            BlockKind.Malachite => L.T("На срезе малахита видны зелёные полосы, похожие на кольца дерева."),
            BlockKind.Turquoise => L.T("Этот камень часто образуется в засушливых местах. Для его роста нужна вода с растворённой медью."),
            BlockKind.Garnet => L.T("Бывают гранаты цвета апельсина и даже свежей травы."),
            BlockKind.SmokyQuartz => L.T("Кварц темнеет под действием природного излучения горных пород. В рецептах нужен именно дымчатый кварц."),
            BlockKind.Netherrack => L.T("В этом красном камне есть и кварц, и сера. Оба можно найти уже у входа в ад."),
            BlockKind.Basalt => L.T("Когда базальтовая лава застывает под водой, она может образовать округлые «подушки»."),
            BlockKind.Blackstone => L.T("За древними обломками и кристаллами душ придётся спуститься до чернита."),
            BlockKind.Quartz => L.T("У кристалла кварца часто шесть граней по бокам. В рецептах это отдельный ресурс от дымчатого кварца."),
            BlockKind.Sulfur => L.T("У чистой серы ярко-жёлтые кристаллы. Их можно встретить у вулканов."),
            BlockKind.Cinnabar => L.T("Из киновари когда-то делали ярко-красную краску. В этом минерале есть ртуть."),
            BlockKind.FireOpal => L.T("Огненный опал получил имя за тёплый цвет — от жёлтого до красного."),
            BlockKind.AncientDebris => L.T("Ищи в глубине ада. Даже в черните древние обломки встречаются реже алмазов в шахте."),
            BlockKind.SoulCrystal => L.T("Самая редкая находка в черните. Смотри, где среди тёмных блоков мелькнёт голубая искра."),
            _ => string.Empty
        };
        public static long TotalMined(PlayerProfile profile)
        {
            long total = 0;
            foreach (var kind in ResourceInventory.Materials) total = ProfileJournal.Add(total, profile.lifetimeMined[(int)kind]);
            return total;
        }
        public static int FoundCount(PlayerProfile profile)
        {
            int count = 0;
            foreach (var kind in ResourceInventory.Materials) if (Found(profile, kind)) count++;
            return count;
        }
    }
}
