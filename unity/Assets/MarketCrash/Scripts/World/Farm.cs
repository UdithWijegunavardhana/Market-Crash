using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>One player's farm. Its forward axis points to the village square.</summary>
    public class Farm : MonoBehaviour
    {
        private const float RippleSeconds = 0.09f;
        private const float WorkDistance = 1.25f;

        [SerializeField] private PlotView[] plots;
        [SerializeField] private Transform farmerSpot;
        [SerializeField] private GameObject vacantSign;
        [SerializeField] private EstateView estate;
        [SerializeField] private GameObject trophy;

        private int ownedPlots;

        public Vector3 FarmerPosition => farmerSpot.position;
        public Vector3 Facing => transform.forward;
        public EstateView Estate => estate;

        public void Configure(PlotView[] plotViews, Transform spot, GameObject sign, EstateView estateView, GameObject cup)
        {
            plots = plotViews;
            farmerSpot = spot;
            vacantSign = sign;
            estate = estateView;
            trophy = cup;
            ShowTrophy(false);
        }

        /// <summary>The cup beside the house, for farmers who won a week.</summary>
        public void ShowTrophy(bool won) => trophy.SetActive(won);

        /// <param name="owned">Plots the farmer owns, or 0 for a farm nobody took.</param>
        public void SetOwned(int owned)
        {
            ownedPlots = Mathf.Min(owned, plots.Length);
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

        /// <summary>Plots at their own pace, as in the long-term village. Ripe plants ask to be picked.</summary>
        public void Show(IReadOnlyList<(string cropId, float growth, bool giant)> field)
        {
            for (var i = 0; i < plots.Length; i++)
            {
                var (cropId, growth, giant) = i < field.Count ? field[i] : default;
                plots[i].Show(cropId, growth, invites: growth >= 1f, giant: giant);
            }
        }

        /// <summary>Turns a shot described relative to a farm into one of this farm, which closes in on the plots in use.</summary>
        public CameraRig.Shot ToWorld(CameraRig.Shot shot)
        {
            shot.focus = transform.TransformPoint(shot.focus);
            shot.direction = transform.TransformDirection(shot.direction);
            shot.interest = OwnedCenter() is { } center ? Vector3.ProjectOnPlane(center - shot.focus, Vector3.up) : Vector3.zero;
            return shot;
        }

        private Vector3? OwnedCenter()
        {
            if (ownedPlots == 0) return null;
            var sum = Vector3.zero;
            for (var i = 0; i < ownedPlots; i++) sum += PlotPosition(i);
            return sum / ownedPlots;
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

        public Vector3 PlotPosition(int plot) => plots[plot].transform.position;

        /// <summary>Where the farmer stands to work on a plot, behind it, so the plants stay in view.</summary>
        public Vector3 BesidePlot(int plot) => PlotPosition(plot) - transform.forward * WorkDistance;

        public void Clear()
        {
            foreach (var plot in plots) plot.Show(null, 0f);
        }
    }
}
