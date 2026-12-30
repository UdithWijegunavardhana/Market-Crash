using System;
using System.IO;
using System.Linq;
using MarketCrash.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MarketCrash.EditorTools
{
    /// <summary>Builds the farmer prefabs out of the model packs, and helps the other builders put parts together.</summary>
    public static class PrefabFactory
    {
        private const string Folder = "Assets/MarketCrash/Prefabs/";
        private const float FarmerScale = 0.62f;

        private static readonly string[] HeroGear =
        {
            "Axe", "Shield", "Mug", "Cape", "Hat", "Knife", "Crossbow", "Throwable", "Wand", "Staff", "Spellbook",
        };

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

        /// <summary>A plain block, such as a board or a post.</summary>
        public static void Block(Transform parent, Material paint, Vector3 position, Vector3 size, Quaternion rotation)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(block.GetComponent<Collider>());
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localRotation = rotation;
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = paint;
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

        public static GameObject SavePrefab(GameObject root)
        {
            Directory.CreateDirectory(Folder);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + root.name + ".prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
