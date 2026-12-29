using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Games.Farming;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>
    /// Plant stage: pick a seed, tap plots in the 3D field to plant it, choose land to buy, then lock in. Can be
    /// changed until time is up.
    /// </summary>
    public class PlantPanel
    {
        private const int NoPhase = -1;

        private readonly PlantPlan plan = new PlantPlan();
        private readonly Dictionary<string, VisualElement> seedTiles = new Dictionary<string, VisualElement>();
        private readonly Label seedHint;
        private readonly VisualElement cropList;
        private readonly Label landCaption;
        private readonly Stepper landStepper;
        private readonly Button lockButton;
        private readonly Action<IReadOnlyList<string>> planChanged;
        private FarmingView view;
        private string seedId;
        private bool canAct;
        private bool sent;
        private bool changedSinceSent;
        private int phaseSeq = NoPhase;

        /// <param name="submit">Sends the plan to the server.</param>
        /// <param name="planChanged">Called with the crop in each plot on every redraw, for the 3D field.</param>
        public PlantPanel(VisualElement root, Action<PlantMove> submit, Action<IReadOnlyList<string>> planChanged)
        {
            this.planChanged = planChanged;
            seedHint = root.Q<Label>("seed-hint");
            cropList = root.Q("crop-list");
            landCaption = root.Q<Label>("land-caption");
            lockButton = root.Q<Button>("lock-button");
            landStepper = new Stepper(step => Change(() => plan.ChangeLand(step)));
            root.Q("land-row").Add(landStepper);
            lockButton.clicked += () =>
            {
                changedSinceSent = false;
                submit(plan.ToMove());
                Refresh();
            };
        }

        public void Render(PhaseSummary phase, FarmingView current)
        {
            view = current;
            canAct = phase.CanAct && view.Me != null;
            sent = phase.YourMove != null && phase.YourMove.HasValues;
            if (phaseSeq != phase.Seq)
            {
                phaseSeq = phase.Seq;
                changedSinceSent = false;
                plan.Reset(view, sent ? phase.YourMove.ToObject<PlantMove>() : null);
                seedId ??= view.Crops[0].Id;
                BuildCrops();
            }
            Refresh();
        }

        /// <summary>Plants the picked seed in a plot, or clears the plot if that seed is already there.</summary>
        public void TapPlot(int plot)
        {
            if (!canAct) return;
            var seed = view.Crops.First(crop => crop.Id == seedId);
            if (!plan.Owns(plot)) seedHint.text = "You don't own this plot yet. Buy land below, it is ready next season.";
            else if (plan.Field[plot] == seedId) Change(() => plan.SetPlot(plot, null));
            else if (plan.CanPlant(view, plot, seed)) Change(() => plan.SetPlot(plot, seedId));
            else seedHint.text = $"Not enough coins for {seed.Name}";
        }

        private void PickSeed(string cropId)
        {
            seedId = cropId;
            Refresh();
        }

        private void BuildCrops()
        {
            cropList.Clear();
            seedTiles.Clear();
            foreach (var crop in view.Crops)
            {
                var tile = UiElements.Box("tile");
                tile.Add(UiElements.CropToken(crop));
                tile.Add(UiElements.Text(crop.Name, "tile-title"));
                tile.Add(UiElements.Text(crop.SeedCost.ToString(), "tile-caption"));
                tile.Add(UiElements.Text("", "tile-count"));
                tile.RegisterCallback<ClickEvent>(_ => PickSeed(crop.Id));
                seedTiles[crop.Id] = tile;
                cropList.Add(tile);
            }
        }

        private void Change(Action edit)
        {
            edit();
            changedSinceSent = true;
            Refresh();
        }

        private void Refresh()
        {
            if (view.Me == null)
            {
                lockButton.SetEnabled(false);
                return;
            }

            foreach (var crop in view.Crops)
            {
                var count = plan.PlotsOf(crop);
                var tile = seedTiles[crop.Id];
                var badge = tile.Q<Label>(className: "tile-count");
                badge.text = count.ToString();
                badge.EnableInClassList("hidden", count == 0);
                tile.EnableInClassList("tile--picked", crop.Id == seedId);
            }
            var seed = view.Crops.First(crop => crop.Id == seedId);
            seedHint.text = $"{seed.Name}: costs {seed.SeedCost}, sells for about {seed.BasePrice}. Tap your plots.";
            landStepper.Set(plan.BuyLand, canAct && plan.BuyLand > 0, canAct && plan.CanAddLand(view));
            landCaption.text = $"Land\n{plan.NextLandPrice(view)} coins";

            var lockedIn = sent && !changedSinceSent;
            var action = lockedIn ? "Locked in" : sent ? "Update plan" : "Lock in";
            lockButton.text = $"{action} ({plan.Cost(view)} coins)";
            lockButton.SetEnabled(canAct && !lockedIn);
            planChanged(plan.Field);
        }
    }
}
