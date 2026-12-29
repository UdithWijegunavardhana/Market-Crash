using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>Small signs of life: butterflies over the farm on show on dry days, and puffs where someone works a plot.</summary>
    public class WildLife : MonoBehaviour
    {
        private const int SoilBits = 16;
        private const int LeafBits = 22;

        [SerializeField] private ParticleSystem butterflies;
        [SerializeField] private ParticleSystem soil;
        [SerializeField] private ParticleSystem leaves;

        public void Configure(ParticleSystem butterflySwarm, ParticleSystem soilBits, ParticleSystem leafBits)
        {
            butterflies = butterflySwarm;
            soil = soilBits;
            leaves = leafBits;
        }

        /// <param name="place">Where the camera looks.</param>
        public void Show(bool butterflyWeather, Vector3 place)
        {
            butterflies.transform.position = place + Vector3.up;
            var emission = butterflies.emission;
            emission.enabled = butterflyWeather;
        }

        public void PuffSoil(Vector3 plot) => Puff(soil, plot, SoilBits);

        public void PuffLeaves(Vector3 plot) => Puff(leaves, plot, LeafBits);

        private void Awake() => Show(false, Vector3.zero);

        private static void Puff(ParticleSystem bits, Vector3 plot, int count)
        {
            bits.transform.position = plot + Vector3.up * 0.2f;
            bits.Emit(count);
        }
    }
}
