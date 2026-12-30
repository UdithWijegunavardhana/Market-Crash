using System;
using System.Linq;
using MarketCrash.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarketCrash.EditorTools
{
    /// <summary>The colors of the four seasons, and what drifts through the air: petals, leaves and snowflakes.</summary>
    public static class SeasonBuilder
    {
        private const float AirHeight = 7f;
        private const float AirWidth = 24f;
        /// <summary>As part of the screen, for what drifts right before the camera.</summary>
        private const float LargestOnScreen = 0.012f;

        private static readonly Color None = Color.clear;

        public static Seasons Build(Transform world)
        {
            var root = new GameObject("Seasons");
            root.transform.SetParent(world, false);
            var seasons = root.AddComponent<Seasons>();
            seasons.Configure(new[]
            {
                Leaves("leafsGreen", 1f, new[] { Rgb(118, 176, 74), Rgb(92, 152, 62), Rgb(226, 122, 38), Rgb(112, 132, 112) },
                    new[] { Rgb(246, 176, 202, 0.95f), None, Rgb(190, 58, 40, 0.9f), None }),
                Leaves("leafsDark", 1f, new[] { Rgb(60, 124, 70), Rgb(52, 112, 66), Rgb(58, 104, 60), Rgb(50, 98, 74) }, Enumerable.Repeat(None, 4).ToArray()),
                Leaves("grass", 0.9f, new[] { Rgb(112, 172, 60), Rgb(104, 160, 58), Rgb(170, 146, 60), Rgb(138, 148, 104) },
                    new[] { None, None, Rgb(206, 128, 44, 0.6f), None }),
                Flowers("colorRed", Rgb(214, 66, 58)),
                Flowers("colorPurple", Rgb(150, 92, 190)),
                Flowers("colorYellow", Rgb(246, 200, 66)),
                Ground("Grass", 1.7f, (Rgb(150, 140, 62), Rgb(188, 162, 82)), (Rgb(214, 224, 236), Rgb(248, 251, 255))),
                Ground("GrassLush", 1.7f, (Rgb(142, 134, 58), Rgb(178, 156, 78)), (Rgb(206, 218, 232), Rgb(242, 247, 253))),
                Ground("GrassDry", 1.7f, (Rgb(166, 138, 62), Rgb(202, 164, 86)), (Rgb(224, 231, 240), Rgb(252, 253, 255))),
                Ground("PathEdge", 1.8f, (Rgb(150, 128, 70), Rgb(184, 152, 90)), (Rgb(188, 192, 198), Rgb(228, 233, 240))),
                Ground("Path", 1.6f, (Rgb(172, 130, 86), Rgb(208, 170, 120)), (Rgb(176, 164, 152), Rgb(222, 218, 214))),
                Paint("Fallow", Rgb(156, 160, 88), Rgb(148, 150, 84), Rgb(176, 148, 78), Rgb(222, 229, 238)),
                Paint("Pond", Rgb(70, 134, 158), Rgb(70, 134, 158), Rgb(74, 126, 146), Rgb(176, 210, 226)),
            }, new[]
            {
                Air(root.transform, "Petals", Rgb(252, 196, 216), 9f, 0.1f, 1.1f),
                null,
                Air(root.transform, "Falling Leaves", Rgb(228, 128, 44), 7f, 0.15f, 1.3f),
                Air(root.transform, "Snowflakes", Color.white, 60f, 0.055f, 0.9f),
            });
            return seasons;
        }

        /// <summary>Flakes that fall slower than rain and drift with the wind.</summary>
        public static ParticleSystem Air(Transform parent, string name, Color color, float rate, float size, float fall)
        {
            var bits = new GameObject(name).AddComponent<ParticleSystem>();
            bits.transform.SetParent(parent, false);
            bits.transform.localPosition = Vector3.up * AirHeight;
            var life = AirHeight / fall;
            var main = bits.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;
            main.startLifetime = life;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.3f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6f);
            main.maxParticles = Mathf.CeilToInt(rate * life * 1.2f);
            var emission = bits.emission;
            emission.rateOverTime = rate;
            var shape = bits.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(AirWidth, 0f, AirWidth);
            var velocity = bits.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0.1f, 0.7f);
            velocity.y = new ParticleSystem.MinMaxCurve(-fall * 1.1f, -fall * 0.9f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.3f);
            var turn = bits.rotationOverLifetime;
            turn.enabled = true;
            turn.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
            var look = bits.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = MeshFactory.SeeThrough($"Air-{name}", color);
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.receiveShadows = false;
            look.maxParticleSize = LargestOnScreen;
            return bits;
        }

        private static Seasons.Dress Leaves(string palette, float snow, Color[] colors, Color[] patches) =>
            new Seasons.Dress { material = ArtImport.Color(palette), snow = snow, colors = colors, patches = patches, textures = Array.Empty<Texture2D>() };

        /// <summary>Flowers keep their color and only get covered in snow.</summary>
        private static Seasons.Dress Flowers(string palette, Color color) => Leaves(palette, 1f, Enumerable.Repeat(color, 4).ToArray(), Array.Empty<Color>());

        private static Seasons.Dress Paint(string material, params Color[] colors) =>
            new Seasons.Dress { material = MeshFactory.Known(material), colors = colors, patches = Array.Empty<Color>(), textures = Array.Empty<Texture2D>() };

        /// <summary>The scenery builder makes the summer look, which is also the one of spring.</summary>
        private static Seasons.Dress Ground(string material, float grain, (Color low, Color high) autumn, (Color low, Color high) winter)
        {
            var ground = MeshFactory.Known(material);
            var green = (Texture2D)ground.GetTexture("_BaseMap");
            var textures = new[] { green, green, MeshFactory.Mottled($"{material}Autumn", autumn.low, autumn.high, grain), MeshFactory.Mottled($"{material}Winter", winter.low, winter.high, grain) };
            return new Seasons.Dress { material = ground, colors = Array.Empty<Color>(), patches = Array.Empty<Color>(), textures = textures };
        }

        private static Color Rgb(int r, int g, int b, float a = 1f) => new Color(r / 255f, g / 255f, b / 255f, a);
    }
}
