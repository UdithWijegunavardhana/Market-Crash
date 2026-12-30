using System;
using System.Threading.Tasks;
using MarketCrash.Audio;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Open your saved farm, or play with friends: by invite, by code or in a new village. The server address is in the settings.</summary>
    public class HomeScreen : RoomScreen
    {
        private const string PrefName = "party.playerName";
        private const string DefaultName = "Farmer";
        private TextField nameField;
        private TextField codeField;
        private TextField serverField;
        private Button farmButton;
        private Button friendsButton;
        private Button newFriendsButton;
        private Button joinButton;
        private Label connectionLabel;
        private VisualElement settings;
        private AccountPanel account;
        private FriendsPanel friends;
        private InviteCard invite;
        private Label waitingBadge;
        private Button musicButton;
        private Button soundsButton;
        private Button remindersButton;

        protected override string ScreenName => "home";

        protected override bool ShouldShow(RoomSnapshot room) => room == null && Client.Village == null;

        protected override void Bind()
        {
            nameField = Root.Q<TextField>("name-field");
            codeField = Root.Q<TextField>("code-field");
            serverField = Root.Q<TextField>("server-field");
            farmButton = Root.Q<Button>("farm-button");
            friendsButton = Root.Q<Button>("friends-button");
            newFriendsButton = Root.Q<Button>("new-friends-button");
            joinButton = Root.Q<Button>("join-button");
            connectionLabel = Root.Q<Label>("connection-label");
            settings = Root.Q("settings");

            musicButton = Root.Q<Button>("music-button");
            soundsButton = Root.Q<Button>("sounds-button");
            musicButton.clicked += () => ShowSound(SoundPlayer.MusicOn = !SoundPlayer.MusicOn, SoundPlayer.SoundsOn);
            soundsButton.clicked += () => ShowSound(SoundPlayer.MusicOn, SoundPlayer.SoundsOn = !SoundPlayer.SoundsOn);
            ShowSound(SoundPlayer.MusicOn, SoundPlayer.SoundsOn);
            remindersButton = Root.Q<Button>("reminders-button");
            remindersButton.EnableInClassList("hidden", !Reminders.Supported);
            remindersButton.clicked += () => ShowReminders(Reminders.On = !Reminders.On);
            ShowReminders(Reminders.On);

            nameField.SetValueWithoutNotify(PlayerPrefs.GetString(PrefName, DefaultName));
            codeField.RegisterValueChangedCallback(e => codeField.SetValueWithoutNotify(e.newValue.ToUpperInvariant()));
            serverField.RegisterValueChangedCallback(e => ChangeServer(e.newValue));
            farmButton.clicked += () => Run(GoToFarm());
            account = new AccountPanel(Root);
            friends = new FriendsPanel(Root, OpenAccount, code => Run(GoToFriends(code)));
            invite = new InviteCard(Root.Q("invite"), code => Run(Client.AcceptInvite(code, PlayerName())), code => Run(Client.DeclineInvite(code)));
            waitingBadge = Root.Q<Label>("waiting-badge");
            Root.Q<Button>("account-button").clicked += OpenFriends;
            Root.Q<Button>("settings-button").clicked += OpenSettings;
            Root.Q<Button>("close-button").clicked += ClosePanels;
            friendsButton.clicked += () => Run(GoToFriends(Client.FriendsCode));
            newFriendsButton.clicked += () => Run(Client.FoundFriendsVillage(PlayerName()));
            joinButton.clicked += () => Run(Client.JoinVillage(codeField.value, PlayerName()));
        }

        protected override void OnClientReady()
        {
            serverField.SetValueWithoutNotify(Client.ServerUrl);
            Client.ConnectionChanged += ShowConnection;
            Client.PlayerChanged += OnPlayerChanged;
            Client.SentAway += OnSentAway;
            ShowConnection(Client.IsConnected);
        }

        protected override void Render(RoomSnapshot room)
        {
            var ready = Client.IsReady;
            foreach (var button in new[] { farmButton, friendsButton, newFriendsButton, joinButton }) button.SetEnabled(ready);
            invite.Show(ready ? Client.Player : null);
            UiElements.SetBadge(waitingBadge, Client.Player?.Waiting ?? 0);
            var hasFriends = Client.FriendsCode.Length > 0;
            farmButton.text = !ready ? "Connecting..." : Client.HasFarm ? "Go to my farm" : "Start my farm";
            friendsButton.text = hasFriends ? $"Friends' village {Client.FriendsCode}" : "Play with friends";
            newFriendsButton.EnableInClassList("hidden", !hasFriends);
        }

        private async Task GoToFarm()
        {
            try
            {
                await (Client.HasFarm ? Client.OpenVillage() : Client.FoundVillage(PlayerName()));
            }
            finally
            {
                Render(null);
            }
        }

        private void OpenFriends()
        {
            ClosePanels();
            if (Client.Player != null) friends.Open(Client);
            else account.Open(Client);
        }

        private void OpenAccount()
        {
            ClosePanels();
            account.Open(Client);
        }

        private void OpenSettings()
        {
            ClosePanels();
            settings.RemoveFromClassList("hidden");
        }

        private void ClosePanels()
        {
            settings.AddToClassList("hidden");
            account.Close();
            friends.Close();
        }

        private void OnPlayerChanged(PlayerSnapshot _)
        {
            friends.Refresh();
            Render(null);
        }

        /// <param name="code">Empty makes a new village.</param>
        private async Task GoToFriends(string code)
        {
            try
            {
                await (code.Length > 0 ? Client.OpenFriendsVillage(code) : Client.FoundFriendsVillage(PlayerName()));
            }
            finally
            {
                Render(null);
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Client == null) return;
            Client.ConnectionChanged -= ShowConnection;
            Client.PlayerChanged -= OnPlayerChanged;
            Client.SentAway -= OnSentAway;
        }

        private void OnSentAway() => ShowError("The founder of that village has ended your farm there.");

        private void ShowConnection(bool connected)
        {
            connectionLabel.text = connected ? "Connected" : "Connecting...";
            connectionLabel.EnableInClassList("status--ready", connected);
            Render(null);
        }

        private void ShowReminders(bool on)
        {
            remindersButton.text = on ? "Reminders on" : "Reminders off";
            remindersButton.EnableInClassList("button--quiet", !on);
        }

        private void ShowSound(bool music, bool sounds)
        {
            musicButton.text = music ? "Music on" : "Music off";
            soundsButton.text = sounds ? "Sounds on" : "Sounds off";
            musicButton.EnableInClassList("button--quiet", !music);
            soundsButton.EnableInClassList("button--quiet", !sounds);
        }

        private void ChangeServer(string url)
        {
            var valid = Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
                        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
            ShowError(valid ? "" : "The server address must look like http://192.168.1.20:3000");
            if (!valid) return;
            Client.SetServerUrl(url);
            Render(null);
        }

        private string PlayerName()
        {
            var playerName = nameField.value.Trim();
            if (playerName.Length == 0) playerName = DefaultName;
            PlayerPrefs.SetString(PrefName, playerName);
            PlayerPrefs.Save();
            return playerName;
        }
    }
}
