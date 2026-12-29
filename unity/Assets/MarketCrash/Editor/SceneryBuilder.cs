using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarketCrash.EditorTools
{
    /// <summary>Builds everything around the farms that never moves: ground, paths, market, pond, woods and wild plants.</summary>
    public static class SceneryBuilder
    {
        private const float WoodsStart = 46f;
        private const float WoodsEnd = 100f;
        private const float RoadHeight = 0.03f;
        private const float EdgeHeight = 0.02f;
        private const float PatchHeight = 0.011f;
        private const float PatchWobble = 0.3f;
        private const float RoadLength = 19f;
        private const float RoadMiddle = 15.8f;
        private const float PondSlot = 4.32f;
        private const float PondDistance = 32.5f;
        private const float PondRadius = 2.5f;
        private const int WildPlants = 2600;
        private const float ClumpSize = 0.23f;
        private const float RoadBend = 0.9f;
        private const float LandmarkDistance = 16.5f;
        private const float BeltStart = 21f;
        private const float BeltEnd = 48f;

        private static readonly string[] Grasses = { "grass", "grass_large", "grass_leafs", "grass", "grass_large", "plant_bushSmall" };
        private static readonly string[] Flowers = { "flower_yellowA", "flower_redA", "flower_purpleA" };
        private static readonly string[] Stones = { "rock_smallA", "rock_smallB", "rock_smallC", "rock_smallFlatA" };

        private static Vector3[] groundHeights;

        public static void Build(Transform parent)
        {
            groundHeights = null;
            BuildGround(parent);
            BuildPaths(parent);
            BuildMarket(parent);
            BuildPond(parent);
            BuildWoods(parent);
            BuildBelts(parent);
            BuildWildPlants(parent);
            foreach (var part in parent.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);
        }

        private static void BuildGround(Transform parent)
        {
            var grass = MeshFactory.Mottled("Grass", Rgb(92, 134, 58), Rgb(138, 168, 84), 1.7f);
            var ground = PrefabFactory.Shape(parent, "Ground", MeshFactory.Ground(250f, 130, WoodsStart, 28f),
                MeshFactory.Paint("Grass", Color.white, 0.02f, grass), Vector3.zero, Vector3.one, Quaternion.identity);
            ground.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var patches = new[]
            {
                MeshFactory.Paint("GrassLush", Color.white, 0.02f, MeshFactory.Mottled("GrassLush", Rgb(86, 129, 56), Rgb(127, 161, 77), 1.7f)),
                MeshFactory.Paint("GrassDry", Color.white, 0.02f, MeshFactory.Mottled("GrassDry", Rgb(106, 141, 61), Rgb(148, 171, 87), 1.7f)),
            };
            var taken = new List<(Vector3 place, float reach)>();
            for (var i = 0; i < 420; i++)
            {
                var place = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * new Vector3(0f, PatchHeight, Random.Range(7f, WoodsStart - 3f));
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
            Flat(parent, "Square Edge", MeshFactory.Blob("SquareEdge", VillageBuilder.SquareRadius + 0.55f, 0.09f, 72, 11), edge, Vector3.up * EdgeHeight, Vector3.one, 0f);
            Flat(parent, "Square", MeshFactory.Blob("Square", VillageBuilder.SquareRadius, 0.07f, 72, 12), dirt, Vector3.up * RoadHeight, Vector3.one, 0f);
            for (var i = 0; i < VillageBuilder.FarmCount; i++)
            {
                var turn = VillageBuilder.Around(i).eulerAngles.y;
                var middle = VillageBuilder.Around(i) * new Vector3(0f, 0f, RoadMiddle);
                Flat(parent, "Road Edge", MeshFactory.Ribbon($"RoadEdge{i % 3}", RoadLength + 0.3f, 2.35f, 0.3f, 34, 20 + i % 3, RoadBend), edge, middle + Vector3.up * EdgeHeight, Vector3.one, turn);
                Flat(parent, "Road", MeshFactory.Ribbon($"Road{i % 3}", RoadLength, 1.55f, 0.28f, 34, 30 + i % 3, RoadBend), dirt, middle + Vector3.up * (RoadHeight - 0.004f), Vector3.one, turn);
                var farm = VillageBuilder.Around(i) * new Vector3(0f, 0f, VillageBuilder.FarmDistance);
                Flat(parent, "Yard", MeshFactory.Blob("Yard", 1f, 0.16f, 40, 40), edge, farm + Vector3.up * EdgeHeight, new Vector3(5.1f, 1f, 6.1f), turn);
            }
        }

        private static void BuildMarket(Transform parent)
        {
            PrefabFactory.Part(parent, "Village/building_market_red", new Vector3(0f, 0f, 2.4f), 3.6f, 180f);
            PrefabFactory.Part(parent, "Village/building_market_yellow", new Vector3(5.5f, 0f, 2.3f), 2.5f, 222f);
            PrefabFactory.Part(parent, "Village/building_market_blue", new Vector3(-5.5f, 0f, 2.3f), 2.5f, 138f);
            PrefabFactory.Part(parent, "Village/building_well_blue", new Vector3(-4.6f, 0f, -1.4f), 2.1f, 150f);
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
            foreach (var side in new[] { -1f, 1f }) PrefabFactory.Part(parent, "Nature/tree_oak", new Vector3(side * 2.9f, 0f, 6.6f), 4.4f + side * 0.5f, side * 70f);

            for (var angle = 5f; angle < 360f; angle += Random.Range(5f, 13f))
            {
                if (Mathf.Abs(Mathf.DeltaAngle(Mathf.Round(angle / 45f) * 45f, angle)) < 11f) continue;
                var group = Random.value < 0.35f ? Stones : Random.value < 0.4f ? Flowers : Grasses;
                Wild(parent, group, angle, VillageBuilder.SquareRadius + Random.Range(0.1f, 0.8f), 1f);
            }
        }

        private static void BuildPond(Transform parent)
        {
            var middle = VillageBuilder.Around(PondSlot) * new Vector3(0f, 0f, PondDistance);
            var mud = MeshFactory.Paint("Mud", Rgb(150, 118, 80), 0.1f);
            Flat(parent, "Pond Shore", MeshFactory.Blob("PondShore", PondRadius + 0.4f, 0.14f, 36, 51), mud, middle + Vector3.up * RoadHeight, Vector3.one, 0f);
            Flat(parent, "Pond", MeshFactory.Blob("Pond", PondRadius, 0.14f, 36, 51), MeshFactory.Paint("Pond", Rgb(70, 134, 158), 0.93f), middle + Vector3.up * (RoadHeight + 0.015f), Vector3.one, 0f);
            LifeBuilder.Ripples(parent, middle + Vector3.up * (RoadHeight + 0.03f), PondRadius * 1.1f);
            for (var i = 0; i < 6; i++)
            {
                var place = Quaternion.Euler(0f, i * 63f, 0f) * new Vector3(0f, 0f, Random.Range(0.5f, 1.6f));
                PrefabFactory.Part(parent, i % 2 == 0 ? "Nature/lily_large" : "Nature/lily_small", middle + place + Vector3.up * (RoadHeight + 0.02f), 1.7f, i * 80f);
            }
            for (var angle = 0f; angle < 360f; angle += Random.Range(14f, 26f))
            {
                var group = Random.value < 0.5f ? Stones : Grasses;
                var place = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, PondRadius + Random.Range(0.1f, 0.5f));
                PrefabFactory.Part(parent, "Nature/" + Any(group), middle + place, Random.Range(1.3f, 2.2f), Random.Range(0f, 360f));
            }
        }

        private static void BuildWoods(Transform parent)
        {
            var landmarks = new[] { "church_red", "tavern_green", "watermill_blue", "home_B_yellow", "home_B_blue", "home_B_red" };
            for (var i = 0; i < landmarks.Length; i++)
            {
                var slot = i + (i < 3 ? 1.5f : 2.5f);
                PrefabFactory.Part(parent, "Village/building_" + landmarks[i], VillageBuilder.Around(slot) * new Vector3(0f, 0f, LandmarkDistance), 4f, slot * 45f + 180f);
            }

            var trees = new[] { "tree_default", "tree_oak", "tree_detailed", "tree_fat", "tree_pineRoundA", "tree_pineRoundC", "tree_small" };
            for (var i = 0; i < 300; i++)
            {
                var angle = Random.Range(0f, 360f);
                var distance = Mathf.Lerp(WoodsStart + 1f, WoodsEnd, Mathf.Sqrt(Random.value));
                PlaceOnGround(parent, "Nature/" + Any(trees), angle, distance, Random.Range(2.6f, 4.6f));
            }
        }

        /// <summary>Rows of trees and bushes between the farms, so nobody can see what the neighbours grow.</summary>
        private static void BuildBelts(Transform parent)
        {
            var trees = new[] { "tree_default", "tree_oak", "tree_detailed", "tree_fat", "tree_pineRoundA", "tree_small" };
            var bushes = new[] { "plant_bushLarge", "plant_bushDetailed", "plant_bushSmall" };
            for (var i = 0; i < VillageBuilder.FarmCount; i++)
            for (var distance = BeltStart; distance < BeltEnd; distance += Random.Range(1.5f, 2.3f))
            {
                var angle = (i + 0.5f) * 360f / VillageBuilder.FarmCount;
                float Aside(float reach) => Random.Range(-reach, reach) / distance * Mathf.Rad2Deg;
                PlaceOnGround(parent, "Nature/" + Any(trees), angle + Aside(1.3f), distance, Random.Range(2.4f, 3.9f));
                PlaceOnGround(parent, "Nature/" + Any(bushes), angle + Aside(2.4f), distance + 0.7f, Random.Range(2.2f, 4.2f));
            }
        }

        /// <summary>Grass and flowers in clumps, thicker towards the woods, and none where people walk or build.</summary>
        private static void BuildWildPlants(Transform parent)
        {
            for (var i = 0; i < WildPlants; i++)
            {
                var angle = Random.Range(0f, 360f);
                var distance = Mathf.Sqrt(Random.Range(Mathf.Pow(VillageBuilder.SquareRadius + 0.8f, 2f), WoodsStart * WoodsStart));
                var place = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, distance);
                var clump = Mathf.PerlinNoise(place.x * ClumpSize + 40f, place.z * ClumpSize + 40f);
                if (clump < 0.42f || !IsFree(place, angle, distance)) continue;
                var flowers = Mathf.PerlinNoise(place.x * ClumpSize + 90f, place.z * ClumpSize + 10f) > 0.62f;
                Wild(parent, flowers ? Flowers : Random.value < 0.06f ? Stones : Grasses, angle, distance, Mathf.Lerp(0.9f, 1.5f, clump));
            }
        }

        private static bool IsFree(Vector3 place, float angle, float distance)
        {
            var slot = Mathf.Round(angle * VillageBuilder.FarmCount / 360f);
            var onFarm = Quaternion.Inverse(VillageBuilder.Around(slot)) * place;
            var across = Mathf.Abs(onFarm.x);
            if (across < 1.5f + RoadBend && distance < VillageBuilder.FarmDistance) return false;
            if (across < 5.4f && distance > VillageBuilder.FarmDistance - 6f && distance < VillageBuilder.FarmDistance + 11f) return false;
            if (across < 6.8f && distance > VillageBuilder.FarmDistance + 4.5f && distance < VillageBuilder.FarmDistance + 9.5f) return false;
            return Vector3.Distance(place, VillageBuilder.Around(PondSlot) * new Vector3(0f, 0f, PondDistance)) > PondRadius + 0.6f;
        }

        private static void Wild(Transform parent, string[] group, float angle, float distance, float scale)
        {
            var plant = PlaceOnGround(parent, "Nature/" + Any(group), angle, distance, scale * Random.Range(0.9f, 1.6f));
            foreach (var part in plant.GetComponentsInChildren<Renderer>()) part.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static GameObject PlaceOnGround(Transform parent, string model, float angle, float distance, float scale)
        {
            var ground = parent.Find("Ground").GetComponent<MeshFilter>().sharedMesh;
            groundHeights ??= ground.vertices;
            var place = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, distance);
            var side = Mathf.RoundToInt(Mathf.Sqrt(ground.vertexCount));
            var size = ground.bounds.size.x;
            var x = Mathf.RoundToInt((place.x / size + 0.5f) * (side - 1));
            var z = Mathf.RoundToInt((place.z / size + 0.5f) * (side - 1));
            place.y = groundHeights[z * side + x].y - 0.03f;
            return PrefabFactory.Part(parent, model, place, scale, Random.Range(0f, 360f));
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
