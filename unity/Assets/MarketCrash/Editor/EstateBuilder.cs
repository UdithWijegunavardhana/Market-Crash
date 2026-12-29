using System;
using System.Linq;
using MarketCrash.World;
using UnityEditor;
using UnityEngine;

namespace MarketCrash.EditorTools
{
    /// <summary>Builds everything a farmer can own besides land, at every level, and the animals.</summary>
    public static class EstateBuilder
    {
        private const int PensPerSide = 3;
        private const int HousesWithChimney = 3;

        private static readonly Vector2[] BarnOutline =
        {
            new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1.05f), new Vector2(0.64f, 1.7f),
            new Vector2(0f, 2.05f), new Vector2(-0.64f, 1.7f), new Vector2(-1f, 1.05f),
        };

        private const int FirstRoofEdge = 2;
        private const int LastRoofEdge = 5;
        private const float BarnDepth = 2.2f;
        private const float RoofThickness = 0.1f;

        /// <param name="depth">How much further back the buildings stand, behind the field.</param>
        /// <param name="roof">Color name of the house models.</param>
        /// <param name="treeTurn">So the oaks do not all look the same.</param>
        public static EstateView Build(Transform farm, float depth, string roof, float treeTurn, EstateView.AnimalPrefab[] animals)
        {
            var root = Group(farm, "Estate", Vector3.back * depth);
            var home = new Vector3(-1.5f, 0f, -5.1f);
            var houses = new[]
            {
                PrefabFactory.Part(root, "Village/building_home_A_" + roof, home, 3.6f),
                Fit(PrefabFactory.Part(root, "Village/building_home_B_" + roof, home, 1f), 2.7f),
                Fit(PrefabFactory.Part(root, "Village/building_tavern_" + roof, home + Vector3.back * 0.3f, 1f), 3.3f),
                Fit(PrefabFactory.Part(root, "Village/building_castle_" + roof, home + Vector3.back * 0.6f, 1f), 3.9f),
            };
            foreach (var house in houses.Take(HousesWithChimney)) LifeBuilder.Smoke(house);
            var barns = new[] { Barn(root, 1, 0.72f), Barn(root, 2, 0.92f), Barn(root, 3, 1.1f) };
            var tools = new[]
            {
                PrefabFactory.Part(root, "Village/wheelbarrow", new Vector3(0.55f, 0f, -4f), 2.4f, 200f),
                Fit(PrefabFactory.Part(root, "Village/building_well_" + roof, new Vector3(4.6f, 0f, -2.4f), 1f), 1.2f),
                Windmill(root, roof),
            };
            var tree = PrefabFactory.Part(root, "Nature/tree_oak", new Vector3(2.7f, 0f, -5.4f), 2.6f, treeTurn);

            var spots = Enumerable.Range(0, PensPerSide * 2).Select(i =>
            {
                var side = i % 2 == 0 ? 1f : -1f;
                var row = i / 2;
                return Group(root, $"Animal Spot {i + 1}", new Vector3(side * (row == 1 ? 2.65f : 1.6f), 0f, 6.3f + depth + row * 0.85f));
            }).ToArray();

            var estate = root.gameObject.AddComponent<EstateView>();
            estate.Configure(houses, barns, tools, tree, spots, animals);
            return estate;
        }

        public static EstateView.AnimalPrefab[] BuildAnimals() => new[]
        {
            Animal("hen", 0.6f, Hen),
            Animal("sheep", 0.8f, Sheep),
            Animal("cow", 1.1f, Cow),
        };

        private static GameObject Windmill(Transform parent, string roof)
        {
            var mill = Fit(PrefabFactory.Part(parent, "Village/building_windmill_" + roof, new Vector3(-5.1f, 0f, -4.4f), 1f), 2.4f);
            PrefabUtility.UnpackPrefabInstance(mill, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            mill.GetComponentsInChildren<Transform>().First(t => t.name.Contains("fan")).gameObject.AddComponent<Mover>().Configure(new Vector3(0f, 0f, 40f));
            return mill;
        }

        public static GameObject Barn(Transform parent, int level, float scale)
        {
            var barn = Group(parent, $"Barn {level}", new Vector3(2.45f, 0f, -5.5f));
            barn.localScale = Vector3.one * scale;
            var red = MeshFactory.Paint("BarnRed", new Color(0.84f, 0.26f, 0.23f));
            var white = MeshFactory.Paint("BarnTrim", new Color(0.95f, 0.92f, 0.86f));
            var roof = ArtImport.Color("woodDark");
            Solid(barn, "Walls", MeshFactory.Extrude("BarnWalls", BarnDepth, BarnOutline), red, Vector3.zero);
            for (var i = FirstRoofEdge; i <= LastRoofEdge; i++)
            {
                var from = BarnOutline[i];
                var to = BarnOutline[(i + 1) % BarnOutline.Length];
                var along = (to - from).normalized;
                var outward = new Vector2(along.y, -along.x) * RoofThickness;
                var slab = MeshFactory.Extrude($"BarnRoof{i}", BarnDepth + 0.24f, to, from, from + outward, to + outward);
                Solid(barn, "Roof", slab, roof, Vector3.zero);
            }

            var front = BarnDepth / 2f;
            Box(barn, white, new Vector3(0f, 0.5f, front), new Vector3(1f, 1f, 0.06f));
            Box(barn, red, new Vector3(0f, 0.47f, front + 0.02f), new Vector3(0.84f, 0.86f, 0.06f));
            foreach (var tilt in new[] { 45f, -45f }) Box(barn, white, new Vector3(0f, 0.47f, front + 0.04f), new Vector3(1.12f, 0.08f, 0.06f), tilt);
            Box(barn, white, new Vector3(0f, 1.42f, front), new Vector3(0.42f, 0.36f, 0.06f));
            Box(barn, roof, new Vector3(0f, 1.42f, front + 0.02f), new Vector3(0.3f, 0.24f, 0.06f));
            if (level == 3)
            {
                var silo = MeshFactory.Lathe("Silo", 12, new Vector2(0.45f, 0f), new Vector2(0.45f, 2.2f), new Vector2(0.34f, 2.5f), new Vector2(0f, 2.66f));
                Solid(barn, "Silo", silo, MeshFactory.Paint("Silo", new Color(0.72f, 0.75f, 0.78f), 0.3f), new Vector3(1.5f, 0f, -0.4f));
            }
            return barn.gameObject;
        }

        private static void Hen(Transform body)
        {
            var white = MeshFactory.Paint("HenFeathers", new Color(0.97f, 0.95f, 0.9f));
            var red = MeshFactory.Paint("BarnRed", new Color(0.84f, 0.26f, 0.23f));
            var orange = MeshFactory.Paint("HenBeak", new Color(0.95f, 0.62f, 0.16f));
            Ball(body, white, new Vector3(0f, 0.27f, 0f), new Vector3(0.3f, 0.3f, 0.4f));
            Ball(body, white, new Vector3(0f, 0.4f, -0.19f), new Vector3(0.1f, 0.26f, 0.16f), -35f);
            Ball(body, white, new Vector3(0f, 0.46f, 0.15f), new Vector3(0.16f, 0.26f, 0.17f));
            Ball(body, red, new Vector3(0f, 0.6f, 0.15f), new Vector3(0.04f, 0.1f, 0.14f));
            Ball(body, red, new Vector3(0f, 0.41f, 0.25f), new Vector3(0.05f, 0.08f, 0.04f));
            Ball(body, orange, new Vector3(0f, 0.49f, 0.26f), new Vector3(0.05f, 0.05f, 0.12f));
            Eyes(body, 0.07f, 0.52f, 0.2f, 0.03f);
            foreach (var side in new[] { -0.07f, 0.07f }) Leg(body, orange, new Vector3(side, 0f, 0.02f), 0.02f, 0.16f);
        }

        private static void Sheep(Transform body)
        {
            var wool = MeshFactory.Paint("Wool", new Color(0.95f, 0.93f, 0.87f));
            var dark = MeshFactory.Paint("SheepFace", new Color(0.25f, 0.21f, 0.2f));
            Ball(body, wool, new Vector3(0f, 0.46f, 0f), new Vector3(0.52f, 0.48f, 0.72f));
            for (var i = 0; i < 8; i++)
            {
                var around = Quaternion.Euler(0f, i * 45f, 0f) * new Vector3(0f, 0f, 1f);
                Ball(body, wool, new Vector3(around.x * 0.2f, 0.5f + i % 2 * 0.1f, around.z * 0.28f), Vector3.one * 0.28f);
            }
            Ball(body, dark, new Vector3(0f, 0.58f, 0.42f), new Vector3(0.2f, 0.24f, 0.28f), 20f);
            Ball(body, wool, new Vector3(0f, 0.7f, 0.36f), new Vector3(0.2f, 0.14f, 0.18f));
            foreach (var side in new[] { -1f, 1f }) Ball(body, dark, new Vector3(side * 0.14f, 0.62f, 0.36f), new Vector3(0.14f, 0.05f, 0.08f));
            Eyes(body, 0.085f, 0.62f, 0.5f, 0.045f);
            Legs(body, dark, 0.15f, 0.2f, 0.045f, 0.3f);
        }

        private static void Cow(Transform body)
        {
            var white = MeshFactory.Paint("CowHide", new Color(0.96f, 0.94f, 0.9f));
            var brown = MeshFactory.Paint("CowPatch", new Color(0.42f, 0.26f, 0.17f));
            var pink = MeshFactory.Paint("CowNose", new Color(0.93f, 0.68f, 0.64f));
            Ball(body, white, new Vector3(0f, 0.66f, 0f), new Vector3(0.6f, 0.58f, 1.05f));
            Ball(body, brown, new Vector3(0.13f, 0.76f, 0.16f), new Vector3(0.38f, 0.42f, 0.42f));
            Ball(body, brown, new Vector3(-0.12f, 0.74f, -0.24f), new Vector3(0.42f, 0.44f, 0.46f));
            Ball(body, white, new Vector3(0f, 0.92f, 0.56f), new Vector3(0.3f, 0.34f, 0.36f));
            Ball(body, pink, new Vector3(0f, 0.84f, 0.72f), new Vector3(0.25f, 0.2f, 0.18f));
            Ball(body, pink, new Vector3(0f, 0.4f, -0.2f), new Vector3(0.22f, 0.16f, 0.24f));
            foreach (var side in new[] { -1f, 1f })
            {
                Ball(body, brown, new Vector3(side * 0.21f, 0.98f, 0.5f), new Vector3(0.18f, 0.07f, 0.1f));
                Ball(body, ArtImport.Color("woodInner"), new Vector3(side * 0.1f, 1.11f, 0.52f), new Vector3(0.05f, 0.14f, 0.05f));
            }
            Eyes(body, 0.12f, 0.97f, 0.68f, 0.05f);
            Legs(body, white, 0.18f, 0.32f, 0.07f, 0.48f);
        }

        private static void Eyes(Transform body, float side, float height, float forward, float size)
        {
            var black = MeshFactory.Paint("AnimalEye", new Color(0.08f, 0.07f, 0.07f), 0.6f);
            foreach (var sign in new[] { -1f, 1f }) Ball(body, black, new Vector3(sign * side, height, forward), Vector3.one * size);
        }

        private static void Legs(Transform body, Material material, float side, float forward, float radius, float height)
        {
            foreach (var x in new[] { -side, side })
            foreach (var z in new[] { -forward, forward })
                Leg(body, material, new Vector3(x, 0f, z), radius, height);
        }

        private static void Leg(Transform body, Material material, Vector3 place, float radius, float height)
        {
            var mesh = MeshFactory.Lathe("Leg", 6, new Vector2(1f, 0f), new Vector2(0.85f, 1f));
            PrefabFactory.Shape(body, "Leg", mesh, material, place, new Vector3(radius, height, radius), Quaternion.identity);
        }

        private static void Ball(Transform body, Material material, Vector3 center, Vector3 size, float pitch = 0f)
        {
            const int rings = 6;
            var outline = Enumerable.Range(0, rings + 1).Select(i => Mathf.PI * i / rings).Select(a => new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) / 2f).ToArray();
            outline[0].x = outline[rings].x = 0f;
            PrefabFactory.Shape(body, "Ball", MeshFactory.Lathe("Ball", 9, outline), material, center, size, Quaternion.Euler(pitch, 0f, 0f));
        }

        private static void Box(Transform parent, Material material, Vector3 center, Vector3 size, float tilt = 0f)
        {
            var mesh = MeshFactory.Extrude("Box", 1f, new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f));
            PrefabFactory.Shape(parent, "Box", mesh, material, center, size, Quaternion.Euler(0f, 0f, tilt));
        }

        private static void Solid(Transform parent, string name, Mesh mesh, Material material, Vector3 position) =>
            PrefabFactory.Shape(parent, name, mesh, material, position, Vector3.one, Quaternion.identity);

        private static EstateView.AnimalPrefab Animal(string kind, float size, Action<Transform> build)
        {
            var root = new GameObject(kind);
            var body = Group(root.transform, "Body", Vector3.zero);
            build(body);
            root.AddComponent<FarmAnimal>().Configure(body, size);
            return new EstateView.AnimalPrefab { kind = kind, prefab = PrefabFactory.SavePrefab(root).GetComponent<FarmAnimal>() };
        }

        /// <summary>Scales a model so its wider side has this many world units.</summary>
        private static GameObject Fit(GameObject part, float width)
        {
            var bounds = part.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((all, next) =>
            {
                all.Encapsulate(next);
                return all;
            });
            part.transform.localScale *= width / Mathf.Max(bounds.size.x, bounds.size.z);
            return part;
        }

        private static Transform Group(Transform parent, string name, Vector3 position)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            return group;
        }
    }
}
