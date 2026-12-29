using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>One plot of a farm: wild grass until owned, then soil with whatever is planted in it.</summary>
    public class PlotView : MonoBehaviour
    {
        private const float PlantArea = 1.15f;
        private const float TapWidth = 1.6f;
        private const float BareTapHeight = 0.15f;
        private const float PlantedTapHeight = 0.6f;
        private const float GrowSeconds = 0.7f;
        private const float Overshoot = 1.9f;
        private const float RipeBounce = 0.07f;
        private const float RipeBounceSpeed = 4f;

        [SerializeField] private GameObject soil;
        [SerializeField] private GameObject wild;
        [SerializeField] private CropCatalog catalog;

        private Transform plants;
        private string cropId;
        private float fromScale;
        private float toScale;
        private float elapsed = GrowSeconds;
        private bool beckons;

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
        public void Show(string newCropId, float growth, float delay = 0f, bool invites = false)
        {
            beckons = invites;
            if (cropId == newCropId && Mathf.Approximately(toScale, growth)) return;
            if (cropId != newCropId) Replant(newCropId);
            fromScale = plants != null ? plants.localScale.x : 0f;
            toScale = growth;
            elapsed = -delay;
        }

        private void Replant(string newCropId)
        {
            if (plants != null) Destroy(plants.gameObject);
            plants = null;
            cropId = newCropId;
            var entry = newCropId == null ? null : catalog.Find(newCropId);
            if (entry == null) return;

            plants = new GameObject(newCropId).transform;
            plants.SetParent(transform, false);
            plants.localScale = Vector3.zero;
            var spacing = PlantArea / entry.plantsPerSide;
            for (var i = 0; i < entry.plantsPerSide * entry.plantsPerSide; i++)
            {
                var column = i % entry.plantsPerSide - (entry.plantsPerSide - 1) / 2f;
                var row = i / entry.plantsPerSide - (entry.plantsPerSide - 1) / 2f;
                var plant = Instantiate(entry.plant, plants).transform;
                plant.localPosition = new Vector3(column * spacing, 0f, row * spacing);
                plant.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                plant.localScale *= Random.Range(0.88f, 1.12f);
            }
        }

        private void Update()
        {
            if (elapsed >= GrowSeconds)
            {
                if (beckons && plants != null) plants.localScale = Vector3.one * toScale * (1f + RipeBounce * Mathf.Sin(Time.time * RipeBounceSpeed));
                return;
            }
            elapsed += Time.deltaTime;
            if (plants == null || elapsed < 0f) return;
            plants.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, toScale, EaseOutBack(Mathf.Clamp01(elapsed / GrowSeconds)));
        }

        private static float EaseOutBack(float t)
        {
            var back = t - 1f;
            return 1f + back * back * ((Overshoot + 1f) * back + Overshoot);
        }
    }
}
