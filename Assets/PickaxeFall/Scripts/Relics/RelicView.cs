using UnityEngine;
using UnityEngine.UIElements;

namespace PickaxeFall
{
    public sealed partial class GameHud
    {
        readonly Button[] relicSlots=new Button[3];
        VisualElement relicResult;Label finder;
        int relicSlot,relicItem;int relicRewardKey=-1;
        void BuildRelicSlots(VisualElement parent)
        {
            var row=Box(parent,"relic-loadout");Text(row,L.T("РЕЛИКВИИ"),"relic-eyebrow");
            for(int i=0;i<3;i++)
            {
                int slot=i;relicSlots[i]=Button(row,"+",()=>OpenRelics(slot),"stone-button relic-slot");
                relicSlots[i].name="relic-slot-"+i;
            }
            finder=Text(root,"","relic-finder");finder.pickingMode=PickingMode.Ignore;
        }
        void OpenRelics(int slot=0)
        {
            if(!game.CanTrade)return;relicSlot=slot;
            var inventory=game.Economy.Profile.relics;
            var card=OpenModal(L.T("Реликвии"));card.AddToClassList("relic-dialog");
            Text(card,L.T("Три разных предмета. Снаряжение меняется между спусками."),"description");
            var slotsRow=Box(card,"village-actions");
            for(int i=0;i<3;i++)
            {
                int selected=i;var button=Button(slotsRow,L.F("МЕСТО {0}",i+1),()=>OpenRelics(selected),"stone-button village-small");
                button.EnableInClassList("active",slot==i);
            }
            var choices=Box(card,"relic-choices");
            for(int i=0;i<RelicCatalog.Count;i++)
            {
                int item=i;var button=Button(choices,"",()=>{relicItem=item;OpenRelics(slot);},"stone-button relic-choice");
                Icon(button,RelicArt.Icon(i),"relic-art").style.unityBackgroundImageTintColor=inventory.levels[i]>0?Color.white:new Color(.13f,.18f,.18f);
                button.EnableInClassList("active",relicItem==i);
            }
            int id=relicItem,level=inventory.levels[id];var row=Box(card,"relic-card");
            var head=Box(row,"building-summary");var icon=Icon(head,RelicArt.Icon(id),"relic-art");
            if(level==0)icon.style.unityBackgroundImageTintColor=new Color(.13f,.18f,.18f);
            BoldText(head,level==0?L.T("Неизвестная реликвия"):L.T(RelicCatalog.Names[id]),"section-label");
            if(level==0)Text(row,L.T("Ищи в сундуках и выигрывай испытания спавнеров."),"description");
            else
            {
                Text(row,RelicCatalog.Description(id,level),"description");
                Text(row,L.F("Ступень {0}/3 · повторных находок: {1}",level,inventory.copies[id]),"footnote");
                bool equipped=inventory.equipped[slot]==id;
                Button(row,L.T(equipped?"СНЯТЬ":"НАДЕТЬ"),()=>{game.EquipRelic(slot,equipped?-1:id);OpenRelics(slot);},"stone-button primary");
                if(level<3)
                {
                    Text(row,L.F("Нужно экземпляров: {0}/{1} · монет: {2}",inventory.copies[id],RelicCatalog.CopiesRequired(level),RelicCatalog.CoinsRequired(level)),"description");
                    RecipeChip(row,RelicCatalog.Material(level),game.Economy.Profile.resources[(int)RelicCatalog.Material(level)],RelicCatalog.MaterialCount(level));
                    bool affordable=inventory.copies[id]>=RelicCatalog.CopiesRequired(level)&&game.Wallet>=RelicCatalog.CoinsRequired(level)&&game.Economy.Profile.resources[(int)RelicCatalog.Material(level)]>=RelicCatalog.MaterialCount(level);
                    var buy=Button(row,L.T("УЛУЧШИТЬ"),()=>{game.UpgradeRelic(id);OpenRelics(slot);},"stone-button compact-button");buy.SetEnabled(affordable);buy.EnableInClassList("buy-ready",affordable);
                }
            }
            Button(card,L.T("ГОТОВО"),()=>CloseModal(),"stone-button compact-button").name="relic-done";
        }
        void TickRelics()
        {
            if(relicSlots[0]==null)return;
            for(int i=0;i<3;i++)
            {
                int id=game.Economy.Profile.relics.equipped[i];var slot=relicSlots[i];
                slot.text=id<0?"+":"";slot.style.backgroundImage=id<0?new StyleBackground(StyleKeyword.None):new StyleBackground(RelicArt.Icon(id));
                slot.tooltip=id<0?L.T("Выбрать реликвию"):L.T(RelicCatalog.Names[id]);
            }
            int key=System.HashCode.Combine(game.Phase,game.PendingRelic(0),game.PendingRelic(1),game.PendingRelic(2),game.IntroRelicReward);
            if(key!=relicRewardKey){relicRewardKey=key;relicResult.Clear();
            if(game.Phase==RunPhase.Finished)
            {
                for(int i=0;i<3;i++)
                {int count=game.PendingRelic(i)+(i==0&&game.IntroRelicReward?1:0);if(count<=0)continue;var row=Box(relicResult,"village-good-cost");Icon(row,RelicArt.Icon(i),"village-good-icon");Text(row,L.T(RelicCatalog.Names[i])+" ×"+count,"description");}
            }
            }
            Display(finder,false);
            if(game.Phase!=RunPhase.Mining||hudHidden||game.ActiveRelics.FinderRange<=0||game.SelectedTool==null||!game.SelectedTool.IsAlive)return;
            var tool=game.SelectedTool;MineBlock nearest=null;float best=game.ActiveRelics.FinderRange;
            foreach(var block in game.World.LoadedBlocks)
            {
                if(block.Kind!=BlockKind.Chest&&block.Kind!=BlockKind.MinecartChest)continue;
                float distance=Vector2.Distance(tool.Body.position,block.transform.position);
                if(distance<best){best=distance;nearest=block;}
            }
            if(nearest==null||!Camera.main)return;
            var screen=Camera.main.WorldToScreenPoint(nearest.transform.position);
            var point=RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(Mathf.Clamp(screen.x,80,Screen.width-180),Screen.height-Mathf.Clamp(screen.y,Screen.height*.25f,Screen.height*.78f)));
            finder.style.left=point.x;finder.style.top=point.y;
            finder.text=(nearest.transform.position.x<tool.transform.position.x?"← ":"→ ")+L.F("СУНДУК · {0} м",Mathf.CeilToInt(best));Display(finder,true);
        }
    }
}
