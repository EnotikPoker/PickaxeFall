using UnityEngine;
using UnityEngine.UIElements;
namespace PickaxeFall
{
    public sealed partial class GameHud
    {
        ChestPresentation showing;
        VisualElement shade,boxArt,lid,lockArt,prizes,shine;
        Label prompt;
        float chestTime;
        int chestFrame;
        SpriteRenderer travellingCart;
        readonly VisualElement[] glints=new VisualElement[12];

        // Cell removal and loot are already committed. Replay only the motion after a reload.
        void MoveCart(float seconds)
        {
            if(!travellingCart)return;
            travellingCart.enabled=seconds<0;
            if(seconds>=0)
            {
                UnityEngine.Object.Destroy(travellingCart.gameObject);
                travellingCart=null;
                return;
            }
            float t=Mathf.Clamp01(1+seconds/.85f);
            float distance=Mathf.Abs(showing.railEnd-showing.railStart);
            float along=t*t*distance;
            // Each lower run of track starts with a one-cell drop.
            float drop=0;
            for(int step=1;step<=2;step++)
            {
                float edge=Mathf.Ceil(step*(distance+1)/3f);
                float elapsed=.85f*Mathf.Max(0,t-Mathf.Sqrt((edge-.65f)/distance));
                drop+=Mathf.Clamp01(18*elapsed*elapsed);
            }
            travellingCart.transform.position=new Vector3(Mathf.Lerp(showing.railStart,showing.railEnd,t*t),
                -showing.railRow-.5f-drop,-.1f);
        }
        void MakeChest(ChestPresentation reward)
        {
            shade?.RemoveFromHierarchy();
            showing=reward;chestTime=0;chestFrame=Time.frameCount;
            if(travellingCart)UnityEngine.Object.Destroy(travellingCart.gameObject);
            if(reward.cart && reward.railStart!=reward.railEnd && !game.Settings.ReducedEffects)
            {
                travellingCart=new GameObject("Released minecart").AddComponent<SpriteRenderer>();
                travellingCart.transform.SetParent(game.World.transform,false);
                travellingCart.sortingOrder=8;
                travellingCart.sprite=PixelArt.WorldBlock(BlockKind.MinecartChest,0,BlockKind.Stone,false);
                chestTime=-.85f;
            }
            shade=Box(root,"spawner-overlay");shade.name="reward-overlay";
            shade.style.justifyContent=Justify.Center;shade.style.alignItems=Align.Center;
            shade.style.backgroundColor=new Color(.025f,.02f,.06f,.88f);
            var card=Box(shade,"modal-card spawner-card");
            BoldText(card,reward.trial?L.P("ПЕЧАТИ СНЯТЫ","SEALS BROKEN"):L.P("СОКРОВИЩА","TREASURE"),"title");
            boxArt=Box(card,"");boxArt.style.width=168;boxArt.style.height=168;boxArt.style.alignSelf=Align.Center;
            bool rare=System.Array.Exists(reward.kinds,id=>DeepProgression.Rare((BlockKind)id));
            Color light=reward.relic>=0?(reward.shards>0?new Color(.83f,.4f,1):new Color(1,.75f,.2f)):
                rare?Color.cyan:System.Array.Exists(reward.kinds,id=>Progression.IsOre((BlockKind)id))?Color.green:Color.white;
            shine=ArtPiece(boxArt,6,56,156,48,light);
            var sprite=reward.trial?PixelArt.Block(BlockKind.Spawner,0):reward.cart?PixelArt.Block(BlockKind.MinecartChest,0):PixelArt.Chest();
            var lower=ArtPiece(boxArt,0,66,168,102,Color.clear);lower.style.overflow=Overflow.Hidden;
            ArtPiece(lower,0,-66,168,168,Color.white,sprite);
            lid=ArtPiece(boxArt,0,0,168,66,Color.clear);lid.style.overflow=Overflow.Hidden;
            ArtPiece(lid,0,0,168,168,Color.white,sprite);
            lockArt=ArtPiece(boxArt,75,60,18,24,new Color32(255,215,95,255));
            for(int i=0;i<glints.Length;i++)
                glints[i]=ArtPiece(boxArt,84,66,4+i%3*2,4+i%3*2,i%3==0?Color.white:light);
            prizes=Box(card,"");prizes.style.alignItems=Align.Center;
            for(int i=0;i<reward.kinds.Length;i++)
            {
                var row=Box(prizes,"treasure-row");var kind=(BlockKind)reward.kinds[i];
                Icon(row,PixelArt.ResourceIcon(kind),"recipe-icon");
                BoldText(row,GameBalance.BlockName(kind)+"  +"+reward.counts[i],"description");
            }
            if(reward.coins>0)BoldText(prizes,"+"+reward.coins+L.P(" мон."," coins"),"description");
            if(reward.relic>=0)
            {
                Icon(prizes,PixelArt.Relic(reward.relic),"mineral-art mineral-large");
                BoldText(prizes,RelicCatalog.Name(reward.relic),"section-label");
                if(reward.shards==0)
                {
                    Text(prizes,RelicCatalog.Effect(reward.relic,1),"description cost-enough");
                    Text(prizes,RelicCatalog.Drawback(reward.relic),"description cost-short");
                }
            }
            if(reward.shards>0)BoldText(prizes,"+"+reward.shards+L.P(" осколков"," shards"),"description");
            prompt=Text(card,"","section-label");
            shade.RegisterCallback<PointerDownEvent>(e=>{
                e.StopImmediatePropagation();
                if(e.button!=0||Time.frameCount<=chestFrame||game.PlatformFrozen||game.SystemSuspended)return;
                chestFrame=Time.frameCount;
                if(chestTime<EndTime){chestTime=EndTime;return;}
                game.ContinueChest();shade.RemoveFromHierarchy();showing=null;
            },TrickleDown.TrickleDown);
        }
        float EndTime=>1.2f+.1f*prizes.childCount;
        void TickChest()
        {
            bool visible=game.Presenting&&!game.TrialOpen&&!game.Paused&&!game.PlatformFrozen&&!game.SystemSuspended;
            if(shade!=null)Display(shade,visible);
            if(!visible)
            {
                if(travellingCart)travellingCart.enabled=false;
                return;
            }
            if(showing!=game.Rewards[0])MakeChest(game.Rewards[0]);
            shade.BringToFront();
            chestTime+=Time.unscaledDeltaTime;
            if(game.Settings.ReducedEffects)chestTime=EndTime;
            MoveCart(chestTime);
            shade.style.opacity=Mathf.Clamp01(1+chestTime*6);
            if(chestTime<0)return;
            float t=chestTime,open=Mathf.SmoothStep(0,1,(t-.5f)/.4f);
            boxArt.style.scale=new Scale(Vector3.one*Mathf.Lerp(.45f,1,t*5));
            boxArt.style.left=t>.2f&&t<.5f?Mathf.Sin(t*70)*4:0;
            lid.style.top=-36*open;lid.style.opacity=showing.trial?1-open:1;
            shine.style.opacity=open;
            for(int i=0;i<glints.Length;i++)
            {
                float v=Mathf.Clamp01((t-.53f-i%3*.045f)*1.5f);
                glints[i].style.left=84+Mathf.Cos(i*2.4f)*v*112;
                glints[i].style.top=64-(130+Mathf.Sin(i*2.4f)*64)*v+86*v*v;
                glints[i].style.opacity=4*v*(1-v);
            }
            lockArt.style.left=75+open*70;lockArt.style.top=60-40*Mathf.Sin(open*Mathf.PI);lockArt.style.opacity=1-open;
            for(int i=0;i<prizes.childCount;i++)
            {
                float v=Mathf.Clamp01((t-.86f-.1f*i)*4);
                var item=prizes[i];item.style.opacity=v;
                item.style.top=-65*(1-v);item.style.left=Mathf.Sin(v*Mathf.PI)*(i%2==0?36:-36);
            }
            SetText(prompt,t>=EndTime?L.P("Нажми, чтобы продолжить","Tap to continue"):L.P("Нажми, чтобы открыть","Tap to reveal"));
        }
    }
}
