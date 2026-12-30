using System;
using System.Linq;
using System.Threading.Tasks;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Seeds to plant by tapping bare plots, giant ones from the merchant first, and one button that brings in everything that is ready.</summary>
    public class SeedTab : VillageTab
    {
        private const string GiantPrefix = "giant-";

        private readonly Button harvestButton;

        public SeedTab(VisualElement root, IVillageDesk desk, Action<VillageTab> opened) : base(root, "seed", desk, opened)
        {
            harvestButton = root.Q<Button>("harvest-button");
            harvestButton.clicked += () => Desk.Act(HarvestAll());
        }

        public override void Refresh()
        {
            var level = Village.Mine.Level;
            var nextLevel = Village.Crops.Where(crop => crop.Level > level).Select(crop => crop.Level).DefaultIfEmpty(level).Min();
            var seeds = Village.Crops.Where(crop => crop.Level <= nextLevel).Select(crop => TileOf(crop, level));
            Tiles.Show(Village.Crops.Where(crop => Own.GiantSeedsOf(crop.Id) > 0).Select(GiantTileOf).Concat(seeds).ToList());
            Hint = IsGiant ? GiantHintFor(PickedCrop) : HintFor(PickedCrop, level);

            var ready = RipePlots().Length + ReadyAnimals();
            harvestButton.text = ready > 0 ? $"Harvest {ready}" : NextHarvest();
            harvestButton.SetEnabled(ready > 0);
        }

        private bool IsGiant => Tiles.PickedId.StartsWith(GiantPrefix, StringComparison.Ordinal);

        private VillageCrop PickedCrop => Village.CropOf(IsGiant ? Tiles.PickedId.Substring(GiantPrefix.Length) : Tiles.PickedId);

        /// <summary>Plants the picked seed, and tells what the soil makes of it.</summary>
        public void Plant(int plot)
        {
            var before = Own.Soil.ElementAtOrDefault(plot);
            Desk.Act(Client.PlantPlot(plot, PickedCrop.Id, IsGiant), SoilNews(before, PickedCrop));
        }

        public void Harvest(int plot)
        {
            var planting = Village.Mine.Plots[plot];
            var crop = Village.CropOf(planting.Crop);
            var again = planting.Picked + 1 < crop.Pickings ? $" More in {UiText.Duration(crop.RegrowMinutes * 60)}." : "";
            Desk.Act(Client.HarvestPlots(new[] { plot }), $"{UiText.Plural(planting.Crates, "crate")} of {crop.Name.ToLowerInvariant()} in the store.{again}");
        }

        private static PickTiles.Tile TileOf(VillageCrop crop, int level) => new PickTiles.Tile
        {
            Id = crop.Id,
            Name = crop.Name,
            Locked = crop.Level > level,
            Caption = crop.Level > level ? $"Level {crop.Level}" : UiText.Duration(crop.GrowMinutesNow * 60),
            CaptionTone = crop.Level > level || crop.GrowMinutesNow == crop.GrowMinutes ? PickTiles.Tone.Plain
                : crop.GrowMinutesNow < crop.GrowMinutes ? PickTiles.Tone.Good : PickTiles.Tone.Bad,
        };

        private static PickTiles.Tile GiantTileOf(VillageCrop crop) => new PickTiles.Tile
        {
            Id = GiantPrefix + crop.Id,
            Name = "Giant",
            Icons = new[] { crop.Id },
            Caption = UiText.Duration(crop.GrowMinutesNow * 60),
            CaptionTone = PickTiles.Tone.Good,
            Count = Own.GiantSeedsOf(crop.Id),
        };

        private static string GiantHintFor(VillageCrop seed) => $"Giant {seed.Many}: you have {UiText.Plural(Own.GiantSeedsOf(seed.Id), "seed")} from the merchant. Each gives twice the crates.";

        private static string HintFor(VillageCrop seed, int level)
        {
            if (seed.Level > level) return $"{seed.Name} opens at level {seed.Level}. Harvests and orders teach you.";
            var harvests = seed.Pickings > 1 ? $"{seed.Pickings} x " : "";
            var likes = seed.Growth.Where(growth => growth.Value > 1f).Select(growth => WeatherText.NameOf(growth.Key));
            var extra = Own.StarterSeeds > 0 ? $"Your next {UiText.Plural(Own.StarterSeeds, "seed")} cost half."
                : Village.Season.Crops.Contains(seed.Id) ? $"In season: grows faster this {Village.Season.Name.ToLowerInvariant()}."
                : $"Likes {string.Join(", ", likes)}.";
            return $"{seed.Name}: seed {seed.SeedCost}, {harvests}{seed.Crates} crates at {seed.Price}. {extra}";
        }

        private static string SoilNews(string before, VillageCrop now)
        {
            if (before == null || now.Id == VillageSnapshot.SoilFeeder) return null;
            if (before == now.Id) return $"{now.Name} again? The soil is tired and gives a crate less.";
            return before == VillageSnapshot.SoilFeeder ? "Beans fed this soil. It gives a crate more." : null;
        }

        private static string NextHarvest()
        {
            var crops = Village.Mine.Plots.Where(planting => planting != null).Select(planting => (name: Village.CropOf(planting.Crop).Name, readyAt: planting.ReadyAt));
            var products = Village.Mine.Estate.Animals.Select(animal => (name: Village.ProductOf(animal), readyAt: animal.ReadyAt));
            var coming = crops.Concat(products).OrderBy(item => item.readyAt).ToList();
            return coming.Count == 0 ? "Nothing planted" : $"{coming[0].name} in {UiText.TimeLeft(coming[0].readyAt, Client.ServerNowMs)}";
        }

        private static async Task HarvestAll()
        {
            var ripe = RipePlots();
            var products = ReadyAnimals();
            if (products > 0) await Client.CollectProducts();
            if (ripe.Length > 0) await Client.HarvestPlots(ripe);
        }

        private static int ReadyAnimals() => Village.Mine.Estate.Animals.Count(animal => animal.IsReady(Client.ServerNowMs));

        private static int[] RipePlots()
        {
            var plots = Village.Mine.Plots;
            return Enumerable.Range(0, plots.Count).Where(i => plots[i] != null && plots[i].IsRipe(Client.ServerNowMs)).ToArray();
        }
    }
}
