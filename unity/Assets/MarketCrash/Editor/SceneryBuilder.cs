using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarketCrash.EditorTools
{
    /// <summary>Builds everything around the farms that never moves: ground, paths, market, pond, woods and wild plants.</summary>
    public static class SceneryBuilder
    {
        private const float WoodsEnd = 112f;
        private const float RoadHeight = 0.03f;
        private const float EdgeHeight = 0.02f;
        private const float YardHeight = 0.015f;
        private const float PatchHeight = 0.011f;
        private const float PatchWobble = 0.3f;
        private const float HillLift = 0.12f;
        private const int WildPlants = 4200;
        private const float ClumpSize = 0.23f;
        private const int GroveTries = 1500;
        private const float GroveSize = 0.075f;
        private const float GroveNoise = 0.56f;

        private static readonly string[] Grasses = { "grass", "grass_large", "grass_leafs", "grass", "grass_large", "plant_bushSmall" };
        private static readonly string[] Flowers = { "flower_yellowA", "flower_redA", "flower_purpleA" };
        private static readonly string[] Stones = { "rock_smallA", "rock_smallB", "rock_smallC", "rock_smallFlatA" };
        private static readonly string[] Trees = { "tree_default", "tree_oak", "tree_detailed", "tree_fat", "tree_pineRoundA", "tree_pineRoundC", "tree_small" };
        private static readonly string[] Bushes = { "plant_bushLarge", "plant_bushDetailed", "plant_bushSmall" };

        private static Vector3[] groundHeights;
        private static float groundSize;

        public static void Build(Transform parent)
        {
            BuildGround(parent);
            BuildPaths(parent);
            BuildMarket(parent);
            BuildBuildings(parent);
            foreach (var (middle, radius) in VillageMap.Ponds) BuildPond(parent, middle, radius);
            BuildWoods(parent);
            BuildGroves(parent);
            BuildHedges(parent);
            BuildRoadsides(parent);
            BuildWildPlants(parent);
            foreach (var part in parent.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);
        }

        private static void BuildGround(Transform parent)
        {
            var grass = MeshFactory.Mottled("Grass", Rgb(92, 134, 58), Rgb(138, 168, 84), 1.7f);
            var ground = PrefabFactory.Shape(parent, "Ground", MeshFactory.Ground(290f, 150, VillageMap.FlatRadius, 28f),
                MeshFactory.Paint("Grass", Color.white, 0.02f, grass), Vector3.zero, Vector3.one, Quaternion.identity);
            ground.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var shape = ground.GetComponent<MeshFilter>().sharedMesh;
            groundHeights = shape.vertices;
            groundSize = shape.bounds.size.x;

            var patches = new[]
            {
                MeshFactory.Paint("GrassLush", Color.white, 0.02f, MeshFactory.Mottled("GrassLush", Rgb(86, 129, 56), Rgb(127, 161, 77), 1.7f)),
                MeshFactory.Paint("GrassDry", Color.white, 0.02f, MeshFactory.Mottled("GrassDry", Rgb(106, 141, 61), Rgb(148, 171, 87), 1.7f)),
            };
            var taken = new List<(Vector3 place, float reach)>();
            for (var i = 0; i < 700; i++)
            {
                var place = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * new Vector3(0f, PatchHeight, Random.Range(7f, VillageMap.FlatRadius - 3f));
                var size = new Vector3(Random.Range(0.8f, 2.6f), 1f, Random.Range(0.8f, 2.6f));
                var reach = Mathf.Max(size.x, size.z) * (1f + PatchWobble);
                if (taken.Exists(other => Vector3.Distance(other.place, place) < other.reach + reach)) continue;
                taken.Add((place, reach));
                Flat(parent, "Patch", MeshFactory.Blob($"Patch{i % 4}", 1f, PatchWobble, 22, i % 4), patches[i % 2], place, size, Random.Range(0f, 360f));
            }
        }

        private static void BuildPaths(Transform parent)
        {
            var dirt = MeshFactory.Paint("Path", Color.white, 0.02f, MeshFactory.Mottled("Path", Rgb(176, 136, 90), Rgb(214, 178, 128), 1.6f));
            var edge = MeshFactory.Paint("PathEdge", Color.white, 0.02f, MeshFactory.Mottled("PathEdge", Rgb(132, 134, 70), Rgb(168, 158, 92), 1.8f));
            Flat(parent, "Square Edge", MeshFactory.Blob("SquareEdge", VillageMap.SquareRadius + 0.6f, 0.16f, 72, 11), edge, Vector3.up * EdgeHeight, Vector3.one, 0f);
            Flat(parent, "Square", MeshFactory.Blob("Square", VillageMap.SquareRadius, 0.15f, 72, 11), dirt, Vector3.up * RoadHeight, Vector3.one, 0f);
            for (var i = 0; i < VillageMap.Roads.Count; i++)
            {
                var road = VillageMap.Roads[i];
                Flat(parent, "Road Edge", MeshFactory.Strip($"RoadEdge{i}", OnGround(road.path), road.width + 0.8f, 0.4f, 20 + i), edge, Vector3.up * EdgeHeight, Vector3.one, 0f);
                Flat(parent, "Road", MeshFactory.Strip($"Road{i}", OnGround(road.path), road.width, 0.35f, 40 + i), dirt, Vector3.up * (RoadHeight - 0.004f), Vector3.one, 0f);
            }
            foreach (var farm in VillageMap.Farms)
                Flat(parent, "Yard", MeshFactory.Blob("Yard", 1f, 0.16f, 40, 40), edge, farm.position + Vector3.up * YardHeight, new Vector3(5.1f, 1f, 6.1f), farm.turn);
        }

        /// <summary>Lifted a little on the hills, where the ground between two steps may bulge.</summary>
        private static IReadOnlyList<Vector3> OnGround(IReadOnlyList<Vector3> path) =>
            path.Select(point => point + Vector3.up * (HeightAt(point) + (point.magnitude > VillageMap.FlatRadius ? HillLift : 0f))).ToList();

        private static void BuildMarket(Transform parent)
        {
            PrefabFactory.Part(parent, "Food/crate_tomatoes", new Vector3(3.5f, 0f, -0.9f), 0.42f, 20f);
            PrefabFactory.Part(parent, "Food/crate_carrots", new Vector3(4.4f, 0f, -0.3f), 0.42f, -15f);
            PrefabFactory.Part(parent, "Food/crate_potatoes", new Vector3(4.3f, 0f, -1.6f), 0.42f, 40f);
            PrefabFactory.Part(parent, "Food/crate_lettuce", new Vector3(5.3f, 0f, -0.9f), 0.42f, 8f);
            PrefabFactory.Part(parent, "Food/crate_onions", new Vector3(-3.2f, 0f, 3.6f), 0.42f, 30f);
            PrefabFactory.Part(parent, "Food/crate_cheese", new Vector3(3.3f, 0f, 3.8f), 0.42f, -24f);
            PrefabFactory.Part(parent, "Village/wheelbarrow", new Vector3(3.2f, 0f, -2.6f), 2.4f, 210f);
            PrefabFactory.Part(parent, "Village/barrel", new Vector3(-3.3f, 0f, 0.1f), 3f);
            PrefabFactory.Part(parent, "Village/barrel", new Vector3(-3.9f, 0f, 0.5f), 3f, 40f);
            PrefabFactory.Part(parent, "Village/sack", new Vector3(-3.2f, 0f, -0.7f), 3.2f, 70f);
            PrefabFactory.Part(parent, "Village/sack", new Vector3(3.4f, 0f, 0.4f), 3f, 200f);
            PrefabFactory.Part(parent, "Nature/stump_round", new Vector3(-5.6f, 0f, -3f), 1.5f, 30f);
            PrefabFactory.Part(parent, "Nature/tree_oak", new Vector3(-3.4f, 0f, 6.9f), 4.9f, 70f);
            PrefabFactory.Part(parent, "Nature/tree_default", new Vector3(4.4f, 0f, 5.8f), 3.9f, 200f);

            for (var angle = 5f; angle < 360f; angle += Random.Range(5f, 13f))
            {
                var place = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, VillageMap.SquareRadius + Random.Range(0.5f, 1.4f));
                if (VillageMap.Gap(place) > 0.2f) Wild(parent, Random.value < 0.35f ? Stones : Random.value < 0.4f ? Flowers : Grasses, place, 1f);
            }
        }

        /// <summary>Houses and stalls. The windmill is not here, because its sails turn.</summary>
        private static void BuildBuildings(Transform parent)
        {
            foreach (var building in VillageMap.Buildings.Where(building => !building.model.StartsWith("windmill")))
            {
                Build(parent, building);
                if (building.model.StartsWith("market") && building.place.position.magnitude > VillageMap.SquareRadius) SetOutGoods(parent, building.place);
            }
        }

        public static GameObject Build(Transform parent, VillageMap.Building building) =>
            PrefabFactory.Part(parent, "Village/building_" + building.model, building.place.position, building.scale, building.place.turn);

        /// <summary>A few goods beside a stall, never the same way twice.</summary>
        private static void SetOutGoods(Transform parent, VillageMap.Place stall)
        {
            var goods = new[] { ("Food/crate_tomatoes", 0.42f), ("Food/crate_carrots", 0.42f), ("Food/crate_potatoes", 0.42f), ("Food/crate_lettuce", 0.42f), ("Village/barrel", 2.8f), ("Village/sack", 3f) };
            foreach (var side in new[] { -1f, 1f })
            for (var i = 0; i < 2; i++)
            {
                var (model, scale) = goods[Random.Range(0, goods.Length)];
                PrefabFactory.Part(parent, model, stall.At(side * Random.Range(1.6f, 2f), 0.5f + i * 0.9f + Random.Range(-0.1f, 0.1f)), scale, Random.Range(0f, 360f));
            }
        }

        private static void BuildPond(Transform parent, Vector3 middle, float radius)
        {
            var mud = MeshFactory.Paint("Mud", Rgb(150, 118, 80), 0.1f);
            Flat(parent, "Pond Shore", MeshFactory.Blob($"PondShore{radius}", radius + 0.4f, 0.24f, 36, 51), mud, middle + Vector3.up * RoadHeight, Vector3.one, 0f);
            Flat(parent, "Pond", MeshFactory.Blob($"Pond{radius}", radius, 0.24f, 36, 51), MeshFactory.Paint("Pond", Rgb(70, 134, 158), 0.93f), middle + Vector3.up * (RoadHeight + 0.015f), Vector3.one, 0f);
            LifeBuilder.Ripples(parent, middle + Vector3.up * (RoadHeight + 0.03f), radius * 1.1f);
            for (var i = 0; i < 6; i++)
            {
                var place = Quaternion.Euler(0f, i * 63f, 0f) * new Vector3(0f, 0f, Random.Range(0.2f, 0.62f) * radius);
                PrefabFactory.Part(parent, i % 2 == 0 ? "Nature/lily_large" : "Nature/lily_small", middle + place + Vector3.up * (RoadHeight + 0.02f), 1.7f, i * 80f);
            }
            for (var angle = 0f; angle < 360f; angle += Random.Range(14f, 26f))
            {
                var group = Random.value < 0.5f ? Stones : Grasses;
                var place = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, radius + Random.Range(0.1f, 0.5f));
                PrefabFactory.Part(parent, "Nature/" + Any(group), middle + place, Random.Range(1.3f, 2.2f), Random.Range(0f, 360f));
            }
        }

        /// <summary>The forest on the hills around the village.</summary>
        private static void BuildWoods(Transform parent)
        {
            for (var i = 0; i < 380; i++)
            {
                var place = AnyPlace(VillageMap.FlatRadius - 2f, WoodsEnd);
                if (VillageMap.Gap(place) > 1.5f) Stand(parent, Any(Trees), place, Random.Range(2.6f, 4.8f));
            }
        }

        /// <summary>Groves of trees and bushes in the open land, with meadows between them.</summary>
        private static void BuildGroves(Transform parent)
        {
            var taken = new List<Vector3>();
            for (var i = 0; i < GroveTries; i++)
            {
                var place = AnyPlace(VillageMap.SquareRadius + 3f, VillageMap.FlatRadius);
                if (Mathf.PerlinNoise(place.x * GroveSize + 33f, place.z * GroveSize + 71f) < GroveNoise) continue;
                var tree = Random.value < 0.6f;
                if (VillageMap.Gap(place) < (tree ? 1.7f : 0.8f) || VillageMap.BlocksView(place)) continue;
                if (taken.Exists(other => Vector3.Distance(other, place) < 1.9f)) continue;
                taken.Add(place);
                Stand(parent, tree ? Any(Trees) : Any(Bushes), place, tree ? Random.Range(2.3f, 4.6f) : Random.Range(2.2f, 4.2f));
            }
        }

        /// <summary>Loose rows of trees and bushes at the sides and back of each farm, so nobody can see what the neighbours grow.</summary>
        private static void BuildHedges(Transform parent)
        {
            foreach (var farm in VillageMap.Farms)
            {
                for (var z = -13f; z < 5f; z += Random.Range(1.3f, 2.4f))
                foreach (var side in new[] { -1f, 1f })
                    Hedge(parent, farm.At(side * Random.Range(7.7f, 9.8f), z + Random.Range(-0.5f, 0.5f)));
                for (var x = -7f; x < 7f; x += Random.Range(1.5f, 2.6f)) Hedge(parent, farm.At(x, -Random.Range(14f, 16.4f)));
            }
        }

        private static void Hedge(Transform parent, Vector3 place)
        {
            var tree = Random.value < 0.45f;
            if (VillageMap.Gap(place) < (tree ? 0.9f : 0.5f) || VillageMap.BlocksView(place) && tree) return;
            Stand(parent, tree ? Any(Trees) : Any(Bushes), place, tree ? Random.Range(2.3f, 3.9f) : Random.Range(2.6f, 4.4f));
        }

        /// <summary>Tufts, flowers and stones at the edge of the roads.</summary>
        private static void BuildRoadsides(Transform parent)
        {
            foreach (var road in VillageMap.Roads)
            for (var i = 1; i < road.path.Count - 1; i += Random.Range(1, 4))
            {
                var across = Quaternion.LookRotation(road.path[i + 1] - road.path[i]) * Vector3.right * (Random.value < 0.5f ? -1f : 1f);
                var place = road.path[i] + across * (road.width / 2f + Random.Range(0.3f, 1f));
                if (VillageMap.Gap(place) < 0.15f) continue;
                Wild(parent, Random.value < 0.25f ? Stones : Random.value < 0.3f ? Flowers : Grasses, place, 1.05f);
            }
        }

        /// <summary>Grass and flowers in clumps, and none where people walk or build.</summary>
        private static void BuildWildPlants(Transform parent)
        {
            for (var i = 0; i < WildPlants; i++)
            {
                var place = AnyPlace(VillageMap.SquareRadius + 0.8f, VillageMap.FlatRadius);
                var clump = Mathf.PerlinNoise(place.x * ClumpSize + 40f, place.z * ClumpSize + 40f);
                if (clump < 0.46f || VillageMap.Gap(place) < 0.3f) continue;
                var flowers = Mathf.PerlinNoise(place.x * ClumpSize + 90f, place.z * ClumpSize + 10f) > 0.62f;
                Wild(parent, flowers ? Flowers : Random.value < 0.06f ? Stones : Grasses, place, Mathf.Lerp(0.9f, 1.5f, clump));
            }
        }

        private static void Wild(Transform parent, string[] group, Vector3 place, float scale)
        {
            var plant = Stand(parent, Any(group), place, scale * Random.Range(0.9f, 1.6f));
            foreach (var part in plant.GetComponentsInChildren<Renderer>()) part.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Spread evenly over the ring between two distances from the market.</summary>
        private static Vector3 AnyPlace(float from, float to) =>
            Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * new Vector3(0f, 0f, Mathf.Sqrt(Random.Range(from * from, to * to)));

        private static GameObject Stand(Transform parent, string model, Vector3 place, float scale) =>
            PrefabFactory.Part(parent, "Nature/" + model, place + Vector3.up * (HeightAt(place) - 0.03f), scale, Random.Range(0f, 360f));

        private static float HeightAt(Vector3 place)
        {
            var side = Mathf.RoundToInt(Mathf.Sqrt(groundHeights.Length));
            float Cell(float along) => (along / groundSize + 0.5f) * (side - 1);
            var x = Cell(place.x);
            var z = Cell(place.z);
            var left = Mathf.FloorToInt(x);
            var near = Mathf.FloorToInt(z);
            float Corner(int dx, int dz) => groundHeights[(near + dz) * side + left + dx].y;
            return Mathf.Lerp(Mathf.Lerp(Corner(0, 0), Corner(1, 0), x - left), Mathf.Lerp(Corner(0, 1), Corner(1, 1), x - left), z - near);
        }

        private static void Flat(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 scale, float turn)
        {
            var shape = PrefabFactory.Shape(parent, name, mesh, material, position, scale, Quaternion.Euler(0f, turn, 0f));
            shape.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static string Any(IReadOnlyList<string> names) => names[Random.Range(0, names.Count)];

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
    }
}
