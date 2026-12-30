using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Brings friends into the open village: with one tap on a friend, or with its code.</summary>
    public class InvitePage : TogetherPage
    {
        private const string CopyText = "Copy code";

        private readonly VisualElement list;
        private readonly Label title;
        private readonly Label note;
        private readonly Button codeButton;
        private readonly HashSet<string> invited = new HashSet<string>();

        public InvitePage(VisualElement panel) : base(panel, "invite")
        {
            list = Root.Q("invite-list");
            title = Root.Q<Label>("invite-code");
            note = Root.Q<Label>("invite-note");
            codeButton = Root.Q<Button>("copy-code-button");
            codeButton.text = CopyText;
            codeButton.clicked += CopyCode;
        }

        /// <summary>For another village: nobody is invited there yet.</summary>
        public void Reset()
        {
            invited.Clear();
            codeButton.text = CopyText;
        }

        public override void Refresh()
        {
            title.text = $"Village {Village.Code}";
            list.Clear();
            var friends = FriendsToInvite();
            foreach (var friend in friends) list.Add(Row(friend));
            note.EnableInClassList("hidden", friends.Count > 0);
            note.text = !Village.MarketOnly ? "Neighbours can settle here with this code. To invite friends directly, open a friends' village."
                : Client.Player == null ? "Send this code to your friends. With an account, made on the home screen, you can invite them directly."
                : "Send this code to your friends, or add them on the home screen to invite them directly.";
        }

        /// <summary>Your own village only takes neighbours by code.</summary>
        private static List<Friend> FriendsToInvite() => Client.Player == null || !Village.MarketOnly
            ? new List<Friend>()
            : Client.Player.Friends.Where(friend => friend.Status == Friend.Agreed).OrderByDescending(friend => friend.Online).ToList();

        private VisualElement Row(Friend friend)
        {
            var isInvited = invited.Contains(friend.Login);
            var button = UiElements.SmallButton(isInvited ? "Invited" : "Invite", "button--go", () => Run(Invite(friend.Login)));
            button.SetEnabled(!isInvited);
            return UiElements.PersonRow(friend.Login, friend.Online ? "Online" : "Offline", friend.Online, button);
        }

        private async Task Invite(string login)
        {
            await Client.InviteFriend(login);
            invited.Add(login);
            Refresh();
        }

        private void CopyCode()
        {
            GUIUtility.systemCopyBuffer = Village.Code;
            codeButton.text = "Copied";
        }
    }
}
