using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace PickaxeFall
{
    public sealed partial class GameHud
    {
        readonly Label[] bagCounts = new Label[ResourceInventory.SlotCount];
        readonly List<AbilityCard> abilityCards=new();
        readonly List<UpgradeCard> upgradeCards = new();
        readonly List<Button> categoryButtons = new(), tierButtons = new();
        Label bagValue, bagGoal, selectedToolName;
        Button sellBag, sellSurplus;
        VisualElement shopCards, tierSelector, soonPanel, bagGoalResources;
        int shopCategory, shopTier;
        UpgradeKey pinned => game.Economy.Profile.goalKind==GoalKind.Upgrade?ProfileRules.Key(game.Economy.Profile.goalIndex):new(UpgradeKind.Damage);
        float nextTrade;
        int shownShopKey=-1;readonly System.Collections.Generic.Dictionary<int,Vector2> shopScroll=new();

        bool affordableOnly;
        void BuildInventory(VisualElement parent)
        {
            BoldText(parent, L.T("Твой рюкзак"), "title");
            Button(parent,L.P("РЕЛИКВИИ","RELICS"),()=>OpenRelics(),"stone-button compact-button");
            bagValue = Text(parent, "", "description"); bagValue.name = "bag-value";
            bagGoal = Text(parent, "", "goal-note"); bagGoal.name = "bag-goal";
            bagGoalResources=Box(parent,"recipe-resources");bagGoalResources.name="goal-materials";
            var grid = Box(parent, "bag-grid");
            foreach(var kind in ResourceInventory.Materials)
            {
                int i=(int)kind;
                var card = Button(grid, "", () => OpenSale(kind), "resource-card inset"); card.name = "sell-" + kind;
                Icon(card, PixelArt.ResourceIcon(kind), "bag-icon");
                BoldText(card, kind == BlockKind.Deepstone ? L.T("Глубинный сланец") : GameBalance.BlockName(kind), "bag-name");
                bagCounts[i] = BoldText(card, "0", "bag-count"); bagCounts[i].name = "count-" + kind;
                Text(card, game.Economy.Price(i) + L.T(" мон. за шт."), "bag-price").name="price-"+i;
            }
            var reserve=Box(parent,"reserve-options");
            Text(reserve,L.T("ОСТАВЛЯТЬ НА"), "micro");
            foreach(int steps in new[]{1,3,5,0}){int n=steps;var b=Button(reserve,n==0?L.T("МАКС."):n+L.T(" УР."),()=>{game.Settings.SetReserveSteps(n);game.Settings.Save();game.Economy.ReserveSteps=n;RefreshInventory();},"stone-button reserve-choice");b.name="reserve-"+n;}
            sellSurplus=Button(parent,L.T("ПРОДАТЬ ЛИШНЕЕ"),OpenSellSurplus,"stone-button primary");sellSurplus.name="sell-surplus";
            Button(parent,L.T("СНЯТЬ ЦЕЛЬ"),()=>PinGoal(GoalKind.None),"stone-button secondary").name="clear-goal";
            sellBag = Button(parent, L.T("ПРОДАТЬ ВЕСЬ РЮКЗАК"), OpenSellAll, "stone-button primary"); sellBag.name = "sell-bag";
            Text(parent, L.T("Нажми на ресурс, чтобы продать выбранное количество или весь запас этого вида."), "footnote");
        }
        void RefreshInventory()
        {
            SetText(root.Q<Label>("price-"+(int)BlockKind.Gold),game.Economy.Price((int)BlockKind.Gold)+L.T(" мон. за шт."));
            bool quote = game.Economy.TryInventoryValue(out long total);
            bagValue.text = L.T(quote ? L.F("Предметов: {0}\nМожно продать за {1} монет", (Short(game.Inventory.Total)), (Exact(total))) : L.T("Большой запас: продавай ресурсы частями."));
            sellBag.SetEnabled(quote && total > 0 && game.CanTrade);
            foreach(var kind in ResourceInventory.Materials){int i=(int)kind;bagCounts[i].text= L.T(Short(game.Inventory[kind]));Display(bagCounts[i].parent,game.Economy.Profile.discovered[i]||game.Inventory[kind]>0);}
            bagGoal.text= L.T(game.Economy.GoalTitle);Display(root.Q(className:"reserve-options"),game.Economy.Profile.goalKind==GoalKind.Upgrade);
            if(game.Economy.Profile.goalKind==GoalKind.Upgrade){var key=ProfileRules.Key(game.Economy.Profile.goalIndex);int first=game.Economy.Profile.Level(key)+1;int last=game.Economy.ReserveSteps==0?Progression.MaxLevel(key.Kind):Math.Min(Progression.MaxLevel(key.Kind),first+game.Economy.ReserveSteps-1);bagGoal.text= L.T(Progression.Title(key.Kind)+(key.Kind<=UpgradeKind.Durability?" · "+L.T(game.ShopBalance.pickaxes[key.Tier].title):"")+L.T(" · запас на ур. ")+first+"–"+last);}
            foreach(int n in new[]{1,3,5,0})root.Q<Button>("reserve-"+n)?.EnableInClassList("active",n==game.Economy.ReserveSteps);
            bagGoalResources.Clear();
            if(game.Economy.Profile.goalKind!=GoalKind.None){
                var target=game.Economy.ReservationCost();
                if(target.Coins>0)bagGoal.text+=L.T("\nНа покупки: ")+Exact(target.Coins)+L.T(" монет");
                foreach(var material in ResourceInventory.Materials)if(target.Resources[(int)material]>0)RecipeLine(bagGoalResources,material,game.Inventory[material],target.Resources[(int)material]);
            }
            long surplus=0;try{game.Economy.SurplusQuote(out surplus);checked{_=game.Wallet+surplus;}}catch(OverflowException){surplus=0;}
            bool hasGoal=game.Economy.Profile.goalKind!=GoalKind.None;
            sellSurplus.SetEnabled(hasGoal&&surplus>0&&game.CanTrade);
            sellSurplus.text= L.T(!hasGoal?L.T("ВЫБЕРИ ЦЕЛЬ ДЛЯ ПРОДАЖИ"):surplus>0?L.T("ПРОДАТЬ ЛИШНЕЕ · ")+Short(surplus)+L.T(" МОН."):L.T("ЛИШНИХ РЕСУРСОВ НЕТ"));
        }
        public static bool TrySaleQuantity(string value, long available, out long quantity)
        {
            return long.TryParse(value?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out quantity) && quantity > 0 && quantity <= available;
        }
        VisualElement OpenModal(string heading)
        {
            CancelUiPresses();DismissHint();modal.Clear(); Display(modal, true);
            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.AddToClassList("modal-scroll"); modal.Add(scroll);
            var card = Box(scroll.contentContainer, "modal-card"); BoldText(card, heading, "title"); return card;
        }
        void OpenSale(BlockKind kind)
        {
            if (!game.CanTrade) return;
            long available = game.Inventory[kind]; var card = OpenModal(GameBalance.BlockName(kind));
            Text(card, L.F("В рюкзаке: {0}\nЦена: {1} монет за шт.", (Exact(available)), (game.Economy.Price((int)kind))), "description");
            Text(card, L.T("Сколько продать?"), "section-label");
            var input = new TextField { value = available > 0 ? "1" : "0", maxLength = 19, keyboardType = TouchScreenKeyboardType.NumberPad, name = "sale-quantity" };
            input.AddToClassList("quantity-input"); card.Add(input);
            var quote = BoldText(card, "", "sale-quote");
            var confirm = Button(card, L.T("ПРОДАТЬ"), () =>
            {
                if (Time.unscaledTime < nextTrade || !TrySaleQuantity(input.value, game.Inventory[kind], out long count)) return;
                nextTrade = Time.unscaledTime + 0.25f; ConfirmTargetSale(kind,count);
            }, "stone-button primary",UiSound.None); confirm.name = "sale-confirm";
            void UpdateQuote()
            {
                bool valid = TrySaleQuantity(input.value, game.Inventory[kind], out long count);
                long money = 0;
                if (valid) { try { money = checked(count * game.Economy.Price((int)kind)); checked { _ = money + game.Wallet; } } catch (OverflowException) { valid = false; } }
                quote.text = L.T(valid ? L.F("Ты получишь {0} монет", (Exact(money))) : L.T("Укажи доступное целое количество.")); confirm.SetEnabled(valid);
            }
            input.RegisterValueChangedCallback(_ => UpdateQuote()); UpdateQuote();
            var all = Button(card, L.T("ПРОДАТЬ ВЕСЬ ЭТОТ ВИД"), () =>
            {
                if (Time.unscaledTime < nextTrade) return;
                nextTrade = Time.unscaledTime + 0.25f; ConfirmTargetSale(kind,game.Inventory[kind]);
            }, "stone-button secondary"); all.name = "sale-all-kind"; all.SetEnabled(available > 0);
            Button(card, L.T("ОТМЕНА"), () => CloseModal(), "stone-button secondary");
        }
        void OpenSellAll()
        {
            if (!game.CanTrade || !game.Economy.TryInventoryValue(out long value) || value == 0) return;
            var card = OpenModal(L.T("Продать весь рюкзак?"));
            ReservationWarning(card,null,0);
            Text(card, L.F("Предметов: {0}\nВыручка: {1} монет\n\nБудут проданы и материалы для улучшений. Продажу нельзя отменить.", (Exact(game.Inventory.Total)), (Exact(value))), "description");
            Button(card, L.T("ПРОДАТЬ ВСЁ"), () => { if (Time.unscaledTime < nextTrade) return; nextTrade = Time.unscaledTime + 0.25f; if (game.SellAll()) CloseModal(); }, "stone-button primary").name = "sale-confirm-all";
            Button(card, L.T("ОСТАВИТЬ РЕСУРСЫ"), () => CloseModal(), "stone-button secondary");
        }
        void BuildShop(VisualElement parent)
        {
            BoldText(parent, L.T("Улучшения"), "title");
            var categories = Box(parent, "shop-categories"); string[] names = { L.T("КИРКИ"), L.T("ДОБЫЧА"), L.P("ЗАЩИТА","SURVIVAL"), L.T("ПРИЁМЫ"), L.P("РЕЛИКВИИ","RELICS") };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i; var b = Button(categories, names[i], () => { shopCategory = index; RebuildShop(); }, "stone-button category"); b.name = "shop-category-" + i; categoryButtons.Add(b);
            }
            var only = Button(parent,L.P("ТОЛЬКО ДОСТУПНЫЕ","AFFORDABLE ONLY"),()=>{affordableOnly=!affordableOnly;RebuildShop();},"stone-button compact-button");
            only.RegisterCallback<ClickEvent>(_=>only.EnableInClassList("active",affordableOnly));
            tierSelector = Box(parent, "tier-selector");
            for (int i = 0; i < 5; i++)
            {
                int tier = i;
                var b = Button(tierSelector, "", () => { shopTier = tier; RebuildShop(); }, "stone-button tier-button"); b.tooltip = L.T(game.ShopBalance.pickaxes[i].title); b.name = "shop-tier-" + i;
                Icon(b, PixelArt.Pickaxe(i), "tier-icon"); tierButtons.Add(b);
            }
            selectedToolName = BoldText(parent, "", "selected-tool");
            toolHitCounts = Text(parent, "", "description"); shopCards = Box(parent, "shop-cards");
            soonPanel = Box(parent, "soon-panel");
            BoldText(soonPanel, L.T("Новые карты и кирки"), "title");
            Text(soonPanel, L.T("Выбери карту перед спуском. Улучшения кирок действуют во всех локациях."), "description");
            RebuildShop();
        }
        void RebuildShop()
        {
            var scroll=root.Q<ScrollView>("shop-page-scroll");if(scroll!=null&&shownShopKey>=0)shopScroll[shownShopKey]=scroll.scrollOffset;
            shownShopKey=shopCategory*10+(shopCategory==0?shopTier:0);Vector2 restore=shopScroll.TryGetValue(shownShopKey,out var saved)?saved:Vector2.zero;
            if(scroll!=null)scroll.schedule.Execute(()=>scroll.scrollOffset=restore).ExecuteLater(1);
            shopCards.Clear(); upgradeCards.Clear();abilityCards.Clear();
            Display(tierSelector, shopCategory == 0); Display(selectedToolName, shopCategory == 0); Display(toolHitCounts, false); Display(soonPanel, false);
            if (shopCategory == 0) { AddCard(new(UpgradeKind.Damage, shopTier)); AddCard(new(UpgradeKind.Durability, shopTier)); }
            else if (shopCategory == 1) foreach (var kind in new[] { UpgradeKind.Fortune, UpgradeKind.TntFind, UpgradeKind.Careful, UpgradeKind.ImpactPower, UpgradeKind.Shrapnel, UpgradeKind.EarthDigger, UpgradeKind.Geologist, UpgradeKind.GoldRush,UpgradeKind.Prospector,UpgradeKind.Drill,UpgradeKind.Sapper,UpgradeKind.FirstStrike }) AddCard(new(kind));
            else if (shopCategory == 2) foreach (var kind in new[] { UpgradeKind.TeamChance, UpgradeKind.TeamSize, UpgradeKind.DoubleBench, UpgradeKind.DoubleBlast, UpgradeKind.LastChance,UpgradeKind.Underwater,UpgradeKind.HeatShield,UpgradeKind.Mechanic }) AddCard(new(kind));
            else if(shopCategory==4)foreach(var k in new[]{UpgradeKind.TreasureHunter,UpgradeKind.Archaeologist,UpgradeKind.Collector}) AddCard(new(k));
            else if (shopCategory == 3)
            {
                foreach(var kind in new[] {AbilityKind.Dash,AbilityKind.Plunge})if(!affordableOnly||game.Economy.CanUnlock(kind,out _))abilityCards.Add(new AbilityCard(this,shopCards,kind));
                foreach (var kind in new[] { UpgradeKind.EnergyCapacity, UpgradeKind.EnergyCharge, UpgradeKind.EnergyEfficiency, UpgradeKind.DashForce, UpgradeKind.PlungeDepth,UpgradeKind.Steering,UpgradeKind.Tailwind,UpgradeKind.Precision }) AddCard(new(kind));
            }
            RefreshShop();
        }
        void AddCard(UpgradeKey key) {if(!affordableOnly||game.Economy.CanBuy(key,out _)) upgradeCards.Add(new UpgradeCard(this, shopCards, key));}
        void RefreshShop()
        {
            for (int i = 0; i < categoryButtons.Count; i++) categoryButtons[i].EnableInClassList("active", i == shopCategory);
            for (int i = 0; i < tierButtons.Count; i++) tierButtons[i].EnableInClassList("active", i == shopTier);
            selectedToolName.text = L.T(game.ShopBalance.pickaxes[shopTier].title);
            if (shopCategory == 0)
            {
                int damage = game.PreviewDamageHalfUnits(shopTier);
                bool canUpgrade = game.Economy.Profile.Level(new(UpgradeKind.Damage, shopTier)) < Progression.MaxLevel(UpgradeKind.Damage);
                int nextDamage = canUpgrade ? damage + Progression.DamageStepHalfUnits(shopTier,game.Economy.Config) : damage;
                toolHitCounts.text = L.T("Ударов на глубине появления") + (canUpgrade ? L.T(" сейчас → после +урона:") : ":") + L.T("\nКамень ") + HitComparison(BlockKind.Stone, damage, nextDamage) + L.T(" · Медь ") + HitComparison(BlockKind.Copper, damage, nextDamage) + L.T(" · Железо ") + HitComparison(BlockKind.Iron, damage, nextDamage) + L.T(" · Алмаз ") + HitComparison(BlockKind.Diamond, damage, nextDamage);
            }
            foreach (var card in upgradeCards) card.Refresh();
            foreach(var card in abilityCards)card.Refresh();
        }
        Label toolHitCounts;
        string HitComparison(BlockKind kind, int damage, int nextDamage) => Hits(kind, damage) + (damage == nextDamage ? "" : "→" + Hits(kind, nextDamage));
        int Hits(BlockKind kind, int damage)
        {
            int hp = game.ShopBalance.BlockHealthHalfUnits(kind, game.ShopBalance.Block(kind).minimumDepth);
            return (hp + damage - 1) / damage;
        }
        string ResourceRecipe(UpgradeCost cost, bool owned = false)
        {
            var text = new StringBuilder();
            for (int i = 0; i < ResourceInventory.SlotCount; i++)
            {
                if (cost.Resources[i] == 0) continue;
                if (text.Length > 0) text.Append(" · ");
                text.Append(GameBalance.BlockName((BlockKind)i)).Append(' ');
                if (owned) text.Append(Short(game.Inventory[(BlockKind)i])).Append('/');
                text.Append(Exact(cost.Resources[i]));
            }
            return text.ToString();
        }
        RunUpgrades EnergyPreview(UpgradeKey key,int level)
        {
            var profile=game.Economy.Profile.Copy();profile.upgrades[key.Index]=level;return new RunUpgrades(profile,game.Economy.Config);
        }
        string UpgradeEffect(UpgradeKey key, int level)
        {
            if (key.Kind == UpgradeKind.Damage) return Progression.Number(game.ShopBalance.pickaxes[key.Tier].damage + level * Progression.DamageStepHalfUnits(key.Tier,game.Economy.Config) * 0.5) + L.T(" урона");
            if (key.Kind == UpgradeKind.Durability) return (game.ShopBalance.pickaxes[key.Tier].durability + level * Progression.DurabilityStep(key.Tier,game.Economy.Config)) + L.T(" прочности");
            if (key.Kind == UpgradeKind.TeamSize) return (2 + level) + L.T(" кирки");
            return key.Kind switch
            {
                UpgradeKind.Steering=>Progression.Number(20+level*1.2)+"°",
                UpgradeKind.Mechanic=>level.ToString(),
                UpgradeKind.Collector=>"+"+Progression.Number(level*.1)+L.P(" оск. за повтор"," shards per duplicate"),
                UpgradeKind.EnergyCapacity => EnergyPair(EnergyPreview(key,level),false),
                UpgradeKind.EnergyCharge => EnergyPair(EnergyPreview(key,level),true),
                UpgradeKind.EnergyEfficiency => "−" + Progression.Number(level*game.Economy.Config.efficiencyStep*100) + L.T("% расхода"),
                UpgradeKind.DashForce => Progression.Number(game.Economy.Config.dashSpeed + game.Economy.Config.dashSpeedStep * level) + L.T(" м/с"),
                UpgradeKind.PlungeDepth => (1 + level) + L.T(" блоков"),
                UpgradeKind.ImpactPower => "+" + Progression.Number(level * game.Economy.Config.impactStep * 0.5) + L.T(" урона сильного удара"),
                UpgradeKind.Underwater => "−"+Progression.Number(30*(1-level/10f))+L.T("% урона в воде"),
                UpgradeKind.HeatShield => "−"+Progression.Number(level*5)+L.T("% износа в лаве"),
                UpgradeKind.Shrapnel => Progression.Number(level * game.Economy.Config.shrapnelStep * 0.5) + L.T(" соседу"),
                _ => Progression.Number(level * Progression.ChanceStep(key.Kind,game.Economy.Config) * 100) + "%"
            };
        }
        static Sprite SkillArt(UpgradeKey key) => key.Kind switch
        {
            UpgradeKind.Damage => PixelArt.Pickaxe(key.Tier),
            UpgradeKind.Durability or UpgradeKind.LastChance => SlateIcons.Get("heart"),
            UpgradeKind.EarthDigger => PixelArt.Block(BlockKind.Dirt,0),
            UpgradeKind.Underwater => PixelArt.Block(BlockKind.Water,0),
            UpgradeKind.HeatShield => PixelArt.Block(BlockKind.Lava,0),
            UpgradeKind.TreasureHunter => PixelArt.Block(BlockKind.Chest,0),
            UpgradeKind.DoubleBench => SlateIcons.Get("anvil"),
            UpgradeKind.DoubleBlast or UpgradeKind.TntFind => PixelArt.Block(BlockKind.Tnt,0),
            UpgradeKind.DashForce => SlateIcons.Get("arrow"),
            UpgradeKind.PlungeDepth => SlateIcons.Get("down"),
            UpgradeKind.Geologist or UpgradeKind.Fortune => PixelArt.ResourceIcon(BlockKind.Diamond),
            UpgradeKind.Prospector=>PixelArt.ResourceIcon(BlockKind.Iron),
            UpgradeKind.Steering or UpgradeKind.Tailwind=>SlateIcons.Get("arrow"),
            UpgradeKind.GoldRush=>PixelArt.ResourceIcon(BlockKind.Gold),
            UpgradeKind.Precision=>PixelArt.Relic(6),
            UpgradeKind.Sapper=>PixelArt.Block(BlockKind.Tnt,0),
            UpgradeKind.Drill=>PixelArt.ResourceIcon(BlockKind.Obsidian),
            UpgradeKind.Archaeologist=>PixelArt.Chest(),
            UpgradeKind.Mechanic=>SlateIcons.Get("anvil"),
            UpgradeKind.Collector=>PixelArt.Relic(14),
            UpgradeKind.TeamSize or UpgradeKind.TeamChance => SlateIcons.Get("star"),
            UpgradeKind.EnergyCapacity or UpgradeKind.EnergyCharge or UpgradeKind.EnergyEfficiency => SlateIcons.Get("bolt"),
            _ => SlateIcons.Get("spark")
        };

        sealed class UpgradeCard
        {
            readonly GameHud hud;readonly UpgradeKey key;readonly SkillLock skillLock;
            readonly VisualElement box,resources,pin;readonly Label heading,effect,cost,reason;readonly Button buy;
            public UpgradeCard(GameHud owner,VisualElement parent,UpgradeKey upgrade)
            {
                hud=owner;key=upgrade;box=Box(parent,"upgrade-card compact-skill");box.name="upgrade-"+key.Kind+"-"+key.Tier;
                var content=Box(box,"skill-content");var row=Box(content,"skill-heading");
                Icon(row,SkillArt(key),"skill-art").pickingMode=PickingMode.Ignore;
                heading=hud.BoldText(row,"","upgrade-title");
                hud.Button(row,"?",()=>hud.ShowSkillDetails(Progression.Title(key.Kind),Progression.Description(key.Kind,hud.game.Economy.Config)+(key.Kind==UpgradeKind.Damage?"\n\n"+hud.toolHitCounts.text:"")),"skill-info").name="info-"+key.Index;
                Text(content,SkillSummary(key.Kind),"skill-summary");
                effect=hud.BoldText(content,"","upgrade-effect");
                var priceRow=Box(content,"skill-price-row");cost=hud.BoldText(priceRow,"","upgrade-price");resources=Box(priceRow,"recipe-resources");
                reason=Text(content,"","upgrade-reason");
                buy=hud.Button(content,L.T("УЛУЧШИТЬ"),()=>{
                    if(Time.unscaledTime<hud.nextTrade)return;hud.nextTrade=Time.unscaledTime+.25f;if(hud.game.Buy(key))
                    {
                        Haptics.Pulse(hud.game.Settings);
                        if(hud.game.Settings.ReducedEffects)return;
                        box.AddToClassList("purchase-flash");
                        box.schedule.Execute(()=>box.RemoveFromClassList("purchase-flash")).ExecuteLater(350);
                    }
                },"stone-button skill-buy",UiSound.None);buy.name="buy-"+key.Kind+"-"+key.Tier;
                pin=PaperPin(box);pin.name="goal-pin-"+key.Index;
                skillLock=new SkillLock(hud,box,key.RevealIndex);
                CardClick(box,()=>{if(!skillLock.IsOpen)skillLock.Activate();else if(hud.game.Economy.Profile.Level(key)<Progression.MaxLevel(key.Kind))hud.ToggleCardGoal(GoalKind.Upgrade,key.Index);});
            }
            public void Refresh()
            {
                int level=hud.game.Economy.Profile.Level(key),max=Progression.MaxLevel(key.Kind);
                heading.text= L.T(Progression.Title(key.Kind)+"  "+level+"/"+max);
                effect.text= L.T(hud.UpgradeEffect(key,level)+(level<max?" → "+hud.UpgradeEffect(key,level+1):L.T(" · МАКС.")));
                Display(pin,skillLock.IsOpen&&hud.game.Economy.Profile.goalKind==GoalKind.Upgrade&&hud.game.Economy.Profile.goalIndex==key.Index);
                skillLock.Refresh();
                bool available=hud.game.Economy.CanBuy(key,out string why)&&hud.game.CanTrade;
                buy.SetEnabled(available);buy.text= L.T(level>=max?"ПРОКАЧАНО":available?"УЛУЧШИТЬ":"НЕДОСТУПНО");
                buy.EnableInClassList("buy-ready",available);buy.EnableInClassList("buy-blocked",!available&&level<max);
                resources.Clear();Display(buy,skillLock.IsOpen&&level<max);
                if(level>=max){cost.text= L.T("");reason.text= L.T("");Display(reason,false);return;}
                var price=Progression.Cost(key,level+1,hud.game.Economy.Config);
                cost.text= L.T(Exact(price.Coins)+L.T(" мон."));
                cost.EnableInClassList("cost-enough",hud.game.Wallet>=price.Coins);cost.EnableInClassList("cost-short",hud.game.Wallet<price.Coins);
                for(int i=0;i<ResourceInventory.SlotCount;i++)
                {
                    if(price.Resources[i]==0)continue;
                    var kind=(BlockKind)i;
                    hud.RecipeChip(resources,kind,hud.game.Inventory[kind],price.Resources[i]);
                }
                reason.text= L.T(why??"");Display(reason,!available&&skillLock.IsOpen);
            }
        }
    }
}
