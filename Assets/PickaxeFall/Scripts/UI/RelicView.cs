using UnityEngine;
using UnityEngine.UIElements;
namespace PickaxeFall
{
    public static class RelicCatalog
    {
        static readonly string[] Ru={"Пружинный сердечник","Направляющая","Магнитная катушка","Каменное сердце","Расколотая звезда","Песочные часы","Буровой наконечник","Солнечный диск","Перо странника","Монета старателя","Сердце вулкана","Ледяное ядро","Проклятая рукоять","Печать возрождения","Осколок души"};
        static readonly string[] En={"Spring core","Guide rail","Magnetic coil","Stone heart","Broken star","Hourglass","Drill bit","Sun disc","Wanderer's feather","Prospector's coin","Volcanic heart","Ice core","Cursed handle","Seal of rebirth","Soul fragment"};
        public static string Name(int id)=>L.P(Ru[id],En[id]);
        public static string Drawback(int id)=>id switch{
            0=>L.P("Урон −5%","Damage −5%"),1=>L.P("Цена рывка +10%","Dash cost +10%"),2=>L.P("Прочность −8%","Durability −8%"),
            3=>L.P("Урон руде −10%","Ore damage −10%"),5 or 11=>L.P("Восстановление энергии −10%","Energy regeneration −10%"),
            6=>L.P("Цена пробоя +10%","Plunge cost +10%"),7=>L.P("Ниже 30% прочности урон −10%","Below 30% durability damage −10%"),
            8=>L.P("Отскок −10%","Bounce −10%"),10=>L.P("Износ в лаве +15%","Lava wear +15%"),
            12=>L.P("Прочность −20%","Durability −20%"),13=>L.P("Прочность −15%","Durability −15%"),_=>""};
        public static string Effect(int id,int rank)
        {
            float k=.75f+rank*.25f;
            return id switch{
                0=>L.P("Сила отскока +","Bounce +")+20*k+"%",
                1=>L.P("Скорость рывка +","Dash speed +")+20*k+"%",
                2=>L.P("Соседняя руда за каждые ","Adjacent ore every ")+(6-rank)+L.P(" блоков руды"," ore blocks"),
                3=>L.P("За 30 камня защита +","Shield per 30 stone +")+(rank+2),
                4=>L.P("Каждый 10-й сильный удар по площади ","Every 10th strong hit splashes ")+50*k+"%",
                5=>L.P("После сундука энергия ×2 на ","Double recharge after chests for ")+5*k+L.P(" с"," s"),
                6=>L.P("Каждый третий пробой +","Every third plunge +")+rank+L.P(" бл."," blocks"),
                7=>L.P("Выше 70% прочности урон +","Above 70% durability damage +")+25*k+"%",
                8=>L.P("Поворот +","Steering +")+10*k+"°",
                9=>L.P("Первая руда каждого вида ×","First of each ore ×")+(1+rank),
                10=>L.P("После лавы урон на 4 с +","Damage for 4 s after lava +")+40*k+"%",
                11=>L.P("Защита от лавы ","Lava immunity ")+3*k+L.P(" с"," s"),
                12=>L.P("Урон +","Damage +")+25*k+"%",
                13=>L.P("Одно возрождение с ","One revive at ")+10*k+"%",
                _=>L.P("Взрыв при поломке, радиус ","Break blast radius ")+2*k};
        }
    }
    public sealed partial class GameHud
    {
        void OpenRelics(int id=-1)
        {
            if(!game.CanTrade)return;
            var p=game.Economy.Profile;var r=p.relics;
            var card=OpenModal(L.P("Реликвии","Relics"));
            Text(card,L.P("Осколки · ","Shards · ")+r.shards+"     "+L.P("Ячейки · ур. 2 / 5 / 8","Slots · lv. 2 / 5 / 8"),"description");
            var row=Box(card,"tier-selector");
            for(int i=0;i<3;i++)
            {
                int item=r.slots[i];
                var slot=Button(row,item<0?(i<RelicState.Capacity(p.profileLevel)?"+":"—"):"",()=>OpenRelics(item),"stone-button tier-button");
                if(item>=0)Icon(slot,PixelArt.Relic(item),"tier-icon");
            }
            if(id>=0&&r.ranks[id]>0)
            {
                int rank=r.ranks[id];
                BoldText(card,RelicCatalog.Name(id)+" · "+rank+"/3","title");
                Icon(card,PixelArt.Relic(id),"mineral-art mineral-large");
                Text(card,RelicCatalog.Effect(id,rank),"description cost-enough");
                Text(card,RelicCatalog.Drawback(id),"description cost-short");
                void Change(bool upgrade)
                {
                    if(game.Economy.ChangeRelic(id,upgrade)){game.Audio?.Play("skill");Refresh();OpenRelics(id);}
                    else Toast(L.P("Проверь уровень, ресурсы и свободные места","Check level, materials and slots"));
                }
                Button(card,System.Array.IndexOf(r.slots,id)>=0?L.P("СНЯТЬ","REMOVE"):L.P("НАДЕТЬ","EQUIP"),()=>Change(false),"stone-button compact-button");
                if(rank<3){
                    Text(card,"→ "+RelicCatalog.Effect(id,rank+1),"description");
                    Button(card,rank==1?L.P("УР. 3 · 12 ОСК. + 1500 МОН.","LV 3 · 12 SHARDS + 1500 COINS"):L.P("УР. 10 · 32 ОСК. + 6000 МОН.","LV 10 · 32 SHARDS + 6000 COINS"),()=>Change(true),"stone-button compact-button");
                }
            }
            for(int m=0;m<3;m++)
            {
                Text(card,WorldCatalog.Name((MapId)m),"section-label");
                var grid=Box(card,"tier-selector");
                for(int n=0;n<5;n++){
                    int key=m*5+n;
                    var tile=Button(grid,"",()=>OpenRelics(key),"stone-button tier-button");
                    Icon(tile,PixelArt.Relic(key),"tier-icon");
                    tile.EnableInClassList("mineral-unknown",r.ranks[key]==0);
                    tile.SetEnabled(r.ranks[key]>0);
                    tile.EnableInClassList("active",System.Array.IndexOf(r.slots,key)>=0);
                }
            }
            Button(card,L.P("НАЗАД","BACK"),()=>CloseModal(),"stone-button compact-button");
        }
    }
}
