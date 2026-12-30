using System.Collections.Generic;
using MarketCrash.World;
using UnityEngine;

namespace MarketCrash.EditorTools
{
    /// <summary>The crops that only the long-term village has.</summary>
    public static partial class PlantBuilder
    {
        private static IEnumerable<PlantGrowth.Stage> Potato(Bed bed)
        {
            yield return Sprout(bed, 0.16f);
            yield return bed.Stage("Bush", 0.16f, PlantGrowth.Always, 0.3f, part =>
            {
                for (var i = 0; i < 20; i++) Leaf(part, "PotatoLeaf", 0.3f, 0.17f, 0.12f, i % 3 == 0 ? Green : DeepGreen, Vector3.up * (0.05f + i * 0.014f), i * 137f, 12f + i * 3.2f);
            });
            yield return bed.Stage("Flowers", 0.5f, RipeFrom, 0.6f, part =>
            {
                for (var i = 0; i < 4; i++) Blossom(part, "PotatoPetal", 0.07f, Rgb(244, 238, 255), Around(i * 95f, 0.11f, 0.4f));
            });
            yield return bed.Stage("Potatoes", RipeFrom, PlantGrowth.Always, 1f, part =>
            {
                var tuber = Lathe("PotatoTuber", 8, (0f, -0.12f), (0.065f, -0.09f), (0.085f, 0f), (0.06f, 0.085f), (0f, 0.11f));
                for (var i = 0; i < 5; i++) Shape(part, tuber, Paint("Potato", Rgb(214, 164, 92)), Around(i * 72f, 0.25f, 0.05f), Quaternion.Euler(82f, i * 50f, 0f));
            });
        }

        private static IEnumerable<PlantGrowth.Stage> Cabbage(Bed bed)
        {
            yield return Sprout(bed, 0.16f, 1.2f);
            yield return bed.Stage("Leaves", 0.16f, PlantGrowth.Always, 0.3f, part =>
            {
                for (var i = 0; i < 12; i++) Leaf(part, "CabbageLeaf", 0.36f, 0.32f, 0.03f, i % 2 == 0 ? Rgb(96, 164, 84) : Rgb(122, 186, 92), Vector3.up * 0.04f, i * 137f, 14f + i * 3.6f);
            });
            yield return bed.Stage("Head", 0.45f, PlantGrowth.Always, 0.3f, part =>
            {
                Shape(part, MeshFactory.Ribbed("CabbageHead", 0.2f, 0.34f, 5), Paint("Cabbage", Rgb(172, 216, 118)), Vector3.up * 0.03f, Quaternion.identity);
                for (var i = 0; i < 5; i++) Leaf(part, "CabbageWrap", 0.31f, 0.3f, 0.09f, Rgb(146, 202, 102), Around(i * 72f, 0.14f, 0.07f), i * 72f, 74f);
            });
        }

        private static IEnumerable<PlantGrowth.Stage> Corn(Bed bed)
        {
            yield return Sprout(bed, 0.14f);
            yield return bed.Stage("Stalk", 0.14f, PlantGrowth.Always, 0.22f, part =>
            {
                Shape(part, Lathe("CornStalk", 7, (0.035f, 0f), (0.028f, 0.8f), (0.014f, 1.32f), (0f, 1.33f)), MeshFactory.Leaf("Plant-Corn", Rgb(116, 172, 62)), Vector3.zero, Quaternion.identity);
                for (var i = 0; i < 9; i++) Leaf(part, "CornLeaf", 0.6f, 0.1f, 0.42f, i % 3 == 0 ? Young : Green, Vector3.up * (0.14f + i * 0.115f), i * 172f, 52f);
            });
            yield return bed.Stage("Tassel", 0.6f, PlantGrowth.Always, 0.4f, part =>
            {
                for (var i = 0; i < 7; i++) Leaf(part, "CornTassel", 0.28f, 0.03f, 0.06f, Straw, Vector3.up * 1.3f, i * 137f, 58f + i * 4f);
            });
            yield return bed.Stage("Young cobs", 0.6f, RipeFrom, 0.4f, part => Cobs(part, 0.75f, false));
            yield return bed.Stage("Cobs", RipeFrom, PlantGrowth.Always, 1f, part => Cobs(part, 1.15f, true));
        }

        private static void Cobs(Transform part, float size, bool open)
        {
            var cob = Lathe("CornCob", 9, (0f, -0.02f), (0.05f, 0.02f), (0.058f, 0.13f), (0.036f, 0.27f), (0f, 0.31f));
            foreach (var (turn, height) in new[] { (20f, 0.48f), (190f, 0.66f), (100f, 0.8f) })
            {
                var tilt = Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(24f, 0f, 0f);
                var place = Around(turn, 0.05f, height);
                Shape(part, cob, Paint("Corn", open ? Rgb(255, 206, 46) : Rgb(150, 196, 84)), place, tilt, size);
                for (var i = 0; i < 3; i++) Leaf(part, "CornHusk", 0.24f * size, 0.12f * size, open ? 0.05f : 0f, Young, place, turn + i * 120f, 66f);
            }
        }

        private static IEnumerable<PlantGrowth.Stage> Strawberry(Bed bed)
        {
            yield return Sprout(bed, 0.16f);
            yield return bed.Stage("Leaves", 0.16f, PlantGrowth.Always, 0.35f, part =>
            {
                for (var i = 0; i < 18; i++) Leaf(part, "StrawberryLeaf", 0.23f, 0.17f, 0.05f, i % 3 == 0 ? Green : DeepGreen, Around(i / 3 * 60f, 0.1f, 0.15f + i / 9 * 0.08f), i / 3 * 60f + (i % 3 - 1) * 62f, 16f);
                for (var i = 0; i < 6; i++) Leaf(part, "StrawberryHeart", 0.17f, 0.13f, 0.03f, Green, Vector3.up * 0.14f, i * 60f + 30f, 44f);
            });
            yield return bed.Stage("Flowers", 0.4f, 0.75f, 0.6f, part =>
            {
                for (var i = 0; i < 5; i++) Blossom(part, "StrawberryPetal", 0.08f, Rgb(255, 252, 246), Around(i * 72f + 20f, 0.22f, 0.27f));
            });
            yield return bed.Stage("Pale berries", 0.7f, RipeFrom, 0.4f, part => Berries(part, 0.75f, Rgb(224, 226, 150)));
            yield return bed.Stage("Berries", RipeFrom, PlantGrowth.Always, 1f, part => Berries(part, 1.15f, Rgb(232, 34, 44)));
        }

        private static void Berries(Transform part, float size, Color color)
        {
            var berry = Lathe("StrawberryFruit", 8, (0f, -0.15f), (0.035f, -0.11f), (0.065f, -0.03f), (0.04f, 0.01f), (0f, 0.015f));
            for (var i = 0; i < 7; i++)
            {
                var place = Around(i * 51f, 0.29f, 0.19f + i % 2 * 0.04f);
                Shape(part, berry, Paint("Strawberry", color, 0.4f), place, Quaternion.Euler(0f, i * 51f, 0f) * Quaternion.Euler(-24f, 0f, 0f), size);
                for (var leaf = 0; leaf < 4; leaf++) Leaf(part, "StrawberryCap", 0.06f, 0.035f, 0.01f, Green, place + Vector3.up * 0.015f, leaf * 90f, 8f);
            }
        }

        private static IEnumerable<PlantGrowth.Stage> Eggplant(Bed bed)
        {
            yield return Sprout(bed, 0.18f);
            yield return bed.Stage("Bush", 0.18f, PlantGrowth.Always, 0.3f, part =>
            {
                Shape(part, Lathe("EggplantStem", 6, (0.03f, 0f), (0.018f, 0.55f), (0f, 0.56f)), Paint("EggplantStem", Rgb(98, 74, 110)), Vector3.zero, Quaternion.identity);
                for (var i = 0; i < 15; i++) Leaf(part, "EggplantLeaf", 0.36f, 0.22f, 0.1f, i % 3 == 0 ? Rgb(104, 158, 86) : Rgb(72, 128, 74), Vector3.up * (0.24f + i * 0.024f), i * 137f, 6f + i * 4f);
            });
            yield return bed.Stage("Flowers", 0.4f, 0.7f, 0.6f, part =>
            {
                for (var i = 0; i < 4; i++) Blossom(part, "EggplantPetal", 0.09f, Rgb(178, 120, 226), Around(i * 90f + 30f, 0.27f, 0.42f));
            });
            yield return bed.Stage("Small eggplants", 0.65f, RipeFrom, 0.4f, part => Eggplants(part, 0.62f, Rgb(150, 110, 176)));
            yield return bed.Stage("Eggplants", RipeFrom, PlantGrowth.Always, 1f, part => Eggplants(part, 1.05f, Rgb(98, 40, 132)));
        }

        private static void Eggplants(Transform part, float size, Color color)
        {
            var fruit = Lathe("EggplantFruit", 9, (0f, -0.29f), (0.07f, -0.26f), (0.09f, -0.18f), (0.05f, -0.04f), (0f, 0f));
            var cap = Lathe("EggplantCap", 6, (0.065f, -0.06f), (0.05f, 0f), (0.014f, 0.02f), (0f, 0.08f));
            for (var i = 0; i < 5; i++)
            {
                var place = Around(i * 72f, 0.26f, 0.33f + i % 2 * 0.09f);
                Shape(part, fruit, Paint("Eggplant", color, 0.65f), place, Quaternion.identity, size);
                Shape(part, cap, Paint("EggplantCap", Green), place, Quaternion.identity, size);
            }
        }

        private static IEnumerable<PlantGrowth.Stage> Watermelon(Bed bed)
        {
            yield return Sprout(bed, 0.14f, 1.4f);
            yield return bed.Stage("Vines", 0.14f, PlantGrowth.Always, 0.25f, part =>
            {
                for (var i = 0; i < 20; i++)
                    Leaf(part, "WatermelonLeaf", 0.3f, 0.2f, 0.06f, i % 3 == 0 ? Rgb(120, 176, 98) : Rgb(74, 138, 78), Around(i * 137f, 0.1f + i * 0.026f, 0.08f + i % 3 * 0.05f), i * 137f + (i % 2 * 2 - 1) * 35f, 16f);
            });
            yield return bed.Stage("Flowers", 0.35f, 0.55f, 0.7f, part =>
            {
                for (var i = 0; i < 4; i++) Blossom(part, "WatermelonPetal", 0.09f, Rgb(255, 220, 70), Around(i * 90f, 0.32f, 0.22f));
            });
            yield return bed.Stage("Melons", 0.55f, PlantGrowth.Always, 0.22f, part =>
            {
                foreach (var (turn, share) in new[] { (60f, 1f), (235f, 0.72f) })
                {
                    var place = Around(turn, 0.24f, 0.2f * share);
                    var lie = Quaternion.Euler(0f, turn + 70f, 0f) * Quaternion.Euler(90f, 0f, 0f);
                    Melon(part, place, lie, share);
                }
            });
        }

        /// <summary>A dark melon with the pale stripes standing out a little from it.</summary>
        private static void Melon(Transform part, Vector3 place, Quaternion lie, float size)
        {
            Shape(part, Lathe("MelonBody", 16, (0f, -0.3f), (0.11f, -0.27f), (0.2f, -0.13f), (0.215f, 0f), (0.2f, 0.13f), (0.11f, 0.27f), (0f, 0.3f)), Paint("Melon", Rgb(38, 104, 52), 0.35f), place, lie, size);
            var stripe = MeshFactory.LeafShape("MelonStripe", 0.27f, 0.055f, -0.11f);
            for (var i = 0; i < 8; i++)
            foreach (var end in new[] { 0f, 180f })
            {
                var around = lie * Quaternion.Euler(end, i * 45f, 0f);
                Shape(part, stripe, MeshFactory.Leaf("Plant-MelonStripe", Rgb(150, 204, 100)), place + around * new Vector3(0f, 0f, 0.219f) * size, around * Quaternion.Euler(-90f, 0f, 0f), size);
            }
        }

        /// <summary>Cloth tunnels over the ridges, which keep a neighbour's crops secret.</summary>
        private static IEnumerable<PlantGrowth.Stage> RowCovers(Bed bed)
        {
            yield return bed.Stage("Covers", 0f, PlantGrowth.Always, 1f, part =>
            {
                foreach (var x in new[] { -0.66f, 0f, 0.66f })
                {
                    Shape(part, MeshFactory.Extrude("RowCover", 1.8f, Arch(0.27f, 0.4f)), Paint("RowCover", Rgb(236, 232, 214), 0.05f), new Vector3(x, -0.05f, 0f), Quaternion.identity);
                    foreach (var z in new[] { -0.88f, -0.3f, 0.3f, 0.88f })
                        Shape(part, MeshFactory.Extrude("RowHoop", 0.05f, Arch(0.285f, 0.42f)), ArtImport.Color("wood"), new Vector3(x, -0.05f, z), Quaternion.identity);
                }
            });
        }

        private static Vector2[] Arch(float halfWidth, float height)
        {
            const int steps = 10;
            var points = new Vector2[steps + 1];
            for (var i = 0; i <= steps; i++) points[i] = new Vector2(Mathf.Cos(Mathf.PI * i / steps) * halfWidth, Mathf.Sin(Mathf.PI * i / steps) * height);
            return points;
        }

        private static void Blossom(Transform part, string petalName, float petal, Color color, Vector3 place)
        {
            for (var i = 0; i < 5; i++) Leaf(part, petalName, petal, petal * 0.7f, 0f, color, place, i * 72f, 24f);
        }

        private static Vector3 Around(float turn, float reach, float height) => Quaternion.Euler(0f, turn, 0f) * new Vector3(0f, height, reach);
    }
}
