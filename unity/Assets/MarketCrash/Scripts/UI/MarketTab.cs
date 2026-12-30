using System;
using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>
    /// Your store and today's prices. Selling a lot at once lowers the price, so it can pay to wait, or to load the cart
    /// for the next market day. In a village with friends the market day is the only place to sell.
    /// </summary>
    public class MarketTab : VillageTab
    {
        private const int Few = 4;
        private const float ClearlyBetter = 1.08f;
        private const float ClearlyWorse = 0.92f;

        private readonly Button fewButton;
        private readonly Button allButton;
        private readonly Button cartButton;

        public MarketTab(VisualElement root, IVillageDesk desk, Action<VillageTab> opened) : base(root, "market", desk, opened)
        {
            fewButton = root.Q<Button>("sell-few-button");
            allButton = root.Q<Button>("sell-all-button");
            cartButton = root.Q<Button>("cart-button");
            fewButton.text = $"Sell {Few}";
            fewButton.clicked += () => Sell(Few);
            cartButton.clicked += () => LoadCart(Fitting(Few));
            allButton.clicked += SellOrLoadAll;
        }

        public override void Refresh()
        {
            Tiles.Show(Village.Crops.Where(crop => crop.Level <= Village.Mine.Level || Own.CratesOf(crop.Id) > 0).Select(TileOf).ToList());
            var crop = Village.CropOf(Tiles.PickedId);
            var have = Own.CratesOf(crop.Id);
            var few = Fitting(Few);
            var all = Fitting(have);
            cartButton.text = $"Cart {few}";
            if (Village.MarketOnly)
            {
                Hint = $"{crop.Name}: usually {crop.UsualPrice} a crate. The price is made when the market opens, by what everyone brings.";
                fewButton.AddToClassList("hidden");
                cartButton.EnableInClassList("hidden", all <= Few);
                allButton.text = have == 0 ? "None in store" : all == 0 ? "Your cart is full" : $"Load {all} on the cart";
                allButton.SetEnabled(all > 0);
                return;
            }
            Hint = $"{crop.Name}: {crop.Price} a crate, usually {crop.UsualPrice}. Your store: {Own.Stored} of {Own.StoreRoom}.";
            fewButton.EnableInClassList("hidden", have <= Few);
            cartButton.EnableInClassList("hidden", few == 0);
            allButton.text = have > 0 ? $"Sell {have} for {crop.StoreWorth}" : "None in store";
            allButton.SetEnabled(have > 0);
        }

        /// <summary>How many of these crates of the picked crop you have and the cart has room for.</summary>
        private int Fitting(int crates) => Math.Min(crates, Math.Min(Own.CratesOf(Tiles.PickedId), Village.MarketDay.CartRoom - Own.Loaded));

        private void SellOrLoadAll()
        {
            var have = Own.CratesOf(Tiles.PickedId);
            if (Village.MarketOnly) LoadCart(Fitting(have));
            else Sell(have);
        }

        private void LoadCart(int crates)
        {
            var free = Village.MarketDay.CartRoom - Own.Loaded - crates;
            Desk.Act(Client.LoadCart(Tiles.PickedId, crates), $"{crates} on the cart, room for {free}. Nobody sees what you bring.");
        }

        private void Sell(int crates) => Desk.Act(Client.Sell(Tiles.PickedId, crates));

        private static PickTiles.Tile TileOf(VillageCrop crop) => new PickTiles.Tile
        {
            Id = crop.Id,
            Name = crop.Name,
            Caption = (Village.MarketOnly ? crop.UsualPrice : crop.Price).ToString(),
            CaptionTone = Village.MarketOnly ? PickTiles.Tone.Plain : crop.Price > crop.UsualPrice * ClearlyBetter ? PickTiles.Tone.Good : crop.Price < crop.UsualPrice * ClearlyWorse ? PickTiles.Tone.Bad : PickTiles.Tone.Plain,
            Count = Own.CratesOf(crop.Id),
        };
    }
}
