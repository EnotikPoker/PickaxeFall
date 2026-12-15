using UnityEngine;
using UnityEngine.UIElements;

namespace PickaxeFall
{
    public sealed partial class GameHud
    {
        readonly MiningGesture gesture = new();
        Label steering;
        static string EnergyPair(RunUpgrades u,bool time) {string Show(float cost)=>time?Progression.Number(u.EnergyCost(cost)/u.EnergyPerSecond)+"s":Mathf.FloorToInt(u.MaxEnergy/u.EnergyCost(cost)+.0001f).ToString();return "→"+Show(u.Config.dashCost)+" ↓"+Show(u.Config.plungeCost);}
        int gesturePointer = -1;
        Label energyLabel, abilityPrices, runBenefits;
        VisualElement energyFill, energyPanel;
        readonly VisualElement[] marks=new VisualElement[2];
        int shownEnergy = -1, shownMaximum = -1, shownSelection = -1;
        RunUpgrades shownUpgrades;
        public bool ModalOpen => game.Presenting || game.TrialOpen || tutorialOpen || modal != null && modal.style.display != DisplayStyle.None;
        void BuildCombat()
        {
            steering=BoldText(root,"","title");
            steering.style.position=Position.Absolute;
            steering.pickingMode=PickingMode.Ignore;
            Display(steering,false);
            playfield.name = "gesture-field"; playfield.pickingMode = PickingMode.Position;
            playfield.RegisterCallback<PointerDownEvent>(e =>
            {
                if (gesturePointer >= 0 || e.button != 0 || !game.ControlsAvailable) return;
                gesturePointer = e.pointerId; gesture.Begin(e.position, Time.unscaledTime); playfield.CapturePointer(e.pointerId); e.StopPropagation();
            });
            playfield.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId != gesturePointer) return;
                if (!game.ControlsAvailable || !playfield.worldBound.Contains(e.position)) CancelGesture(); else gesture.Move(e.position);
            });
            playfield.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.pointerId != gesturePointer) return;
                bool recognized = gesture.End(e.position, Time.unscaledTime, out var kind, out var direction);
                CancelGesture();
                if (recognized && game.ControlsAvailable && game.AbilityUnlocked(kind) && playfield.worldBound.Contains(e.position))
                {
                    bool accepted = game.TryUseAbility(kind, direction);
                    if (!accepted) Toast(game.Energy.CanSpend(game.AbilityCost(kind)) ? L.T("ДОЖДИСЬ ОКОНЧАНИЯ ПРОБИТИЯ") : L.T("НУЖНО БОЛЬШЕ ЭНЕРГИИ"));
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    Debug.Log($"PICKAXEFALL_GESTURE: {kind}; accepted={accepted}; selected={game.SelectedToolIndex}; energy={game.Energy.Value}");
#endif
                }
                e.StopPropagation();
            });
            playfield.RegisterCallback<PointerCancelEvent>(_ => CancelGesture());
            playfield.RegisterCallback<PointerCaptureOutEvent>(_ => { gesture.Cancel(); gesturePointer = -1; });
            var energy = energyPanel = Box(controls, "energy-panel"); controls.Insert(0, energy);
            Glyph(energy,"bolt","bolt-icon");
            energyLabel = BoldText(energy, "", "energy-label"); energyLabel.name = "run-energy";
            energyFill = Box(Box(energy, "energy-track"), "energy-fill");
            for(int i=0;i<marks.Length;i++)
            {
                var marker=marks[i]=Box(energyFill.parent,"");
                marker.style.position=Position.Absolute;
                marker.style.width=4;
                marker.style.height=Length.Percent(48);
                marker.style.top=Length.Percent(i*50);
                marker.style.backgroundColor=i==0?new Color(.4f,1,1):new Color(1,.84f,.26f);
                marker.pickingMode=PickingMode.Ignore;
            }
            abilityPrices = Text(energy, "", "ability-help");
            runBenefits = Text(resultArea, "", "benefit-summary");
            Button(resultArea, L.T("ПОЛЬЗА УЛУЧШЕНИЙ"), ShowBenefits, "stone-button benefits-button").name = "show-benefits";
        }
        public void CancelGesture()
        {
            game.Steer=0; int pointer = gesturePointer; gesturePointer = -1; gesture.Cancel();
            if (pointer >= 0 && playfield.HasPointerCapture(pointer)) playfield.ReleasePointer(pointer);
        }
        void TickCombat()
        {
            Display(energyPanel,game.AbilityUnlocked(AbilityKind.Dash)||game.AbilityUnlocked(AbilityKind.Plunge));
            if (!game.ControlsAvailable) CancelGesture();
            int side = gesture.Hold(Time.unscaledTime,root.worldBound.center.x);
            if (Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)) side=-1;
            if (Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)) side=1;
            game.Steer = game.ControlsAvailable ? side : 0;
            bool show=game.Steer!=0 && game.SelectedTool && Camera.main && !hudHidden;
            Display(steering,show);
            if(show)
            {
                var point=Camera.main.WorldToViewportPoint(game.SelectedTool.transform.position);
                steering.style.left=point.x*root.resolvedStyle.width+side*42-10;
                steering.style.top=(1-point.y)*root.resolvedStyle.height-15;
                steering.style.opacity=.65f;
                SetText(steering,side<0?"←":"→");
            }
            int value = Mathf.RoundToInt(game.Energy.Value * 10), maximum = Mathf.RoundToInt(game.Energy.Maximum * 10);
            if (shownEnergy != value || shownMaximum != maximum || shownSelection != game.SelectedToolIndex)
            {
                shownEnergy = value; shownMaximum = maximum; shownSelection = game.SelectedToolIndex;
                SetText(energyLabel, L.F("{0}/{1}", Mathf.FloorToInt(game.Energy.Value), Mathf.FloorToInt(game.Energy.Maximum)));
                energyFill.style.width = Length.Percent(game.Energy.Maximum > 0 ? 100 * game.Energy.Value / game.Energy.Maximum : 0);
            }
            if (shownUpgrades != game.RunUpgrades)
            {
                shownUpgrades = game.RunUpgrades;
                for(int i=0;i<marks.Length;i++)
                {
                    var kind=(AbilityKind)i;
                    Display(marks[i],game.AbilityUnlocked(kind));
                    marks[i].style.left=Length.Percent(100*game.AbilityCost(kind)/Mathf.Max(1,game.Energy.Maximum));
                }
                string dash=game.AbilityUnlocked(AbilityKind.Dash)?Progression.Number(game.AbilityCost(AbilityKind.Dash)):"";
                string plunge=game.AbilityUnlocked(AbilityKind.Plunge)?Progression.Number(game.AbilityCost(AbilityKind.Plunge)):"";
                SetText(abilityPrices,(game.AbilityUnlocked(AbilityKind.Dash)?"→ "+dash:"")+(game.AbilityUnlocked(AbilityKind.Dash)&&game.AbilityUnlocked(AbilityKind.Plunge)?" · ":"")+(game.AbilityUnlocked(AbilityKind.Plunge)?"↓ "+plunge:""));
            }
        }
        void ShowBenefits()
        {
            if (game.Phase != RunPhase.Finished) return;
            var card = OpenModal(L.T("Польза улучшений")); Text(card, game.Benefits.Details(game.Energy.Earned), "description");
            Button(card, L.T("ГОТОВО"), () => CloseModal(), "stone-button primary");
        }
    }
}
