using System;
using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>
    /// The shopkeeper buys one crop off your cart before the market opens. You name a price until he agrees or walks away.
    /// A fixed price is safe from a crash, but misses a boom.
    /// </summary>
    public class ShopPage : TogetherPage
    {
        private const int PriceStep = 5;

        private readonly Label talk;
        private readonly Label note;
        private readonly VisualElement showing;
        private readonly VisualElement asking;
        private readonly Chooser crops;
        private readonly Stepper price;
        private readonly Button showButton;
        private readonly Button askButton;
        private readonly Button takeButton;
        private int coins;
        private int shownOffer;

        public ShopPage(VisualElement panel) : base(panel, "shop", PageGroup.Town, Sight.Shop)
        {
            talk = Root.Q<Label>("shop-talk");
            note = Root.Q<Label>("shop-note");
            showing = Root.Q("shop-showing");
            asking = Root.Q("shop-asking");
            showButton = Root.Q<Button>("shop-show-button");
            askButton = Root.Q<Button>("shop-ask-button");
            takeButton = Root.Q<Button>("shop-take-button");
            crops = new Chooser(ShowCrop);
            price = new Stepper(step => ChangePrice(coins + step * PriceStep));
            Root.Q("shop-crop").Add(crops);
            Root.Q("shop-price").Insert(1, price);
            showButton.clicked += () => Run(Client.StartHaggle(crops.PickedId));
            askButton.clicked += () => Run(Client.AskPrice(coins));
            takeButton.clicked += () => Run(Client.AskPrice(Village.Own.Haggle.Offer));
        }

        public override void Refresh()
        {
            var haggle = Village.Own.Haggle;
            talk.text = ShopTalk.ToYou(Village);
            showing.EnableInClassList("hidden", haggle != null || Village.Own.Loaded == 0);
            asking.EnableInClassList("hidden", haggle?.State != Haggle.Open);
            note.text = haggle == null
                ? "He buys up to 12 crates of one crop at a fixed price. If the market crashes, you still get it. If it booms, you miss it."
                : haggle.State == Haggle.Open ? $"Usually they bring {haggle.Usual} coins. Ask too much, and he walks away." : "He talks to you once before each market.";
            if (haggle == null) ShowCrop();
            else if (haggle.State == Haggle.Open) ShowOffer(haggle);
            else shownOffer = 0;
        }

        private void ShowCrop()
        {
            crops.Show(OptionsOf(Village.Crops.Where(crop => Village.Own.Cart.TryGetValue(crop.Id, out var crates) && crates > 0)));
            if (crops.PickedId == null) return;
            showButton.text = $"Show him the {Village.CropOf(crops.PickedId).Many}";
        }

        /// <summary>Starts at the usual price, and stays at yours while he answers.</summary>
        private void ShowOffer(Haggle haggle)
        {
            if (shownOffer == 0) coins = haggle.Usual / PriceStep * PriceStep;
            shownOffer = haggle.Offer;
            takeButton.text = $"Take {haggle.Offer}";
            ChangePrice(coins);
        }

        private void ChangePrice(int wanted)
        {
            var haggle = Village.Own.Haggle;
            coins = Math.Max(haggle.Offer + 1, Math.Min(haggle.Usual * 2, wanted));
            price.Set(coins, coins > haggle.Offer + 1, coins < haggle.Usual * 2);
            askButton.text = $"Ask {coins}";
        }
    }
}
