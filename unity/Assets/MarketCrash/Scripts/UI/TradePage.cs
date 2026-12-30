using System;
using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Offers between two farmers: crates for coins, or as a gift. Only the two of them see it.</summary>
    public class TradePage : TogetherPage
    {
        private const int PriceStep = 5;
        private const int MaxPrice = 2000;

        private readonly VisualElement offers;
        private readonly VisualElement maker;
        private readonly Label note;
        private readonly Button offerButton;
        private readonly Chooser neighbours;
        private readonly Chooser crops;
        private readonly Stepper crates;
        private readonly Stepper price;
        private int crateCount = 1;
        private int coins;

        public TradePage(VisualElement panel) : base(panel, "trade")
        {
            offers = Root.Q("trade-offers");
            maker = Root.Q("trade-maker");
            note = Root.Q<Label>("trade-note");
            offerButton = Root.Q<Button>("offer-button");
            neighbours = new Chooser(ShowOffer);
            crops = new Chooser(PickCrop);
            crates = new Stepper(step => ChangeCrates(crateCount + step));
            price = new Stepper(step => ChangePrice(coins + step * PriceStep));
            Root.Q("trade-to").Add(neighbours);
            Root.Q("trade-crop").Add(crops);
            Root.Q("trade-crates").Add(crates);
            Root.Q("trade-price").Add(price);
            offerButton.clicked += () => Run(Client.MakeOffer(neighbours.PickedId, crops.PickedId, crateCount, coins));
        }

        private int Have => crops.PickedId == null ? 0 : Village.Own.CratesOf(crops.PickedId);

        public override void Refresh()
        {
            offers.Clear();
            foreach (var offer in Village.Own.Offers.OrderBy(offer => offer.From == Village.You)) offers.Add(Row(offer));
            var before = crops.PickedId;
            neighbours.Show(Village.Farms.Where(farm => farm.Id != Village.You).Select(farm => new Chooser.Option(farm.Id, UiText.Plain(farm.Name))).ToList());
            crops.Show(Village.Crops.Where(crop => Village.Own.CratesOf(crop.Id) > 0).Select(crop => new Chooser.Option(crop.Id, crop.Name, crop.Id)).ToList());
            var canOffer = !IsAlone && Have > 0;
            maker.EnableInClassList("hidden", !canOffer);
            note.EnableInClassList("hidden", canOffer);
            note.text = IsAlone ? "Nobody else lives here yet. Invite a friend first." : "Your store is empty. Harvest something to offer it.";
            if (!canOffer) return;
            if (crops.PickedId != before) PickCrop();
            else ChangeCrates(crateCount);
        }

        private VisualElement Row(Offer offer)
        {
            var mine = offer.From == Village.You;
            var row = UiElements.Box("list-row");
            row.Add(UiElements.Icon(offer.Crop));
            row.Add(UiElements.TitleAndCaption(
                $"{offer.Crates} {Village.CropOf(offer.Crop).Many} {(offer.Price == 0 ? "as a gift" : $"for {offer.Price}")}",
                $"{(mine ? "To" : "From")} {UiText.Plain(Village.NameOf(mine ? offer.To : offer.From))}"));
            if (mine)
            {
                row.Add(UiElements.SmallButton("Take back", "button--quiet", () => Run(Client.TakeBackOffer(offer.Id))));
                return row;
            }
            row.Add(UiElements.SmallButton(offer.Price == 0 ? "Take" : "Buy", "button--go", () => Run(Client.AnswerOffer(offer.Id, true))));
            row.Add(UiElements.SmallButton("No", "button--stop", () => Run(Client.AnswerOffer(offer.Id, false))));
            return row;
        }

        /// <summary>Starts with one harvest at its usual price.</summary>
        private void PickCrop()
        {
            var crop = Village.CropOf(crops.PickedId);
            crateCount = Math.Min(crop.Crates, Have);
            coins = crop.UsualPrice * crateCount / PriceStep * PriceStep;
            ShowOffer();
        }

        private void ChangeCrates(int count)
        {
            crateCount = Math.Max(1, Math.Min(Have, count));
            ShowOffer();
        }

        private void ChangePrice(int wanted)
        {
            coins = Math.Max(0, Math.Min(MaxPrice, wanted));
            ShowOffer();
        }

        private void ShowOffer()
        {
            crates.Set(crateCount, crateCount > 1, crateCount < Have);
            price.Set(coins, coins > 0, coins < MaxPrice);
            var load = $"{crateCount} {Village.CropOf(crops.PickedId).Many}";
            offerButton.text = coins == 0 ? $"Give {load}" : $"Offer {load} for {coins}";
        }
    }
}
