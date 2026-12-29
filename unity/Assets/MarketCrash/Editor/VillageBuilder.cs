using System.Collections.Generic;
using System.Linq;
using MarketCrash.UI;
using MarketCrash.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace MarketCrash.EditorTools
{
    /// <summary>
    /// Builds the 3D village in the open scene: the square, eight farms around it, the countryside, light and
    /// camera. Everything goes under one "World" object, which is replaced on every run.
    /// </summary>
    public static class VillageBuilder
    {
        private const string WorldName = "World";
        private const int FarmCount = 8;
        private const float FarmDistance = 15.5f;
        private const float PlotSpacing = 1.65f;
        private const float SquareRadius = 7f;
        private const float WoodsStart = 25f;
        private const float WoodsEnd = 78f;
        private const float FenceScale = 1.6f;
        private const float FenceOffset = 0.465f;

        private static readonly string[] Roofs = { "red", "blue", "yellow", "green" };

        private static readonly Color[] PlayerColors =
        {
            Rgb(232, 72, 60), Rgb(58, 132, 226), Rgb(248, 196, 48), Rgb(74, 176, 84),
            Rgb(168, 92, 212), Rgb(244, 134, 46), Rgb(64, 196, 196), Rgb(240, 120, 172),
        };

        public static bool Exists => GameObject.Find(WorldName) != null;

        public static void Build()
        {
            Random.InitState(7);
            groundHeights = null;
            var old = GameObject.Find(WorldName);
            if (old != null) Object.DestroyImmediate(old);

            ArtImport.Apply();
            var crops = PrefabFactory.BuildCrops();
            var world = new GameObject(WorldName).transform;

            var scenery = Group(world, "Scenery");
            BuildGround(scenery);
            BuildSquare(scenery);
            BuildCountryside(scenery);
            foreach (var part in scenery.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);
            BuildMovingParts(world);

            var village = Group(world, "Village").gameObject.AddComponent<Village>();
            var farms = Enumerable.Range(0, FarmCount).Select(i => BuildFarm(village.transform, i, crops)).ToArray();
            var (spots, winner) = BuildSpots(village.transform);
            village.Configure(farms, PrefabFactory.BuildFarmers(), PlayerColors, spots, winner);

            BuildDirector(world, village, crops);
        }

        private static void BuildGround(Transform parent)
        {
            var grass = MeshFactory.Mottled("Grass", Rgb(92, 134, 58), Rgb(138, 168, 84), 1.7f);
            var ground = PrefabFactory.Shape(parent, "Ground", MeshFactory.Ground(190f, 110, WoodsStart, 26f),
                MeshFactory.Paint("Grass", Color.white, 0.02f, grass), Vector3.zero, Vector3.one, Quaternion.identity);
            ground.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void BuildSquare(Transform parent)
        {
            var dirt = MeshFactory.Paint("Path", Color.white, 0.02f, MeshFactory.Mottled("Path", Rgb(176, 136, 90), Rgb(214, 178, 128), 1.6f));
            var disc = MeshFactory.Lathe("Square", 40, new Vector2(1f, 0f), Vector2.zero);
            PrefabFactory.Shape(parent, "Square", disc, dirt, Vector3.up * 0.03f, new Vector3(SquareRadius, 1f, SquareRadius), Quaternion.identity);
            for (var i = 0; i < FarmCount; i++)
            {
                var road = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(road.GetComponent<Collider>());
                road.name = "Road";
                road.transform.SetParent(parent, false);
                road.transform.SetPositionAndRotation(Around(i) * new Vector3(0f, 0.025f, 9.3f), Around(i) * Quaternion.Euler(90f, 0f, 0f));
                road.transform.localScale = new Vector3(1.7f, 6.6f, 1f);
                road.GetComponent<Renderer>().sharedMaterial = dirt;
            }

            PrefabFactory.Part(parent, "Village/building_market_red", new Vector3(0f, 0f, 2.4f), 3.6f, 180f);
            PrefabFactory.Part(parent, "Village/building_well_blue", new Vector3(-4.6f, 0f, -1.2f), 2.1f, 150f);
            PrefabFactory.Part(parent, "Food/crate_tomatoes", new Vector3(3.5f, 0f, -0.9f), 0.42f, 20f);
            PrefabFactory.Part(parent, "Food/crate_carrots", new Vector3(4.4f, 0f, -0.3f), 0.42f, -15f);
            PrefabFactory.Part(parent, "Food/crate_potatoes", new Vector3(4.3f, 0f, -1.6f), 0.42f, 40f);
            PrefabFactory.Part(parent, "Village/wheelbarrow", new Vector3(3.2f, 0f, -2.6f), 2.4f, 210f);
            PrefabFactory.Part(parent, "Village/barrel", new Vector3(-3.3f, 0f, 0.1f), 3f);
            PrefabFactory.Part(parent, "Village/barrel", new Vector3(-3.9f, 0f, 0.5f), 3f, 40f);
            PrefabFactory.Part(parent, "Village/sack", new Vector3(-3.2f, 0f, -0.7f), 3.2f, 70f);
        }

        private static void BuildCountryside(Transform parent)
        {
            var landmarks = new[] { "church_red", "tavern_green", "watermill_blue", "home_B_yellow", "home_B_blue", "home_B_red" };
            for (var i = 0; i < landmarks.Length; i++)
            {
                var slot = i + (i < 3 ? 1.5f : 2.5f);
                PrefabFactory.Part(parent, "Village/building_" + landmarks[i], Around(slot) * new Vector3(0f, 0f, 23.5f), 4f, slot * 45f + 180f);
            }

            var trees = new[] { "tree_default", "tree_oak", "tree_detailed", "tree_fat", "tree_pineRoundA", "tree_pineRoundC", "tree_small" };
            for (var i = 0; i < 300; i++)
            {
                var angle = Random.Range(0f, 360f);
                var distance = Mathf.Lerp(WoodsStart + 1f, WoodsEnd, Mathf.Sqrt(Random.value));
                PlaceOnGround(parent, "Nature/" + trees[Random.Range(0, trees.Length)], angle, distance, Random.Range(2.6f, 4.4f));
            }

            var tufts = new[] { "grass", "grass_large", "grass_leafs", "flower_yellowA", "flower_redA", "flower_purpleA", "plant_bushSmall", "rock_smallA" };
            for (var i = 0; i < 420; i++)
            {
                var angle = Random.Range(0f, 360f);
                var distance = Random.Range(SquareRadius + 0.6f, WoodsStart);
                var toFarm = Quaternion.Euler(0f, -Mathf.Round(angle / 45f) * 45f + angle, 0f) * new Vector3(0f, 0f, distance);
                var onFarm = Mathf.Abs(toFarm.x) < 4.6f && distance > FarmDistance - 5f;
                var onRoad = Mathf.Abs(toFarm.x) < 1.3f;
                if (!onFarm && !onRoad) PlaceOnGround(parent, "Nature/" + tufts[Random.Range(0, tufts.Length)], angle, distance, Random.Range(1f, 1.6f));
            }
        }

        private static void BuildMovingParts(Transform world)
        {
            var mill = PrefabFactory.Part(world, "Village/building_windmill_yellow", Around(0.5f) * new Vector3(0f, 0f, 21f), 5.5f, 22.5f + 180f);
            PrefabUtility.UnpackPrefabInstance(mill, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            mill.GetComponentsInChildren<Transform>().First(t => t.name.Contains("fan")).gameObject.AddComponent<Mover>().Configure(new Vector3(0f, 0f, 25f));

            var clouds = Group(world, "Clouds");
            clouds.gameObject.AddComponent<Mover>().Configure(new Vector3(0f, 0.5f, 0f));
            for (var i = 0; i < 16; i++)
            {
                var cloud = PrefabFactory.Part(clouds, i % 2 == 0 ? "Village/cloud_big" : "Village/cloud_small",
                    Quaternion.Euler(0f, i * 22.5f, 0f) * new Vector3(0f, Random.Range(20f, 30f), Random.Range(48f, 80f)), Random.Range(2.4f, 4f), Random.Range(0f, 360f));
                foreach (var part in cloud.GetComponentsInChildren<Renderer>()) part.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static Farm BuildFarm(Transform parent, int index, CropCatalog crops)
        {
            var farm = Group(parent, $"Farm {index + 1}");
            farm.SetPositionAndRotation(Around(index) * new Vector3(0f, 0f, -FarmDistance), Around(index));

            var columns = new[] { 0.5f, -0.5f, 1.5f, -1.5f };
            var fallowMesh = MeshFactory.Lathe("Fallow", 4, new Vector2(1f, 0f), Vector2.zero);
            var fallow = MeshFactory.Paint("Fallow", Rgb(150, 142, 84), 0.02f);
            var plots = new List<PlotView>();
            for (var row = 0; row < 3; row++)
            foreach (var column in columns)
            {
                var plot = Group(farm, $"Plot {plots.Count + 1}");
                plot.localPosition = new Vector3(column * PlotSpacing, 0.06f, (1 - row) * PlotSpacing);
                PrefabFactory.Shape(plot, "Fallow", fallowMesh, fallow, Vector3.down * 0.04f, new Vector3(1.05f, 1f, 1.05f), Quaternion.Euler(0f, 45f, 0f));
                var soil = Group(plot, "Soil");
                foreach (var side in new[] { -0.37f, 0.37f })
                    PrefabFactory.Part(soil, "Nature/crops_dirtRow", new Vector3(0f, 0.04f, side), new Vector3(1.5f, 2.6f, 1.2f));
                var view = plot.gameObject.AddComponent<PlotView>();
                view.Configure(soil.gameObject, crops);
                plots.Add(view);
            }

            var yard = Group(farm, "Yard");
            PrefabFactory.Part(yard, "Village/building_home_A_" + Roofs[index % Roofs.Length], new Vector3(-1.5f, 0f, -5.1f), 3.6f);
            PrefabFactory.Part(yard, "Nature/tree_oak", new Vector3(2.7f, 0f, -5.4f), 2.6f, index * 70f);
            PrefabFactory.Part(yard, "Nature/log_stack", new Vector3(0.9f, 0f, -4.6f), 1.5f, 90f);
            PrefabFactory.Part(yard, "Village/barrel", new Vector3(1.7f, 0f, -4.3f), 2.6f);
            FenceRun(yard, new Vector3(-3.7f, 0f, 2.9f), new Vector3(-3.7f, 0f, -3.5f));
            FenceRun(yard, new Vector3(3.7f, 0f, -3.5f), new Vector3(3.7f, 0f, 2.9f));
            FenceRun(yard, new Vector3(3.7f, 0f, 2.9f), new Vector3(2.1f, 0f, 2.9f));
            foreach (var part in yard.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);

            var spot = Group(farm, "Farmer Spot");
            spot.localPosition = new Vector3(-3.1f, 0f, 2.75f);
            var sign = PrefabFactory.Part(farm, "Nature/sign", new Vector3(0f, 0f, 3f), 2.6f);

            var result = farm.gameObject.AddComponent<Farm>();
            result.Configure(plots.ToArray(), spot, sign);
            return result;
        }

        private static (Transform[] spots, Transform winner) BuildSpots(Transform parent)
        {
            var places = new[]
            {
                new Vector2(0f, -4.3f), new Vector2(-1.35f, -4f), new Vector2(1.35f, -4f), new Vector2(-0.7f, -2.7f),
                new Vector2(0.7f, -2.7f), new Vector2(-2f, -2.5f), new Vector2(2f, -2.5f), new Vector2(0f, -1.4f),
            };
            var group = Group(parent, "Square Spots");
            var spots = places.Select((place, i) =>
            {
                var spot = Group(group, $"Spot {i + 1}");
                spot.localPosition = new Vector3(place.x, 0f, place.y);
                return spot;
            }).ToArray();
            var winner = Group(group, "Winner Spot");
            winner.SetPositionAndRotation(new Vector3(0f, 0f, -5.8f), Quaternion.Euler(0f, 180f, 0f));
            return (spots, winner);
        }

        private static void BuildDirector(Transform world, Village village, CropCatalog crops)
        {
            var camera = Object.FindAnyObjectByType<Camera>();
            camera.fieldOfView = 50f;
            camera.farClipPlane = 220f;
            camera.clearFlags = CameraClearFlags.Skybox;
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var rig = camera.GetComponent<CameraRig>();
            if (rig == null) rig = camera.gameObject.AddComponent<CameraRig>();

            var director = Group(world, "Director").gameObject;
            var daylight = director.AddComponent<Daylight>();
            var document = Object.FindAnyObjectByType<UIDocument>();
            var tags = director.AddComponent<NameTags>();
            tags.Configure(document, rig);
            var gestures = director.AddComponent<CameraGestures>();
            gestures.Configure(document, rig);
            director.AddComponent<WorldTaps>().Configure(document, rig, gestures, village, document.GetComponent<GameScreen>(), document.GetComponent<VillageScreen>());
            SetUpLight(daylight);
            SetUpGrading(world);

            var farmShot = Shot(new Vector3(0f, 0f, 0.3f), new Vector3(0f, 0.82f, 1f), 9f, height: 4.8f);
            director.AddComponent<VillageDirector>().Configure(village, rig, daylight, WeatherBuilder.Build(world), tags, document.GetComponent<VillageScreen>(), farmShot);
            director.AddComponent<WorldDirector>().Configure(village, rig, daylight, tags, document.GetComponent<GameScreen>(), crops,
                home: Shot(new Vector3(0f, 1f, 0f), new Vector3(0f, 0.5f, -1f), 25f, 0.1f),
                square: Shot(new Vector3(0f, 0.9f, -3.2f), new Vector3(0f, 0.36f, -1f), 5.4f, 0.14f),
                winner: Shot(new Vector3(0f, 0.9f, -5f), new Vector3(0f, 0.28f, -1f), 4.4f, 0.12f),
                farm: farmShot);
        }

        private static void SetUpLight(Daylight daylight)
        {
            var sun = Object.FindObjectsByType<Light>().First(light => light.type == LightType.Directional);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;

            var sky = new Material(Shader.Find("Skybox/Procedural"));
            sky.SetFloat("_SunSize", 0.05f);
            sky.SetFloat("_AtmosphereThickness", 0.8f);
            sky.SetColor("_GroundColor", Rgb(170, 200, 210));
            RenderSettings.skybox = MeshFactory.Save(sky, "Sky.mat");
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 62f;
            RenderSettings.fogEndDistance = 210f;

            daylight.Configure(sun,
                Mood(new Vector2(42f, 28f), Rgb(255, 236, 204), 1.5f, Rgb(150, 190, 226), Rgb(196, 214, 214), Rgb(112, 122, 86), 1.15f),
                Mood(new Vector2(56f, 150f), Rgb(255, 244, 222), 1.45f, Rgb(150, 196, 236), Rgb(190, 216, 226), Rgb(120, 128, 90), 1.25f),
                Mood(new Vector2(24f, 120f), Rgb(255, 196, 140), 1.7f, Rgb(176, 166, 196), Rgb(238, 190, 150), Rgb(120, 98, 78), 1f));
        }

        private static void SetUpGrading(Transform world)
        {
            AssetDatabase.DeleteAsset(MeshFactory.Folder + "Grading.asset");
            var profile = MeshFactory.Save(ScriptableObject.CreateInstance<VolumeProfile>(), "Grading.asset");
            Effect<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
            var colors = Effect<ColorAdjustments>(profile);
            colors.saturation.Override(6f);
            colors.contrast.Override(8f);
            var bloom = Effect<Bloom>(profile);
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(1f);
            Effect<Vignette>(profile).intensity.Override(0.2f);
            var volume = Group(world, "Grading").gameObject.AddComponent<Volume>();
            volume.priority = 1f;
            volume.sharedProfile = profile;
        }

        private static T Effect<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var effect = profile.Add<T>();
            effect.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(effect, profile);
            return effect;
        }

        private static void FenceRun(Transform parent, Vector3 from, Vector3 to)
        {
            var length = Vector3.Distance(from, to);
            var count = Mathf.Max(1, Mathf.RoundToInt(length / FenceScale));
            var along = Quaternion.LookRotation(to - from) * Quaternion.Euler(0f, 90f, 0f);
            for (var i = 0; i < count; i++)
            {
                var center = Vector3.Lerp(from, to, (i + 0.5f) / count);
                var offset = along * new Vector3(0f, 0f, -FenceOffset * FenceScale);
                PrefabFactory.Part(parent, "Nature/fence_simple", center + offset, new Vector3(length / count, 2.1f, FenceScale), along.eulerAngles.y);
            }
        }

        private static void PlaceOnGround(Transform parent, string model, float angle, float distance, float scale)
        {
            var ground = parent.Find("Ground").GetComponent<MeshFilter>().sharedMesh;
            var place = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, distance);
            var side = Mathf.RoundToInt(Mathf.Sqrt(ground.vertexCount));
            var size = ground.bounds.size.x;
            var x = Mathf.RoundToInt((place.x / size + 0.5f) * (side - 1));
            var z = Mathf.RoundToInt((place.z / size + 0.5f) * (side - 1));
            place.y = GroundHeights(ground)[z * side + x].y - 0.03f;
            PrefabFactory.Part(parent, model, place, scale, Random.Range(0f, 360f));
        }

        private static Vector3[] groundHeights;

        private static Vector3[] GroundHeights(Mesh ground) =>
            groundHeights != null && groundHeights.Length == ground.vertexCount ? groundHeights : groundHeights = ground.vertices;

        private static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static Quaternion Around(float slot) => Quaternion.Euler(0f, slot * 360f / FarmCount, 0f);

        private static CameraRig.Shot Shot(Vector3 focus, Vector3 direction, float width, float lift = 0f, float height = 0f) =>
            new CameraRig.Shot { focus = focus, direction = direction, width = width, lift = lift, height = height };

        private static Daylight.Mood Mood(Vector2 sunAngles, Color sun, float intensity, Color sky, Color horizon, Color ground, float exposure) =>
            new Daylight.Mood { sunAngles = sunAngles, sun = sun, sunIntensity = intensity, sky = sky, horizon = horizon, ground = ground, exposure = exposure };

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
    }
}
