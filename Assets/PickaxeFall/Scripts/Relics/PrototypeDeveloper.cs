#if PICKAXEFALL_DEVTOOLS
using System;
using UnityEngine;
using UnityEngine.UIElements;
namespace PickaxeFall
{
    public partial class GameController
    {
        public bool DeveloperPrototypePreset(int stage)
        {
            if(!DeveloperUnlocked||!CanTrade)return false;
            string backup=System.IO.Path.Combine(ProfileDirectory,"PrototypeBackup010","profile-v2.json");
            if(!System.IO.File.Exists(backup)&&!DeveloperRestore(true,"PrototypeBackup010"))return false;
            if(!DeveloperEdit(p=>{
                p.profileLevel=stage==0?2:stage==1?4:5;p.coins=stage==0?200:25000;
                Array.Clear(p.upgrades,0,p.upgrades.Length);Array.Fill(p.resources,0);
                foreach(var kind in ResourceInventory.Materials)p.resources[(int)kind]=stage==0?0:2000;
                if(stage==0){p.resources[(int)BlockKind.Stone]=40;p.resources[(int)BlockKind.Dirt]=20;p.resources[(int)BlockKind.Coal]=4;Array.Clear(p.lifetimeMined,0,p.lifetimeMined.Length);Array.Clear(p.discovered,0,p.discovered.Length);Array.Clear(p.mapRecords,0,p.mapRecords.Length);p.bestDepth=0;p.journal=new ProfileJournal();p.goalKind=GoalKind.None;p.goalIndex=0;}
                p.bridgeStone=stage>0?1000:0;p.bridgeIron=stage>0?50:0;p.portalObsidian=stage>0?10:0;
                Array.Fill(p.revealed,stage>0);
                p.dashUnlocked=p.plungeUnlocked=stage>0;p.villageHints=true;p.relics=new RelicState();p.departure=new();p.village=new VillageState();
                if(stage==2)foreach(var key in Progression.Keys)p.upgrades[key.Index]=Progression.MaxLevel(key.Kind);
            }))return false;
            if(!Economy.TryStartVillage())return false;
            if(stage>0&&!DeveloperEdit(p=>{
                var v=p.village;v.guideStep=5;v.chapter=stage==1?4:7;v.reputation=1000;v.signs=500;
                for(int i=0;i<12;i++)v.buildings[i].level=stage==1?2:3;
                foreach(var resident in v.residents)resident.recruited=true;
                Array.Fill(v.goods,80);v.pantry=VillageCatalog.PantryCapacity(v);Array.Fill(v.missions,true);
                for(int i=0;i<3;i++){p.relics.Grant(i,stage==1?1:8);p.relics.levels[i]=stage==1?1:3;p.relics.equipped[i]=i;}
            }))return false;
            NewRun();SelectHubTab(HubTab.Village);return true;
        }
        public bool DeveloperGrantRelics(int id,int count)
        {
            if(!DeveloperUnlocked||!CanTrade||id<0||id>=3||count<1||count>100)return false;
            bool ok=DeveloperEdit(p=>p.relics.Grant(id,count));if(ok)ResetRunRelics();return ok;
        }
    }
    public sealed partial class GameHud
    {
        void OpenPrototypeTools()
        {
            if(!game.DeveloperUnlocked)return;
            var card=OpenModal("DEV · ПРОТОТИП 0.10.0");
            Text(card,L.T("Тестовое приложение. Перед готовым состоянием сохраняется копия Dev-профиля."),"description");
            foreach(var pair in new[]{(0,"НАЧАЛО"),(1,"СЕРЕДИНА"),(2,"ПОЛНАЯ ПРОКАЧКА")})
            {int stage=pair.Item1;Button(card,pair.Item2,()=>{if(game.DeveloperPrototypePreset(stage))CloseModal();else DevResult(false);},"stone-button compact-button");}
            Button(card,"ВОССТАНОВИТЬ КОПИЮ",()=>{DevResult(game.DeveloperRestore(false,"PrototypeBackup010"));CloseModal();},"stone-button compact-button");
            BoldText(card,L.T("Реликвии"),"section-label");
            var relic=new DropdownField(new(){L.T(RelicCatalog.Names[0]),L.T(RelicCatalog.Names[1]),L.T(RelicCatalog.Names[2])},0);card.Add(relic);
            var count=new IntegerField("Экземпляров"){value=3};card.Add(count);
            Button(card,"ВЫДАТЬ РЕЛИКВИИ",()=>DevResult(game.DeveloperGrantRelics(relic.index,Math.Clamp(count.value,1,100))),"stone-button compact-button");
            Button(card,"СНАРЯЖЕНИЕ",()=>OpenRelics(),"stone-button compact-button");
            BoldText(card,L.T("Новые экспедиции"),"section-label");
            var seed=new IntegerField("Сид (0 — новый)"){value=0};card.Add(seed);
            foreach(int id in ExpeditionPrototype.Missions)
            {
                int mission=id;var d=ExpeditionPrototype.Definition(id,2);
                Button(card,(id+1)+". "+L.T(d.title),()=>{
                    game.DeveloperBypassExpeditions=true;
                    if(!game.Economy.Profile.village.started&&!game.DeveloperVillage(0)){DevResult(false);return;}
                    int actual=seed.value==0?new System.Random().Next(1,int.MaxValue):Math.Max(1,seed.value);
                    if(game.DeveloperExpedition(mission,actual,false)){CloseModal();SelectTab(HubTab.Mine);}else DevResult(false);
                },"stone-button compact-button");
            }
            DevToggle(card,"Боковой тайник в следующем обычном спуске",game.DeveloperSideCache,v=>game.DeveloperSideCache=v);
            Button(card,"НОВАЯ ОБЫЧНАЯ ШАХТА",()=>{game.NewRun();CloseModal();},"stone-button compact-button");
            Button(card,"НАЗАД",OpenDeveloper,"stone-button compact-button");
        }
    }
}
#endif
