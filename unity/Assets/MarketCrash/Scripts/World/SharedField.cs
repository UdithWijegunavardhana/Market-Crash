using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>The field of the whole village. Each bed is one row that somebody planted.</summary>
    public class SharedField : MonoBehaviour
    {
        private const float SproutGrowth = 0.02f;

        [SerializeField] private PlotView[] beds;

        public void Configure(PlotView[] rows)
        {
            beds = rows;
            foreach (var bed in beds) bed.SetOwned(true);
        }

        /// <param name="field">Null while the player is alone.</param>
        public void Show(Net.SharedField field, long now)
        {
            for (var i = 0; i < beds.Length; i++)
            {
                var isPlanted = field?.Crop != null && i < field.Rows;
                beds[i].Show(isPlanted ? field.Crop : null, isPlanted ? Mathf.Lerp(SproutGrowth, 1f, PlantGrowth.InSteps(field.Progress(now))) : 0f, invites: isPlanted && field.IsRipe(now));
            }
        }
    }
}
