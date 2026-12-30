using System;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>
    /// A plant that changes as it grows: a sprout, then leaves, then green fruit, then ripe fruit. Each stage is a part
    /// that shows for a stretch of the growth and gets bigger during it.
    /// </summary>
    public class PlantGrowth : MonoBehaviour
    {
        public const float Always = 2f;

        private const int Steps = 40;

        [Serializable]
        public struct Stage
        {
            public GameObject part;
            [Tooltip("Growth at which it appears. 1 is ripe.")]
            public float from;
            [Tooltip("Growth at which it is gone again. Above 1 it stays.")]
            public float until;
            [Tooltip("Size when it appears. It is full size when it goes, or when ripe.")]
            public float startSize;
        }

        [SerializeField] private Stage[] stages;

        /// <summary>Plants grow in visible steps, and are full size only when ripe.</summary>
        public static float InSteps(float progress) => Mathf.Floor(progress * Steps) / Steps;

        public void Configure(Stage[] growthStages) => stages = growthStages;

        /// <param name="growth">0 is just planted, 1 is ripe.</param>
        public void Show(float growth)
        {
            foreach (var stage in stages)
            {
                var visible = growth >= stage.from && growth < stage.until;
                if (stage.part.activeSelf != visible) stage.part.SetActive(visible);
                if (!visible) continue;
                var progress = Mathf.InverseLerp(stage.from, Mathf.Min(stage.until, 1f), growth);
                stage.part.transform.localScale = Vector3.one * (stage.from >= 1f ? 1f : Mathf.Lerp(stage.startSize, 1f, progress));
            }
        }
    }
}
