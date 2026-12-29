using System;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Host or join a room, and choose the server. Shown while the player is not in a room.</summary>
    public class HomeScreen : RoomScreen
    {
        private const string PrefName = "party.playerName";
        private const string DefaultName = "Farmer";

        private TextField nameField;
        private TextField codeField;
        private TextField serverField;
        private Button hostButton;
        private Button joinButton;
        private Label connectionLabel;

        protected override string ScreenName => "home";

        protected override bool ShouldShow(RoomSnapshot room) => room == null;

        protected override void Bind()
        {
            nameField = Root.Q<TextField>("name-field");
            codeField = Root.Q<TextField>("code-field");
            serverField = Root.Q<TextField>("server-field");
            hostButton = Root.Q<Button>("host-button");
            joinButton = Root.Q<Button>("join-button");
            connectionLabel = Root.Q<Label>("connection-label");

            nameField.SetValueWithoutNotify(PlayerPrefs.GetString(PrefName, DefaultName));
            codeField.RegisterValueChangedCallback(e => codeField.SetValueWithoutNotify(e.newValue.ToUpperInvariant()));
            serverField.RegisterValueChangedCallback(e => ChangeServer(e.newValue));
            hostButton.clicked += () => Run(Client.CreateRoom(PlayerName()));
            joinButton.clicked += () => Run(Client.JoinRoom(codeField.value, PlayerName()));
        }

        protected override void OnClientReady()
        {
            serverField.SetValueWithoutNotify(Client.ServerUrl);
            Client.ConnectionChanged += ShowConnection;
            ShowConnection(Client.IsConnected);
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
            hostButton.SetEnabled(connected);
            joinButton.SetEnabled(connected);
        }

        private void ChangeServer(string url)
        {
            var valid = Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
                        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
            ShowError(valid ? "" : "The server address must look like http://192.168.1.20:3000");
            if (valid) Client.SetServerUrl(url);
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
