using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Games.Farming;
using MarketCrash.Net;
using MarketCrash.World;
using UnityEngine;

namespace MarketCrash.EditorTools
{
    /// <summary>Builds the crops in every stage of their growth, out of leaves, stems and fruit made in code.</summary>
    public static partial class PlantBuilder
    {
        private const float RipeFrom = 1f;

        private static readonly Color Young = Rgb(134, 196, 72);
        private static readonly Color Green = Rgb(82, 152, 52);
        private static readonly Color DeepGreen = Rgb(54, 122, 48);
        private static readonly Color Straw = Rgb(222, 182, 82);

        public static CropCatalog Build()
        {
            var catalog = ScriptableObject.CreateInstance<CropCatalog>();
            catalog.Set(new[]
            {
                Entry(Crops.Beans, 3, 3, Beans),
                Entry(Crops.Carrot, 3, 5, Carrot),
                Entry(Crops.Rice, 3, 5, Rice),
                Entry(Crops.Tomato, 3, 2, Tomato),
                Entry(Crops.Chili, 3, 3, Chili),
                Entry(Crops.Pumpkin, 1, 2, Pumpkin),
                Entry("potato", 3, 3, Potato),
                Entry("cabbage", 3, 3, Cabbage),
                Entry("corn", 3, 3, Corn),
                Entry("strawberry", 3, 4, Strawberry),
                Entry("eggplant", 3, 2, Eggplant),
                Entry("watermelon", 1, 2, Watermelon),
                Entry(Planting.Covered, 1, 1, RowCovers, true),
            });
            return MeshFactory.Save(catalog, "CropCatalog.asset");
        }

        private static CropCatalog.Entry Entry(string cropId, int rows, int plantsPerRow, Func<Bed, IEnumerable<PlantGrowth.Stage>> build, bool aligned = false)
        {
            var root = new GameObject(cropId);
            root.AddComponent<PlantGrowth>().Configure(build(new Bed(cropId, root.transform)).ToArray());
            return new CropCatalog.Entry { cropId = cropId, rows = rows, plantsPerRow = plantsPerRow, aligned = aligned, plant = PrefabFactory.SavePrefab(root) };
        }

        private static IEnumerable<PlantGrowth.Stage> Beans(Bed bed)
        {
            yield return bed.Stage("Pole", 0f, PlantGrowth.Always, 1f, part =>
                Shape(part, Lathe("BeanPole", 6, (0.022f, -0.05f), (0.016f, 1.12f), (0f, 1.13f)), ArtImport.Color("wood"), Vector3.zero, Quaternion.Euler(2f, 0f, 3f)));
            yield return Sprout(bed, 0.2f);
            yield return bed.Stage("Vine", 0.2f, PlantGrowth.Always, 0.3f, part =>
            {
                for (var i = 0; i < 17; i++) Leaf(part, "BeanLeaf", 0.24f, 0.17f, 0.05f, i % 3 == 0 ? Young : Green, new Vector3(0f, 0.08f + i * 0.058f, 0f), i * 137f, 12f);
            });
            yield return bed.Stage("Small pods", 0.7f, RipeFrom, 0.4f, part => Pods(part, 0.7f, Young));
            yield return bed.Stage("Pods", RipeFrom, PlantGrowth.Always, 1f, part => Pods(part, 1.15f, Rgb(170, 212, 88)));
        }

        private static void Pods(Transform part, float size, Color color)
        {
            var pod = Lathe("BeanPod", 6, (0f, -0.22f), (0.03f, -0.17f), (0.032f, -0.05f), (0f, 0f));
            for (var i = 0; i < 9; i++)
            {
                var around = Quaternion.Euler(0f, i * 100f, 0f);
                Shape(part, pod, Paint("BeanPod", color), around * new Vector3(0f, 0.38f + i * 0.075f, 0.13f), around * Quaternion.Euler(-9f, 0f, 0f), size);
            }
        }

        private static IEnumerable<PlantGrowth.Stage> Carrot(Bed bed)
        {
            yield return Sprout(bed, 0.16f);
            yield return bed.Stage("Tops", 0.16f, PlantGrowth.Always, 0.35f, part =>
            {
                for (var i = 0; i < 11; i++) Leaf(part, "CarrotLeaf", 0.36f, 0.09f, 0.16f, i % 2 == 0 ? Green : Young, Vector3.up * 0.03f, i * 137f, 74f - i * 4.5f);
            });
            yield return bed.Stage("Shoulder", 0.65f, PlantGrowth.Always, 0.35f, part =>
                Shape(part, Lathe("CarrotShoulder", 9, (0.085f, -0.08f), (0.095f, 0.03f), (0.06f, 0.09f), (0f, 0.1f)), Paint("Carrot", Rgb(250, 128, 30)), Vector3.zero, Quaternion.identity));
        }

        private static IEnumerable<PlantGrowth.Stage> Rice(Bed bed)
        {
            yield return Sprout(bed, 0.12f);
            yield return bed.Stage("Blades", 0.12f, 0.8f, 0.28f, part => Blades(part, Green, Young));
            yield return bed.Stage("Ears", 0.8f, PlantGrowth.Always, 0.96f, part =>
            {
                Blades(part, Straw, Rgb(178, 172, 74));
                var ear = Lathe("RiceEar", 6, (0f, 0f), (0.03f, 0.06f), (0.034f, 0.18f), (0f, 0.3f));
                for (var i = 0; i < 7; i++)
                {
                    var around = Quaternion.Euler(0f, i * 137f, 0f);
                    Shape(part, ear, MeshFactory.Leaf("Plant-Grain", Rgb(240, 196, 78)), around * new Vector3(0f, 0.6f + i % 3 * 0.05f, 0.05f + i * 0.02f), around * Quaternion.Euler(48f + i * 7f, 0f, 0f));
                }
            });
        }

        private static void Blades(Transform part, Color first, Color second)
        {
            for (var i = 0; i < 13; i++) Leaf(part, "RiceBlade", 0.72f, 0.05f, 0.2f, i % 3 == 0 ? second : first, Vector3.zero, i * 137f, 86f - i * 2.6f);
        }

        private static IEnumerable<PlantGrowth.Stage> Tomato(Bed bed)
        {
            yield return Sprout(bed, 0.18f);
            yield return bed.Stage("Stake", 0.3f, PlantGrowth.Always, 1f, part =>
                Shape(part, Lathe("TomatoStake", 6, (0.022f, -0.05f), (0.018f, 0.95f), (0f, 0.96f)), ArtImport.Color("wood"), new Vector3(0.05f, 0f, -0.05f), Quaternion.identity));
            yield return bed.Stage("Leaves", 0.18f, PlantGrowth.Always, 0.3f, part =>
            {
                Shape(part, Lathe("TomatoStem", 6, (0.025f, 0f), (0.014f, 0.8f), (0f, 0.82f)), MeshFactory.Leaf("Plant-Stem", Green), Vector3.zero, Quaternion.identity);
                for (var i = 0; i < 20; i++) Leaf(part, "TomatoLeaf", 0.38f - i * 0.009f, 0.17f, 0.12f, i % 4 == 0 ? Green : DeepGreen, Vector3.up * (0.12f + i * 0.036f), i * 137f, 24f + i);
            });
            yield return bed.Stage("Green tomatoes", 0.6f, RipeFrom, 0.35f, part => Tomatoes(part, 0.8f, Rgb(150, 192, 76)));
            yield return bed.Stage("Tomatoes", RipeFrom, PlantGrowth.Always, 1f, part => Tomatoes(part, 1.1f, Rgb(226, 48, 38)));
        }

        private static void Tomatoes(Transform part, float size, Color color)
        {
            var fruit = Lathe("Tomato", 9, (0f, -0.075f), (0.06f, -0.06f), (0.088f, 0f), (0.064f, 0.058f), (0f, 0.066f));
            for (var i = 0; i < 9; i++)
            {
                var place = Quaternion.Euler(0f, i * 131f, 0f) * new Vector3(0f, 0.2f + i * 0.062f, 0.25f - i * 0.008f);
                Shape(part, fruit, Paint("Tomato", color, 0.45f), place, Quaternion.identity, size);
            }
        }

        private static IEnumerable<PlantGrowth.Stage> Chili(Bed bed)
        {
            yield return Sprout(bed, 0.18f);
            yield return bed.Stage("Bush", 0.18f, PlantGrowth.Always, 0.3f, part =>
            {
                Shape(part, Lathe("ChiliStem", 6, (0.024f, 0f), (0.016f, 0.4f), (0f, 0.41f)), MeshFactory.Leaf("Plant-Stem", Green), Vector3.zero, Quaternion.identity);
                for (var i = 0; i < 18; i++) Leaf(part, "ChiliLeaf", 0.29f, 0.11f, 0.08f, i % 3 == 0 ? Young : Green, Vector3.up * (0.16f + i * 0.019f), i * 137f, 6f + i * 3.4f);
            });
            yield return bed.Stage("Green chilies", 0.6f, RipeFrom, 0.35f, part => Chilies(part, 0.75f, Rgb(110, 176, 60)));
            yield return bed.Stage("Chilies", RipeFrom, PlantGrowth.Always, 1f, part => Chilies(part, 1.1f, Rgb(222, 30, 26)));
        }

        private static void Chilies(Transform part, float size, Color color)
        {
            var fruit = Lathe("ChiliFruit", 7, (0f, -0.21f), (0.018f, -0.14f), (0.034f, -0.03f), (0f, 0f));
            for (var i = 0; i < 9; i++)
            {
                var around = Quaternion.Euler(0f, i * 131f, 0f);
                Shape(part, fruit, Paint("Chili", color, 0.5f), around * new Vector3(0f, 0.3f + i % 3 * 0.075f, 0.23f), around * Quaternion.Euler(-16f, 0f, 0f), size);
            }
        }

        private static IEnumerable<PlantGrowth.Stage> Pumpkin(Bed bed)
        {
            yield return Sprout(bed, 0.14f, 1.5f);
            yield return bed.Stage("Vines", 0.14f, PlantGrowth.Always, 0.25f, part =>
            {
                for (var i = 0; i < 11; i++)
                {
                    var place = Quaternion.Euler(0f, i * 137f, 0f) * new Vector3(0f, 0.1f + i % 3 * 0.05f, 0.14f + i * 0.045f);
                    Leaf(part, "PumpkinLeaf", 0.42f, 0.4f, 0.12f, i % 3 == 0 ? Green : DeepGreen, place, i * 137f, 18f);
                }
            });
            yield return bed.Stage("Flowers", 0.35f, 0.55f, 0.7f, part =>
            {
                for (var i = 0; i < 3; i++)
                for (var petal = 0; petal < 5; petal++)
                    Leaf(part, "PumpkinPetal", 0.14f, 0.09f, 0.02f, Rgb(255, 200, 40), Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0f, 0.27f, 0.34f), petal * 72f, 38f);
            });
            yield return bed.Stage("Green pumpkins", 0.55f, RipeFrom, 0.25f, part => Pumpkins(part, 0.8f, Rgb(132, 164, 60)));
            yield return bed.Stage("Pumpkins", RipeFrom, PlantGrowth.Always, 1f, part => Pumpkins(part, 1.05f, Rgb(246, 132, 28)));
        }

        private static void Pumpkins(Transform part, float size, Color color)
        {
            var body = MeshFactory.Ribbed("PumpkinBody", 0.3f, 0.4f, 8);
            var stalk = Lathe("PumpkinStalk", 6, (0.05f, 0.33f), (0.03f, 0.42f), (0.04f, 0.5f), (0f, 0.5f));
            foreach (var (place, share) in new[] { (new Vector3(0.12f, 0f, 0.1f), 1f), (new Vector3(-0.36f, 0f, -0.18f), 0.62f) })
            {
                Shape(part, body, Paint("Pumpkin", color, 0.2f), place, Quaternion.Euler(4f, place.x * 200f, 3f), size * share);
                Shape(part, stalk, Paint("PumpkinStalk", Rgb(104, 130, 56)), place, Quaternion.Euler(4f, 0f, 8f), size * share);
            }
        }

        private static PlantGrowth.Stage Sprout(Bed bed, float until, float size = 1f) => bed.Stage("Sprout", 0f, until, 0.45f, part =>
        {
            Shape(part, Lathe("SproutStem", 5, (0.014f, -0.02f), (0.01f, 0.1f), (0f, 0.11f)), MeshFactory.Leaf("Plant-Sprout", Young), Vector3.zero, Quaternion.identity, size);
            for (var i = 0; i < 4; i++) Leaf(part, "SproutLeaf", (i < 2 ? 0.17f : 0.1f) * size, 0.09f * size, 0.03f, Young, Vector3.up * (0.09f + i / 2 * 0.02f) * size, i * 180f + i / 2 * 90f, 28f + i * 8f);
        });

        /// <param name="droop">How far the tip hangs below a straight leaf.</param>
        /// <param name="lift">Degrees above the ground.</param>
        private static void Leaf(Transform part, string name, float length, float width, float droop, Color color, Vector3 position, float turn, float lift) =>
            Shape(part, MeshFactory.LeafShape($"{name}-{Mathf.RoundToInt(length * 1000f)}", length, width, droop), MeshFactory.Leaf("Plant-" + ColorUtility.ToHtmlStringRGB(color), color), position, Quaternion.Euler(-lift, turn, 0f));

        private static void Shape(Transform part, Mesh mesh, Material material, Vector3 position, Quaternion rotation, float size = 1f) =>
            PrefabFactory.Shape(part, mesh.name, mesh, material, position, Vector3.one * size, rotation);

        private static Mesh Lathe(string name, int segments, params (float radius, float height)[] profile) =>
            MeshFactory.Lathe(name, segments, Array.ConvertAll(profile, point => new Vector2(point.radius, point.height)));

        private static Material Paint(string name, Color color, float smoothness = 0.2f) => MeshFactory.Paint($"{name}-{ColorUtility.ToHtmlStringRGB(color)}", color, smoothness);

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        /// <summary>Collects the stages of one crop. Each becomes a single mesh, as a village has thousands of plants.</summary>
        private class Bed
        {
            private readonly string cropId;
            private readonly Transform plant;

            public Bed(string cropId, Transform plant)
            {
                this.cropId = cropId;
                this.plant = plant;
            }

            public PlantGrowth.Stage Stage(string name, float from, float until, float startSize, Action<Transform> build)
            {
                var parts = new GameObject(name);
                build(parts.transform);
                var merged = MeshFactory.Merge($"Crop-{cropId}-{name.Replace(' ', '-')}", parts);
                merged.name = name;
                merged.transform.SetParent(plant, false);
                return new PlantGrowth.Stage { part = merged, from = from, until = until, startSize = startSize };
            }
        }
    }
}
