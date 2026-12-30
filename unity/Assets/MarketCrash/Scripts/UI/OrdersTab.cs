using System;
using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Customers who want certain crops and pay better than the market.</summary>
    public class OrdersTab : VillageTab
    {
        private static readonly string[] WaitingIcon = { "clock" };

        private readonly Label readyCount;
        private readonly Button deliverButton;
        private readonly Button declineButton;

        public OrdersTab(VisualElement root, IVillageDesk desk, Action<VillageTab> opened) : base(root, "orders", desk, opened)
        {
            readyCount = root.Q<Label>("orders-count");
            deliverButton = root.Q<Button>("deliver-button");
            declineButton = root.Q<Button>("decline-button");
            deliverButton.clicked += () => Desk.Act(Client.Deliver(Picked.Id), $"{Picked.Customer} is happy: {Picked.Pays} coins.");
            declineButton.clicked += () => Desk.Act(Client.Decline(Picked.Id));
        }

        private Order Picked => Own.Orders[int.Parse(Tiles.PickedId)];

        public override void Refresh()
        {
            var now = Client.ServerNowMs;
            Tiles.Show(Own.Orders.Select((order, place) => TileOf(order, place.ToString(), now)).ToList());

            var picked = Picked;
            var open = picked.IsOpen(now);
            Hint = open
                ? $"{picked.Customer} wants {string.Join(" and ", picked.Wants.Select(Need))}. You learn {picked.Xp}."
                : $"The next customer comes in {UiText.TimeLeft(picked.From, now)}.";
            deliverButton.text = open ? $"Deliver for {picked.Pays}" : "Nobody here yet";
            deliverButton.SetEnabled(Own.CanFill(picked, now));
            declineButton.EnableInClassList("hidden", !open);
        }

        /// <summary>Shows on the tab how many orders can be filled, also while it is closed.</summary>
        public void RefreshBadge() => UiElements.SetBadge(readyCount, Own.Orders.Count(order => Own.CanFill(order, Client.ServerNowMs)));

        private static PickTiles.Tile TileOf(Order order, string place, long now) => order.IsOpen(now)
            ? new PickTiles.Tile
            {
                Id = place,
                Name = order.Customer,
                Icons = order.Wants.Select(want => want.Crop).ToList(),
                Caption = string.Join("   ", order.Wants.Select(Have)),
                CaptionTone = Own.CanFill(order, now) ? PickTiles.Tone.Good : PickTiles.Tone.Plain,
            }
            : new PickTiles.Tile { Id = place, Name = "On the way", Icons = WaitingIcon, Caption = UiText.TimeLeft(order.From, now) };

        private static string Need(OrderItem want) => $"{want.Crates} {Village.CropOf(want.Crop).Name.ToLowerInvariant()}";

        private static string Have(OrderItem want) => $"{Math.Min(Own.CratesOf(want.Crop), want.Crates)}/{want.Crates}";
    }
}
