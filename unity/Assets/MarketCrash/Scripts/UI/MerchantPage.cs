using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>The travelling merchant, who comes once a day at a surprise time with giant seeds for the first few farmers.</summary>
    public class MerchantPage : TogetherPage
    {
        private readonly VisualElement goods;
        private readonly Label note;
        private readonly Button buyButton;

        public MerchantPage(VisualElement panel) : base(panel, "merchant", PageGroup.Town, Sight.Merchant)
        {
            goods = Root.Q("merchant-goods");
            note = Root.Q<Label>("merchant-note");
            buyButton = Root.Q<Button>("merchant-buy-button");
            buyButton.clicked += () => Run(Client.BuySeeds());
        }

        public override bool IsOffered => Village?.Merchant != null;

        public override void Refresh()
        {
            goods.Clear();
            var stall = Village.Merchant;
            buyButton.EnableInClassList("hidden", stall == null);
            if (stall == null)
            {
                note.text = "The merchant has moved on. He comes back tomorrow, but nobody knows when.";
                return;
            }
            var crop = Village.CropOf(stall.Crop);
            var row = UiElements.Box("list-row", "story-row");
            row.Add(UiElements.Icon(stall.Crop));
            row.Add(UiElements.TitleAndCaption($"{stall.Seeds} giant {crop.Name.ToLowerInvariant()} seeds", $"Each gives {stall.Times} times the crates. Packets left: {stall.Left}"));
            goods.Add(row);
            note.text = stall.Bought ? "You have your packet. Find the giant seeds next to your other seeds." : $"One packet for each farmer. He leaves in {UiText.TimeLeft(stall.LeavesAt, Client.ServerNowMs)}.";
            buyButton.text = stall.Bought ? "Bought" : stall.Left == 0 ? "All gone" : $"Buy for {stall.Price}";
            buyButton.SetEnabled(!stall.Bought && stall.Left > 0);
        }
    }
}
