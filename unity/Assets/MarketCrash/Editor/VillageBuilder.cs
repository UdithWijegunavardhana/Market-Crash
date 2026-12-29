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
        public const int FarmCount = 8;
        public const float FarmDistance = 15.5f;
        private const float PlotSpacing = 1.65f;
        public const float SquareRadius = 7f;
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
            var old = GameObject.Find(WorldName);
            if (old != null) Object.DestroyImmediate(old);

            ArtImport.Apply();
            var crops = PrefabFactory.BuildCrops();
            var world = new GameObject(WorldName).transform;

            var scenery = Group(world, "Scenery");
            SceneryBuilder.Build(scenery);
            BuildMovingParts(world);

            var village = Group(world, "Village").gameObject.AddComponent<Village>();
            var animals = EstateBuilder.BuildAnimals();
            var farms = Enumerable.Range(0, FarmCount).Select(i => BuildFarm(village.transform, i, crops, animals)).ToArray();
            var (spots, winner) = BuildSpots(village.transform);
            village.Configure(farms, PrefabFactory.BuildFarmers(), PlayerColors, spots, winner);

            BuildDirector(world, village, crops);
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

        private static Farm BuildFarm(Transform parent, int index, CropCatalog crops, EstateView.AnimalPrefab[] animals)
        {
            var farm = Group(parent, $"Farm {index + 1}");
            farm.SetPositionAndRotation(Around(index) * new Vector3(0f, 0f, -FarmDistance), Around(index));

            var columns = new[] { 0.5f, -0.5f, 1.5f, -1.5f };
            var fallow = MeshFactory.Paint("Fallow", Rgb(148, 150, 84), 0.02f);
            var plots = new List<PlotView>();
            for (var row = 0; row < 3; row++)
            foreach (var column in columns)
            {
                var plot = Group(farm, $"Plot {plots.Count + 1}");
                plot.localPosition = new Vector3(column * PlotSpacing, 0.06f, (1 - row) * PlotSpacing);
                var wild = Group(plot, "Wild");
                var number = plots.Count;
                PrefabFactory.Shape(wild, "Fallow", MeshFactory.Blob($"Fallow{number % 4}", 0.78f, 0.1f, 18, 60 + number % 4), fallow, Vector3.down * 0.03f, Vector3.one, Quaternion.identity);
                foreach (var weed in Enumerable.Range(0, 3))
                    PrefabFactory.Part(wild, weed == 0 ? "Nature/grass_leafs" : "Nature/grass", Quaternion.Euler(0f, number * 47f + weed * 130f, 0f) * new Vector3(0f, -0.04f, 0.42f), 0.9f + weed * 0.15f, number * 80f);
                var soil = Group(plot, "Soil");
                foreach (var side in new[] { -0.37f, 0.37f })
                    PrefabFactory.Part(soil, "Nature/crops_dirtRow", new Vector3(0f, 0.04f, side), new Vector3(1.5f, 2.6f, 1.2f));
                var view = plot.gameObject.AddComponent<PlotView>();
                view.Configure(soil.gameObject, wild.gameObject, crops);
                plots.Add(view);
            }

            var yard = Group(farm, "Yard");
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
            result.Configure(plots.ToArray(), spot, sign, EstateBuilder.Build(farm, Roofs[index % Roofs.Length], index * 70f, animals));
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
            director.AddComponent<VillageDirector>().Configure(village, rig, daylight, WeatherBuilder.Build(world), tags, document.GetComponent<VillageScreen>(), farmShot, NightBuilder.Build(world, LanternPlaces()));
            director.AddComponent<WorldDirector>().Configure(village, rig, daylight, tags, document.GetComponent<GameScreen>(), crops,
                home: Shot(new Vector3(0f, 1f, 0f), new Vector3(0f, 0.5f, -1f), 25f, 0.1f),
                square: Shot(new Vector3(0f, 0.9f, -3.2f), new Vector3(0f, 0.36f, -1f), 5.4f, 0.14f),
                winner: Shot(new Vector3(0f, 0.9f, -5f), new Vector3(0f, 0.28f, -1f), 4.4f, 0.12f),
                farm: farmShot);
        }

        /// <summary>One beside the house of each farm, behind the plots, and four around the back of the square, so none stands in front of the camera.</summary>
        private static IEnumerable<(Vector3 position, float turn)> LanternPlaces()
        {
            for (var i = 0; i < FarmCount; i++) yield return (Around(i) * new Vector3(3.2f, 0f, FarmDistance + 3.3f), i * 45f + 270f);
            foreach (var slot in new[] { 1.5f, 2.5f, 5.5f, 6.5f }) yield return (Around(slot) * new Vector3(0f, 0f, SquareRadius - 0.6f), slot * 45f + 180f);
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
                Mood(new Vector2(24f, 120f), Rgb(255, 196, 140), 1.7f, Rgb(176, 166, 196), Rgb(238, 190, 150), Rgb(120, 98, 78), 1f),
                Mood(new Vector2(46f, 150f), Rgb(150, 178, 240), 0.55f, Rgb(62, 78, 124), Rgb(52, 66, 104), Rgb(34, 42, 54), 0.2f));
        }

        private static void SetUpGrading(Transform world)
        {
            AssetDatabase.DeleteAsset(MeshFactory.Folder + "Grading.asset");
            var profile = MeshFactory.Save(ScriptableObject.CreateInstance<VolumeProfile>(), "Grading.asset");
            Effect<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
            var colors = Effect<ColorAdjustments>(profile);
            colors.saturation.Override(12f);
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
                var fence = PrefabFactory.Part(parent, "Nature/fence_simple", center + offset, new Vector3(length / count, Random.Range(1.9f, 2.2f), FenceScale), along.eulerAngles.y + Random.Range(-2.5f, 2.5f));
                fence.transform.Rotate(Vector3.right, Random.Range(-3f, 3f), Space.Self);
            }
        }

        private static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        public static Quaternion Around(float slot) => Quaternion.Euler(0f, slot * 360f / FarmCount, 0f);

        private static CameraRig.Shot Shot(Vector3 focus, Vector3 direction, float width, float lift = 0f, float height = 0f) =>
            new CameraRig.Shot { focus = focus, direction = direction, width = width, lift = lift, height = height };

        private static Daylight.Mood Mood(Vector2 sunAngles, Color sun, float intensity, Color sky, Color horizon, Color ground, float exposure) =>
            new Daylight.Mood { sunAngles = sunAngles, sun = sun, sunIntensity = intensity, sky = sky, horizon = horizon, ground = ground, exposure = exposure };

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
    }
}
