// C# mirror of packages/engine/src/protocol.ts. See docs/protocol.md.
// Keep the two in sync: if the server changes an event or a field, change it here too.
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace MarketCrash.Net
{
    /// <summary>Socket event names shared with the server.</summary>
    public static class Events
    {
        // client -> server (all answered with an Ack)
        public const string Create = "room:create";
        public const string Join = "room:join";
        public const string Resume = "room:resume";
        public const string Leave = "room:leave";
        public const string Ready = "room:ready";
        public const string Config = "room:config";
        public const string AddBot = "room:addBot";
        public const string Kick = "room:kick";
        public const string Start = "room:start";
        public const string Skip = "room:skip";
        public const string Rematch = "room:rematch";
        public const string Move = "game:move";
        public const string Vote = "game:vote";
        public const string Chat = "chat:send";
        // server -> client
        public const string State = "room:state";
    }

    /// <summary>Reply to every client action: { ok, data } or { ok: false, error, code }.</summary>
    public class Ack<T>
    {
        public bool Ok { get; set; }
        public T Data { get; set; }
        /// <summary>Human-readable, safe to show to the player.</summary>
        public string Error { get; set; }
        /// <summary>Machine-readable: not_found, full, not_host, bad_state, bad_move, not_allowed, bad_request, not_ready.</summary>
        public string Code { get; set; }
    }

    public class JoinResponse
    {
        public string Code { get; set; }
        public string PlayerId { get; set; }
        public string Token { get; set; }
    }

    /// <summary>Everything needed to render a room, already filtered for this player.</summary>
    public class RoomSnapshot
    {
        public string Code { get; set; }
        public string GameId { get; set; }
        public string GameTitle { get; set; }
        /// <summary>"lobby", "playing" or "finished".</summary>
        public string Status { get; set; }
        public string HostId { get; set; }
        public string You { get; set; }
        /// <summary>Server clock (ms since epoch) when the snapshot was made.</summary>
        public long ServerTime { get; set; }
        public int MinPlayers { get; set; }
        public int MaxPlayers { get; set; }
        /// <summary>Game config. Read it with Config.ToObject&lt;FarmingConfig&gt;().</summary>
        public JObject Config { get; set; }
        public List<PlayerSummary> Players { get; set; } = new List<PlayerSummary>();
        public PhaseSummary Phase { get; set; }
        /// <summary>The game's own view. Use GameAs&lt;FarmingView&gt;().</summary>
        public JToken Game { get; set; }
        public GameResult Result { get; set; }
        public List<ChatMessage> Chat { get; set; } = new List<ChatMessage>();

        public T GameAs<T>() where T : class =>
            Game == null || Game.Type == JTokenType.Null ? null : Game.ToObject<T>();

        public bool IsHost => You != null && You == HostId;
    }

    public class PlayerSummary
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public bool IsBot { get; set; }
        public bool IsHost { get; set; }
        public bool Ready { get; set; }
        public bool Connected { get; set; }
        /// <summary>Left mid-game; a bot plays for them.</summary>
        public bool Autopilot { get; set; }
        /// <summary>Has acted this phase. Never reveals what.</summary>
        public bool Submitted { get; set; }
    }

    public class PhaseSummary
    {
        public int Seq { get; set; }
        public string Id { get; set; }
        /// <summary>"secret", "vote", "timed" or "end".</summary>
        public string Kind { get; set; }
        public string Label { get; set; }
        public long StartedAt { get; set; }
        /// <summary>Server time (ms) when the phase ends, or null.</summary>
        public long? Deadline { get; set; }
        public bool Chat { get; set; }
        public List<string> Options { get; set; }
        public bool CanAct { get; set; }
        public JToken YourMove { get; set; }
        public string YourVote { get; set; }
    }

    public class ChatMessage
    {
        public int Id { get; set; }
        public long At { get; set; }
        public string PlayerId { get; set; }
        public string Name { get; set; }
        public string Text { get; set; }
        public bool System { get; set; }
    }

    public class GameResult
    {
        public List<RankEntry> Ranking { get; set; } = new List<RankEntry>();
        public List<string> Winners { get; set; } = new List<string>();
        public string Summary { get; set; }
    }

    public class RankEntry
    {
        public string PlayerId { get; set; }
        public double Score { get; set; }
    }
}
