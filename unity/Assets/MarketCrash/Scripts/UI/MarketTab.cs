using System;
using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Your store and today's prices. Selling a lot at once lowers the price, so it can pay to wait.</summary>
    public class MarketTab : VillageTab
    {
        private const int Few = 4;
        private const float ClearlyBetter = 1.08f;
        private const float ClearlyWorse = 0.92f;

        private readonly Button fewButton;
        private readonly Button allButton;

        public MarketTab(VisualElement root, IVillageDesk desk, Action<VillageTab> opened) : base(root, "market", desk, opened)
        {
            fewButton = root.Q<Button>("sell-few-button");
            allButton = root.Q<Button>("sell-all-button");
            fewButton.text = $"Sell {Few}";
            fewButton.clicked += () => Sell(Few);
            allButton.clicked += () => Sell(Own.CratesOf(Tiles.PickedId));
        }

        public override void Refresh()
        {
            Tiles.Show(Village.Crops.Where(crop => crop.Level <= Village.Mine.Level || Own.CratesOf(crop.Id) > 0).Select(TileOf).ToList());
            var crop = Village.CropOf(Tiles.PickedId);
            var have = Own.CratesOf(crop.Id);
            Hint = $"{crop.Name}: {crop.Price} a crate, usually {crop.UsualPrice}. Your store: {Own.Stored} of {Own.StoreRoom}.";
            fewButton.EnableInClassList("hidden", have <= Few);
            allButton.text = have > 0 ? $"Sell {have} for {crop.StoreWorth}" : "None in store";
            allButton.SetEnabled(have > 0);
        }

        private void Sell(int crates) => Desk.Act(Client.Sell(Tiles.PickedId, crates));

        private static PickTiles.Tile TileOf(VillageCrop crop) => new PickTiles.Tile
        {
            Id = crop.Id,
            Name = crop.Name,
            Caption = crop.Price.ToString(),
            CaptionTone = crop.Price > crop.UsualPrice * ClearlyBetter ? PickTiles.Tone.Good : crop.Price < crop.UsualPrice * ClearlyWorse ? PickTiles.Tone.Bad : PickTiles.Tone.Plain,
            Count = Own.CratesOf(crop.Id),
        };
    }
}
