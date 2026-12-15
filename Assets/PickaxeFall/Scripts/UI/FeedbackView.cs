using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PickaxeFall
{
    public sealed partial class GameHud
    {
        readonly VisualElement[] motes = new VisualElement[6], coins = new VisualElement[5];
        readonly Queue<(Sprite icon, string text)> notices = new();
        Label nextDepth;
        VisualElement ambient, recordLine, notice, noticeIcon, coinLayer;
        Label noticeText;
        int previousDepth, previousMap = -1;
        float nextBadgeCheck;
        float noticeUntil, nextGlint, gainTime;
        long balanceShown, balanceTarget;
        bool animatingCoins;

        void BuildAmbience()
        {
            ambient=Box(safe,"ambient");
            ambient.pickingMode=PickingMode.Ignore;
            for(int i=0;i<motes.Length;i++) motes[i]=Glyph(ambient,"spark","mote");
        }

        void BuildFeedback()
        {
            nextDepth=BoldText(playfield,"","section-label");
            nextDepth.style.position=Position.Absolute;nextDepth.style.right=18;
            nextDepth.pickingMode=PickingMode.Ignore;
            Display(nextDepth,false);
            recordLine=Box(playfield,"record-line");
            recordLine.pickingMode=PickingMode.Ignore;
            Glyph(recordLine,"flag");
            for(int i=0;i<16;i++) Box(recordLine,"record-dash").pickingMode=PickingMode.Ignore;
            notice=Box(playfield,"notice");
            notice.pickingMode=PickingMode.Ignore;
            noticeIcon=Glyph(notice,"star");
            noticeText=BoldText(notice,"","notice-text");
            noticeText.pickingMode=PickingMode.Ignore;
            coinLayer=Box(root,"coin-layer");
            coinLayer.pickingMode=PickingMode.Ignore;
            for(int i=0;i<coins.Length;i++) coins[i]=Glyph(coinLayer,"coin","flying-coin");
            Display(coinLayer,false);
            balanceShown=balanceTarget=game.Wallet;
            wallet.text=Short(balanceTarget);
        }

        void TickAmbience()
        {
            bool show=game.Phase==RunPhase.Ready && CurrentTab==HubTab.Mine &&
                !game.Settings.ReducedEffects && !ModalOpen;
            Display(ambient,show);
            if(!show)return;
            var map=game.CurrentMap;
            float now=Time.unscaledTime;
            for(int i=0;i<motes.Length;i++)
            {
                var obj=motes[i];
                bool bird=map==MapId.Mine && i<2;
                if(previousMap!=(int)map)
                {
                    obj.style.backgroundImage=Background.FromSprite(SlateIcons.Get(bird?"bird":map==MapId.Mine?"fly":"spark"));
                    obj.style.width=obj.style.height=bird?56:map==MapId.Mine?29:22;
                    obj.style.unityBackgroundImageTintColor=map==MapId.Nether?new Color(1,.44f,.14f):Color.white;
                }
                float t=Mathf.Repeat(i*.373f+now/(bird?22:14+i),1);
                obj.style.left=Length.Percent(t*110-5);
                obj.style.top=Length.Percent(map==MapId.Nether?58-t*45:(bird?16+i*4:39+i*2)+Mathf.Sin(now+i)*2);
                obj.style.opacity=bird?.75f:Mathf.Sin(t*Mathf.PI)*.82f;
            }
            previousMap=(int)map;
        }

        void ResetFeedback()
        {
            previousDepth=game.Depth;
            notices.Clear();
            noticeUntil=0;
            Display(notice,false);
            Display(recordLine,false);
        }

        public void Discovery(BlockKind kind)
        {
            if(game.Phase!=RunPhase.Mining || hudHidden || !game.Settings.LootMessages)return;
            notices.Enqueue((PixelArt.ResourceIcon(kind),L.F("В дневнике · {0}",GameBalance.BlockName(kind))));
        }

        void TickFeedback()
        {
            if(game.CanTrade && Time.unscaledTime>=nextBadgeCheck)
            {
                nextBadgeCheck=Time.unscaledTime+1;
                TickJournalShortcut();
            }
            TickAmbience();
            TickCoins();
            if(game.Phase!=RunPhase.Mining)return;
            int record=startingRecords[(int)game.CurrentMap];
            bool visible=!hudHidden && !game.WorldFrozen;
            int marker=DeepJournal.Next(game.Economy.Profile.journal.deep.milestones[(int)game.CurrentMap]);
            while(marker<=record)marker=DeepJournal.Next(marker);
            bool near=visible&&marker>=game.Depth&&marker-game.Depth<11&&Camera.main;
            Display(nextDepth,near);
            if(near){
                nextDepth.style.top=LootPoint(new Vector2(0,-marker)).y-playfield.worldBound.yMin;
                SetText(nextDepth,"◆ "+marker+L.P(" м"," m"));
            }
            Display(recordLine,false);
            if(visible && record>0 && game.Depth<=record && Camera.main)
            {
                float y=LootPoint(new Vector2(0,-record)).y-playfield.worldBound.yMin;
                if(y>70 && y<playfield.worldBound.height)
                {
                    recordLine.style.top=y-50;
                    Display(recordLine,true);
                }
            }
            if(visible && game.Depth>previousDepth)
            {
                if(record>0 && previousDepth<=record && game.Depth>record)
                {
                    notices.Enqueue((SlateIcons.Get("flag"),L.T("Новый рекорд!")));
                    Haptics.Pulse(game.Settings);
                }
                foreach(var layer in game.Balance.Location.layers)
                    if(previousDepth<layer.startDepth && layer.startDepth<=game.Depth)
                        notices.Enqueue((PixelArt.Block(layer.terrain,0),GameBalance.BlockName(layer.terrain)));
            }
            previousDepth=game.Depth;
            if(!visible){Display(notice,false);if(hudHidden)notices.Clear();return;}
            float now=Time.time;
            if(now>=noticeUntil && notices.Count>0)
            {
                var next=notices.Dequeue();
                noticeIcon.style.backgroundImage=Background.FromSprite(next.icon);
                noticeText.text=next.text;
                noticeUntil=now+1.55f;
            }
            Display(notice,now<noticeUntil);
            if(now<noticeUntil)notice.style.opacity=game.Settings.ReducedEffects?1:Mathf.Clamp01((noticeUntil-now)*5);
            if(now<nextGlint || game.Settings.ReducedEffects)return;
            nextGlint=now+.8f;
            var cam=Camera.main;
            if(!cam)return;
            foreach(var block in game.World.LoadedBlocks)
            {
                if(block.Kind is not (BlockKind.Diamond or BlockKind.Emerald or BlockKind.SoulCrystal or BlockKind.AncientDebris or BlockKind.FireOpal or BlockKind.Garnet))continue;
                var point=cam.WorldToViewportPoint(block.transform.position);
                if(point.x<.03f || point.x>.97f || point.y<.14f || point.y>.9f)continue;
                game.Effects.Impact(block.transform.position,new Color32(255,244,183,230),2);
                break;
            }
        }

        void TickCoins()
        {
            if(game.Wallet!=balanceTarget)
            {
                animatingCoins=game.Wallet>balanceTarget && game.CanTrade && !game.Settings.ReducedEffects;
                balanceTarget=game.Wallet;
                gainTime=Time.unscaledTime;
                Display(coinLayer,animatingCoins);
                if(animatingCoins) coinLayer.BringToFront();
                else wallet.text=Short(balanceShown=balanceTarget);
            }
            if(!animatingCoins)return;
            float age=Time.unscaledTime-gainTime;
            if(age>=.75f || !game.CanTrade)
            {
                animatingCoins=false;
                Display(coinLayer,false);
                wallet.text=Short(balanceShown=balanceTarget);
                return;
            }
            var end=stats.worldBound;
            for(int i=0;i<coins.Length;i++)
            {
                float t=Mathf.Clamp01((age-i*.045f)/.56f);
                coins[i].style.left=Mathf.Lerp(470+i*34,end.xMin+14,t)+Mathf.Sin(t*Mathf.PI)*(80+i*35);
                coins[i].style.top=Mathf.Lerp(root.worldBound.height*.68f,end.center.y-24,t*t);
                coins[i].style.opacity=t>=1?0:Mathf.Clamp01(t*8);
            }
            SetText(wallet,Short(balanceShown+(long)((balanceTarget-balanceShown)*Mathf.Clamp01(age/.75f))));
        }
    }
}
