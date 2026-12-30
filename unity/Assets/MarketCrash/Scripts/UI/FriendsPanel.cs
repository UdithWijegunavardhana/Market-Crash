using System;
using System.Linq;
using System.Threading.Tasks;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Your friends, who wants to be one, and the villages you share with them.</summary>
    public class FriendsPanel
    {
        private const string RemoveText = "Remove";
        private const string ConfirmText = "Sure?";

        private readonly VisualElement panel;
        private readonly VisualElement list;
        private readonly Label note;
        private readonly Label error;
        private readonly TextField friendField;
        private readonly Button accountButton;
        private readonly Action<string> goToVillage;

        private PartyClient client;

        /// <param name="openAccount">Shows the account panel instead.</param>
        /// <param name="goToVillage">Opens the friends' village with this code.</param>
        public FriendsPanel(VisualElement root, Action openAccount, Action<string> goToVillage)
        {
            this.goToVillage = goToVillage;
            panel = root.Q("friends");
            list = panel.Q("friends-list");
            note = panel.Q<Label>("friends-note");
            error = panel.Q<Label>("friends-error");
            friendField = panel.Q<TextField>("friend-field");
            accountButton = panel.Q<Button>("my-account-button");
            accountButton.clicked += openAccount;
            panel.Q<Button>("add-friend-button").clicked += () => Run(Ask());
            panel.Q<Button>("friends-close-button").clicked += Close;
        }

        private bool IsOpen => !panel.ClassListContains("hidden");

        public void Open(PartyClient partyClient)
        {
            client = partyClient;
            panel.RemoveFromClassList("hidden");
            UiActions.SetError(error, "");
            Refresh();
        }

        public void Close() => panel.AddToClassList("hidden");

        /// <summary>Redraws after news from the server. Closes when you were signed out.</summary>
        public void Refresh()
        {
            if (!IsOpen) return;
            var player = client.Player;
            if (player == null)
            {
                Close();
                return;
            }
            accountButton.text = player.Login;
            note.EnableInClassList("hidden", player.Friends.Count > 0);
            list.Clear();
            foreach (var friend in player.Friends.OrderBy(Order)) list.Add(FriendRow(friend));
            foreach (var farm in player.FriendsFarms) list.Add(VillageRow(farm));
        }

        /// <summary>Requests that wait for you come first, then friends who are online.</summary>
        private static int Order(Friend friend) => friend.Status == Friend.Asks ? 0 : friend.Online ? 1 : friend.Status == Friend.Agreed ? 2 : 3;

        private VisualElement FriendRow(Friend friend)
        {
            var login = friend.Login;
            return friend.Status switch
            {
                Friend.Asks => UiElements.PersonRow(login, "Wants to be friends", false,
                    UiElements.SmallButton("Yes", "button--go", () => Run(client.AnswerFriend(login, true))),
                    UiElements.SmallButton("No", "button--stop", () => Run(client.AnswerFriend(login, false)))),
                Friend.Asked => UiElements.PersonRow(login, "Has not answered yet", false,
                    UiElements.SmallButton("Cancel", "button--quiet", () => Run(client.RemoveFriend(login)))),
                _ => UiElements.PersonRow(login, friend.Online ? "Online" : "Offline", friend.Online, RemoveButton(login)),
            };
        }

        /// <summary>Asks once more before it ends a friendship.</summary>
        private Button RemoveButton(string login)
        {
            Button button = null;
            button = UiElements.SmallButton(RemoveText, "button--quiet", () =>
            {
                if (button.text == ConfirmText)
                {
                    Run(client.RemoveFriend(login));
                    return;
                }
                button.text = ConfirmText;
                button.AddToClassList("button--stop");
            });
            return button;
        }

        private VisualElement VillageRow(PlayerFarm farm)
        {
            var row = UiElements.Box("list-row");
            row.Add(UiElements.Icon("barn"));
            row.Add(UiElements.TitleAndCaption($"Village {farm.Code}", UiText.Plain(string.Join(", ", farm.Farmers))));
            row.Add(UiElements.SmallButton("Go", "button--go", () => goToVillage(farm.Code)));
            return row;
        }

        private async Task Ask()
        {
            await client.AskFriend(friendField.value);
            friendField.value = "";
        }

        private void Run(Task action) => UiActions.Run(action, error);
    }
}
