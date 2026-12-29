using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>One player's farm. Its forward axis points to the village square.</summary>
    public class Farm : MonoBehaviour
    {
        private const float RippleSeconds = 0.09f;

        [SerializeField] private PlotView[] plots;
        [SerializeField] private Transform farmerSpot;
        [SerializeField] private GameObject vacantSign;

        public Vector3 FarmerPosition => farmerSpot.position;
        public Vector3 Facing => transform.forward;

        public void Configure(PlotView[] plotViews, Transform spot, GameObject sign)
        {
            plots = plotViews;
            farmerSpot = spot;
            vacantSign = sign;
        }

        /// <param name="owned">Plots the farmer owns, or 0 for a farm nobody took.</param>
        public void SetOwned(int owned)
        {
            vacantSign.SetActive(owned == 0);
            for (var i = 0; i < plots.Length; i++) plots[i].SetOwned(i < owned);
        }

        /// <summary>Fills the plots in crop order. Plots without a crop stay bare.</summary>
        public void Show(IEnumerable<string> cropIds, IReadOnlyDictionary<string, int> plan, float growth)
        {
            Show(cropIds.SelectMany(id => Enumerable.Repeat(id, plan.TryGetValue(id, out var count) ? count : 0)).ToList(), growth);
        }

        /// <param name="field">Crop id per plot, null for a bare one. Plots past the end stay bare.</param>
        /// <param name="ripple">Whether the plots grow one after another instead of all at once.</param>
        public void Show(IReadOnlyList<string> field, float growth, bool ripple = true)
        {
            for (var i = 0; i < plots.Length; i++)
            {
                var cropId = i < field.Count ? field[i] : null;
                plots[i].Show(cropId, cropId == null ? 0f : growth, ripple ? i * RippleSeconds : 0f);
            }
        }

        /// <summary>Number of the nearest plot the ray hits, or -1.</summary>
        public int PlotAt(Ray ray)
        {
            var found = -1;
            var nearest = float.MaxValue;
            for (var i = 0; i < plots.Length; i++)
            {
                if (!plots[i].IsHit(ray, out var distance) || distance >= nearest) continue;
                nearest = distance;
                found = i;
            }
            return found;
        }

        public void Clear()
        {
            foreach (var plot in plots) plot.Show(null, 0f);
        }
    }
}
