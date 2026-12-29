using UnityEngine;

namespace MarketCrash.EditorTools
{
    /// <summary>Pictures of what only the long-term village has: its extra crops, levels and orders.</summary>
    public static partial class IconBuilder
    {
        private static void Potato(Transform root)
        {
            foreach (var (x, y, z, tilt, size) in new[] { (0.2f, 0.12f, 0.2f, -24f, 0.9f), (-0.12f, -0.1f, -0.1f, 32f, 1f) })
            {
                var potato = Group(root, new Vector3(x, y, z), tilt);
                Ball(potato, Rgb(216, 164, 94), Vector3.zero, new Vector3(1f, 0.68f, 0.6f) * size);
                foreach (var (dx, dy) in new[] { (-0.22f, 0.1f), (0.12f, -0.08f), (0.26f, 0.12f) })
                    Ball(potato, Rgb(164, 112, 58), new Vector3(dx, dy, -0.27f) * size, new Vector3(0.09f, 0.05f, 0.06f));
            }
        }

        private static void Cabbage(Transform root)
        {
            Ball(root, Rgb(186, 226, 126), Vector3.zero, Vector3.one * 0.8f);
            for (var i = 0; i < 5; i++)
            {
                var way = Quaternion.Euler(0f, i * 72f + 36f, 0f);
                var leaf = Ball(root, i % 2 == 0 ? Rgb(112, 182, 82) : Rgb(136, 202, 94), way * new Vector3(0f, -0.14f, -0.3f), new Vector3(0.66f, 0.62f, 0.16f));
                leaf.localRotation = way * Quaternion.Euler(-24f, 0f, 0f);
            }
            foreach (var tilt in new[] { -34f, 0f, 34f }) Box(root, Rgb(226, 246, 176), new Vector3(tilt * -0.004f, 0.2f, -0.37f), new Vector3(0.035f, 0.3f, 0.06f), tilt);
        }

        private static void Corn(Transform root)
        {
            var cob = Group(root, Vector3.zero, -24f);
            Shape(cob, Lathe("IconCob", 20, (0f, -0.6f), (0.2f, -0.45f), (0.23f, -0.05f), (0.17f, 0.4f), (0f, 0.62f)), Rgb(250, 190, 34), Vector3.zero, Vector3.one);
            for (var row = 0; row < 7; row++)
            for (var side = -1; side <= 1; side++)
                Ball(cob, Rgb(255, 222, 92), new Vector3(side * 0.125f, -0.22f + row * 0.11f, side == 0 ? -0.2f : -0.15f), new Vector3(0.12f, 0.1f, 0.08f) * (row > 4 ? 0.82f : 1f));
            foreach (var side in new[] { -1f, 1f })
            {
                var husk = Ball(cob, Leaf, new Vector3(side * 0.19f, -0.36f, -0.08f), new Vector3(0.24f, 0.78f, 0.3f));
                husk.localRotation = Quaternion.Euler(0f, 0f, side * -18f);
            }
        }

        private static void Strawberry(Transform root)
        {
            var berry = Group(root, Vector3.zero, 10f);
            Shape(berry, Lathe("IconBerry", 24, (0f, -0.6f), (0.14f, -0.5f), (0.34f, -0.1f), (0.38f, 0.12f), (0.26f, 0.3f), (0f, 0.33f)), Rgb(236, 44, 50), Vector3.zero, Vector3.one);
            foreach (var (x, y, z) in new[] { (-0.2f, 0.1f, -0.33f), (0.02f, 0.12f, -0.38f), (0.22f, 0.08f, -0.32f), (-0.1f, -0.1f, -0.33f), (0.12f, -0.12f, -0.32f), (0f, -0.32f, -0.23f) })
                Ball(berry, Rgb(255, 224, 120), new Vector3(x, y, z), new Vector3(0.045f, 0.075f, 0.04f));
            for (var i = 0; i < 5; i++)
            {
                var way = Quaternion.Euler(0f, i * 72f, 0f);
                Ball(berry, Leaf, way * new Vector3(0f, 0.31f, -0.17f), new Vector3(0.2f, 0.1f, 0.38f)).localRotation = way * Quaternion.Euler(-22f, 0f, 0f);
            }
            Box(berry, Leaf, new Vector3(0f, 0.44f, 0f), new Vector3(0.07f, 0.2f, 0.07f), 0f);
        }

        private static void Eggplant(Transform root)
        {
            var fruit = Group(root, Vector3.zero, -34f);
            Shape(fruit, Lathe("IconEggplant", 24, (0f, -0.62f), (0.2f, -0.55f), (0.31f, -0.3f), (0.26f, 0f), (0.16f, 0.26f), (0f, 0.38f)), Rgb(112, 48, 152), Vector3.zero, Vector3.one);
            Ball(fruit, Rgb(170, 108, 206), new Vector3(-0.12f, -0.26f, -0.26f), new Vector3(0.09f, 0.3f, 0.06f));
            Shape(fruit, Lathe("IconEggplantCap", 5, (0.25f, 0.1f), (0.17f, 0.32f), (0.05f, 0.4f), (0.045f, 0.6f), (0f, 0.6f)), Leaf, Vector3.zero, Vector3.one);
        }

        private static void Watermelon(Transform root)
        {
            var slice = Group(root, Vector3.zero, 14f);
            HalfDisc(slice, "IconMelonRind", 0.66f, 0.3f, Rgb(54, 134, 62));
            HalfDisc(slice, "IconMelonPith", 0.57f, 0.32f, Rgb(214, 240, 170));
            HalfDisc(slice, "IconMelonFlesh", 0.51f, 0.34f, Rgb(244, 70, 74));
            foreach (var (x, y) in new[] { (-0.28f, -0.1f), (0f, -0.12f), (0.28f, -0.1f), (-0.14f, -0.28f), (0.14f, -0.28f) })
                Ball(slice, Outline, new Vector3(x, y, -0.18f), new Vector3(0.055f, 0.09f, 0.05f));
        }

        private static void HalfDisc(Transform root, string name, float radius, float depth, Color color)
        {
            const int steps = 18;
            var outline = new Vector2[steps + 1];
            for (var i = 0; i <= steps; i++)
            {
                var angle = Mathf.PI * i / steps;
                outline[i] = new Vector2(-Mathf.Cos(angle), -Mathf.Sin(angle)) * radius;
            }
            Shape(root, MeshFactory.Extrude(name, depth, outline), color, Vector3.zero, Vector3.one);
        }

        private static void TiredSoil(Transform root)
        {
            Ball(root, Rgb(178, 146, 108), new Vector3(0f, -0.3f, 0f), new Vector3(1.1f, 0.42f, 0.5f));
            foreach (var (x, tilt) in new[] { (-0.26f, 24f), (0.02f, -20f), (0.28f, 28f) }) Box(root, Outline, new Vector3(x, -0.27f, -0.24f), new Vector3(0.04f, 0.26f, 0.08f), tilt);
            var stem = Group(root, new Vector3(0f, -0.1f, 0f), -26f);
            Box(stem, Rgb(168, 140, 62), new Vector3(0f, 0.2f, 0f), new Vector3(0.06f, 0.46f, 0.06f), 0f);
            foreach (var side in new[] { -1f, 1f }) Ball(stem, Rgb(196, 168, 76), new Vector3(side * 0.16f, 0.3f, 0f), new Vector3(0.4f, 0.15f, 0.1f)).localRotation = Quaternion.Euler(0f, 0f, side * -34f);
        }

        private static void Star(Transform root)
        {
            var point = MeshFactory.Extrude("IconStarPoint", 0.22f, new Vector2(-0.24f, 0f), new Vector2(0.24f, 0f), new Vector2(0f, 0.66f));
            for (var i = 0; i < 5; i++) Shape(root, point, Gold, Vector3.zero, Vector3.one, i * 72f);
            Disc(root, "IconStarHeart", 0.29f, 0.11f, Gold, 0f);
        }

        private static void Order(Transform root)
        {
            Box(root, Rgb(178, 112, 62), Vector3.zero, new Vector3(0.9f, 1.15f, 0.1f), 0f);
            Box(root, Cream, new Vector3(0f, -0.05f, -0.07f), new Vector3(0.72f, 0.9f, 0.05f), 0f);
            Box(root, Rgb(150, 164, 178), new Vector3(0f, 0.53f, -0.09f), new Vector3(0.36f, 0.16f, 0.12f), 0f);
            foreach (var (y, color) in new[] { (0.2f, Rgb(236, 70, 50)), (-0.06f, Rgb(255, 146, 34)), (-0.32f, Leaf) })
            {
                Ball(root, color, new Vector3(-0.22f, y, -0.1f), Vector3.one * 0.17f);
                Box(root, Rgb(186, 156, 120), new Vector3(0.1f, y, -0.1f), new Vector3(0.36f, 0.06f, 0.03f), 0f);
            }
        }
    }
}
