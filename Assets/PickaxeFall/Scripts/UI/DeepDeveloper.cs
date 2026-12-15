#if PICKAXEFALL_DEVTOOLS
using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Collections.Generic;
namespace PickaxeFall
{
    public sealed partial class GameHud
    {
        void DeepDeveloper()
        {
            if(!game.DeveloperUnlocked)return;
            var card=OpenModal("Dev · 0.8.8");
            void Add(string name,Action action)=>Button(card,name,action,"stone-button compact-button");
            void Change(Action<PlayerProfile> change)=>DevResult(game.DeveloperEdit(change));
            var rank=new IntegerField("Ранг"){value=3};card.Add(rank);
            Add("ВЫДАТЬ ВСЕ РЕЛИКВИИ",()=>Change(p=>Array.Fill(p.relics.ranks,Mathf.Clamp(rank.value,1,3))));
            Add("+100 ОСКОЛКОВ",()=>Change(p=>p.relics.shards+=100));
            Add("ГАРАНТИЯ В СЛЕДУЮЩЕМ СУНДУКЕ",()=>Change(p=>p.relics.misses=9));
            Add("ЗАВЕРШИТЬ ЗАДАНИЯ",()=>Change(p=>{foreach(var t in p.journal.tasks)t.progress=t.target;}));
            Add("СБРОСИТЬ ЗАДАНИЯ",()=>Change(p=>{p.journal.day=-1;DailyTasks.Ensure(p,game.Platform.UtcMilliseconds);}));
            Add("СБРОСИТЬ РЕЛИКВИИ",()=>DevConfirm("Очистить коллекцию?",()=>game.DeveloperEdit(p=>p.relics=new RelicState())));
            var speed=new FloatField("Скорость кольца"){value=1};card.Add(speed);
            var width=new FloatField("Ширина трещины"){value=1};card.Add(width);
            Add("ТРИ ПЕЧАТИ",()=>{
                game.SealSpeed=Mathf.Clamp(speed.value,.25f,3);
                game.SealWidth=Mathf.Clamp(width.value,.25f,3);
                CloseModal();game.DeveloperScene(2);
            });
            var rooms=new DropdownField("Комната",new List<string>{"Мастерская","Хранилище","Гробница","Кристаллы","Кузница","Алтарь","Тайник"},0);
            card.Add(rooms);
            Add("ПОКАЗАТЬ СТРУКТУРУ",()=>{CloseModal();game.DeveloperFeature(rooms.index,false);});
            var lakes=new DropdownField("Озеро",new List<string>{"Чаша","Склон","Расщелина","Пещера","Сдвоенное","Остров"},0);
            card.Add(lakes);
            Add("ПОКАЗАТЬ ОЗЕРО",()=>{CloseModal();game.DeveloperFeature(lakes.index,true);});
            Add("ЗАСТРЕВАНИЕ · 91 М",()=>{CloseModal();game.DeveloperCorner();});
            var rarity=new DropdownField("Награда",new List<string>{"Камень","Руда","Алмаз","Дубликат","Реликвия"},0);
            card.Add(rarity);
            Add("ПРЕДПРОСМОТР СУНДУКА",()=>{
                CloseModal();if(game.Paused)game.TogglePause();
                int n=rarity.index;
                game.Present(new ChestPresentation(new[]{new LootStack(n==0?BlockKind.Stone:n==1?BlockKind.Iron:BlockKind.Diamond,4)},n<3?-1:3,n==3?4:0,false,false));
            });
            Add("НАЗАД",OpenDeveloper);
        }
    }
    public partial class GameController
    {
        [NonSerialized] public float SealSpeed=1,SealWidth=1;
        public void DeveloperFeature(int type,bool lake)
        {
            if(!DeveloperUnlocked)return;
            MapId map=lake||type==6?MapId.Mine:(MapId)(type/2);
            var rules=Instantiate(ShopBalance);rules.map=map;
            try
            {
                for(int seed=1;seed<4096;seed++)
                {
                    var g=new MineGenerator(rules,seed);
                    if(lake&&g.LakeShape(2)!=type)continue;
                    for(int row=69;row<120;row++)
                    {
                        var room=g.RoomAt(0,row);
                        if(lake?row<75||!g.TryLakeCell(0,row,out byte k)||k!=(byte)BlockKind.Water&&k!=(byte)BlockKind.Lava:
                            room==null||room.type!=type||room.row!=row||Mathf.Abs(room.x)>2)continue;
                        DeveloperRun(map,4,1,seed,row-5);
                        return;
                    }
                }
            }
            finally{Destroy(rules);}
        }
        public void DeveloperCorner()
        {
            if(!DeveloperUnlocked)return;
            DeveloperRun(MapId.Mine,2,1,448110788,91);
            for(int x=-4;x<=0;x++)for(int row=90;row<=93;row++)World.DeveloperClear(x,row);
            World.DebugSetCell(-1,92,BlockKind.Deepstone);World.DebugSetCell(-3,92,BlockKind.Deepstone);
            World.Liquids.DebugSet(-2,92,BlockKind.Water);
            var b=Pickaxe.Body;b.position=new Vector2(-1.96767f,-91.8944f);b.rotation=252.0813f;
            b.linearVelocity=Vector2.zero;b.angularVelocity=0;Physics2D.SyncTransforms();
            cameraFollow?.SnapToTools();SaveProgress();
        }
    }
}
#endif
