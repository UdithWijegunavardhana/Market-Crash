using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace MarketCrash.EditorTools
{
    /// <summary>
    /// Takes the pictures for the UI: crops, shop items, weather and symbols, all made of the game's own models. Each
    /// gets a dark outline. The styles in Icons.uss refer to them by file name.
    /// </summary>
    public static partial class IconBuilder
    {
        private const string Folder = "Assets/MarketCrash/UI/Icons/";
        private const string StyleSheet = "Assets/MarketCrash/UI/Icons.uss";
        private const int PhotoSize = 512;
        private const int IconSize = 256;
        private const int OutlineWidth = 9;
        private const float Margin = 1.12f;

        private static readonly Color Outline = Rgb(74, 42, 24);
        private static readonly Color Gold = Rgb(255, 196, 40);
        private static readonly Color DeepGold = Rgb(240, 150, 24);
        private static readonly Color Cream = Rgb(255, 246, 222);
        private static readonly Color Sky = Rgb(70, 160, 236);
        private static readonly Color Leaf = Rgb(104, 184, 56);
        private static readonly Quaternion ThreeQuarter = Quaternion.Euler(22f, 208f, 0f);
        private static readonly Quaternion Front = Quaternion.identity;

        [MenuItem("Market Crash/Rebuild Icons")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var camera = SetUpStudio();
            Directory.CreateDirectory(Folder);
            foreach (var (name, view, build) in Subjects())
            {
                var subject = new GameObject(name);
                build(subject.transform);
                Photograph(camera, subject, view, Folder + name + ".png");
                Object.DestroyImmediate(subject);
            }
            AssetDatabase.ImportAsset(StyleSheet, ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Puts the model behind the picture of a crop into the scene, about one meter in size.</summary>
        public static void Place(string subject, Transform parent) => Subjects().First(entry => entry.name == subject).build(parent);

        private static IEnumerable<(string name, Quaternion view, Action<Transform> build)> Subjects()
        {
            yield return ("beans", Front, Beans);
            yield return ("carrot", Front, Carrot);
            yield return ("rice", Front, Rice);
            yield return ("tomato", ThreeQuarter, root => Model(root, "Food/food_ingredient_tomato", Vector3.zero));
            yield return ("chili", Front, Chili);
            yield return ("pumpkin", Quaternion.Euler(16f, 0f, 0f), Pumpkin);

            yield return ("potato", Front, Potato);
            yield return ("cabbage", Quaternion.Euler(20f, 0f, 0f), Cabbage);
            yield return ("corn", Front, Corn);
            yield return ("strawberry", Front, Strawberry);
            yield return ("eggplant", Front, Eggplant);
            yield return ("watermelon", Front, Watermelon);
            yield return ("tired", Quaternion.Euler(10f, 0f, 0f), TiredSoil);
            yield return ("star", Front, Star);
            yield return ("order", Front, Order);

            yield return ("land", ThreeQuarter, Land);
            yield return ("house", ThreeQuarter, root => Model(root, "Village/building_home_A_red", Vector3.zero));
            yield return ("tools", ThreeQuarter, root => Model(root, "Village/wheelbarrow", new Vector3(0f, 60f, 0f)));
            yield return ("barn", ThreeQuarter, root => EstateBuilder.Barn(root, 1, 1f).SetActive(true));
            yield return ("hen", Quaternion.Euler(10f, 222f, 0f), root => Prefab(root, "hen"));
            yield return ("sheep", Quaternion.Euler(10f, 222f, 0f), root => Prefab(root, "sheep"));
            yield return ("cow", Quaternion.Euler(10f, 222f, 0f), root => Prefab(root, "cow"));

            yield return ("sunny", Front, root => Sun(root, Gold, DeepGold));
            yield return ("heat", Front, root => Sun(root, Rgb(255, 122, 40), Rgb(226, 50, 30)));
            yield return ("cloudy", Front, root => Cloud(root, Color.white));
            yield return ("rain", Front, Rain);
            yield return ("storm", Front, Storm);
            yield return ("snow", Front, Snow);

            yield return ("coin", Quaternion.Euler(0f, 22f, 0f), Coin);
            yield return ("shop", Quaternion.Euler(10f, 0f, 0f), Stall);
            yield return ("basket", ThreeQuarter, root => Model(root, "Food/crate_carrots", Vector3.zero));
            yield return ("seeds", Quaternion.Euler(10f, 0f, 0f), Sprout);
            yield return ("friends", Front, Friends);
            yield return ("deal", Front, Seal);
            yield return ("settings", Front, Gear);
            yield return ("clock", Front, Clock);
            yield return ("trophy", Quaternion.Euler(8f, 0f, 0f), Trophy);
            yield return ("back", Front, root => Arrow(root, 180f));
            yield return ("next", Front, root => Arrow(root, 0f));
            yield return ("close", Front, Cross);
        }

        private static void Beans(Transform root)
        {
            foreach (var (tilt, x) in new[] { (28f, -0.16f), (-4f, 0.12f) })
            {
                var pod = Group(root, new Vector3(x, 0f, x), tilt);
                Shape(pod, Lathe("IconPod", 20, (0f, -0.52f), (0.09f, -0.42f), (0.13f, -0.2f), (0.13f, 0.2f), (0.09f, 0.42f), (0f, 0.52f)), Leaf, Vector3.zero, Vector3.one);
                for (var i = -1; i <= 1; i++) Ball(pod, Rgb(166, 220, 84), new Vector3(0f, i * 0.24f, -0.07f), Vector3.one * 0.22f);
            }
        }

        private static void Chili(Transform root)
        {
            var body = Group(root, Vector3.zero, 38f);
            Shape(body, Lathe("IconChili", 20, (0f, -0.7f), (0.06f, -0.5f), (0.14f, -0.15f), (0.17f, 0.12f), (0.12f, 0.24f), (0f, 0.27f)), Rgb(226, 36, 30), Vector3.zero, Vector3.one);
            Shape(body, Lathe("IconStalk", 12, (0f, 0.2f), (0.13f, 0.21f), (0.04f, 0.32f), (0.035f, 0.5f), (0f, 0.5f)), Leaf, Vector3.zero, Vector3.one);
        }

        private static void Carrot(Transform root)
        {
            var body = Group(root, Vector3.zero, -32f);
            Shape(body, Lathe("IconCarrot", 20, (0f, -0.75f), (0.09f, -0.5f), (0.2f, -0.05f), (0.25f, 0.18f), (0.19f, 0.3f), (0f, 0.33f)), Rgb(255, 132, 28), Vector3.zero, Vector3.one);
            foreach (var y in new[] { -0.32f, -0.04f }) Box(body, Rgb(222, 98, 14), new Vector3(0.03f, y, -0.18f), new Vector3(0.16f, 0.035f, 0.08f), 0f);
            foreach (var tilt in new[] { -30f, 0f, 30f })
                Shape(body, Lathe("IconCarrotLeaf", 14, (0.03f, 0.26f), (0.1f, 0.5f), (0.07f, 0.68f), (0f, 0.76f)), Leaf, Vector3.zero, Vector3.one, tilt);
        }

        private static void Rice(Transform root)
        {
            var straw = Rgb(224, 172, 60);
            var stem = Lathe("IconStraw", 10, (0.035f, -0.62f), (0.03f, 0.2f), (0f, 0.22f));
            foreach (var tilt in new[] { -26f, -13f, 0f, 13f, 26f })
            {
                var stalk = Group(root, new Vector3(0f, 0f, Mathf.Abs(tilt) * 0.004f), tilt);
                Shape(stalk, stem, straw, Vector3.zero, Vector3.one);
                for (var i = 0; i < 6; i++) Ball(stalk, Rgb(255, 216, 104), new Vector3(i % 2 == 0 ? -0.055f : 0.055f, 0.16f + i * 0.085f, -0.03f), new Vector3(0.13f, 0.18f, 0.12f));
            }
            Ball(root, Rgb(196, 70, 52), new Vector3(0f, -0.3f, -0.02f), new Vector3(0.36f, 0.13f, 0.3f));
        }

        private static void Pumpkin(Transform root)
        {
            for (var i = 0; i < 9; i++)
            {
                var way = Quaternion.Euler(0f, i * 40f, 0f) * Vector3.back;
                Ball(root, i % 2 == 0 ? Rgb(255, 146, 34) : Rgb(246, 124, 20), way * 0.27f, new Vector3(0.52f, 0.78f, 0.52f));
            }
            Shape(root, Lathe("IconPumpkinStalk", 10, (0.11f, 0.3f), (0.07f, 0.44f), (0.09f, 0.6f), (0f, 0.6f)), Rgb(98, 150, 52), Vector3.zero, Vector3.one, -10f);
        }

        private static void Land(Transform root)
        {
            foreach (var side in new[] { -0.37f, 0.37f })
            {
                PrefabFactory.Part(root, "Nature/crops_dirtRow", new Vector3(0f, 0f, side), new Vector3(1.3f, 3f, 1.2f));
                foreach (var x in new[] { -0.4f, 0f, 0.4f }) PrefabFactory.Part(root, "Nature/plant_bushSmall", new Vector3(x, 0.2f, side), 1.1f, x * 200f);
            }
        }

        private static void Sun(Transform root, Color face, Color rays)
        {
            Ball(root, face, Vector3.zero, Vector3.one);
            var ray = Lathe("IconRay", 12, (0.16f, 0.6f), (0f, 0.95f));
            for (var i = 0; i < 9; i++) Shape(root, ray, rays, Vector3.zero, Vector3.one, i * 40f);
        }

        private static void Cloud(Transform root, Color color)
        {
            Ball(root, color, new Vector3(0f, 0.12f, 0f), Vector3.one * 0.8f);
            Ball(root, color, new Vector3(0.45f, -0.05f, 0.05f), Vector3.one * 0.55f);
            Ball(root, color, new Vector3(-0.45f, -0.03f, 0.05f), Vector3.one * 0.6f);
            Ball(root, color, new Vector3(0f, -0.14f, 0.08f), new Vector3(1.2f, 0.36f, 0.4f));
        }

        private static void Rain(Transform root)
        {
            Cloud(root, Rgb(206, 220, 234));
            var drop = Lathe("IconDrop", 16, (0f, -0.12f), (0.07f, -0.08f), (0.085f, 0f), (0.04f, 0.12f), (0f, 0.22f));
            foreach (var (x, y) in new[] { (-0.38f, -0.56f), (0f, -0.68f), (0.38f, -0.56f) }) Shape(root, drop, Sky, new Vector3(x, y, 0f), Vector3.one * 1.3f);
        }

        private static void Storm(Transform root)
        {
            Cloud(root, Rgb(122, 138, 166));
            var half = MeshFactory.Extrude("IconBolt", 0.12f, new Vector2(-0.16f, 0f), new Vector2(0.06f, -0.08f), new Vector2(0.16f, 0.42f), new Vector2(-0.02f, 0.42f));
            Shape(root, half, Gold, new Vector3(0.02f, -0.6f, -0.3f), Vector3.one);
            Shape(root, half, Gold, new Vector3(-0.02f, -0.64f, -0.3f), Vector3.one, 180f);
        }

        private static void Snow(Transform root)
        {
            Cloud(root, Rgb(206, 220, 234));
            foreach (var (x, y) in new[] { (-0.42f, -0.55f), (0f, -0.72f), (0.42f, -0.55f) }) Ball(root, Color.white, new Vector3(x, y, 0f), Vector3.one * 0.24f);
        }

        /// <summary>A rolled letter with a wax seal, for a secret promise.</summary>
        private static void Seal(Transform root)
        {
            Box(root, Cream, Vector3.zero, new Vector3(0.8f, 1f, 0.06f), -8f);
            foreach (var (y, width) in new[] { (0.26f, 0.5f), (0.08f, 0.56f), (-0.1f, 0.4f) }) Box(root, Rgb(178, 150, 116), new Vector3(0.02f, y, -0.05f), new Vector3(width, 0.06f, 0.03f), -8f);
            var wax = Group(root, new Vector3(0.24f, -0.32f, -0.08f), 0f);
            Disc(wax, "IconWax", 0.2f, 0.06f, Rgb(214, 44, 40), 0f);
            Disc(wax, "IconWaxMark", 0.1f, 0.08f, Rgb(168, 26, 28), 0f);
        }

        private static void Coin(Transform root)
        {
            var disc = Group(root, Vector3.zero, 0f);
            disc.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Shape(disc, Lathe("IconCoin", 40, (0f, -0.09f), (0.5f, -0.09f), (0.5f, 0.09f), (0.39f, 0.09f), (0.39f, 0.05f), (0f, 0.05f)), Gold, Vector3.zero, Vector3.one);
            Shape(disc, Lathe("IconCoinMark", 4, (0f, 0.04f), (0.24f, 0.04f), (0.2f, 0.1f), (0f, 0.1f)), DeepGold, Vector3.zero, Vector3.one);
        }

        private static void Sprout(Transform root)
        {
            Ball(root, Rgb(134, 84, 50), new Vector3(0f, -0.36f, 0f), new Vector3(0.95f, 0.42f, 0.5f));
            Shape(root, Lathe("IconStem", 12, (0.055f, -0.3f), (0.045f, 0.2f), (0f, 0.22f)), Leaf, Vector3.zero, Vector3.one);
            foreach (var side in new[] { -1f, 1f })
            {
                var leaf = Ball(root, Rgb(128, 208, 66), new Vector3(side * 0.27f, 0.3f, -0.02f), new Vector3(0.62f, 0.32f, 0.16f));
                leaf.localRotation = Quaternion.Euler(0f, 0f, side * 28f);
            }
        }

        private static void Stall(Transform root)
        {
            var wood = Rgb(178, 112, 62);
            foreach (var side in new[] { -0.52f, 0.52f }) Box(root, wood, new Vector3(side, 0f, 0f), new Vector3(0.09f, 1.1f, 0.09f), 0f);
            Box(root, wood, new Vector3(0f, -0.36f, -0.05f), new Vector3(1.24f, 0.42f, 0.4f), 0f);
            for (var i = 0; i < 5; i++)
            {
                var color = i % 2 == 0 ? Rgb(232, 62, 50) : Color.white;
                var x = (i - 2) * 0.27f;
                var cloth = Box(root, color, new Vector3(x, 0.44f, -0.12f), new Vector3(0.27f, 0.08f, 0.62f), 0f);
                cloth.localRotation = Quaternion.Euler(-32f, 0f, 0f);
                Ball(root, color, new Vector3(x, 0.27f, -0.38f), new Vector3(0.27f, 0.24f, 0.08f));
            }
            foreach (var (x, color) in new[] { (-0.36f, Rgb(255, 132, 28)), (0f, Rgb(226, 40, 34)), (0.36f, Rgb(128, 208, 66)) })
                Ball(root, color, new Vector3(x, -0.1f, -0.12f), Vector3.one * 0.3f);
        }

        private static void Friends(Transform root)
        {
            foreach (var (x, z, size, color) in new[] { (0.27f, 0.2f, 0.85f, Sky), (-0.2f, -0.2f, 1f, Rgb(244, 134, 46)) })
            {
                var pawn = Group(root, new Vector3(x, 0f, z), 0f);
                pawn.localScale = Vector3.one * size;
                Shape(pawn, Lathe("IconPawn", 24, (0f, -0.5f), (0.34f, -0.5f), (0.32f, -0.2f), (0.2f, 0f), (0f, 0.04f)), color, Vector3.zero, Vector3.one);
                Ball(pawn, Rgb(255, 214, 170), new Vector3(0f, 0.2f, 0f), Vector3.one * 0.44f);
            }
        }

        private static void Gear(Transform root)
        {
            var steel = Rgb(214, 224, 232);
            var tooth = MeshFactory.Extrude("IconTooth", 0.22f, new Vector2(-0.13f, 0f), new Vector2(0.13f, 0f), new Vector2(0.09f, 0.6f), new Vector2(-0.09f, 0.6f));
            for (var i = 0; i < 8; i++) Shape(root, tooth, steel, Vector3.zero, Vector3.one, i * 45f);
            Disc(root, "IconHub", 0.43f, 0.13f, steel, 0f);
            Disc(root, "IconHole", 0.18f, 0.14f, Outline, 0f);
        }

        private static void Clock(Transform root)
        {
            Disc(root, "IconClockRim", 0.5f, 0.1f, Rgb(232, 84, 60), 0f);
            Disc(root, "IconClockFace", 0.4f, 0.12f, Cream, 0f);
            Box(root, Outline, new Vector3(0f, 0.12f, -0.15f), new Vector3(0.07f, 0.3f, 0.04f), 0f);
            Box(root, Outline, new Vector3(0.08f, -0.02f, -0.15f), new Vector3(0.22f, 0.07f, 0.04f), 0f);
        }

        private static void Trophy(Transform root)
        {
            Shape(root, Lathe("IconCup", 32, (0f, -0.5f), (0.3f, -0.5f), (0.28f, -0.4f), (0.07f, -0.32f), (0.07f, -0.14f), (0.28f, 0f), (0.36f, 0.45f), (0.29f, 0.45f), (0f, 0.3f)), Gold, Vector3.zero, Vector3.one);
            foreach (var side in new[] { -1f, 1f })
            {
                Box(root, DeepGold, new Vector3(side * 0.42f, 0.36f, 0f), new Vector3(0.24f, 0.09f, 0.09f), 0f);
                Box(root, DeepGold, new Vector3(side * 0.42f, 0.2f, 0f), new Vector3(0.09f, 0.34f, 0.09f), side * -24f);
            }
        }

        private static void Arrow(Transform root, float turn)
        {
            var arrow = Group(root, Vector3.zero, turn);
            Shape(arrow, MeshFactory.Extrude("IconArrow", 0.2f, new Vector2(0.45f, 0f), new Vector2(-0.05f, 0.45f), new Vector2(-0.05f, -0.45f)), Cream, Vector3.zero, Vector3.one);
            Box(arrow, Cream, new Vector3(-0.25f, 0f, 0f), new Vector3(0.45f, 0.32f, 0.2f), 0f);
        }

        private static void Cross(Transform root)
        {
            foreach (var turn in new[] { 45f, -45f }) Box(root, Cream, Vector3.zero, new Vector3(1f, 0.26f, 0.2f), turn);
        }

        private static Camera SetUpStudio()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Rgb(236, 240, 255);
            RenderSettings.ambientEquatorColor = Rgb(186, 180, 176);
            RenderSettings.ambientGroundColor = Rgb(140, 118, 104);
            RenderSettings.fog = false;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Rgb(255, 246, 226);
            sun.intensity = 1.25f;

            var camera = new GameObject("Camera").AddComponent<Camera>();
            sun.transform.SetParent(camera.transform, false);
            sun.transform.localRotation = Quaternion.Euler(38f, 28f, 0f);
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.allowHDR = false;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 100f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            return camera;
        }

        private static void Photograph(Camera camera, GameObject subject, Quaternion view, string path)
        {
            camera.transform.rotation = view;
            Frame(camera, subject);
            var dark = Shoot(camera, Color.black);
            var light = Shoot(camera, Color.white);
            var solid = new bool[dark.Length];
            for (var i = 0; i < dark.Length; i++) solid[i] = light[i].g - dark[i].g < 0.5f;
            Save(Outlined(dark, solid), path);
        }

        /// <summary>Centers the subject and leaves room for the outline.</summary>
        private static void Frame(Camera camera, GameObject subject)
        {
            var low = Vector3.positiveInfinity;
            var high = Vector3.negativeInfinity;
            var toCamera = Quaternion.Inverse(camera.transform.rotation);
            foreach (var filter in subject.GetComponentsInChildren<MeshFilter>())
            foreach (var vertex in filter.sharedMesh.vertices)
            {
                var point = toCamera * filter.transform.TransformPoint(vertex);
                low = Vector3.Min(low, point);
                high = Vector3.Max(high, point);
            }
            var center = (low + high) / 2f;
            camera.transform.position = camera.transform.rotation * new Vector3(center.x, center.y, low.z - 5f);
            camera.orthographicSize = Mathf.Max(high.x - low.x, high.y - low.y) / 2f * Margin;
        }

        private static Color[] Shoot(Camera camera, Color background)
        {
            var target = RenderTexture.GetTemporary(PhotoSize, PhotoSize, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.backgroundColor = background;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var photo = new Texture2D(PhotoSize, PhotoSize, TextureFormat.RGBA32, false);
            photo.ReadPixels(new Rect(0f, 0f, PhotoSize, PhotoSize), 0, 0);
            var pixels = photo.GetPixels();
            RenderTexture.active = null;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(photo);
            return pixels;
        }

        private static Color[] Outlined(Color[] photo, bool[] solid)
        {
            var result = new Color[photo.Length];
            for (var y = 0; y < PhotoSize; y++)
            for (var x = 0; x < PhotoSize; x++)
            {
                var i = y * PhotoSize + x;
                if (solid[i]) result[i] = new Color(photo[i].r, photo[i].g, photo[i].b, 1f);
                else if (IsNearSolid(solid, x, y)) result[i] = Outline;
            }
            return result;
        }

        private static bool IsNearSolid(bool[] solid, int x, int y)
        {
            for (var dy = -OutlineWidth; dy <= OutlineWidth; dy++)
            for (var dx = -OutlineWidth; dx <= OutlineWidth; dx++)
            {
                if (dx * dx + dy * dy > OutlineWidth * OutlineWidth) continue;
                var nx = x + dx;
                var ny = y + dy;
                if (nx >= 0 && ny >= 0 && nx < PhotoSize && ny < PhotoSize && solid[ny * PhotoSize + nx]) return true;
            }
            return false;
        }

        /// <summary>Halves the picture, which smooths its edges, and saves it.</summary>
        private static void Save(Color[] pixels, string path)
        {
            var icon = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
            for (var y = 0; y < IconSize; y++)
            for (var x = 0; x < IconSize; x++)
            {
                var sum = Color.clear;
                foreach (var (dx, dy) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) })
                {
                    var pixel = pixels[(y * 2 + dy) * PhotoSize + x * 2 + dx];
                    sum += new Color(pixel.r * pixel.a, pixel.g * pixel.a, pixel.b * pixel.a, pixel.a);
                }
                icon.SetPixel(x, y, sum.a > 0f ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a / 4f) : Color.clear);
            }
            File.WriteAllBytes(path, icon.EncodeToPNG());
            Object.DestroyImmediate(icon);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        private static void Model(Transform root, string path, Vector3 turn)
        {
            var holder = Group(root, Vector3.zero, 0f);
            PrefabFactory.Part(holder, path, Vector3.zero, 1f);
            holder.localRotation = Quaternion.Euler(turn);
        }

        private static void Prefab(Transform root, string name) =>
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/MarketCrash/Prefabs/{name}.prefab"), root);

        private static Transform Group(Transform parent, Vector3 position, float tilt)
        {
            var group = new GameObject("Group").transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            group.localRotation = Quaternion.Euler(0f, 0f, tilt);
            return group;
        }

        private static Transform Shape(Transform parent, Mesh mesh, Color color, Vector3 position, Vector3 scale, float tilt = 0f) =>
            PrefabFactory.Shape(parent, mesh.name, mesh, Paint(color), position, scale, Quaternion.Euler(0f, 0f, tilt)).transform;

        private static Transform Ball(Transform parent, Color color, Vector3 position, Vector3 size) => Primitive(parent, PrimitiveType.Sphere, color, position, size, 0f);

        private static Transform Box(Transform parent, Color color, Vector3 position, Vector3 size, float tilt) => Primitive(parent, PrimitiveType.Cube, color, position, size, tilt);

        private static Transform Primitive(Transform parent, PrimitiveType type, Color color, Vector3 position, Vector3 size, float tilt)
        {
            var part = GameObject.CreatePrimitive(type);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = Paint(color);
            return part.transform;
        }

        /// <summary>A flat cylinder facing the camera.</summary>
        private static void Disc(Transform parent, string name, float radius, float halfDepth, Color color, float tilt)
        {
            var disc = Shape(parent, Lathe(name, 40, (0f, -halfDepth), (radius, -halfDepth), (radius, halfDepth), (0f, halfDepth)), color, Vector3.zero, Vector3.one, tilt);
            disc.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private static Mesh Lathe(string name, int segments, params (float radius, float height)[] profile) =>
            MeshFactory.Lathe(name, segments, Array.ConvertAll(profile, point => new Vector2(point.radius, point.height)));

        private static Material Paint(Color color) => MeshFactory.Paint("Icon-" + ColorUtility.ToHtmlStringRGB(color), color, 0.25f);

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
    }
}
