using System.Linq;
using MarketCrash.Net;

namespace MarketCrash.UI
{
    /// <summary>
    /// Client-side mirror of the start checks in Room.start (packages/engine/src/room.ts), used only to
    /// enable the Start button and explain why it is off. The server stays the authority and re-checks.
    /// </summary>
    public static class LobbyRules
    {
        public static bool CanStart(RoomSnapshot room) => room.IsHost && StartHint(room).Length == 0;

        /// <summary>Why the game cannot start yet, or an empty string when it can.</summary>
        public static string StartHint(RoomSnapshot room)
        {
            if (room.Players.Count < room.MinPlayers)
                return $"Need at least {room.MinPlayers} players. Add bots to fill seats.";

            var waiting = room.Players
                .Where(p => !p.IsBot && p.Id != room.HostId && !p.Ready && p.Connected)
                .Select(p => UiText.Plain(p.Name))
                .ToList();
            return waiting.Count > 0 ? $"Waiting for {string.Join(", ", waiting)} to be ready" : "";
        }
    }
}
