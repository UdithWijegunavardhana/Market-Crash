using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;
using UnityEngine;

namespace MarketCrash.UI
{
    /// <summary>
    /// Plays a market day cart by cart: each one comes down the road, unloads, and moves the prices. The best sale comes
    /// last. Reports from before carts came one by one are over at once.
    /// </summary>
    public class MarketReveal
    {
        private const float StartSeconds = 0.8f;
        private const float LongestTurn = 3f;
        private const float MostSeconds = 18f;
        private const float WayToSquare = 2.6f;
        private const float LastLook = 0.9f;

        private readonly List<CartArrival> arrivals;
        private readonly float startedAt;
        private readonly float turn;
        private bool skipped;

        public MarketReveal(MarketDayReport report)
        {
            arrivals = report.Arrivals;
            startedAt = Time.time + StartSeconds;
            turn = Mathf.Min(LongestTurn, MostSeconds / Mathf.Max(1, arrivals.Count));
        }

        /// <summary>Carts that are on their way or here.</summary>
        public int Entered { get; private set; }

        /// <summary>Carts that have unloaded.</summary>
        public int Unloaded { get; private set; }

        /// <summary>Whether everything is sold.</summary>
        public bool IsOver { get; private set; }

        /// <summary>The last cart that unloaded, or null.</summary>
        public CartArrival Newest => Unloaded > 0 ? arrivals[Unloaded - 1] : null;

        /// <summary>The cart that is on its way, or null.</summary>
        public CartArrival Coming => Entered > Unloaded ? arrivals[Unloaded] : null;

        /// <returns>Whether anything has changed since the last call.</returns>
        public bool Advance()
        {
            if (IsOver) return false;
            var before = (Entered, Unloaded);
            Entered = CountAt(0f);
            Unloaded = CountAt(WayToSquare);
            IsOver = skipped || arrivals.Count == 0 || CountAt(WayToSquare + LastLook) == arrivals.Count;
            return IsOver || before != (Entered, Unloaded);
        }

        public void Skip() => skipped = true;

        public bool HasEntered(string farmId) => IsAmong(farmId, Entered);

        public bool HasUnloaded(string farmId) => IsAmong(farmId, Unloaded);

        /// <summary>A farm that is not in the list stayed at home, or belongs to an old report.</summary>
        private bool IsAmong(string farmId, int carts) => IsOver || arrivals.Take(carts).Any(arrival => arrival.Farm == farmId);

        private int CountAt(float delay) =>
            skipped ? arrivals.Count : Mathf.Clamp(Mathf.FloorToInt((Time.time - startedAt - delay) / turn) + 1, 0, arrivals.Count);
    }
}
