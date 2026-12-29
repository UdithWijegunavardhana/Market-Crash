using System.Linq;
using MarketCrash.Games.Farming;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>The room before the game starts: room code, who is in, ready states, and the host's controls.</summary>
    public class LobbyScreen : RoomScreen
    {
        private const long CopiedLabelMs = 1500;
        private const int MinSeasons = 3;
        private const int MaxSeasons = 20;

        private Label gameTitle;
        private Label roomCode;
        private Label playersHeading;
        private Label hintLabel;
        private VisualElement playerList;
        private VisualElement seasonsRow;
        private Stepper seasonsStepper;
        private Button copyButton;
        private Button readyButton;
        private Button addBotButton;
        private Button startButton;

        protected override string ScreenName => "lobby";

        protected override bool ShouldShow(RoomSnapshot room) => room?.Status == "lobby";

        protected override void Bind()
        {
            gameTitle = Root.Q<Label>("game-title");
            roomCode = Root.Q<Label>("room-code");
            playersHeading = Root.Q<Label>("players-heading");
            hintLabel = Root.Q<Label>("hint-label");
            playerList = Root.Q("player-list");
            seasonsRow = Root.Q("seasons-row");
            copyButton = Root.Q<Button>("copy-button");
            readyButton = Root.Q<Button>("ready-button");
            addBotButton = Root.Q<Button>("add-bot-button");
            startButton = Root.Q<Button>("start-button");

            seasonsStepper = new Stepper(ChangeSeasons);
            seasonsRow.Add(seasonsStepper);

            copyButton.clicked += CopyCode;
            readyButton.clicked += ToggleReady;
            addBotButton.clicked += () => Run(Client.AddBot());
            startButton.clicked += () => Run(Client.StartGame());
            Root.Q<Button>("leave-button").clicked += () => Run(Client.LeaveRoom());
        }

        protected override void Render(RoomSnapshot room)
        {
            gameTitle.text = room.GameTitle;
            roomCode.text = room.Code;
            playersHeading.text = $"Players {room.Players.Count}/{room.MaxPlayers}";

            playerList.Clear();
            foreach (var player in room.Players) playerList.Add(BuildTile(player, room.Players.IndexOf(player), room));

            RenderControls(room, FindMe(room));
        }

        private void RenderControls(RoomSnapshot room, PlayerSummary me)
        {
            var ready = me != null && me.Ready;
            readyButton.EnableInClassList("hidden", room.IsHost || me == null);
            readyButton.EnableInClassList("button--go", !ready);
            readyButton.text = ready ? "Not ready" : "I'm ready";

            addBotButton.EnableInClassList("hidden", !room.IsHost);
            addBotButton.SetEnabled(room.Players.Count < room.MaxPlayers);
            startButton.EnableInClassList("hidden", !room.IsHost);
            startButton.SetEnabled(LobbyRules.CanStart(room));

            var seasons = SeasonsOf(room);
            seasonsRow.EnableInClassList("hidden", !room.IsHost);
            seasonsStepper.Set(seasons, seasons > MinSeasons, seasons < MaxSeasons);

            if (room.IsHost) hintLabel.text = LobbyRules.StartHint(room);
            else hintLabel.text = ready ? "Waiting for the host to start" : "Tap I'm ready when you are set";
        }

        private VisualElement BuildTile(PlayerSummary player, int seat, RoomSnapshot room)
        {
            var playerName = UiText.Plain(player.Name);
            var (status, modifier) = StatusOf(player);
            var tile = UiElements.Box("player");
            tile.Add(UiElements.Avatar(playerName, seat));
            tile.Add(UiElements.Text(player.Id == room.You ? "You" : playerName, "player-name"));
            tile.Add(UiElements.Text(player.IsBot ? "Bot" : status, "status", "player-status", modifier));
            if (!room.IsHost || player.Id == room.You) return tile;

            var remove = new Button(() => Run(Client.Kick(player.Id)));
            foreach (var style in new[] { "button", "button--stop", "button--round", "remove-button" }) remove.AddToClassList(style);
            remove.Add(UiElements.Icon("close"));
            tile.Add(remove);
            return tile;
        }

        private static (string text, string modifier) StatusOf(PlayerSummary player)
        {
            if (!player.Connected) return ("Offline", "status--bad");
            if (player.IsHost) return ("Host", "status--ready");
            return player.Ready ? ("Ready", "status--ready") : ("Not ready", "status--waiting");
        }

        private static PlayerSummary FindMe(RoomSnapshot room) => room.Players.FirstOrDefault(p => p.Id == room.You);

        private static int SeasonsOf(RoomSnapshot room) =>
            (room.Config?.ToObject<FarmingConfig>() ?? new FarmingConfig()).Seasons;

        private void ChangeSeasons(int step) => Run(Client.SetConfig(new { seasons = SeasonsOf(Client.Room) + step }));

        private void ToggleReady() => Run(Client.SetReady(!FindMe(Client.Room).Ready));

        private void CopyCode()
        {
            GUIUtility.systemCopyBuffer = Client.Room.Code;
            copyButton.text = "Copied";
            copyButton.schedule.Execute(() => copyButton.text = "Copy").StartingIn(CopiedLabelMs);
        }
    }
}
