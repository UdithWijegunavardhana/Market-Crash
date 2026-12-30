using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;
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
    /// Builds the 3D village in the open scene: the market, eight farms, the countryside, light and
    /// camera. Everything goes under one "World" object, which is replaced on every run.
    /// </summary>
    public static class VillageBuilder
    {
        private const string WorldName = "World";
        private const float PlotSize = 2.3f;
        private const float PlotStray = 0.16f;
        private const int PlotRows = 4;
        private const float YardDepth = 3.4f;
        private const int SoilShapes = 4;
        private const float FenceScale = 1.6f;
        private const float FenceOffset = 0.465f;
        private const int LanternSteps = 24;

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
            var crops = PlantBuilder.Build();
            var world = new GameObject(WorldName).transform;

            var scenery = Group(world, "Scenery");
            SceneryBuilder.Build(scenery);
            BuildMovingParts(world);

            var village = Group(world, "Village").gameObject.AddComponent<Village>();
            var animals = EstateBuilder.BuildAnimals();
            var farms = VillageMap.Farms.Select((place, i) => BuildFarm(village.transform, place, i, crops, animals)).ToArray();
            var (spots, winner) = BuildSpots(village.transform);
            var farmers = PrefabFactory.BuildFarmers();
            village.Configure(farms, farmers, PlayerColors, spots, winner);

            BuildDirector(world, village, farmers, crops);
        }

        private static void BuildMovingParts(Transform world)
        {
            var windmill = VillageMap.Buildings.First(building => building.model.StartsWith("windmill"));
            var mill = SceneryBuilder.Build(world, windmill);
            PrefabUtility.UnpackPrefabInstance(mill, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            mill.GetComponentsInChildren<Transform>().First(t => t.name.Contains("fan")).gameObject.AddComponent<Mover>().Configure(new Vector3(0f, 0f, 25f));

            var clouds = Group(world, "Clouds");
            clouds.gameObject.AddComponent<Mover>().Configure(new Vector3(0f, 0.5f, 0f));
            for (var i = 0; i < 16; i++)
            {
                var cloud = PrefabFactory.Part(clouds, i % 2 == 0 ? "Village/cloud_big" : "Village/cloud_small",
                    Quaternion.Euler(0f, i * 22.5f, 0f) * new Vector3(0f, Random.Range(20f, 30f), Random.Range(80f, 115f)), Random.Range(2.4f, 4f), Random.Range(0f, 360f));
                foreach (var part in cloud.GetComponentsInChildren<Renderer>()) part.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static Farm BuildFarm(Transform parent, VillageMap.Place place, int index, CropCatalog crops, EstateView.AnimalPrefab[] animals)
        {
            var farm = Group(parent, $"Farm {index + 1}");
            farm.SetPositionAndRotation(place.position, place.Rotation);

            var columns = new[] { 0f, 1f, -1f };
            var fallow = MeshFactory.Paint("Fallow", Rgb(148, 150, 84), 0.02f);
            var plots = new List<PlotView>();
            var earth = MeshFactory.Paint("Soil", Color.white, 0.03f, MeshFactory.Mottled("Soil", Rgb(104, 66, 40), Rgb(158, 108, 68), 2f));
            for (var row = 0; row < PlotRows; row++)
            foreach (var column in columns)
            {
                var plot = Group(farm, $"Plot {plots.Count + 1}");
                plot.localPosition = new Vector3(column * 2.5f + Random.Range(-PlotStray, PlotStray), 0.04f, ((PlotRows - 1) / 2f - row) * 2.42f + Random.Range(-PlotStray, PlotStray));
                plot.localRotation = Quaternion.Euler(0f, Random.Range(-5f, 5f), 0f);
                var wild = Group(plot, "Wild");
                var number = plots.Count;
                PrefabFactory.Shape(wild, "Fallow", MeshFactory.Blob($"Fallow{number % 4}", 1.08f, 0.14f, 18, 60 + number % 4), fallow, Vector3.down * 0.03f, Vector3.one, Quaternion.identity);
                foreach (var weed in Enumerable.Range(0, 5))
                    PrefabFactory.Part(wild, weed == 0 ? "Nature/grass_leafs" : "Nature/grass", Quaternion.Euler(0f, number * 47f + weed * 137f, 0f) * new Vector3(0f, -0.04f, 0.25f + weed * 0.14f), 1.1f + weed % 3 * 0.2f, number * 80f);
                var soil = Group(plot, "Soil");
                var bed = PrefabFactory.Shape(soil, "Bed", MeshFactory.SoilBed($"SoilBed{number % SoilShapes}", PlotSize, 3, 0.1f, number % SoilShapes), earth, Vector3.down * 0.02f, Vector3.one, Quaternion.identity);
                bed.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                var view = plot.gameObject.AddComponent<PlotView>();
                view.Configure(soil.gameObject, wild.gameObject, crops);
                plots.Add(view);
            }

            var yard = Group(farm, "Yard");
            PrefabFactory.Part(yard, "Nature/log_stack", new Vector3(0.9f, 0f, -4.6f - YardDepth), 1.5f, 90f);
            PrefabFactory.Part(yard, "Village/barrel", new Vector3(1.7f, 0f, -4.3f - YardDepth), 2.6f);
            FenceRun(yard, new Vector3(-4.7f, 0f, 3.6f), new Vector3(-5.1f, 0f, -6.4f));
            FenceRun(yard, new Vector3(5.1f, 0f, -6.4f), new Vector3(4.6f, 0f, 2.2f));
            FenceRun(yard, new Vector3(4.6f, 0f, 2.2f), new Vector3(3.6f, 0f, 5.2f));
            foreach (var part in yard.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);

            var spot = Group(farm, "Farmer Spot");
            spot.localPosition = new Vector3(-2.2f, 0f, 6.7f);
            var sign = PrefabFactory.Part(farm, "Nature/sign", new Vector3(0f, 0f, 5.6f), 2.6f);

            var result = farm.gameObject.AddComponent<Farm>();
            result.Configure(plots.ToArray(), spot, sign, EstateBuilder.Build(farm, YardDepth, Roofs[index % Roofs.Length], index * 70f, animals), ProjectsBuilder.Trophy(farm, YardDepth));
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

        private static void BuildDirector(Transform world, Village village, Farmer[] farmers, CropCatalog crops)
        {
            var camera = Object.FindAnyObjectByType<Camera>();
            camera.fieldOfView = 50f;
            camera.farClipPlane = 280f;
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

            var farmShot = Shot(new Vector3(0f, 0f, -1.2f), new Vector3(0f, 0.9f, 1f), 10.4f, height: 11.5f);
            director.AddComponent<VillageDirector>().Configure(village, rig, daylight, WeatherBuilder.Build(world), tags, document.GetComponent<VillageScreen>(), farmShot,
                Shot(new Vector3(0f, 0.7f, -4.1f), new Vector3(0f, 0.5f, -1f), 5.6f, 0.1f), GoodsBuilder.Build(world, crops.Entries.Select(entry => entry.cropId).Where(id => id != Planting.Covered)), CartBuilder.Build(world), ProjectsBuilder.Build(world), TownBuilder.Build(world, tags, farmers, crops), SeasonBuilder.Build(world), NightBuilder.Build(world, LanternPlaces()), LifeBuilder.Build(world), AudioBuilder.Build(world));
            director.AddComponent<WorldDirector>().Configure(village, rig, daylight, tags, document.GetComponent<GameScreen>(), crops,
                home: Shot(new Vector3(0f, 1f, 0f), new Vector3(0f, 0.62f, -1f), 31f, 0.1f),
                square: Shot(new Vector3(0f, 0.9f, -3.2f), new Vector3(0f, 0.36f, -1f), 5.4f, 0.14f),
                winner: Shot(new Vector3(0f, 0.9f, -5f), new Vector3(0f, 0.28f, -1f), 4.4f, 0.12f),
                farm: farmShot);
        }

        /// <summary>One beside the house of each farm, behind the plots, and the rest along the roads.</summary>
        private static IEnumerable<(Vector3 position, float turn)> LanternPlaces()
        {
            foreach (var farm in VillageMap.Farms) yield return (farm.At(-3.2f, -3.3f - YardDepth), farm.turn + 90f);
            foreach (var road in VillageMap.Roads.Where(road => road.path.Count > 2 * LanternSteps))
            for (var i = LanternSteps / 2; i < road.path.Count - 1; i += LanternSteps)
            {
                var along = Quaternion.LookRotation(road.path[i + 1] - road.path[i]);
                var beside = road.path[i] + along * Vector3.right * (road.width / 2f + 0.5f);
                if (VillageMap.Gap(beside) > 0.2f && !VillageMap.BlocksView(beside) && beside.magnitude < VillageMap.FlatRadius) yield return (beside, along.eulerAngles.y - 90f);
            }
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
            RenderSettings.fogStartDistance = 85f;
            RenderSettings.fogEndDistance = 250f;

            daylight.Configure(sun,
                Mood(new Vector2(42f, 28f), Rgb(255, 236, 204), 1.5f, Rgb(150, 190, 226), Rgb(196, 214, 214), Rgb(112, 122, 86), 1.15f),
                Mood(new Vector2(56f, 150f), Rgb(255, 244, 222), 1.45f, Rgb(150, 196, 236), Rgb(190, 216, 226), Rgb(120, 128, 90), 1.25f),
                Mood(new Vector2(24f, 120f), Rgb(255, 196, 140), 1.7f, Rgb(176, 166, 196), Rgb(238, 190, 150), Rgb(120, 98, 78), 1f),
                Mood(new Vector2(46f, 150f), Rgb(164, 190, 246), 0.95f, Rgb(92, 112, 170), Rgb(78, 96, 142), Rgb(52, 62, 78), 0.24f));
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

        private static CameraRig.Shot Shot(Vector3 focus, Vector3 direction, float width, float lift = 0f, float height = 0f) =>
            new CameraRig.Shot { focus = focus, direction = direction, width = width, lift = lift, height = height };

        private static Daylight.Mood Mood(Vector2 sunAngles, Color sun, float intensity, Color sky, Color horizon, Color ground, float exposure) =>
            new Daylight.Mood { sunAngles = sunAngles, sun = sun, sunIntensity = intensity, sky = sky, horizon = horizon, ground = ground, exposure = exposure };

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
    }
}
