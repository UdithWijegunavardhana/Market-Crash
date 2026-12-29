using MarketCrash.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarketCrash.EditorTools
{
    /// <summary>Builds the weather over the village: falling rain, splashes on the ground, and lightning.</summary>
    public static class WeatherBuilder
    {
        private const float RainHeight = 13f;
        private const float RainArea = 26f;
        private const float RainSpeed = 24f;

        public static Weather Build(Transform world)
        {
            var root = new GameObject("Weather").transform;
            root.SetParent(world, false);
            var water = Water();

            var weather = root.gameObject.AddComponent<Weather>();
            weather.Configure(new[]
            {
                Look("sunny", 1f, 1f, Color.white, 0f),
                Look("cloudy", 0.55f, 0.85f, Rgb(176, 186, 196), 0.45f, wind: 1.3f),
                Look("rain", 0.3f, 0.7f, Rgb(138, 152, 168), 0.7f, rain: 0.6f, wind: 1.7f),
                Look("storm", 0.22f, 0.55f, Rgb(112, 124, 146), 0.8f, rain: 1f, lightning: true, wind: 3f),
                Look("heat", 1.25f, 1.1f, Rgb(255, 188, 104), 0.6f, wind: 0.5f),
            }, new[] { Drops(root, water), Splashes(root, water) }, Lightning(root));
            return weather;
        }

        private static ParticleSystem Drops(Transform parent, Material water)
        {
            var drops = Particles(parent, "Rain", water, RainHeight, rate: 1500f, life: RainHeight / RainSpeed, size: 0.025f);
            var velocity = drops.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = 1.5f;
            velocity.y = -RainSpeed;
            velocity.z = 0f;
            var look = drops.GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Stretch;
            look.velocityScale = 0.035f;
            look.lengthScale = 1f;
            return drops;
        }

        private static ParticleSystem Splashes(Transform parent, Material water)
        {
            var splashes = Particles(parent, "Splashes", water, 0.12f, rate: 500f, life: 0.22f, size: 0.13f);
            var size = splashes.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.2f, 1f, 1f));
            splashes.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            return splashes;
        }

        private static ParticleSystem Particles(Transform parent, string name, Material material, float height, float rate, float life, float size)
        {
            var particles = new GameObject(name).AddComponent<ParticleSystem>();
            particles.transform.SetParent(parent, false);
            particles.transform.localPosition = Vector3.up * height;
            var main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = life;
            main.startSpeed = 0f;
            main.startSize = size;
            main.maxParticles = Mathf.CeilToInt(rate * life * 1.2f);
            var emission = particles.emission;
            emission.rateOverTime = rate;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(RainArea, 0f, RainArea);
            var look = particles.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = material;
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.receiveShadows = false;
            return particles;
        }

        private static Light Lightning(Transform parent)
        {
            var light = new GameObject("Lightning").AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.rotation = Quaternion.Euler(60f, -40f, 0f);
            light.type = LightType.Directional;
            light.color = Rgb(214, 226, 255);
            light.shadows = LightShadows.None;
            light.enabled = false;
            return light;
        }

        private static Material Water()
        {
            var water = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { renderQueue = (int)RenderQueue.Transparent };
            water.SetColor("_BaseColor", new Color(0.84f, 0.91f, 1f, 0.4f));
            water.SetFloat("_Surface", 1f);
            water.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            water.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            water.SetFloat("_ZWrite", 0f);
            water.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            water.SetOverrideTag("RenderType", "Transparent");
            return MeshFactory.Save(water, "Water.mat");
        }

        private static Weather.Look Look(string kind, float sun, float exposure, Color tint, float tintAmount, float rain = 0f, bool lightning = false, float wind = 1f) =>
            new Weather.Look { kind = kind, sun = sun, exposure = exposure, tint = tint, tintAmount = tintAmount, rain = rain, lightning = lightning, wind = wind };

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
    }
}
