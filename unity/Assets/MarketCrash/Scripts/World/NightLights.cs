using System.Linq;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>Lanterns and fireflies that come on after dark. Only the lanterns nearest to the view give light, to suit phones.</summary>
    public class NightLights : MonoBehaviour
    {
        private const int MaxLit = 3;
        private const float FadeSeconds = 2f;
        private const float GlowFrom = 0.3f;

        [SerializeField] private Light[] lanterns;
        [SerializeField] private Renderer[] flames;
        [SerializeField] private ParticleSystem fireflies;
        [SerializeField] private float intensity = 6f;

        private bool dark;
        private float level;

        public void Configure(Light[] lanternLights, Renderer[] lanternFlames, ParticleSystem fireflySwarm)
        {
            lanterns = lanternLights;
            flames = lanternFlames;
            fireflies = fireflySwarm;
        }

        /// <param name="place">Where the camera looks.</param>
        /// <param name="isWinter">Whether it is too cold for fireflies.</param>
        public void Show(bool night, Vector3 place, bool isWinter = false)
        {
            dark = night;
            transform.position = place;
            var emission = fireflies.emission;
            emission.enabled = night && !isWinter;
            var nearest = lanterns.OrderBy(lantern => (lantern.transform.position - place).sqrMagnitude).Take(MaxLit).ToList();
            foreach (var lantern in lanterns) lantern.enabled = level > 0f && nearest.Contains(lantern);
        }

        private void Awake()
        {
            var emission = fireflies.emission;
            emission.enabled = false;
            Apply();
        }

        private void Update()
        {
            var target = dark ? 1f : 0f;
            if (Mathf.Approximately(level, target)) return;
            level = Mathf.MoveTowards(level, target, Time.deltaTime / FadeSeconds);
            Apply();
        }

        private void Apply()
        {
            foreach (var lantern in lanterns)
            {
                lantern.intensity = intensity * level;
                if (level <= 0f) lantern.enabled = false;
            }
            foreach (var flame in flames) flame.enabled = level > GlowFrom;
        }
    }
}
