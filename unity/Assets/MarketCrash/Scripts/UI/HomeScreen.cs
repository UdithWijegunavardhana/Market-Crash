using System;
using System.Threading.Tasks;
using MarketCrash.Audio;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Open your saved farm, start a quick match or join friends by code. The server address is in the settings.</summary>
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
        private Button musicButton;
        private Button soundsButton;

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

            nameField.SetValueWithoutNotify(PlayerPrefs.GetString(PrefName, DefaultName));
            codeField.RegisterValueChangedCallback(e => codeField.SetValueWithoutNotify(e.newValue.ToUpperInvariant()));
            serverField.RegisterValueChangedCallback(e => ChangeServer(e.newValue));
            farmButton.clicked += () => Run(GoToFarm());
            account = new AccountPanel(Root, Run);
            Root.Q<Button>("account-button").clicked += () =>
            {
                settings.AddToClassList("hidden");
                account.Toggle(Client);
            };
            Root.Q<Button>("settings-button").clicked += () =>
            {
                account.Close();
                settings.ToggleInClassList("hidden");
            };
            Root.Q<Button>("close-button").clicked += () => settings.AddToClassList("hidden");
            friendsButton.clicked += () => Run(GoToFriends());
            newFriendsButton.clicked += () => Run(Client.FoundFriendsVillage(PlayerName()));
            joinButton.clicked += () => Run(Client.JoinVillage(codeField.value, PlayerName()));
        }

        protected override void OnClientReady()
        {
            serverField.SetValueWithoutNotify(Client.ServerUrl);
            Client.ConnectionChanged += ShowConnection;
            ShowConnection(Client.IsConnected);
        }

        protected override void Render(RoomSnapshot room)
        {
            var hasFriends = Client.FriendsCode.Length > 0;
            farmButton.text = !Client.IsConnected ? "Connecting..." : Client.HasFarm ? "Go to my farm" : "Start my farm";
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

        private async Task GoToFriends()
        {
            try
            {
                await (Client.FriendsCode.Length > 0 ? Client.OpenFriendsVillage(Client.FriendsCode) : Client.FoundFriendsVillage(PlayerName()));
            }
            finally
            {
                Render(null);
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Client != null) Client.ConnectionChanged -= ShowConnection;
        }

        private void ShowConnection(bool connected)
        {
            connectionLabel.text = connected ? "Connected" : "Connecting...";
            connectionLabel.EnableInClassList("status--ready", connected);
            Render(null);
            farmButton.SetEnabled(connected);
            friendsButton.SetEnabled(connected);
            newFriendsButton.SetEnabled(connected);
            joinButton.SetEnabled(connected);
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
