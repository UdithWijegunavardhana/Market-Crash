using System;
using System.Linq;
using System.Threading.Tasks;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>What your coins can buy: land, a better house, tools and barn, and animals. Pick a tile, then buy.</summary>
    public class ShopPanel
    {
        private const string LandId = "land";

        private readonly PickTiles tiles;
        private readonly Button buyButton;
        private readonly Button sellButton;

        /// <param name="act">Runs an action and shows what went wrong.</param>
        /// <param name="picked">Called after another tile is picked.</param>
        public ShopPanel(VisualElement root, Action<Task> act, Action picked)
        {
            tiles = new PickTiles(root.Q("shop-list"), "shop--", picked);
            buyButton = root.Q<Button>("buy-button");
            sellButton = root.Q<Button>("sell-button");
            buyButton.clicked += () => act(Buy());
            sellButton.clicked += () => act(Client.SellAnimal(tiles.PickedId));
        }

        /// <summary>One line about the picked tile.</summary>
        public string Hint { get; private set; } = "";

        private static PartyClient Client => PartyClient.Instance;
        private static VillageSnapshot Village => Client.Village;
        private static VillageFarm Mine => Village.Mine;

        private UpgradeOffer PickedUpgrade => Village.Shop.Upgrades.FirstOrDefault(offer => offer.Id == tiles.PickedId);
        private AnimalOffer PickedAnimal => Village.Shop.Animals.FirstOrDefault(offer => offer.Kind == tiles.PickedId);

        /// <summary>Rebuilds the tiles from the newest snapshot.</summary>
        public void Build()
        {
            var land = (id: LandId, name: "Land", price: Mine.LandPrice, owned: Mine.Plots.Count);
            var upgrades = Village.Shop.Upgrades.Select(offer => (id: offer.Id, name: offer.Name, price: Next(offer)?.Price, owned: Mine.Estate.LevelOf(offer.Id)));
            var animals = Village.Shop.Animals.Select(offer => (id: offer.Kind, name: offer.Name, price: (int?)offer.Price, owned: Mine.Estate.CountOf(offer.Kind)));
            var offers = upgrades.Prepend(land).Concat(animals).ToList();

            tiles.Build(offers.Select(offer => (offer.id, offer.name, offer.price?.ToString() ?? "Max")));
            foreach (var offer in offers)
            {
                tiles.SetCount(offer.id, offer.owned);
                if (Mine.Coins >= offer.price) tiles.ToneCaption(offer.id, true);
            }
            Refresh();
        }

        public void Refresh()
        {
            sellButton.EnableInClassList("hidden", PickedAnimal == null || Mine.Estate.CountOf(PickedAnimal.Kind) == 0);
            if (PickedAnimal != null)
            {
                var room = Mine.Estate.Barn == 0 ? "Needs a barn." : $"{LevelNow("barn").Perk}, {Mine.Estate.Animals.Count} taken.";
                var every = UiText.Duration(PickedAnimal.Minutes * 60);
                Offer(PickedAnimal.Price, "Buy", $"{PickedAnimal.Name}: {PickedAnimal.Product} for {PickedAnimal.ProductPrice} every {every}. {room}");
                sellButton.text = $"Sell {PickedAnimal.Refund}";
            }
            else if (PickedUpgrade != null)
            {
                var next = Next(PickedUpgrade);
                Offer(next?.Price, "Build", next == null ? $"{LevelNow(PickedUpgrade.Id).Name}: {LevelNow(PickedUpgrade.Id).Perk}." : $"{next.Name}: {next.Perk}.");
            }
            else Offer(Mine.LandPrice, "Buy", $"Land: {Mine.Plots.Count} of {Village.MaxPlots} plots are yours.");
        }

        private void Offer(int? price, string verb, string hint)
        {
            Hint = hint;
            buyButton.text = price == null ? "Nothing left to buy" : $"{verb} for {price}";
            buyButton.SetEnabled(price != null);
        }

        private Task Buy() =>
            PickedAnimal != null ? Client.BuyAnimal(PickedAnimal.Kind) : PickedUpgrade != null ? Client.Upgrade(PickedUpgrade.Id) : Client.BuyLand();

        private UpgradeLevel Next(UpgradeOffer offer) => offer.Levels.ElementAtOrDefault(Mine.Estate.LevelOf(offer.Id));

        private UpgradeLevel LevelNow(string id) => Village.Shop.Upgrades.First(offer => offer.Id == id).Levels[Mine.Estate.LevelOf(id) - 1];
    }
}
