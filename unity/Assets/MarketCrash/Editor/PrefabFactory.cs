using System;
using System.IO;
using System.Linq;
using MarketCrash.Games.Farming;
using MarketCrash.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MarketCrash.EditorTools
{
    /// <summary>Builds the crop and farmer prefabs out of the model packs.</summary>
    public static class PrefabFactory
    {
        private const string Folder = "Assets/MarketCrash/Prefabs/";
        private const float FarmerScale = 0.62f;

        private static readonly string[] HeroGear =
        {
            "Axe", "Shield", "Mug", "Cape", "Hat", "Knife", "Crossbow", "Throwable", "Wand", "Staff", "Spellbook",
        };

        public static CropCatalog BuildCrops()
        {
            var catalog = ScriptableObject.CreateInstance<CropCatalog>();
            catalog.Set(new[]
            {
                Entry(Crops.Beans, 2, Beans),
                Entry(Crops.Carrot, 3, plant => Part(plant, "Nature/crop_carrot", new Vector3(0f, -0.28f, 0f), 1.25f)),
                Entry(Crops.Rice, 3, plant => Part(plant, "Nature/crops_wheatStageB", Vector3.zero, new Vector3(0.95f, 1.6f, 0.95f))),
                Entry(Crops.Tomato, 2, Tomato),
                Entry(Crops.Chili, 2, Chili),
                Entry(Crops.Pumpkin, 1, Pumpkin),
            });
            return MeshFactory.Save(catalog, "CropCatalog.asset");
        }

        public static Farmer[] BuildFarmers()
        {
            var controller = BuildAnimator();
            return new[] { "Rogue", "Barbarian", "Mage" }.Select(name => BuildFarmer(name, controller)).ToArray();
        }

        public static GameObject Part(Transform parent, string model, Vector3 position, float scale, float turn = 0f) =>
            Part(parent, model, position, Vector3.one * scale, turn);

        public static GameObject Part(Transform parent, string model, Vector3 position, Vector3 scale, float turn = 0f)
        {
            var part = (GameObject)PrefabUtility.InstantiatePrefab(ArtImport.Model(model), parent);
            var baseRotation = part.transform.localRotation;
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(0f, turn, 0f) * baseRotation;
            part.transform.localScale = Vector3.Scale(part.transform.localScale, scale);
            return part;
        }

        public static GameObject Shape(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 scale, Quaternion rotation)
        {
            var shape = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localRotation = rotation;
            shape.transform.localScale = scale;
            shape.GetComponent<MeshFilter>().sharedMesh = mesh;
            shape.GetComponent<MeshRenderer>().sharedMaterial = material;
            return shape;
        }

        private static CropCatalog.Entry Entry(string cropId, int plantsPerSide, Action<Transform> build)
        {
            var root = new GameObject(cropId);
            build(root.transform);
            return new CropCatalog.Entry { cropId = cropId, plantsPerSide = plantsPerSide, plant = SavePrefab(root) };
        }

        private static void Beans(Transform plant)
        {
            var pole = MeshFactory.Lathe("Pole", 6, new Vector2(0.02f, 0f), new Vector2(0.015f, 1f), Vector2.up);
            var pod = MeshFactory.Lathe("Pod", 6, Vector2.zero, new Vector2(0.03f, 0.05f), new Vector2(0.03f, 0.2f), new Vector2(0f, 0.25f));
            var podColor = MeshFactory.Paint("BeanPod", new Color(0.62f, 0.8f, 0.3f), 0.25f);
            for (var i = 0; i < 3; i++)
            {
                var around = Quaternion.Euler(0f, i * 120f, 0f);
                Shape(plant, "Pole", pole, ArtImport.Color("wood"), around * new Vector3(0f, 0f, 0.2f), Vector3.one * 1.1f, around * Quaternion.Euler(-11f, 0f, 0f));
                Part(plant, "Nature/plant_bushSmall", new Vector3(0f, 0.08f + i * 0.27f, 0f), 1.15f - i * 0.25f, i * 50f);
                Shape(plant, "Pod", pod, podColor, around * new Vector3(0.05f, 0.75f - i * 0.12f, 0.2f), Vector3.one * 1.3f, around * Quaternion.Euler(165f, 0f, 0f));
            }
        }

        private static void Tomato(Transform plant)
        {
            Part(plant, "Nature/plant_bushDetailed", Vector3.zero, new Vector3(0.85f, 2.1f, 0.85f));
            for (var i = 0; i < 5; i++)
            {
                var place = Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, 0.2f + i % 3 * 0.15f, 0.2f);
                Part(plant, "Food/food_ingredient_tomato", place, 0.24f, i * 40f);
            }
        }

        private static void Chili(Transform plant)
        {
            var chili = MeshFactory.Lathe("Chili", 7, Vector2.zero, new Vector2(0.022f, 0.07f), new Vector2(0.042f, 0.2f), new Vector2(0f, 0.24f));
            var red = MeshFactory.Paint("Chili", new Color(0.82f, 0.08f, 0.08f), 0.55f);
            Part(plant, "Nature/plant_bushLarge", Vector3.zero, new Vector3(1.2f, 1.9f, 1.2f));
            for (var i = 0; i < 7; i++)
            {
                var around = Quaternion.Euler(0f, i * 51f, 0f);
                Shape(plant, "Chili", chili, red, around * new Vector3(0f, 0.16f + i % 3 * 0.11f, 0.23f), Vector3.one * 1.1f, around * Quaternion.Euler(-20f, 0f, 0f));
            }
        }

        private static void Pumpkin(Transform plant)
        {
            Part(plant, "Nature/crop_pumpkin", new Vector3(0.12f, 0.02f, 0.05f), 1.55f);
            Part(plant, "Nature/crop_pumpkin", new Vector3(-0.34f, 0.02f, -0.24f), 0.95f, 70f);
            Part(plant, "Nature/plant_bushSmall", new Vector3(-0.3f, 0f, 0.3f), 1.3f);
            Part(plant, "Nature/plant_bushSmall", new Vector3(0.35f, 0f, -0.38f), 1.2f, 60f);
        }

        private static AnimatorController BuildAnimator()
        {
            var path = MeshFactory.Folder + "Farmer.controller";
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var states = controller.layers[0].stateMachine;
            foreach (var (state, clip) in new[]
                     {
                         (nameof(Farmer.Mood.Idle), "Idle"), ("Walk", "Walking_A"), (nameof(Farmer.Mood.Work), "Interact"),
                         (nameof(Farmer.Mood.Cheer), "Cheer"), (nameof(Farmer.Mood.Sulk), "Sit_Floor_Idle"),
                     })
                states.AddState(state).motion = ArtImport.Clip(clip);
            return controller;
        }

        private static Farmer BuildFarmer(string character, RuntimeAnimatorController controller)
        {
            var root = new GameObject("Farmer-" + character);
            var model = Part(root.transform, "Characters/" + character, Vector3.zero, FarmerScale);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var part in model.GetComponentsInChildren<Transform>(true).ToList())
            {
                if (part != null && HeroGear.Any(gear => part.name.Contains(gear))) UnityEngine.Object.DestroyImmediate(part.gameObject);
            }

            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            var farmer = root.AddComponent<Farmer>();
            farmer.Configure(animator, AddHat(model.transform));
            return SavePrefab(root).GetComponent<Farmer>();
        }

        /// <summary>Straw hat resting on the head. Returns the ribbon, which takes the player's color.</summary>
        private static Renderer AddHat(Transform model)
        {
            var bones = model.GetComponentsInChildren<Transform>();
            var head = bones.First(bone => bone.name == "head");
            var skull = bones.First(bone => bone.name.EndsWith("_Head")).GetComponent<Renderer>().bounds;
            var straw = MeshFactory.Paint("Straw", new Color(0.93f, 0.78f, 0.45f));
            var ribbon = MeshFactory.Paint("Ribbon", Color.white);
            var hatMesh = MeshFactory.Lathe("Hat", 14, new Vector2(0f, 0.02f), new Vector2(0.98f, -0.1f), new Vector2(1f, -0.06f),
                new Vector2(0.56f, 0.06f), new Vector2(0.5f, 0.42f), new Vector2(0.34f, 0.54f), new Vector2(0f, 0.56f));
            var bandMesh = MeshFactory.Lathe("HatBand", 14, new Vector2(0.57f, 0.06f), new Vector2(0.555f, 0.18f), new Vector2(0.5f, 0.18f));

            var width = Mathf.Max(skull.size.x, skull.size.z) * 0.86f;
            var place = new Vector3(skull.center.x, skull.max.y - skull.size.y * 0.22f, skull.center.z);
            var hat = Shape(null, "Hat", hatMesh, straw, place, Vector3.one * width, Quaternion.Euler(-6f, 0f, 0f));
            var band = Shape(hat.transform, "Band", bandMesh, ribbon, Vector3.zero, Vector3.one, Quaternion.identity);
            hat.transform.SetParent(head, true);
            return band.GetComponent<Renderer>();
        }

        private static GameObject SavePrefab(GameObject root)
        {
            Directory.CreateDirectory(Folder);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + root.name + ".prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
