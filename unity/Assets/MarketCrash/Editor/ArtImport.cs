using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MarketCrash.EditorTools
{
    /// <summary>Import settings for the model packs: our color palette, and only the animations we use.</summary>
    public static class ArtImport
    {
        public const string Art = "Assets/MarketCrash/Art/";
        public const string AnimationSource = Art + "Characters/Rogue.fbx";

        private static readonly Dictionary<string, Color> Palette = new Dictionary<string, Color>
        {
            ["grass"] = Rgb(104, 160, 58),
            ["leafsGreen"] = Rgb(92, 152, 62),
            ["leafsDark"] = Rgb(52, 112, 66),
            ["leafsFall"] = Rgb(236, 118, 32),
            ["wood"] = Rgb(176, 126, 82),
            ["woodDark"] = Rgb(132, 88, 56),
            ["woodBark"] = Rgb(122, 84, 58),
            ["woodBarkDark"] = Rgb(92, 64, 48),
            ["woodInner"] = Rgb(232, 190, 92),
            ["woodBirch"] = Rgb(222, 208, 186),
            ["_defaultMat"] = Rgb(206, 176, 88),
            ["dirt"] = Rgb(126, 84, 54),
            ["dirtDark"] = Rgb(96, 62, 42),
            ["stone"] = Rgb(150, 152, 156),
            ["colorRed"] = Rgb(214, 66, 58),
            ["colorPurple"] = Rgb(150, 92, 190),
            ["colorYellow"] = Rgb(246, 200, 66),
        };

        private static readonly HashSet<string> Leafy = new HashSet<string> { "grass", "leafsGreen", "leafsDark", "leafsFall", "_defaultMat", "colorRed", "colorPurple", "colorYellow" };

        private static readonly string[] Clips = { "Idle", "Walking_A", "Cheer", "Interact", "Sit_Floor_Idle" };

        public static GameObject Model(string path) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(Art + path + ".fbx") ?? throw new FileNotFoundException(Art + path + ".fbx");

        public static AnimationClip Clip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(AnimationSource).OfType<AnimationClip>().First(clip => clip.name == name);

        public static Material Color(string name) => Leafy.Contains(name) ? MeshFactory.Leaf("Palette-" + name, Palette[name]) : MeshFactory.Paint("Palette-" + name, Palette[name]);

        /// <summary>Sets up imported models. Refreshes every palette material, so none keeps a link to an old shader, which shows as pink.</summary>
        public static void Apply()
        {
            foreach (var name in Palette.Keys) Color(name);
            foreach (var path in Directory.GetFiles(Art + "Nature", "*.fbx")) UsePalette(path);
            foreach (var path in Directory.GetFiles(Art + "Characters", "*.fbx")) SetUpCharacter(path);
        }

        private static void UsePalette(string path)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer.GetExternalObjectMap().Count > 0) return;
            foreach (var name in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().Select(m => m.name).ToList())
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), Color(name));
            importer.importAnimation = false;
            importer.SaveAndReimport();
        }

        private static void SetUpCharacter(string path)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (path != AnimationSource)
            {
                if (!importer.importAnimation) return;
                importer.importAnimation = false;
                importer.SaveAndReimport();
                return;
            }
            if (importer.clipAnimations.Length > 0) return;
            var clips = importer.defaultClipAnimations.Where(clip => Clips.Contains(clip.name)).ToArray();
            foreach (var clip in clips) clip.loopTime = true;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
    }
}
