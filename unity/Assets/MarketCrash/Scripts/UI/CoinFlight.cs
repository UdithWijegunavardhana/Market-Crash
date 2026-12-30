using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Coins that fly from where they were earned to the counter.</summary>
    public class CoinFlight
    {
        private const int MostCoins = 8;
        private const int CoinsWorth = 8;
        private const int FlightMs = 520;
        private const int GapMs = 55;
        private const float Spread = 90f;

        private readonly VisualElement layer;
        private readonly VisualElement counter;

        /// <param name="layer">Covers the screen.</param>
        public CoinFlight(VisualElement layer, VisualElement counter)
        {
            this.layer = layer;
            this.counter = counter;
        }

        public void Launch(VisualElement from, int earned)
        {
            var start = layer.WorldToLocal(new Vector2(from.worldBound.center.x, from.worldBound.yMin));
            var end = layer.WorldToLocal(new Vector2(counter.worldBound.xMin, counter.worldBound.yMin));
            for (var i = 0; i < Mathf.Clamp(earned / CoinsWorth, 1, MostCoins); i++) Send(start + Random.insideUnitCircle * Spread, end, i * GapMs);
        }

        private void Send(Vector2 start, Vector2 end, int delayMs)
        {
            var coin = UiElements.Icon("coin");
            coin.AddToClassList("flying-coin");
            coin.style.left = start.x;
            coin.style.top = start.y;
            layer.Add(coin);
            coin.schedule.Execute(() => coin.style.translate = new Translate(end.x - start.x, end.y - start.y)).StartingIn(delayMs + GapMs);
            coin.schedule.Execute(coin.RemoveFromHierarchy).StartingIn(delayMs + GapMs + FlightMs);
        }
    }
}
