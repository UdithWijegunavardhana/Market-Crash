// Talks to the NestJS party server over Socket.IO. C# counterpart of packages/client/src/index.ts.
//
// Put one PartyClient on a GameObject in your first scene. It survives scene loads.
// UI code calls the async actions (CreateRoom, JoinRoom, SendMove, ...) and listens to StateChanged.
// Never change game state locally: send an action, then render the next RoomSnapshot.
using System;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using SocketIOClient;
using SocketIOClient.Newtonsoft.Json;
using UnityEngine;

namespace MarketCrash.Net
{
    /// <summary>The server refused an action, or did not answer. Message is safe to show to the player.</summary>
    public class ActionException : Exception
    {
        public string Code { get; }

        public ActionException(string message, string code = null) : base(message)
        {
            Code = code;
        }
    }

    public partial class PartyClient : MonoBehaviour
    {
        public static PartyClient Instance { get; private set; }

        [Tooltip("Android emulator: http://10.0.2.2:3000. Real phone: your laptop's Wi-Fi address, e.g. http://192.168.1.20:3000.")]
        [SerializeField] private string serverUrl = "http://localhost:3000";
        [Tooltip("Used instead of Server Url on Android until the player picks another server. 10.0.2.2 is the computer running the emulator.")]
        [SerializeField] private string androidServerUrl = "http://10.0.2.2:3000";
        [SerializeField] private float ackTimeoutSeconds = 10f;

        /// <summary>Fired on the main thread with every new snapshot.</summary>
        public event Action<RoomSnapshot> StateChanged;
        /// <summary>Fired on the main thread when the socket connects or drops.</summary>
        public event Action<bool> ConnectionChanged;

        public RoomSnapshot Room { get; private set; }
        public bool IsConnected { get; private set; }
        public string ServerUrl => serverUrl;
        public bool HasSession => !string.IsNullOrEmpty(savedCode) && !string.IsNullOrEmpty(savedToken);

        /// <summary>serverTime - localTime, in ms. Updated with every snapshot.</summary>
        public long ClockOffsetMs { get; private set; }
        public long ServerNowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + ClockOffsetMs;

        /// <summary>Seconds left in the current phase, for countdowns.</summary>
        public float PhaseSecondsLeft =>
            Room?.Phase?.Deadline is long deadline ? Mathf.Max(0f, (deadline - ServerNowMs) / 1000f) : 0f;

        /// <summary>Written into the app by the iOS build.</summary>
        public const string BuiltInAddressFile = "server-address.txt";

        private const string PrefUrl = "party.serverUrl";
        private const string PrefCode = "party.code";
        private const string PrefSeatToken = "party.token";

        private SocketIOUnity socket;
        private string savedCode;
        private string savedToken;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            serverUrl = PlayerPrefs.GetString(PrefUrl, DefaultServerUrl());
            savedCode = PlayerPrefs.GetString(PrefCode, "");
            savedToken = PlayerPrefs.GetString(PrefSeatToken, "");
        }

        private void Start() => Connect();

        /// <summary>iOS test builds carry the address of the computer that built them, because localhost is the phone itself.</summary>
        private string DefaultServerUrl()
        {
            if (Application.platform == RuntimePlatform.Android) return androidServerUrl;
            if (Application.platform != RuntimePlatform.IPhonePlayer) return serverUrl;
            var path = Path.Combine(Application.streamingAssetsPath, BuiltInAddressFile);
            return File.Exists(path) ? File.ReadAllText(path).Trim() : serverUrl;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            CloseSocket();
        }

        /// <summary>Point the game at another server (for example from a settings screen) and reconnect.</summary>
        public void SetServerUrl(string url)
        {
            serverUrl = url.Trim().TrimEnd('/');
            Player = null;
            PlayerPrefs.SetString(PrefUrl, serverUrl);
            PlayerPrefs.Save();
            Connect();
        }

        public void Connect()
        {
            CloseSocket();
            var current = new SocketIOUnity(new Uri(serverUrl), new SocketIOOptions
            {
                Transport = SocketIOClient.Transport.TransportProtocol.WebSocket,
                Reconnection = true,
            });
            socket = current;
            // The server speaks camelCase JSON. Incoming names match case-insensitively.
            current.JsonSerializer = new NewtonsoftJsonSerializer(new JsonSerializerSettings
            {
                ContractResolver = new CamelCasePropertyNamesContractResolver(),
                NullValueHandling = NullValueHandling.Ignore,
            });

            // Fires on the first connect and after every automatic reconnect.
            // Events from a socket we already replaced are ignored.
            current.OnConnected += (_, __) => UnityThread.executeInUpdate(() =>
            {
                if (socket != current) return;
                SetConnected(true);
                if (HasSession) _ = TryResume();
                _ = Return();
            });
            current.OnDisconnected += (_, __) => UnityThread.executeInUpdate(() =>
            {
                if (socket == current) SetConnected(false);
            });

            current.OnUnityThread(Events.State, response =>
            {
                if (socket != current) return;
                var snapshot = response.GetValue<RoomSnapshot>();
                Room = snapshot;
                ClockOffsetMs = snapshot.ServerTime - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                StateChanged?.Invoke(snapshot);
            });

            ListenToVillage(current);
            ListenToAccount(current);

            current.Connect();
        }

        // ------------------------------------------------------------------ actions

        public async Task<JoinResponse> CreateRoom(string playerName, string gameId = "farming") =>
            Enter(await Call<JoinResponse>(Events.Create, new { gameId, name = playerName }));

        public async Task<JoinResponse> JoinRoom(string code, string playerName) =>
            Enter(await Call<JoinResponse>(Events.Join, new { code = code.Trim().ToUpperInvariant(), name = playerName }));

        public async Task LeaveRoom()
        {
            try
            {
                await Call<object>(Events.Leave, new { });
            }
            finally
            {
                Forget();
            }
        }

        public Task SetReady(bool ready) => Call<object>(Events.Ready, new { ready });
        /// <summary>Partial config patch, for example new { seasons = 8 }. Host only.</summary>
        public Task SetConfig(object config) => Call<object>(Events.Config, new { config });
        public Task AddBot() => Call<object>(Events.AddBot, new { });
        public Task Kick(string playerId) => Call<object>(Events.Kick, new { playerId });
        public Task StartGame() => Call<object>(Events.Start, new { });
        public Task SkipPhase() => Call<object>(Events.Skip, new { });
        public Task Rematch() => Call<object>(Events.Rematch, new { });
        /// <summary>Game-specific move, for Market Crash a Games.Farming.PlantMove.</summary>
        public Task SendMove(object move) => Call<object>(Events.Move, new { move });
        public Task Vote(string option) => Call<object>(Events.Vote, new { option });
        public Task SendChat(string text) => Call<object>(Events.Chat, new { text });

        // ------------------------------------------------------------------ internals

        private async Task TryResume()
        {
            try
            {
                Enter(await Call<JoinResponse>(Events.Resume, new { code = savedCode, token = savedToken }));
            }
            catch (ActionException e) when (e.Code != "timeout" && e.Code != "offline")
            {
                // The room is gone or the seat was taken over: go back to the home screen.
                Debug.Log($"[PartyClient] Could not resume {savedCode}: {e.Message}");
                Forget();
            }
            catch (ActionException e)
            {
                Debug.LogWarning($"[PartyClient] Resume will retry on next connect: {e.Message}");
            }
        }

        private JoinResponse Enter(JoinResponse res)
        {
            savedCode = res.Code;
            savedToken = res.Token;
            PlayerPrefs.SetString(PrefCode, savedCode);
            PlayerPrefs.SetString(PrefSeatToken, savedToken);
            PlayerPrefs.Save();
            return res;
        }

        private void Forget()
        {
            savedCode = "";
            savedToken = "";
            PlayerPrefs.DeleteKey(PrefCode);
            PlayerPrefs.DeleteKey(PrefSeatToken);
            PlayerPrefs.Save();
            Room = null;
            StateChanged?.Invoke(null);
        }

        /// <summary>Emit an action and wait for its Ack. Throws ActionException when the server says no.</summary>
        private async Task<T> Call<T>(string eventName, object payload)
        {
            if (socket == null || !socket.Connected) throw new ActionException("Not connected to the server", "offline");

            var reply = new TaskCompletionSource<Ack<T>>(TaskCreationOptions.RunContinuationsAsynchronously);
            await socket.EmitAsync(eventName, response =>
            {
                try
                {
                    reply.TrySetResult(response.GetValue<Ack<T>>());
                }
                catch (Exception e)
                {
                    reply.TrySetException(e);
                }
            }, payload);

            var first = await Task.WhenAny(reply.Task, Task.Delay(TimeSpan.FromSeconds(ackTimeoutSeconds)));
            if (first != reply.Task) throw new ActionException("The server did not answer", "timeout");

            var ack = await reply.Task;
            if (ack == null || !ack.Ok) throw new ActionException(ack?.Error ?? "Something went wrong", ack?.Code);
            return ack.Data;
        }

        private void SetConnected(bool connected)
        {
            if (IsConnected == connected) return;
            IsConnected = connected;
            identified = false;
            ConnectionChanged?.Invoke(connected);
        }

        private void CloseSocket()
        {
            if (socket == null) return;
            var old = socket;
            socket = null;
            old.Disconnect();
            old.Dispose();
            SetConnected(false);
        }
    }
}
