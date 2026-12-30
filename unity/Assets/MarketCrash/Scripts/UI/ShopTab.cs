using System;
using System.Linq;
using System.Threading.Tasks;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>What your coins can buy: land, a better house, tools and barn, and animals. Pick a tile, then buy.</summary>
    public class ShopTab : VillageTab
    {
        private const string LandId = "land";

        private readonly Button buyButton;
        private readonly Button sellButton;

        public ShopTab(VisualElement root, IVillageDesk desk, Action<VillageTab> opened) : base(root, "shop", desk, opened)
        {
            buyButton = root.Q<Button>("buy-button");
            sellButton = root.Q<Button>("sell-button");
            buyButton.clicked += () => Desk.Act(Buy());
            sellButton.clicked += () => Desk.Act(Client.SellAnimal(Tiles.PickedId));
        }

        private static VillageFarm Mine => Village.Mine;

        private UpgradeOffer PickedUpgrade => Village.Shop.Upgrades.FirstOrDefault(offer => offer.Id == Tiles.PickedId);
        private AnimalOffer PickedAnimal => Village.Shop.Animals.FirstOrDefault(offer => offer.Kind == Tiles.PickedId);

        public override void Refresh()
        {
            var land = (id: LandId, name: "Land", price: Mine.LandPrice, owned: Mine.Plots.Count);
            var upgrades = Village.Shop.Upgrades.Select(offer => (id: offer.Id, name: offer.Name, price: Next(offer)?.Price, owned: Mine.Estate.LevelOf(offer.Id)));
            var animals = Village.Shop.Animals.Select(offer => (id: offer.Kind, name: offer.Name, price: (int?)offer.Price, owned: Mine.Estate.CountOf(offer.Kind)));
            Tiles.Show(upgrades.Prepend(land).Concat(animals).Select(offer => new PickTiles.Tile
            {
                Id = offer.id,
                Name = offer.name,
                Caption = offer.price?.ToString() ?? "Max",
                CaptionTone = Own.Coins >= offer.price ? PickTiles.Tone.Good : PickTiles.Tone.Plain,
                Count = offer.owned,
            }).ToList());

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
