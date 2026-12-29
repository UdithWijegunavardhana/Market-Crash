using System.Collections.Generic;
using System.Linq;
using MarketCrash.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarketCrash.EditorTools
{
    /// <summary>Builds lanterns by every farm and around the square, and the fireflies.</summary>
    public static class NightBuilder
    {
        private const float LanternScale = 0.62f;
        private const float LanternRange = 9f;
        private const float FireflyArea = 16f;

        /// <summary>Where the light sits in the lantern model, before scaling.</summary>
        private static readonly Vector3 FlamePlace = new Vector3(0f, 2.05f, 0.75f);

        /// <param name="places">Position and turn of each lantern.</param>
        public static NightLights Build(Transform world, IEnumerable<(Vector3 position, float turn)> places)
        {
            var posts = new GameObject("Lanterns").transform;
            posts.SetParent(world, false);
            var lanterns = places.Select(place => Lantern(posts, place.position, place.turn)).ToList();

            var night = new GameObject("Night").AddComponent<NightLights>();
            night.transform.SetParent(world, false);
            night.Configure(lanterns.Select(lantern => lantern.light).ToArray(), lanterns.Select(lantern => lantern.flame).ToArray(), Fireflies(night.transform));
            return night;
        }

        private static (Light light, Renderer flame) Lantern(Transform parent, Vector3 position, float turn)
        {
            var post = PrefabFactory.Part(parent, "Halloween/post_lantern", position, LanternScale, turn);
            var flamePosition = position + Quaternion.Euler(0f, turn, 0f) * FlamePlace * LanternScale;

            var ball = MeshFactory.Lathe("Flame", 6, new Vector2(0f, -0.5f), new Vector2(0.5f, 0f), new Vector2(0f, 0.7f));
            var flame = PrefabFactory.Shape(parent, "Flame", ball, MeshFactory.Glow("Flame", new Color(4f, 2.2f, 0.7f)), flamePosition, Vector3.one * 0.14f, Quaternion.identity);
            flame.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(post.transform.parent, false);
            light.transform.position = flamePosition + Vector3.up * 0.3f;
            light.type = LightType.Point;
            light.color = new Color(1f, 0.72f, 0.4f);
            light.range = LanternRange;
            light.shadows = LightShadows.None;
            return (light, flame.GetComponent<Renderer>());
        }

        private static ParticleSystem Fireflies(Transform parent)
        {
            var swarm = new GameObject("Fireflies").AddComponent<ParticleSystem>();
            swarm.transform.SetParent(parent, false);
            swarm.transform.localPosition = Vector3.up * 0.9f;
            var main = swarm.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 6f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
            main.maxParticles = 80;
            var emission = swarm.emission;
            emission.rateOverTime = 12f;
            var shape = swarm.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(FireflyArea, 1.4f, FireflyArea);
            var noise = swarm.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.4f;
            var size = swarm.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.2f, 1f), new Keyframe(0.5f, 0.35f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0f)));
            var look = swarm.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = MeshFactory.Glow("Firefly", new Color(2.4f, 3f, 0.8f));
            look.shadowCastingMode = ShadowCastingMode.Off;
            return swarm;
        }
    }
}
