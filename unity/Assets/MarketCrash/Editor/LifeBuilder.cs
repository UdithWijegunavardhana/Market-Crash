using System.Linq;
using MarketCrash.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarketCrash.EditorTools
{
    /// <summary>Builds what stirs in the village: chimney smoke, butterflies, birds, ripples, and puffs of soil and leaves.</summary>
    public static class LifeBuilder
    {
        private const int Birds = 5;
        private const int WingBeats = 14;

        public static WildLife Build(Transform world)
        {
            var life = new GameObject("Wild Life").AddComponent<WildLife>();
            life.transform.SetParent(world, false);
            life.Configure(Butterflies(life.transform),
                Bits(life.transform, "Soil Bits", Rgb(126, 82, 50), Rgb(92, 58, 36), 2.2f, 0.07f),
                Bits(life.transform, "Leaf Bits", Rgb(140, 200, 76), Rgb(250, 206, 70), 3f, 0.1f));
            Flock(world, new Vector3(4f, 13f, 6f), 15f, 9f);
            Flock(world, new Vector3(-8f, 16f, 10f), 22f, -7f);
            return life;
        }

        /// <summary>Smoke from the highest point of a house, which is its chimney.</summary>
        public static void Smoke(GameObject house)
        {
            var top = house.GetComponentsInChildren<MeshFilter>()
                .SelectMany(filter => filter.sharedMesh.vertices.Select(filter.transform.TransformPoint))
                .OrderByDescending(point => point.y).First();
            var smoke = New("Smoke", house.transform, MeshFactory.SeeThrough("Smoke", new Color(0.95f, 0.94f, 0.92f, 0.32f)), 14);
            smoke.transform.position = top;
            smoke.transform.rotation = Quaternion.identity;
            smoke.transform.localScale = Vector3.one / house.transform.lossyScale.x;
            var main = smoke.main;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 4.5f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.26f);
            main.startRotation3D = true;
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6f);
            var emission = smoke.emission;
            emission.rateOverTime = 2.4f;
            Shaped(smoke, new Vector3(0.05f, 0f, 0.05f));
            Drift(smoke, new Vector3(0.22f, 0.55f, 0.06f));
            Resize(smoke, new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.75f, 1.9f), new Keyframe(1f, 0f)));
            var look = smoke.GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Mesh;
            look.mesh = MeshFactory.Lathe("SmokePuff", 7, new Vector2(0f, -0.5f), new Vector2(0.42f, -0.26f), new Vector2(0.5f, 0.06f), new Vector2(0.3f, 0.4f), new Vector2(0f, 0.5f));
        }

        /// <summary>Rings that widen on still water.</summary>
        public static void Ripples(Transform parent, Vector3 middle, float radius)
        {
            var ripples = New("Ripples", parent, MeshFactory.SeeThrough("Ripple", new Color(0.86f, 0.95f, 1f, 0.35f)), 8);
            ripples.transform.position = middle;
            var main = ripples.main;
            main.startLifetime = 3.2f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1f);
            var emission = ripples.emission;
            emission.rateOverTime = 1.6f;
            Shaped(ripples, new Vector3(radius, 0f, radius));
            Resize(ripples, AnimationCurve.EaseInOut(0f, 0f, 1f, 1f));
            Fade(ripples);
            var look = ripples.GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Mesh;
            look.mesh = MeshFactory.Lathe("RippleRing", 20, new Vector2(1f, 0f), new Vector2(0.9f, 0f));
        }

        private static ParticleSystem Butterflies(Transform parent)
        {
            var swarm = New("Butterflies", parent, MeshFactory.Glow("Butterfly", Rgb(255, 214, 96)), 7);
            var main = swarm.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.24f);
            main.startRotation3D = true;
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6f);
            var emission = swarm.emission;
            emission.rateOverTime = 0.7f;
            Shaped(swarm, new Vector3(9f, 0.8f, 10f));
            var noise = swarm.noise;
            noise.enabled = true;
            noise.strength = 0.8f;
            noise.frequency = 0.35f;
            var size = swarm.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = true;
            var appear = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.05f, 1f), new Keyframe(0.95f, 1f), new Keyframe(1f, 0f));
            size.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(Enumerable.Range(0, WingBeats * 2 + 1).Select(i => new Keyframe(i / (WingBeats * 2f), i % 2 == 0 ? 0.25f : 1f)).ToArray()));
            size.y = new ParticleSystem.MinMaxCurve(1f, appear);
            size.z = new ParticleSystem.MinMaxCurve(1f, appear);
            var look = swarm.GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Mesh;
            look.mesh = Wings("ButterflyWings", 0.5f, 0.9f, 0.18f);
            return swarm;
        }

        private static ParticleSystem Bits(Transform parent, string name, Color one, Color other, float speed, float size)
        {
            var bits = New(name, parent, MeshFactory.SeeThrough("Bits", Color.white), 200);
            var main = bits.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.5f);
            main.startColor = new ParticleSystem.MinMaxGradient(one, other);
            main.gravityModifier = 0.9f;
            var emission = bits.emission;
            emission.enabled = false;
            var shape = bits.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.8f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Resize(bits, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.7f, 0.8f), new Keyframe(1f, 0f)));
            return bits;
        }

        private static void Flock(Transform world, Vector3 middle, float radius, float degreesPerSecond)
        {
            var flock = new GameObject("Flock").transform;
            flock.SetParent(world, false);
            flock.position = middle;
            flock.gameObject.AddComponent<Mover>().Configure(new Vector3(0f, degreesPerSecond, 0f));
            var feathers = MeshFactory.Paint("Feathers", Rgb(250, 250, 246));
            for (var i = 0; i < Birds; i++)
            {
                var row = (i + 1) / 2;
                var side = i % 2 == 0 ? 1f : -1f;
                var ahead = Mathf.Sign(degreesPerSecond);
                var place = Quaternion.Euler(0f, -ahead * row * 3.4f, 0f) * new Vector3(0f, row * 0.12f, radius + side * row * 0.7f);
                var bird = PrefabFactory.Shape(flock, "Bird", Wings("BirdWings", 1f, 0.34f, 0.28f), feathers, place, Vector3.one * 0.55f, Quaternion.Euler(0f, ahead * (90f - row * 3.4f), 0f));
                bird.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        /// <summary>Two raised wings, seen from both sides, flying along z.</summary>
        private static Mesh Wings(string name, float span, float depth, float raise)
        {
            var body = new Vector3(0f, 0f, depth / 2f);
            var tail = new Vector3(0f, 0f, -depth / 2f);
            var corners = new[] { -1f, 1f }.SelectMany(side =>
            {
                var tip = new Vector3(side * span, raise, -depth * 0.1f);
                return new[] { body, tip, tail, tail, tip, body };
            });
            return MeshFactory.Triangles(name, corners.ToList());
        }

        private static ParticleSystem New(string name, Transform parent, Material material, int most)
        {
            var particles = new GameObject(name).AddComponent<ParticleSystem>();
            particles.transform.SetParent(parent, false);
            var main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = most;
            var look = particles.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = material;
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.receiveShadows = false;
            return particles;
        }

        private static void Shaped(ParticleSystem particles, Vector3 box)
        {
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;
        }

        private static void Drift(ParticleSystem particles, Vector3 speed)
        {
            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = speed.x;
            velocity.y = speed.y;
            velocity.z = speed.z;
        }

        private static void Resize(ParticleSystem particles, AnimationCurve curve)
        {
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);
        }

        private static void Fade(ParticleSystem particles)
        {
            var color = particles.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
        }

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
    }
}
