using System;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>
    /// Makes the land look like the season: blossoms in spring, orange trees in autumn, snow in winter, and something in
    /// the air to match. It changes the shared materials, so it costs nothing while a season lasts.
    /// </summary>
    public class Seasons : MonoBehaviour
    {
        /// <summary>One material in every season, in the order of Ids. Empty arrays leave that side as it is.</summary>
        [Serializable]
        public struct Dress
        {
            public Material material;
            public Color[] colors;
            [Tooltip("For foliage: patches of another color, A is how much of it.")]
            public Color[] patches;
            public Texture2D[] textures;
            [Tooltip("For foliage: how much snow it carries in winter.")]
            public float snow;
        }

        private const int Plain = 1;
        private const int Winter = 3;

        /// <summary>As sent by the server.</summary>
        public static readonly string[] Ids = { "spring", "summer", "autumn", "winter" };

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int PatchColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int Snow = Shader.PropertyToID("_Cutoff");

        [SerializeField] private Dress[] dresses;
        [Tooltip("What falls through the air in each season. Empty for nothing.")]
        [SerializeField] private ParticleSystem[] air;

        private int shown = Plain;

        public void Configure(Dress[] seasonDresses, ParticleSystem[] seasonAir)
        {
            dresses = seasonDresses;
            air = seasonAir;
        }

        /// <param name="place">Where the camera looks.</param>
        public void Show(string season, Vector3 place)
        {
            transform.position = place;
            var next = Mathf.Max(0, Array.IndexOf(Ids, season));
            if (next != shown) DressAs(next);
            Blow(next);
        }

        /// <summary>Clears the air. The land keeps its look behind the home screen.</summary>
        public void Hide() => Blow(-1);

        private void Awake() => Blow(-1);

        /// <summary>The materials belong to the project, so they go back to how they were.</summary>
        private void OnDisable() => DressAs(Plain);

        private void DressAs(int season)
        {
            shown = season;
            foreach (var dress in dresses)
            {
                if (dress.colors.Length > 0) dress.material.SetColor(BaseColor, dress.colors[season]);
                if (dress.patches.Length > 0) dress.material.SetColor(PatchColor, dress.patches[season]);
                if (dress.textures.Length > 0) dress.material.SetTexture(BaseMap, dress.textures[season]);
                if (dress.snow > 0f) dress.material.SetFloat(Snow, season == Winter ? dress.snow : 0f);
            }
        }

        private void Blow(int season)
        {
            for (var i = 0; i < air.Length; i++)
            {
                if (air[i] == null) continue;
                var emission = air[i].emission;
                emission.enabled = i == season;
            }
        }
    }
}
