using System;
using System.Linq;
using MarketCrash.World;
using UnityEngine;

namespace MarketCrash.EditorTools
{
    /// <summary>Builds what the village makes together, each with its building site, and the cup for the best farm of a week.</summary>
    public static class ProjectsBuilder
    {
        private const float SiteMargin = 1.5f;
        private const float SiteMiddle = 1f;
        private const float BridgeTurn = 24f;
        private const float BridgeRise = 0.9f;
        private const float BridgeOverhang = 1.1f;
        private const float BridgeHalfWidth = 0.7f;
        private const int BridgeBoards = 26;
        private const int PostEvery = 5;

        private static readonly Vector3 TrophyPlace = new Vector3(-3.9f, 0f, -2.1f);
        private static readonly Color Gold = new Color(1f, 0.76f, 0.2f);

        public static Projects Build(Transform world)
        {
            var root = Group(world, "Projects", Vector3.zero);
            var builders = new Action<Transform, float>[] { Bridge, Fountain, Garden, Statue };
            var sites = VillageMap.Sites.Select((site, i) =>
            {
                var place = Group(root, $"Site {i + 1}", site.position);
                var done = Group(place, "Done", Vector3.zero);
                builders[i](done, site.room);
                var works = Group(place, "Works", i == 0 ? new Vector3(0f, 0f, -site.room - 1.2f) : Vector3.zero);
                Works(works);
                return new Projects.Site { done = done.gameObject, works = works.gameObject, shot = ShotOf(site.position, site.room + SiteMargin) };
            }).ToArray();
            var projects = root.gameObject.AddComponent<Projects>();
            projects.Configure(sites);
            return projects;
        }

        /// <summary>A golden cup on a stone, beside the house.</summary>
        public static GameObject Trophy(Transform farm, float depth)
        {
            var place = Group(farm, "Trophy", TrophyPlace + Vector3.back * depth);
            Stone(place, "TrophyStone", 0.42f, 0.55f);
            var cup = MeshFactory.Lathe("TrophyCup", 16, new Vector2(0f, 0f), new Vector2(0.26f, 0f), new Vector2(0.24f, 0.08f), new Vector2(0.07f, 0.16f), new Vector2(0.07f, 0.34f),
                new Vector2(0.24f, 0.46f), new Vector2(0.34f, 0.72f), new Vector2(0.36f, 0.92f), new Vector2(0.31f, 0.92f), new Vector2(0.2f, 0.56f), new Vector2(0f, 0.5f));
            PrefabFactory.Shape(place, "Cup", cup, GoldPaint(), Vector3.up * 0.55f, Vector3.one, Quaternion.identity);
            foreach (var side in new[] { -1f, 1f })
            {
                Block(place, GoldPaint(), new Vector3(side * 0.42f, 1.33f, 0f), new Vector3(0.18f, 0.06f, 0.06f), 0f);
                Block(place, GoldPaint(), new Vector3(side * 0.49f, 1.2f, 0f), new Vector3(0.06f, 0.3f, 0.06f), 0f);
                Block(place, GoldPaint(), new Vector3(side * 0.38f, 1.07f, 0f), new Vector3(0.24f, 0.06f, 0.06f), 0f);
            }
            return place.gameObject;
        }

        private static CameraRig.Shot ShotOf(Vector3 place, float halfWidth) =>
            new CameraRig.Shot { focus = place + Vector3.up * SiteMiddle, direction = new Vector3(0f, 0.6f, -1f), width = halfWidth * 2f, height = halfWidth * 1.7f };

        /// <summary>Boards in a low arch from shore to shore, with a rail on both sides.</summary>
        private static void Bridge(Transform parent, float radius)
        {
            parent.localRotation = Quaternion.Euler(0f, 90f + BridgeTurn, 0f);
            var wood = MeshFactory.Paint("BridgeWood", new Color(0.66f, 0.44f, 0.26f));
            var dark = MeshFactory.Paint("BridgeRail", new Color(0.5f, 0.32f, 0.19f));
            var half = radius + BridgeOverhang;
            Vector3 At(float i) => new Vector3(0f, 0.1f + BridgeRise * Mathf.Sin(Mathf.PI * i / BridgeBoards), Mathf.Lerp(-half, half, i / BridgeBoards));
            for (var i = 0; i < BridgeBoards; i++)
            {
                var along = At(i + 1) - At(i);
                Beam(parent, wood, (At(i) + At(i + 1)) / 2f, new Vector3(BridgeHalfWidth * 2f, 0.08f, along.magnitude * 0.88f), along);
            }
            foreach (var side in new[] { -1f, 1f })
            {
                var shift = new Vector3(side * BridgeHalfWidth, 0f, 0f);
                for (var i = 0; i <= BridgeBoards; i += PostEvery)
                {
                    Block(parent, dark, At(i) + shift + Vector3.up * 0.32f, new Vector3(0.1f, 0.8f, 0.1f), 0f);
                    if (i + PostEvery > BridgeBoards) continue;
                    var along = At(i + PostEvery) - At(i);
                    Beam(parent, dark, (At(i) + At(i + PostEvery)) / 2f + shift + Vector3.up * 0.66f, new Vector3(0.08f, 0.08f, along.magnitude), along);
                }
            }
        }

        private static void Fountain(Transform parent, float radius)
        {
            var stone = StonePaint();
            var water = MeshFactory.Paint("Pond", new Color(0.275f, 0.525f, 0.62f), 0.93f);
            var basin = MeshFactory.Lathe("FountainBasin", 24, new Vector2(1.5f, 0f), new Vector2(1.5f, 0.45f), new Vector2(1.25f, 0.45f), new Vector2(1.25f, 0.15f), new Vector2(0f, 0.15f));
            var bowl = MeshFactory.Lathe("FountainBowl", 20, new Vector2(0.24f, 0f), new Vector2(0.15f, 0.2f), new Vector2(0.15f, 1f), new Vector2(0.62f, 1.25f), new Vector2(0.66f, 1.36f), new Vector2(0.56f, 1.36f), new Vector2(0f, 1.2f));
            var pool = MeshFactory.Lathe("FountainPool", 24, new Vector2(1f, 0f), new Vector2(0f, 0.001f));
            var spray = MeshFactory.Lathe("FountainSpray", 14, new Vector2(0.6f, -0.95f), new Vector2(0.52f, -0.25f), new Vector2(0.3f, 0.22f), new Vector2(0.1f, 0.4f), new Vector2(0f, 0.42f));
            PrefabFactory.Shape(parent, "Basin", basin, stone, Vector3.zero, Vector3.one, Quaternion.identity);
            PrefabFactory.Shape(parent, "Pool", pool, water, Vector3.up * 0.34f, new Vector3(1.27f, 1f, 1.27f), Quaternion.identity);
            PrefabFactory.Shape(parent, "Bowl", bowl, stone, Vector3.up * 0.15f, Vector3.one, Quaternion.identity);
            PrefabFactory.Shape(parent, "Bowl Pool", pool, water, Vector3.up * 1.46f, new Vector3(0.58f, 1f, 0.58f), Quaternion.identity);
            PrefabFactory.Shape(parent, "Spray", spray, MeshFactory.SeeThrough("FountainSpray", new Color(0.82f, 0.94f, 1f, 0.45f)), Vector3.up * 1.4f, Vector3.one, Quaternion.identity);
        }

        private static void Garden(Transform parent, float radius)
        {
            var flowers = new[] { "Nature/flower_redA", "Nature/flower_yellowA", "Nature/flower_purpleA" };
            for (var ring = 0; ring < 3; ring++)
            {
                var count = 7 + ring * 6;
                for (var i = 0; i < count; i++)
                    PrefabFactory.Part(parent, flowers[ring], Quaternion.Euler(0f, 360f * i / count + ring * 9f, 0f) * Vector3.forward * (0.75f + ring * 0.5f), 1.7f, i * 77f);
            }
            PrefabFactory.Part(parent, "Nature/plant_bushDetailed", Vector3.zero, 2.2f);
            for (var i = 0; i < 6; i++)
                if (i != 3) PrefabFactory.Part(parent, "Nature/plant_bushSmall", Quaternion.Euler(0f, 60f * i, 0f) * Vector3.forward * (radius - 0.4f), 1.7f, i * 50f);
            foreach (var side in new[] { -1f, 1f }) Bench(parent, new Vector3(side * 1.1f, 0f, -radius + 0.45f), side * -14f);
        }

        private static void Statue(Transform parent, float radius)
        {
            Stone(parent, "StatueStep", 1.15f, 0.25f);
            Stone(parent, "StatueStone", 0.78f, 1f);
            var pumpkin = Group(parent, "Pumpkin", Vector3.up * 1.45f);
            IconBuilder.Place("pumpkin", pumpkin);
            pumpkin.localScale = Vector3.one * 1.25f;
            foreach (var part in pumpkin.GetComponentsInChildren<Renderer>()) part.sharedMaterials = Enumerable.Repeat(GoldPaint(), part.sharedMaterials.Length).ToArray();
        }

        /// <summary>What lies around while something is being built.</summary>
        private static void Works(Transform parent)
        {
            var wood = MeshFactory.Paint("BridgeWood", new Color(0.66f, 0.44f, 0.26f));
            PrefabFactory.Part(parent, "Nature/log_stack", new Vector3(-0.85f, 0f, 0.25f), 1.5f, 70f);
            PrefabFactory.Part(parent, "Village/wheelbarrow", new Vector3(0.95f, 0f, 0.45f), 2.2f, 215f);
            PrefabFactory.Part(parent, "Village/barrel", new Vector3(0.25f, 0f, 0.85f), 2.4f);
            PrefabFactory.Part(parent, "Nature/sign", new Vector3(0.1f, 0f, -0.5f), 2.4f, 180f);
            for (var i = 0; i < 4; i++) Block(parent, wood, new Vector3(1.05f, 0.05f + i * 0.07f, -0.55f), new Vector3(1.1f, 0.06f, 0.22f), i * 11f - 14f);
        }

        private static void Bench(Transform parent, Vector3 place, float turn)
        {
            var wood = MeshFactory.Paint("BridgeWood", new Color(0.66f, 0.44f, 0.26f));
            var bench = Group(parent, "Bench", place);
            bench.localRotation = Quaternion.Euler(0f, turn, 0f);
            Block(bench, wood, new Vector3(0f, 0.34f, 0f), new Vector3(1.1f, 0.07f, 0.36f), 0f);
            foreach (var side in new[] { -1f, 1f }) Block(bench, wood, new Vector3(side * 0.42f, 0.16f, 0f), new Vector3(0.09f, 0.32f, 0.3f), 0f);
        }

        private static void Stone(Transform parent, string name, float radius, float height) => PrefabFactory.Shape(parent, name,
            MeshFactory.Lathe(name, 12, new Vector2(radius, 0f), new Vector2(radius, height * 0.9f), new Vector2(radius * 0.92f, height), new Vector2(0f, height)), StonePaint(), Vector3.zero, Vector3.one, Quaternion.identity);

        private static void Block(Transform parent, Material paint, Vector3 position, Vector3 size, float turn) => Shape(parent, paint, position, size, Quaternion.Euler(0f, turn, 0f));

        private static void Beam(Transform parent, Material paint, Vector3 position, Vector3 size, Vector3 along) => Shape(parent, paint, position, size, Quaternion.LookRotation(along));

        private static void Shape(Transform parent, Material paint, Vector3 position, Vector3 size, Quaternion rotation)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(block.GetComponent<Collider>());
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localRotation = rotation;
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = paint;
        }

        private static Material StonePaint() => MeshFactory.Paint("ProjectStone", new Color(0.72f, 0.7f, 0.66f), 0.05f);

        private static Material GoldPaint() => MeshFactory.Paint("TrophyGold", Gold, 0.7f);

        private static Transform Group(Transform parent, string name, Vector3 position)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            return group;
        }
    }
}
