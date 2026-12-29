using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>
    /// Your saved farm: pick a seed and tap a bare plot to plant, tap a ripe one to sell it, spend your
    /// coins in the shop, and look at the neighbours' farms. Crops grow in real time, also while the app is closed.
    /// </summary>
    public class VillageScreen : RoomScreen
    {
        private const float RefreshSeconds = 0.5f;
        private const float MessageSeconds = 4f;

        private Label coinsLabel;
        private Label plotsLabel;
        private Label visitLabel;
        private Label hintLabel;
        private VisualElement chips;
        private VisualElement visitRow;
        private VisualElement sheet;
        private VisualElement ownTools;
        private VisualElement[] seedParts;
        private VisualElement[] shopParts;
        private Button shopButton;
        private VisualElement shopIcon;
        private Button harvestButton;
        private PickTiles seeds;
        private ShopPanel shop;
        private bool shopping;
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
            coinsLabel = Root.Q<Label>("coins-label");
            plotsLabel = Root.Q<Label>("plots-label");
            visitRow = Root.Q("visit-row");
            visitLabel = Root.Q<Label>("visit-label");
            hintLabel = Root.Q<Label>("hint-label");
            ownTools = Root.Q("own-tools");
            seedParts = new[] { Root.Q("seed-list"), Root.Q("seed-row") };
            shopParts = new[] { Root.Q("shop-list"), Root.Q("shop-row") };
            shopButton = Root.Q<Button>("shop-button");
            shopIcon = Root.Q("shop-icon");
            harvestButton = Root.Q<Button>("harvest-button");
            seeds = new PickTiles(Root.Q("seed-list"), () => Say(null));
            shop = new ShopPanel(Root, Act, () => Say(null));
            weather = new WeatherChip(Root.Q("weather-chip"));

            shopButton.clicked += ToggleShop;
            harvestButton.clicked += () => Act(HarvestAll());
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
            if (plot >= plots.Count) Say("You don't own this plot yet. The shop sells land.");
            else if (plots[plot] == null) Act(Client.PlantPlot(plot, seeds.PickedId));
            else if (plots[plot].IsRipe(Client.ServerNowMs)) Act(Client.HarvestPlots(new[] { plot }));
            else Say($"{CropOf(plots[plot].Crop).Name} is ready in {TimeLeft(plots[plot].ReadyAt)}");
        }

        /// <summary>One of your animals was tapped in the 3D world.</summary>
        public void TapAnimal(int index)
        {
            if (!IsShown || Visiting != 0 || index >= Village.Mine.Estate.Animals.Count) return;
            var animal = Village.Mine.Estate.Animals[index];
            if (animal.IsReady(Client.ServerNowMs)) Act(Client.CollectProducts());
            else Say($"{ProductOf(animal)} in {TimeLeft(animal.ReadyAt)}");
        }

        protected override void Render(RoomSnapshot room)
        {
            Visiting = Mathf.Min(Visiting, Village.Farms.Count - 1);
            seeds.Build(Village.Crops.Select(crop => (crop.Id, crop.Name, UiText.Duration(crop.GrowMinutesNow * 60))));
            foreach (var crop in Village.Crops.Where(crop => crop.GrowMinutesNow != crop.GrowMinutes))
                seeds.ToneCaption(crop.Id, crop.GrowMinutesNow < crop.GrowMinutes);
            shop.Build();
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
            coinsLabel.text = farm.Coins.ToString();
            plotsLabel.text = $"{farm.Plots.Count}/{Village.MaxPlots}";
            weather.Show(Village.WeatherFrom(Client.ServerNowMs), Client.ServerNowMs);
            visitRow.EnableInClassList("hidden", Village.Farms.Count < 2);
            visitLabel.text = Visiting == 0 ? "Your farm" : $"{UiText.Plain(farm.Name)}'s farm";
            ownTools.EnableInClassList("hidden", Visiting != 0);
            foreach (var part in seedParts) part.EnableInClassList("hidden", shopping);
            foreach (var part in shopParts) part.EnableInClassList("hidden", !shopping);
            shopButton.text = shopping ? "Seeds" : "Shop";
            UiElements.SetIcon(shopIcon, shopping ? "seeds" : "shop");
            shop.Refresh();
            hintLabel.text = message != null && Time.time < messageUntil ? message : Visiting != 0 ? NextHarvest(farm) : shopping ? shop.Hint : SeedHint();

            var ripe = RipePlots().Length + ReadyAnimals();
            harvestButton.text = ripe > 0 ? $"Harvest {ripe}" : NextHarvest(Village.Mine);
            harvestButton.SetEnabled(ripe > 0);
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
            var crops = farm.Plots.Where(planting => planting != null).Select(planting => (name: CropOf(planting.Crop).Name, readyAt: planting.ReadyAt));
            var products = farm.Estate.Animals.Select(animal => (name: ProductOf(animal), readyAt: animal.ReadyAt));
            var coming = crops.Concat(products).OrderBy(item => item.readyAt).ToList();
            if (coming.Count == 0) return "Nothing planted";
            return coming[0].readyAt <= Client.ServerNowMs ? "Ready to harvest" : $"{coming[0].name} in {TimeLeft(coming[0].readyAt)}";
        }

        private async Task HarvestAll()
        {
            var ripe = RipePlots();
            var products = ReadyAnimals();
            if (ripe.Length > 0) await Client.HarvestPlots(ripe);
            if (products > 0) await Client.CollectProducts();
        }

        private int ReadyAnimals() => Village.Mine.Estate.Animals.Count(animal => animal.IsReady(Client.ServerNowMs));

        private string ProductOf(Animal animal) => UiText.Title(Village.Shop.Animals.First(offer => offer.Kind == animal.Kind).Product);

        private int[] RipePlots()
        {
            var plots = Village.Mine.Plots;
            return Enumerable.Range(0, plots.Count).Where(i => plots[i] != null && plots[i].IsRipe(Client.ServerNowMs)).ToArray();
        }

        private string TimeLeft(long readyAt) =>
            UiText.Duration(Mathf.CeilToInt((readyAt - Client.ServerNowMs) / 1000f));

        private VillageCrop CropOf(string id) => Village.Crops.First(crop => crop.Id == id);

        private void Visit(int step)
        {
            Visiting = (Visiting + step + Village.Farms.Count) % Village.Farms.Count;
            Say(null);
        }

        private void ToggleShop()
        {
            shopping = !shopping;
            Say(null);
        }

        private void CopyCode()
        {
            GUIUtility.systemCopyBuffer = Village.Code;
            Say($"Copied your village code {Village.Code}. Friends can join with it.");
        }

        private void Act(Task action)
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
