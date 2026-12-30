using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;
using UnityEngine;

namespace MarketCrash.UI
{
    /// <summary>
    /// Plays a market day in three acts. The carts come down the road one by one and unload, the shopkeeper calls the
    /// price of each crop with the biggest surprise last, and then the best farmer is cheered. Reports from before carts
    /// came one by one are over at once.
    /// </summary>
    public class MarketReveal
    {
        private const float StartSeconds = 0.8f;
        private const float LongestTurn = 3f;
        private const float MostSeconds = 18f;
        private const float WayToSquare = 2.6f;
        private const float CountSeconds = 2f;
        private const float LongestCall = 2.4f;
        private const float MostCallSeconds = 12f;
        private const float CrownSeconds = 2.8f;

        private readonly List<CartArrival> arrivals;
        private readonly List<CropSale> calls;
        private readonly float startedAt;
        private readonly float turn;
        private readonly float callsAt;
        private readonly float callTurn;
        private bool skipped;

        public MarketReveal(MarketDayReport report)
        {
            arrivals = report.Arrivals;
            calls = report.Crops.OrderBy(Surprise).ToList();
            startedAt = Time.time + StartSeconds;
            turn = Mathf.Min(LongestTurn, MostSeconds / Mathf.Max(1, arrivals.Count));
            callsAt = (arrivals.Count - 1) * turn + WayToSquare + CountSeconds;
            callTurn = Mathf.Min(LongestCall, MostCallSeconds / Mathf.Max(1, calls.Count));
        }

        /// <summary>Carts that are on their way or here.</summary>
        public int Entered { get; private set; }

        /// <summary>Carts that have unloaded.</summary>
        public int Unloaded { get; private set; }

        /// <summary>Crops whose price has been called.</summary>
        public int Called { get; private set; }

        /// <summary>Whether all prices are known and the best farmer is on show.</summary>
        public bool IsCrowning { get; private set; }

        /// <summary>Whether everything is sold.</summary>
        public bool IsOver { get; private set; }

        /// <summary>The last cart that unloaded, or null.</summary>
        public CartArrival Newest => Unloaded > 0 ? arrivals[Unloaded - 1] : null;

        /// <summary>The cart that is on its way, or null.</summary>
        public CartArrival Coming => Entered > Unloaded ? arrivals[Unloaded] : null;

        /// <summary>Whether all carts are here and no price is known yet.</summary>
        public bool IsCounting => Unloaded == arrivals.Count && Called == 0;

        /// <summary>The crop whose price was called last, or null.</summary>
        public CropSale NewestPrice => Called > 0 ? calls[Called - 1] : null;

        /// <returns>Whether anything has changed since the last call.</returns>
        public bool Advance()
        {
            if (IsOver) return false;
            var before = (Entered, Unloaded, Called, IsCrowning);
            var time = Time.time - startedAt;
            Entered = CountAt(time, turn, arrivals.Count);
            Unloaded = CountAt(time - WayToSquare, turn, arrivals.Count);
            Called = CountAt(time - callsAt, callTurn, calls.Count);
            var crownAt = callsAt + calls.Count * callTurn;
            IsCrowning = skipped || time >= crownAt;
            IsOver = skipped || arrivals.Count == 0 || time >= crownAt + CrownSeconds;
            return IsOver || before != (Entered, Unloaded, Called, IsCrowning);
        }

        public void Skip() => skipped = true;

        public bool HasEntered(string farmId) => IsAmong(farmId, Entered);

        public bool HasUnloaded(string farmId) => IsAmong(farmId, Unloaded);

        /// <summary>Whether everybody knows what this crop sells for.</summary>
        public bool IsCalled(CropSale sale) => IsOver || calls.IndexOf(sale) < Called;

        /// <summary>A farm that is not in the list stayed at home, or belongs to an old report.</summary>
        private bool IsAmong(string farmId, int carts) => IsOver || arrivals.Take(carts).Any(arrival => arrival.Farm == farmId);

        private int CountAt(float time, float every, int all) => skipped ? all : Mathf.Clamp(Mathf.FloorToInt(time / every) + 1, 0, all);

        /// <summary>How far the price is from the usual one, up or down. Half of it is as surprising as double.</summary>
        private static float Surprise(CropSale sale) => Mathf.Abs(Mathf.Log((float)Mathf.Max(1, sale.Price) / sale.UsualPrice));
    }
}
