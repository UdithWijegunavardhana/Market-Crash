using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Brings friends into the open village: with one tap on a friend, or with its code.</summary>
    public class InvitePanel
    {
        private readonly VisualElement panel;
        private readonly VisualElement list;
        private readonly Label title;
        private readonly Label note;
        private readonly Label error;
        private readonly Button codeButton;
        private readonly HashSet<string> invited = new HashSet<string>();

        private PartyClient client;
        private string code;

        public InvitePanel(VisualElement panel)
        {
            this.panel = panel;
            list = panel.Q("invite-list");
            title = panel.Q<Label>("invite-code");
            note = panel.Q<Label>("invite-note");
            error = panel.Q<Label>("invite-error");
            codeButton = panel.Q<Button>("copy-code-button");
            codeButton.clicked += CopyCode;
            panel.Q<Button>("invite-close-button").clicked += Close;
        }

        public bool IsOpen => !panel.ClassListContains("hidden");

        public void Open(PartyClient partyClient)
        {
            client = partyClient;
            if (code != client.Village.Code) invited.Clear();
            code = client.Village.Code;
            title.text = $"Village {code}";
            codeButton.text = "Copy code";
            UiActions.SetError(error, "");
            panel.RemoveFromClassList("hidden");
            Refresh();
        }

        public void Close() => panel.AddToClassList("hidden");

        /// <summary>Redraws after news from the server about your friends.</summary>
        public void Refresh()
        {
            if (!IsOpen) return;
            list.Clear();
            var friends = client.Player?.Friends.Where(friend => friend.Status == Friend.Agreed).OrderByDescending(friend => friend.Online).ToList() ?? new List<Friend>();
            foreach (var friend in friends) list.Add(Row(friend));
            note.EnableInClassList("hidden", friends.Count > 0);
            note.text = client.Player == null
                ? "Send this code to your friends. With an account, made on the home screen, you can invite them directly."
                : "Send this code to your friends, or add them on the home screen to invite them directly.";
        }

        private VisualElement Row(Friend friend)
        {
            var isInvited = invited.Contains(friend.Login);
            var button = UiElements.SmallButton(isInvited ? "Invited" : "Invite", "button--go", () => UiActions.Run(Invite(friend.Login), error));
            button.SetEnabled(!isInvited);
            return UiElements.PersonRow(friend.Login, friend.Online ? "Online" : "Offline", friend.Online, button);
        }

        private async Task Invite(string login)
        {
            await client.InviteFriend(login);
            invited.Add(login);
            Refresh();
        }

        private void CopyCode()
        {
            GUIUtility.systemCopyBuffer = code;
            codeButton.text = "Copied";
        }
    }
}
