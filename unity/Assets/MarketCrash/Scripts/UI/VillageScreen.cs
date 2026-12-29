using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>
    /// Your saved farm: pick a seed and tap a bare plot to plant, tap a ripe one to sell it, buy land, and look
    /// at the neighbours' farms. Crops grow in real time, also while the app is closed.
    /// </summary>
    public class VillageScreen : RoomScreen
    {
        private const float RefreshSeconds = 0.5f;
        private const float MessageSeconds = 4f;

        private Label titleLabel;
        private Label statsLabel;
        private Label visitLabel;
        private Label hintLabel;
        private VisualElement chips;
        private VisualElement visitRow;
        private VisualElement sheet;
        private VisualElement ownTools;
        private Button landButton;
        private Button harvestButton;
        private SeedTiles seeds;
        private WeatherChip weather;
        private float nextRefresh;
        private string message;
        private float messageUntil;

        /// <summary>Which farm is on show: 0 is yours, then the neighbours as in VillageSnapshot.MineFirst.</summary>
        public int Visiting { get; private set; }

        protected override string ScreenName => "village";

        private VillageSnapshot Village => Client.Village;

        protected override bool ShouldShow(RoomSnapshot room) => room == null && Village != null;

        protected override void Bind()
        {
            chips = Root.Q("chips");
            sheet = Root.Q(className: "sheet");
            titleLabel = Root.Q<Label>("title-label");
            statsLabel = Root.Q<Label>("stats-label");
            visitRow = Root.Q("visit-row");
            visitLabel = Root.Q<Label>("visit-label");
            hintLabel = Root.Q<Label>("hint-label");
            ownTools = Root.Q("own-tools");
            landButton = Root.Q<Button>("land-button");
            harvestButton = Root.Q<Button>("harvest-button");
            seeds = new SeedTiles(Root.Q("seed-list"), () => Say(null));
            weather = new WeatherChip(Root.Q("weather-chip"));

            landButton.clicked += () => Act(Client.BuyLand());
            harvestButton.clicked += () => Act(Client.HarvestPlots(RipePlots()));
            Root.Q<Button>("previous-button").clicked += () => Visit(-1);
            Root.Q<Button>("next-button").clicked += () => Visit(1);
            Root.Q<Button>("copy-button").clicked += CopyCode;
            Root.Q<Button>("home-button").clicked += () => Client.CloseVillage();
        }

        /// <summary>The part of the screen between the panels, or false while hidden.</summary>
        public bool TryGetFreeArea(out Vector2 area)
        {
            area = default;
            return IsShown && UiElements.TryGetGap(chips, sheet, out area);
        }

        /// <summary>One of your plots was tapped in the 3D world.</summary>
        public void TapPlot(int plot)
        {
            if (!IsShown || Visiting != 0) return;
            var plots = Village.Mine.Plots;
            if (plot >= plots.Count) Say("You don't own this plot yet. You can buy land below.");
            else if (plots[plot] == null) Act(Client.PlantPlot(plot, seeds.PickedId));
            else if (plots[plot].IsRipe(Client.ServerNowMs)) Act(Client.HarvestPlots(new[] { plot }));
            else Say($"{CropOf(plots[plot].Crop).Name} is ready in {TimeLeft(plots[plot])}");
        }

        protected override void Render(RoomSnapshot room)
        {
            Visiting = Mathf.Min(Visiting, Village.Farms.Count - 1);
            seeds.Build(Village.Crops.Select(crop => (crop.Id, crop.Name, UiText.Duration(crop.GrowMinutesNow * 60))));
            foreach (var crop in Village.Crops.Where(crop => crop.GrowMinutesNow != crop.GrowMinutes))
                seeds.ToneCaption(crop.Id, crop.GrowMinutesNow < crop.GrowMinutes);
            Refresh();
        }

        private void Update()
        {
            if (!IsShown || Time.time < nextRefresh) return;
            nextRefresh = Time.time + RefreshSeconds;
            Refresh();
        }

        private void Refresh()
        {
            var farm = Village.MineFirst[Visiting];
            titleLabel.text = $"Village {Village.Code}";
            statsLabel.text = $"{farm.Coins} coins | {farm.Plots.Count}/{Village.MaxPlots} plots | {UiText.Plural(Village.Farms.Count, "farm")}";
            weather.Show(Village.WeatherFrom(Client.ServerNowMs), Client.ServerNowMs);
            visitRow.EnableInClassList("hidden", Village.Farms.Count < 2);
            visitLabel.text = Visiting == 0 ? "Your farm" : $"{UiText.Plain(farm.Name)}'s farm";
            ownTools.EnableInClassList("hidden", Visiting != 0);
            hintLabel.text = message != null && Time.time < messageUntil ? message : Visiting == 0 ? SeedHint() : NextHarvest(farm);

            var ripe = RipePlots().Length;
            harvestButton.text = ripe > 0 ? $"Harvest {ripe}" : NextHarvest(Village.Mine);
            harvestButton.SetEnabled(ripe > 0);
            var landPrice = Village.Mine.LandPrice;
            landButton.text = landPrice == null ? "No more land" : $"Land {landPrice}";
            landButton.SetEnabled(landPrice != null);
        }

        private string SeedHint()
        {
            var seed = CropOf(seeds.PickedId);
            return $"{seed.Name}: costs {seed.SeedCost}, sells for {seed.Price}. {Taste(seed)}";
        }

        private static string Taste(VillageCrop seed)
        {
            var likes = seed.Growth.Where(growth => growth.Value > 1f).Select(growth => growth.Key).ToList();
            var dislikes = seed.Growth.Where(growth => growth.Value < 1f).Select(growth => growth.Key).ToList();
            return $"Likes {string.Join(" and ", likes)}, not {string.Join(" or ", dislikes)}.";
        }

        private string NextHarvest(VillageFarm farm)
        {
            var growing = farm.Plots.Where(planting => planting != null).ToList();
            if (growing.Count == 0) return "Nothing planted";
            var next = growing.OrderBy(planting => planting.ReadyAt).First();
            return next.IsRipe(Client.ServerNowMs) ? "Ready to harvest" : $"{CropOf(next.Crop).Name} in {TimeLeft(next)}";
        }

        private int[] RipePlots()
        {
            var plots = Village.Mine.Plots;
            return Enumerable.Range(0, plots.Count).Where(i => plots[i] != null && plots[i].IsRipe(Client.ServerNowMs)).ToArray();
        }

        private string TimeLeft(Planting planting) =>
            UiText.Duration(Mathf.CeilToInt((planting.ReadyAt - Client.ServerNowMs) / 1000f));

        private VillageCrop CropOf(string id) => Village.Crops.First(crop => crop.Id == id);

        private void Visit(int step)
        {
            Visiting = (Visiting + step + Village.Farms.Count) % Village.Farms.Count;
            Say(null);
        }

        private void CopyCode()
        {
            GUIUtility.systemCopyBuffer = Village.Code;
            Say($"Copied {Village.Code}. Friends can join with it.");
        }

        private void Act(System.Threading.Tasks.Task action)
        {
            Say(null);
            Run(action);
        }

        private void Say(string text)
        {
            message = text;
            messageUntil = Time.time + MessageSeconds;
            ShowError("");
            Refresh();
        }
    }
}
