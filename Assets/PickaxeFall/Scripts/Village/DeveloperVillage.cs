#if PICKAXEFALL_DEVTOOLS
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
namespace PickaxeFall
{
    public partial class GameController
    {
        public bool DeveloperBypassExpeditions {get;set;}
        public bool DeveloperVillageValue(string field,int index,long value)
        {
            if(!DeveloperUnlocked||!CanTrade)return false;
            return DeveloperEdit(p=>{
                var v=p.village;
                switch(field)
                {
                    case "chapter":v.chapter=Math.Clamp((int)value,1,7);break;
                    case "reputation":v.reputation=Math.Max(0,value);break;
                    case "signs":v.signs=Math.Max(0,value);break;
                    case "good":v.goods[Math.Clamp(index,0,10)]=Math.Max(0,value);break;
                    case "food":v.pantry=Math.Clamp(value,0,VillageCatalog.PantryCapacity(v));break;
                    case "harvest":v.harvest=Math.Clamp(value,0,VillageCatalog.HarvestCapacity(v));break;
                    case "building":
                        index=Math.Clamp(index,0,11);var b=v.buildings[index];b.level=Math.Clamp((int)value,0,3);b.constructionUntil=0;
                        if(b.level==0){b.batchActive=false;b.batchRecipe=-1;b.workRemaining=0;b.recipe=-1;}
                        var workers=Enumerable.Range(0,8).Where(i=>v.residents[i].workplace==index).ToArray();
                        foreach(var worker in workers.Skip(b.level==0?0:VillageCatalog.Workplaces(v,index)))v.residents[worker].workplace=-1;
                        break;
                    case "construction":var site=v.buildings[Math.Clamp(index,0,11)];if(site.constructionUntil>0){site.constructionUntil=0;site.level=Math.Min(3,site.level+1);}break;
                    case "batch":var batch=v.buildings[Math.Clamp(index,0,11)];if(batch.batchActive){var d=VillageCatalog.Recipes[batch.batchRecipe];if(d.output==VillageGood.Food)v.harvest+=d.count;else v.goods[(int)d.output]+=d.count;v.produced+=d.count;batch.batchActive=false;batch.batchRecipe=-1;batch.workRemaining=0;}break;
                    case "resident":index=Math.Clamp(index,0,7);v.residents[index].recruited=true;v.residents[index].workplace=-1;break;
                    case "assign":index=Math.Clamp(index,0,7);int workplace=Math.Clamp((int)value,-1,11);v.residents[index].recruited=true;if(workplace>=0&&v.buildings[workplace].level==0)throw new InvalidOperationException();if(workplace>=0)foreach(var other in v.residents.Where(r=>r.workplace==workplace))other.workplace=-1;v.residents[index].workplace=workplace;break;
                    case "reset":p.village=new VillageState();break;
                }
                v.processedAt=Platform.UtcMilliseconds;
            });
        }
        public bool DeveloperExpedition(int mission,int seed,bool challenge)
        {
            if(!DeveloperUnlocked||!CanTrade)return false;
            if(!StartExpedition(mission,challenge))return false;
            Seed=Math.Max(1,seed);World.ResetWorld(Seed);Notify();return true;
        }
    }
    public sealed partial class GameHud
    {
        void OpenDeveloperVillage()
        {
            if(!game.DeveloperUnlocked)return;var card=OpenModal("DEV · ДЕРЕВНЯ");
            foreach(var pair in new[]{(0,"ОТКРЫТЬ ДЕРЕВНЮ"),(1,"ЗАПАСЫ ДЕРЕВНИ"),(3,"СЕРЕДИНА РАЗВИТИЯ"),(2,"ВСЁ ВОССТАНОВЛЕНО")})
            {int preset=pair.Item1;Button(card,pair.Item2,()=>{game.DeveloperRestore(true);DevResult(game.DeveloperVillage(preset));},"stone-button compact-button");}
            var chapter=new IntegerField("Глава 1–7"){value=game.Economy.Profile.village.chapter};card.Add(chapter);Button(card,"ПРИМЕНИТЬ ГЛАВУ",()=>DevResult(game.DeveloperVillageValue("chapter",0,chapter.value)),"stone-button compact-button");
            var amount=new LongField("Количество"){value=100};card.Add(amount);
            foreach(var field in new[]{("reputation","РЕПУТАЦИЯ"),("signs","ЗНАКИ"),("food","ПАЙКИ"),("harvest","УРОЖАЙ")})
            {string key=field.Item1;Button(card,field.Item2,()=>DevResult(game.DeveloperVillageValue(key,0,amount.value)),"stone-button village-small");}
            var goods=new DropdownField("Изделие",VillageCatalog.Goods.ToList(),0);card.Add(goods);Button(card,"ЗАДАТЬ ЗАПАС",()=>DevResult(game.DeveloperVillageValue("good",goods.index,amount.value)),"stone-button compact-button");
            var building=new DropdownField("Постройка",VillageCatalog.Buildings.ToList(),0);card.Add(building);var level=new IntegerField("Уровень 0–3"){value=1};card.Add(level);
            Button(card,"УРОВЕНЬ ПОСТРОЙКИ",()=>DevResult(game.DeveloperVillageValue("building",building.index,level.value)),"stone-button compact-button");
            Button(card,"ЗАВЕРШИТЬ СТРОЙКУ",()=>DevResult(game.DeveloperVillageValue("construction",building.index,0)),"stone-button compact-button");Button(card,"ЗАВЕРШИТЬ ПАРТИЮ",()=>DevResult(game.DeveloperVillageValue("batch",building.index,0)),"stone-button compact-button");
            var resident=new DropdownField("Житель",VillageCatalog.ResidentNames.ToList(),0);card.Add(resident);
            Button(card,"ПРИГЛАСИТЬ / ОСВОБОДИТЬ",()=>DevResult(game.DeveloperVillageValue("resident",resident.index,0)),"stone-button compact-button");Button(card,"НАЗНАЧИТЬ В ВЫБРАННУЮ ПОСТРОЙКУ",()=>DevResult(game.DeveloperVillageValue("assign",resident.index,building.index)),"stone-button compact-button");
            var mission=new DropdownField("Экспедиция",VillageCatalog.Missions.Select(d=>(d.id+1)+". "+d.title).ToList(),0);card.Add(mission);var seed=new IntegerField("Сид"){value=8127};card.Add(seed);
            DevToggle(card,"Обход условий экспедиций",game.DeveloperBypassExpeditions,x=>game.DeveloperBypassExpeditions=x);
            var challenge=new Toggle("Сложное испытание");card.Add(challenge);
            Button(card,"ПОДГОТОВИТЬ ЭКСПЕДИЦИЮ",()=>{if(game.DeveloperExpedition(mission.index,seed.value,challenge.value)){CloseModal();SelectTab(HubTab.Mine);}else DevResult(false);},"stone-button primary");
            Button(card,"ПОВТОРИТЬ ОБУЧЕНИЕ ДЕРЕВНИ",()=>OpenVillageGuide(0),"stone-button compact-button");
            Button(card,"СБРОСИТЬ ТОЛЬКО ДЕРЕВНЮ",()=>DevConfirm("Сбросить деревню Dev-профиля?",()=>{game.DeveloperRestore(true);return game.DeveloperVillageValue("reset",0,0);}),"stone-button compact-button buy-blocked");
            Button(card,"НАЗАД",OpenDeveloper,"stone-button compact-button");
        }
    }
}
#endif
