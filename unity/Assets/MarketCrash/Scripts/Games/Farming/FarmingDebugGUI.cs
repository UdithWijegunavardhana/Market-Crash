// Bare-bones IMGUI screen that plays a full Market Crash game with no art.
// Use it to check the server connection and the flow, then replace it with the real 3D farm and UI.
// Add it to the same GameObject as PartyClient. Remove it from release builds.
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;
using UnityEngine;

namespace MarketCrash.Games.Farming
{
    [RequireComponent(typeof(PartyClient))]
    public class FarmingDebugGUI : MonoBehaviour
    {
        private PartyClient client;
        private string playerName = "Farmer";
        private string joinCode = "";
        private string serverUrl = "";
        private string chatText = "";
        private string status = "";
        private int buyLand;
        private readonly Dictionary<string, int> plan = new Dictionary<string, int>();
        private int planForPhase = -1;
        private Vector2 scroll;

        private void Awake()
        {
            client = GetComponent<PartyClient>();
        }

        private void OnGUI()
        {
            var scale = Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUILayout.BeginArea(new Rect(10, 10, Screen.width / scale - 20, Screen.height / scale - 20));
            scroll = GUILayout.BeginScrollView(scroll);

            GUILayout.Label($"Server: {client.ServerUrl} ({(client.IsConnected ? "connected" : "offline")})");
            if (!string.IsNullOrEmpty(status)) GUILayout.Label(status);

            var room = client.Room;
            if (room == null) DrawHome();
            else DrawRoom(room);

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawHome()
        {
            GUILayout.BeginHorizontal();
            serverUrl = GUILayout.TextField(serverUrl == "" ? client.ServerUrl : serverUrl, GUILayout.Width(260));
            if (GUILayout.Button("Use server")) client.SetServerUrl(serverUrl);
            GUILayout.EndHorizontal();

            GUILayout.Label("Your name");
            playerName = GUILayout.TextField(playerName, 20);
            if (GUILayout.Button("Host a new game")) Run(client.CreateRoom(playerName));
            GUILayout.BeginHorizontal();
            joinCode = GUILayout.TextField(joinCode, 4, GUILayout.Width(80));
            if (GUILayout.Button("Join")) Run(client.JoinRoom(joinCode, playerName));
            GUILayout.EndHorizontal();
        }

        private void DrawRoom(RoomSnapshot room)
        {
            GUILayout.Label($"Room {room.Code} · {room.GameTitle} · {room.Status}");
            var phase = room.Phase;
            if (phase != null) GUILayout.Label($"{phase.Label} · {client.PhaseSecondsLeft:0}s");

            foreach (var p in room.Players)
            {
                var tags = new List<string>();
                if (p.IsHost) tags.Add("host");
                if (room.Status == "lobby" && p.Ready) tags.Add("ready");
                if (p.Submitted) tags.Add("locked in");
                if (!p.Connected) tags.Add("offline");
                if (p.Autopilot) tags.Add("autopilot");
                GUILayout.Label($"• {p.Name} {(tags.Count > 0 ? "(" + string.Join(", ", tags) + ")" : "")}");
            }

            if (room.Status == "lobby") DrawLobby(room);
            else DrawGame(room);

            DrawChat(room);
            if (GUILayout.Button("Leave room")) Run(client.LeaveRoom());
        }

        private void DrawLobby(RoomSnapshot room)
        {
            var me = room.Players.FirstOrDefault(p => p.Id == room.You);
            if (me != null && GUILayout.Button(me.Ready ? "Not ready" : "Ready")) Run(client.SetReady(!me.Ready));
            if (!room.IsHost) return;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Add bot")) Run(client.AddBot());
            if (GUILayout.Button("Quick game (3 seasons)")) Run(client.SetConfig(new { seasons = 3, talkSeconds = 5 }));
            if (GUILayout.Button("Start")) Run(client.StartGame());
            GUILayout.EndHorizontal();
        }

        private void DrawGame(RoomSnapshot room)
        {
            var view = room.GameAs<FarmingView>();
            if (view == null) return;

            GUILayout.Label($"Forecast: {view.Forecast?.Title} - {view.Forecast?.Description}");
            if (view.Me != null) GUILayout.Label($"You: {view.Me.Money} coins, {view.Me.Plots} plots (next plot costs {view.Me.LandPrice})");

            if (view.Stage == Stages.Plant && room.Phase != null && room.Phase.CanAct && view.Me != null)
            {
                if (planForPhase != room.Phase.Seq)
                {
                    planForPhase = room.Phase.Seq;
                    plan.Clear();
                    buyLand = 0;
                }
                var used = plan.Values.Sum();
                foreach (var crop in view.Crops)
                {
                    plan.TryGetValue(crop.Id, out var n);
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"{crop.Name} (seed {crop.SeedCost}, base {crop.BasePrice}): {n}", GUILayout.Width(260));
                    if (GUILayout.Button("-") && n > 0) plan[crop.Id] = n - 1;
                    if (GUILayout.Button("+") && used < view.Me.Plots) plan[crop.Id] = n + 1;
                    GUILayout.EndHorizontal();
                }
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Buy land: {buyLand}", GUILayout.Width(260));
                if (GUILayout.Button("-") && buyLand > 0) buyLand--;
                if (GUILayout.Button("+") && view.Me.Plots + buyLand < view.Me.MaxPlots) buyLand++;
                GUILayout.EndHorizontal();
                var label = room.Phase.YourMove != null ? "Update my plan" : "Lock in";
                if (GUILayout.Button(label))
                    Run(client.SendMove(new PlantMove { Plant = new Dictionary<string, int>(plan), BuyLand = buyLand }));
            }

            var last = view.History.FirstOrDefault();
            if (last != null && (view.Stage == Stages.Harvest || view.Stage == Stages.End))
            {
                GUILayout.Label($"Season {last.Season} prices: " +
                                string.Join(", ", last.Prices.Select(kv => $"{kv.Key} {kv.Value} (supply {last.Supply[kv.Key]})")));
                if (last.Surprise != null) GUILayout.Label($"Surprise: {last.Surprise.Title}");
            }

            GUILayout.Label("Standings:");
            foreach (var s in view.Standings) GUILayout.Label($"  {s.Name}: {s.NetWorth} ({s.Money} cash, {s.Plots} plots)");

            if (room.Result != null)
            {
                var winners = room.Players.Where(p => room.Result.Winners.Contains(p.Id)).Select(p => p.Name);
                GUILayout.Label($"Winner: {string.Join(", ", winners)}");
                if (room.IsHost && GUILayout.Button("Rematch")) Run(client.Rematch());
            }
            else if (room.IsHost && GUILayout.Button("Skip phase"))
            {
                Run(client.SkipPhase());
            }
        }

        private void DrawChat(RoomSnapshot room)
        {
            foreach (var m in room.Chat.Skip(Mathf.Max(0, room.Chat.Count - 6)))
                GUILayout.Label(m.System ? $"  * {m.Text}" : $"  {m.Name}: {m.Text}");
            GUILayout.BeginHorizontal();
            chatText = GUILayout.TextField(chatText, 200);
            if (GUILayout.Button("Send", GUILayout.Width(80)) && chatText.Trim() != "")
            {
                Run(client.SendChat(chatText));
                chatText = "";
            }
            GUILayout.EndHorizontal();
        }

        private async void Run(System.Threading.Tasks.Task action)
        {
            status = "";
            try
            {
                await action;
            }
            catch (ActionException e)
            {
                status = e.Message;
            }
        }
    }
}
