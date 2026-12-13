using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace PickaxeFall
{
    public enum HubTab { Mine, Inventory, Shop }

    public sealed partial class GameHud : IDisposable
    {
        readonly GameController game;
        readonly VisualElement root, safe, header, window, mineView, inventoryView, shopView, controls, sceneInfo, brand, stats, tabs, resultArea, roulette, pauseOverlay, modal, playfield;
        readonly Label depth, wallet, title, toast, result;
        readonly Button action, pause, sound, hudToggle;
        bool hudHidden;
        readonly Button[] tabButtons = new Button[4];
        readonly VisualElement[] slots;
        readonly ToolStatus[] toolStatuses = new ToolStatus[5];
        readonly ResourceGrid runGrid;
        readonly Font bold;
        VisualElement badge, spinIcon;
        float toastUntil;
        Rect previousSafeArea;
        int lastWidth, lastHeight;
        public HubTab CurrentTab { get; private set; }
        public Rect GameplayViewport
        {
            get
            {
                if(hudHidden)
                {
                    Rect screen=root.worldBound,field=playfield.worldBound;
                    if(FiniteBounds(screen)&&FiniteBounds(field))return new Rect((field.xMin-screen.xMin)/screen.width,1-(field.yMax-screen.yMin)/screen.height,field.width/screen.width,field.height/screen.height);
                }
                Rect all = root.worldBound, top = sceneInfo.worldBound, bottom = controls.worldBound;
                if (!FiniteBounds(all) || !FiniteBounds(top) || !FiniteBounds(bottom) || bottom.yMin <= top.yMax) return new Rect(0.04f, 0.24f, 0.92f, 0.53f);
                return new Rect(top.xMin / all.width, 1 - bottom.yMin / all.height, top.width / all.width,
                    Mathf.Max(0.2f, (bottom.yMin - top.yMax) / all.height));
            }
        }

        static bool FiniteBounds(Rect r)=>r.width>0&&r.height>0&&FiniteNumber(r.x)&&FiniteNumber(r.y)&&FiniteNumber(r.width)&&FiniteNumber(r.height);
        static bool FiniteNumber(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);

        public GameHud(GameController owner, VisualElement document, StyleSheet style)
        {
            game = owner;startingRecords=(int[])owner.Economy.Profile.mapRecords.Clone(); root = document; root.styleSheets.Add(style); root.AddToClassList("screen"); root.pickingMode = PickingMode.Ignore;
            var regular = Resources.Load<Font>("Fonts/Monocraft"); bold = Resources.Load<Font>("Fonts/Monocraft-Bold");
            if (regular) root.style.unityFontDefinition = FontDefinition.FromFont(regular);
            safe = Box(root, "safe"); safe.pickingMode = PickingMode.Ignore;
            BuildAmbience();
            header = Box(safe, "header"); brand = Box(header, "brand-row");
            BoldText(brand, "Pickaxe<color=#FFD469>Fall</color>", "brand");
            var buttons = Box(brand, "header-buttons");
            profileButton=Button(buttons,L.T("УР. 1"),OpenProfile,"stone-button small-button profile-button");profileButton.name="open-profile";
            journalShortcut=GlyphButton(buttons,"book",L.T("Дневник шахтёра"),()=>OpenJournal(HasRewards()?1:0),"open-journal");
            badge=BoldText(journalShortcut,"!","reward-badge");badge.pickingMode=PickingMode.Ignore;
            sound=GlyphButton(buttons,"gear",L.T("Настройки игры"),OpenSettings,"open-settings");
            stats=Box(header,"wallet");
            Glyph(stats,"coin");
            wallet=BoldText(stats,"0","wallet-value");
#if PICKAXEFALL_DEVTOOLS
            BuildDeveloperShortcut(stats);
#endif
            sceneInfo=Box(safe,"run-top");
            var gauge=Box(sceneInfo,"depth-gauge");
            Glyph(gauge,"down");
            depth=BoldText(gauge,L.T("0 м"),"run-depth");
            Box(sceneInfo,"run-space");
            hudToggle=GlyphButton(sceneInfo,"eye",L.T("Скрыть интерфейс"),ToggleHud,"toggle-hud");
            Box(hudToggle,"hud-eye-slash").pickingMode=PickingMode.Ignore;
            pause=GlyphButton(sceneInfo,"pause",L.T("Пауза"),game.TogglePause,"open-pause");
            window = Box(safe, "hub-window");
            mineView = Box(window, "inventory-panel mine-panel"); mineView.name = "mine-page";
            title = BoldText(mineView, "", "title");
            roulette = Box(mineView, "roulette"); slots = new VisualElement[game.Balance.pickaxes.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = Box(roulette, "tool-slot inset"); Icon(slots[i], PixelArt.Pickaxe(i), "slot-icon");
                slots[i].AddToClassList("tier-"+i);
                BoldText(slots[i], $"{Progression.Number(game.Balance.RollChance(i) * 100)}%", "slot-odds");
            }
            resultArea = Box(mineView, "result-area"); result = Text(resultArea, "", "result");
            runGrid = new ResourceGrid(resultArea, "run-resources", true);BuildPlatformControls();
            action = Button(mineView, L.T("КРУТИТЬ РУЛЕТКУ"), MainAction, "stone-button primary"); action.name = "main-action";action.AddToClassList("reliable-button");
            reliablePresses.Add(new ReliablePress(action,()=>{game.Audio?.Ui(UiSound.Tap);MainAction();},false));
            spinIcon=Glyph(action,"roll","spin-icon");
            BuildReel();
            inventoryView = Page(window, "inventory-page"); BuildInventory(inventoryView);
            shopView = Page(window, "shop-page"); BuildShop(shopView);
            playfield = Box(safe, "playfield"); playfield.pickingMode = PickingMode.Ignore;
            controls = Box(safe, "mining-panel"); var toolRow = Box(controls, "tool-status-row");
            for (int i = 0; i < 5; i++) toolStatuses[i] = new ToolStatus(this, toolRow, i);

            tabs=Box(safe,"tabs");
            string[] captions={L.T("Шахта"),L.T("Рюкзак"),L.T("Улучшения"),L.T("Карты")};
            string[] glyphs={"","bag","anvil","map"};
            for(int i=0;i<tabButtons.Length;i++)
            {
                int index=i;
                var tab=(HubTab)i;
                var button=tabButtons[i]=Button(tabs,"",()=>{
                    if(!game.CanTrade)return;
                    game.Audio?.Ui(UiSound.Navigate);
                    if(index==3)OpenMaps((int)game.CurrentMap);
                    else if(CurrentTab!=tab)game.SelectHubTab(tab);
                },"stone-button tab",UiSound.None);
                button.name=i==3?"open-maps":"tab-"+tab.ToString().ToLowerInvariant();
                Icon(button,i==0?PixelArt.Pickaxe(3):SlateIcons.Get(glyphs[i]),"tab-art");
                BoldText(button,captions[i],"tab-text");
            }
            BuildFeedback();
            toast = BoldText(root, "", "toast"); toast.pickingMode = PickingMode.Ignore; Display(toast, false);
            pauseOverlay = Box(root, "pause-overlay"); var pausePanel = Box(pauseOverlay, "modal-card");
            BoldText(pausePanel, L.T("Пауза"), "title");
            Glyph(Button(pausePanel, L.T("ПРОДОЛЖИТЬ"), game.TogglePause, "stone-button primary"),"play","spin-icon");
            var settings=Button(pausePanel,L.T("НАСТРОЙКИ"),OpenSettings,"stone-button secondary");settings.name="pause-settings";Glyph(settings,"gear","spin-icon");
            modal = Box(root, "modal-overlay"); modal.name = "trade-modal"; Display(modal, false);
            BuildCombat(); game.Changed += Refresh; Refresh();
        }
        public void SelectTab(HubTab tab) { CloseModal(); CurrentTab = tab; Refresh(); }
        public void Tick()
        {
            TickPlatformControls();
#if PICKAXEFALL_DEVTOOLS
            TickDeveloperShortcut();
#endif
            TickSpawner();TickBlockHealth();TickTreasure();TickCombat(); TickPresentation(); TickProfile(); TickTutorial();
            TickFeedback();
            SetText(depth, game.Depth + L.T(" м"));
            if (game.Phase == RunPhase.Mining || game.Phase == RunPhase.Breaking)
            {
                for (int i = 0; i < 5; i++) toolStatuses[i].Update(game.Pickaxes[i], i < game.RunToolCount);

            }
            if (Time.unscaledTime > toastUntil) Display(toast, false);
            Rect area = Screen.safeArea;
            if (area != previousSafeArea || lastWidth != Screen.width || lastHeight != Screen.height)
            {
                previousSafeArea = area; lastWidth = Screen.width; lastHeight = Screen.height;
                float scale = 1080f / Mathf.Max(1, Screen.width);
                // On phones with a small central camera hole it fits in the unused
                // gap between the wordmark and profile. Keep full insets for wide
                // notches, off-centre cutouts and all modal sheets.
                float inset=Screen.height-area.yMax;
#if UNITY_ANDROID && !UNITY_EDITOR
                if(inset>0 && area.xMin==0 && area.xMax==Screen.width && Screen.fullScreen)
                {
                    var cutouts=Screen.cutouts;
                    if(cutouts.Length==1 && cutouts[0].yMax>=Screen.height-1 &&
                       cutouts[0].xMin*scale>=474 && cutouts[0].xMax*scale<=570 &&
                       cutouts[0].height>=inset-1 && inset*scale<=134)
                        inset=Mathf.Min(inset,22/scale);
                }
#endif
                safe.style.paddingTop=8+inset*scale;
                modal.style.paddingTop=pauseOverlay.style.paddingTop=Mathf.Max(40,8+(Screen.height-area.yMax)*scale);
                safe.style.paddingBottom = 16 + area.y * scale;
                safe.style.paddingLeft = 24 + area.xMin * scale; safe.style.paddingRight = 24 + (Screen.width - area.xMax) * scale;
            }
        }
        void Refresh()
        {
            if (!game.Pickaxe) return;
            TickJournalShortcut();
            if(game.Phase is RunPhase.Ready or RunPhase.Equipped)startingRecords[(int)game.CurrentMap]=game.BestDepth;
            if(presentedPhase!=game.Phase)CancelUiPresses();
            bool newResults=game.Phase==RunPhase.Finished && presentedPhase!=RunPhase.Finished;
            if(presentedPhase!=game.Phase)ResetFeedback();
            presentedPhase=game.Phase;
            if(newResults)StartResults();
            if(game.Phase!=RunPhase.Finished){mineView.style.translate=new Translate(0,0,0);mineView.style.opacity=1;}
            bool active = game.Phase == RunPhase.Mining || game.Phase == RunPhase.Breaking;
            if(!active)hudHidden=false;
            ApplyHudVisibility(active);
            bool rolling=game.Phase==RunPhase.Spinning;
            bool finished=game.Phase==RunPhase.Finished;
            Display(reel,rolling);
            Display(header,!active&&!rolling);
            Display(window,!active&&!rolling); Display(tabs,!active&&!rolling); Display(playfield, active);
            Display(mineView, CurrentTab == HubTab.Mine); window.EnableInClassList("mine-window", CurrentTab == HubTab.Mine); Display(inventoryView.GetFirstAncestorOfType<ScrollView>(), CurrentTab == HubTab.Inventory); Display(shopView.GetFirstAncestorOfType<ScrollView>(), CurrentTab == HubTab.Shop);
            Display(pause, game.Phase == RunPhase.Mining); Display(pauseOverlay, game.Paused); Display(sound,game.CanTrade);
            for(int i=0;i<tabButtons.Length;i++)
            {
                tabButtons[i].EnableInClassList("active",i==(int)CurrentTab);
                tabButtons[i].SetEnabled(game.CanTrade);
            }
            controls.EnableInClassList("solo",game.RunToolCount==1);
            controls.EnableInClassList("has-energy", game.AbilityUnlocked(AbilityKind.Dash)||game.AbilityUnlocked(AbilityKind.Plunge));
            action.SetEnabled(game.CanTrade);
            Display(title,finished);
            Display(resultArea,finished);
            Display(roulette,!finished);
            Display(spinIcon,!finished);
            mineView.EnableInClassList("results",finished);
            if(CurrentTab==HubTab.Inventory)RefreshInventory();
            if(CurrentTab==HubTab.Shop)RefreshShop();
            if(finished)
            {
                SetText(runBenefits,game.Benefits.Summary);
                title.text=L.F("Спуск завершён · {0} м",game.Depth);
                result.text=L.F("Добыча на {0} мон.  ·  Блоков: {1}",Short(game.PotentialSaleValue),game.BlocksBroken);
            }
            action.text=finished?L.T("В ШАХТУ"):L.T("КРУТИТЬ РУЛЕТКУ");
        }
        void ToggleHud()
        {
            if(game.Phase!=RunPhase.Mining&&game.Phase!=RunPhase.Breaking)return;
            CancelGesture();hudHidden=!hudHidden;ApplyHudVisibility(true);
        }
        void ApplyHudVisibility(bool active)
        {
            root.EnableInClassList("hud-hidden",hudHidden);
            Display(sceneInfo,active);Display(controls,active&&!hudHidden);Display(hudToggle,active);Display(pause,active&&!hudHidden&&game.Phase==RunPhase.Mining);Display(depth.parent,!hudHidden);
            hudToggle.EnableInClassList("hud-is-hidden",hudHidden);
            hudToggle.tooltip=L.T(hudHidden?"Показать интерфейс":"Скрыть интерфейс");
        }
        static VisualElement Glyph(VisualElement parent,string key,string cls="glyph")
        {
            var art=Icon(parent,SlateIcons.Get(key),cls);
            art.pickingMode=PickingMode.Ignore;
            return art;
        }
        Button GlyphButton(VisualElement parent,string key,string tip,Action pressed,string id)
        {
            var b=Button(parent,"",pressed,"stone-button glyph-button");
            b.name=id;b.tooltip=tip;Glyph(b,key);
            return b;
        }
        public void Toast(string message) { toast.text = L.T(message); toastUntil = Time.unscaledTime + 2.3f; Display(toast, true); }
        public bool CloseModal() { CancelUiPresses();if(tutorialOpen){EndTutorial();return true;} if (modal == null || modal.style.display == DisplayStyle.None) return false; Display(modal, false); modal.Clear(); FinishSettings(); return true; }
        void MainAction() { if(game.PlatformFrozen)return;if (game.Phase == RunPhase.Ready) game.Spin(); else if (game.Phase == RunPhase.Finished) game.RepeatRun(); }
        public void Dispose() { CancelUiPresses(); game.Changed -= Refresh; }
        static void Display(VisualElement element, bool visible) => element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        static void SetText(Label label, string value) { if (label.text != value) label.text = L.T(value); }
        static VisualElement Box(VisualElement parent, string classes) { var item = new VisualElement(); AddClasses(item, classes); parent.Add(item); return item; }
        static Label Text(VisualElement parent, string text, string classes) { var item = new Label(L.T(text)); AddClasses(item, classes); parent.Add(item); return item; }
        Label BoldText(VisualElement parent, string text, string classes) { var item = Text(parent, text, classes); if (bold) item.style.unityFontDefinition = FontDefinition.FromFont(bold); return item; }
        static VisualElement Icon(VisualElement parent, Sprite sprite, string classes) { var icon = Box(parent, classes); icon.style.backgroundImage = Background.FromSprite(sprite); return icon; }
        Button Button(VisualElement parent, string text, Action click, string classes,UiSound cue=UiSound.Tap)
        {
            var button = new Button(()=>{game.Audio?.Ui(cue);click();}) { text = L.T(text) };
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            button.userData = click; // Command binding for isolated development previews.
#endif
            if (bold) button.style.unityFontDefinition = FontDefinition.FromFont(bold); AddClasses(button, classes); parent.Add(button); return button; }
        Label Stat(VisualElement parent, string title, string value) { var slot = Box(parent, "stat inset"); Text(slot, title, "stat-title"); return BoldText(slot, value, "stat-value"); }
        static void AddClasses(VisualElement element, string classes) { foreach (string name in classes.Split(' ')) element.AddToClassList(name); }
        static VisualElement Page(VisualElement parent, string name)
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical) { name = name + "-scroll" }; scroll.AddToClassList("page-scroll");
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden; parent.Add(scroll);
            var body = Box(scroll.contentContainer, "inventory-panel"); body.name = name; return body;
        }
        public static string Short(long n) => n >= 1000000000 ? Progression.Number(n / 1000000000d) + L.T(" млрд") : n >= 1000000 ? Progression.Number(n / 1000000d) + L.T(" млн") : n >= 10000 ? Progression.Number(n / 1000d) + L.T(" тыс") : n.ToString();
        static string Exact(long n) => n.ToString("N0", L.Culture);

        sealed class ToolStatus
        {
            readonly GameHud owner;
            readonly VisualElement box, icon, fill;
            readonly Label value;
            int tier = -1, hp = -1, max = -1;
            public ToolStatus(GameHud hud, VisualElement parent, int index)
            {
                box = Box(parent, "tool-status"); box.name = "tool-select-" + index;
                box.RegisterCallback<ClickEvent>(e => { if (hud.game.ControlsAvailable) hud.game.SelectTool(index); e.StopPropagation(); });
                owner = hud;
                icon = Icon(box, PixelArt.Pickaxe(0), "tool-status-icon");
                Glyph(box,"heart","heart-icon");
                value = hud.BoldText(box, "", "tool-health"); value.name = "health-" + index;
                fill = Box(Box(box, "health-track"), "health-fill");
            }
            public void Update(FallingPickaxe tool, bool visible)
            {
                Display(box, visible); if (!visible) return;
                box.EnableInClassList("tool-selected", tool.IsAlive && owner.game.LivingToolCount>1 && owner.game.SelectedToolIndex == tool.ToolIndex);
                int state=tool.Tier*4+tool.WearStage;
                if(tier!=state){tier=state;icon.style.backgroundImage=Background.FromSprite(PixelArt.Worn(tool.Tier,tool.WearStage));}
                int current = tool.IsAlive ? tool.Durability : 0;
                if (hp == current && max == tool.MaxDurability) return;
                hp = current; max = tool.MaxDurability; value.text = L.T(hp + "/" + max);
                fill.style.width = Length.Percent(100f * hp / max); box.style.opacity = hp > 0 ? 1 : 0.4f;
                fill.style.backgroundColor = (Color)(hp > max / 4 ? new Color32(107, 162, 52, 255) : new Color32(193, 74, 43, 255));
            }
        }
        sealed class ResourceGrid
        {
            readonly Label[] counts = new Label[ResourceInventory.SlotCount]; readonly long[] previous = new long[ResourceInventory.SlotCount];
            public ResourceGrid(VisualElement parent, string name, bool compact)
            {
                var grid = Box(parent, compact ? "resource-grid compact" : "resource-grid"); grid.name = name;
                foreach(var kind in ResourceInventory.Materials)
                {
                    int i=(int)kind;previous[i] = -1; var slot = Box(grid, "resource-slot inset");
                    Icon(slot, PixelArt.ResourceIcon(kind), "resource-icon");
                    counts[i] = Text(slot, "0", "stack-count"); counts[i].name = "count-" + kind;
                    if (!compact) Text(slot, kind == BlockKind.Deepstone ? L.T("Сланец") : GameBalance.BlockName(kind), "resource-name");
                }
            }
            public void Update(Func<BlockKind, long> quantity,Func<BlockKind,bool> visible=null)
            {
                foreach(var kind in ResourceInventory.Materials){int i=(int)kind;long n=quantity(kind);Display(counts[i].parent,visible!=null?visible(kind):n>0);if(n==previous[i])continue;previous[i]=n;counts[i].text= L.T(Short(n));}
            }
        }
    }
}
