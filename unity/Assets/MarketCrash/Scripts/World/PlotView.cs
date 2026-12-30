using System.Collections.Generic;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>One plot of a farm: wild grass until owned, then soil with whatever is planted in it.</summary>
    public class PlotView : MonoBehaviour
    {
        private const float RowSpacing = 0.66f;
        private const float RowLength = 1.85f;
        private const float RidgeHeight = 0.1f;
        private const float Stray = 0.05f;
        private const float Lean = 5f;
        private const float SlowestPace = 0.86f;
        private const float TapWidth = 2.1f;
        private const float BareTapHeight = 0.15f;
        private const float PlantedTapHeight = 0.7f;
        private const float GrowSeconds = 0.7f;
        private const float Overshoot = 1.9f;
        private const float RipeBounce = 0.05f;
        private const float RipeBounceSpeed = 4f;
        private const float GiantSize = 1.45f;

        [SerializeField] private GameObject soil;
        [SerializeField] private GameObject wild;
        [SerializeField] private CropCatalog catalog;

        private readonly List<(PlantGrowth plant, float pace)> plants = new List<(PlantGrowth plant, float pace)>();
        private Transform bed;
        private string cropId;
        private float shown;
        private float fromGrowth;
        private float toGrowth;
        private float elapsed = GrowSeconds;
        private bool isNew;
        private bool beckons;
        private float size = 1f;

        public void Configure(GameObject soilObject, GameObject wildGrass, CropCatalog cropCatalog)
        {
            soil = soilObject;
            wild = wildGrass;
            catalog = cropCatalog;
        }

        public void SetOwned(bool owned)
        {
            soil.SetActive(owned);
            wild.SetActive(!owned);
        }

        /// <summary>Whether a ray hits this plot, plants included, and how far away.</summary>
        public bool IsHit(Ray ray, out float distance)
        {
            var height = cropId == null ? BareTapHeight : PlantedTapHeight;
            var box = new Bounds(Vector3.up * height / 2f, new Vector3(TapWidth, height, TapWidth));
            var local = new Ray(transform.InverseTransformPoint(ray.origin), transform.InverseTransformDirection(ray.direction));
            return box.IntersectRay(local, out distance);
        }

        /// <param name="newCropId">Null for a bare plot.</param>
        /// <param name="growth">1 is ripe.</param>
        /// <param name="delay">Seconds to wait before growing, to ripple across a field.</param>
        /// <param name="invites">Whether the plants bob gently, to ask for a tap.</param>
        /// <param name="giant">Whether they grow from a seed of the merchant.</param>
        public void Show(string newCropId, float growth, float delay = 0f, bool invites = false, bool giant = false)
        {
            beckons = invites;
            size = giant ? GiantSize : 1f;
            if (cropId == newCropId && Mathf.Approximately(toGrowth, growth)) return;
            isNew = cropId != newCropId;
            if (isNew) Replant(newCropId);
            fromGrowth = isNew ? growth : shown;
            toGrowth = growth;
            elapsed = -delay;
        }

        private void Replant(string newCropId)
        {
            if (bed != null) Destroy(bed.gameObject);
            bed = null;
            plants.Clear();
            cropId = newCropId;
            var entry = newCropId == null ? null : catalog.Find(newCropId);
            if (entry == null) return;

            bed = new GameObject(newCropId).transform;
            bed.SetParent(transform, false);
            bed.localPosition = Vector3.up * RidgeHeight;
            bed.localScale = new Vector3(1f, 0f, 1f);
            for (var i = 0; i < entry.rows * entry.plantsPerRow; i++)
            {
                var row = i % entry.rows - (entry.rows - 1) / 2f;
                var along = i / entry.rows - (entry.plantsPerRow - 1) / 2f;
                var plant = Instantiate(entry.plant, bed).transform;
                if (entry.aligned)
                {
                    plants.Add((plant.GetComponent<PlantGrowth>(), 1f));
                    continue;
                }
                plant.localPosition = new Vector3(row * RowSpacing + Random.Range(-Stray, Stray), 0f, along * RowLength / entry.plantsPerRow + Random.Range(-Stray, Stray));
                plant.localRotation = Quaternion.Euler(Random.Range(-Lean, Lean), Random.Range(0f, 360f), Random.Range(-Lean, Lean));
                plant.localScale *= Random.Range(0.88f, 1.12f);
                plants.Add((plant.GetComponent<PlantGrowth>(), Random.Range(SlowestPace, 1f)));
            }
        }

        private void Update()
        {
            if (bed == null) return;
            if (elapsed >= GrowSeconds)
            {
                if (beckons) bed.localScale = SizeAt(1f + RipeBounce * Mathf.Sin(Time.time * RipeBounceSpeed));
                return;
            }
            elapsed += Time.deltaTime;
            if (elapsed < 0f) return;
            var progress = Mathf.Clamp01(elapsed / GrowSeconds);
            shown = Mathf.Lerp(fromGrowth, toGrowth, progress);
            foreach (var (plant, pace) in plants) plant.Show(shown >= 1f ? 1f : shown * pace);
            bed.localScale = SizeAt(isNew ? EaseOutBack(progress) : 1f);
        }

        private Vector3 SizeAt(float height) => new Vector3(1f, height, 1f) * size;

        private static float EaseOutBack(float t)
        {
            var back = t - 1f;
            return 1f + back * back * ((Overshoot + 1f) * back + Overshoot);
        }
    }
}
