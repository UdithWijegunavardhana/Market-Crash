using System;
using System.IO;
using MarketCrash.Net;
using MarketCrash.UI;
using Unity.Notifications;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.EditorTools
{
    /// <summary>
    /// Wires the Lobby scene and the player settings, and builds the game. Safe to run again: it only
    /// adds what is missing. From a terminal, use -batchmode -executeMethod with these method names.
    /// </summary>
    public static class ProjectSetup
    {
        private const string UiFolder = "Assets/MarketCrash/UI/";
        private const string PanelPath = UiFolder + "PanelSettings.asset";
        private const string ScenePath = "Assets/Lobby.unity";
        private const string PhoneAppId = "com.partygames.marketcrash";

        [MenuItem("Market Crash/Set Up Project")]
        public static void SetUp()
        {
            SetUpScene();
            SetUpPlayer();
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetup] Done");
        }

        [MenuItem("Market Crash/Rebuild Village")]
        public static void RebuildVillage()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            WireScreens();
            VillageBuilder.Build();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Market Crash/Build Mac")]
        public static void BuildMac() => Build(BuildTarget.StandaloneOSX, "Builds/MarketCrash.app");

        [MenuItem("Market Crash/Build Android (Development)")]
        public static void BuildAndroid() => Build(BuildTarget.Android, "Builds/MarketCrash.apk");

        /// <summary>Makes an Xcode project. Xcode signs it and puts it on the phone.</summary>
        [MenuItem("Market Crash/Build iOS (Development)")]
        public static void BuildIos() => Build(BuildTarget.iOS, "Builds/iOS");

        private static void Build(BuildTarget target, string path)
        {
            if (EditorUserBuildSettings.activeBuildTarget != target)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(target), target);
            SetUp();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target,
                options = BuildOptions.Development,
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"{target} build: {report.summary.result}, {report.summary.totalErrors} errors");
            Debug.Log($"[ProjectSetup] Built {path}");
        }

        private static void SetUpScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);

            WireScreens();
            if (!VillageBuilder.Exists) VillageBuilder.Build();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void WireScreens()
        {
            FindOrAdd<PartyClient>("Party");
            var document = FindOrAdd<UIDocument>("UI");
            document.panelSettings = LoadOrCreatePanelSettings();
            document.visualTreeAsset = Load<VisualTreeAsset>(UiFolder + "Screens.uxml");
            foreach (var type in new[]
                     {
                         typeof(SafeAreaPadding), typeof(HomeScreen), typeof(LobbyScreen), typeof(GameScreen), typeof(VillageScreen),
                         typeof(ResultsScreen), typeof(TapSounds), typeof(Reminders),
                     })
            {
                if (document.GetComponent(type) == null) document.gameObject.AddComponent(type);
            }
        }

        private static void SetUpPlayer()
        {
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PhoneAppId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, PhoneAppId);
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.Android.forceInternetPermission = true;
            NotificationSettings.iOSSettings.RequestAuthorizationOnAppLaunch = false;
        }

        private static PanelSettings LoadOrCreatePanelSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (settings != null) return settings;

            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Load<ThemeStyleSheet>(UiFolder + "MarketCrash.tss");
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1080, 1920);
            settings.screenMatchMode = PanelScreenMatchMode.Expand;
            AssetDatabase.CreateAsset(settings, PanelPath);
            return settings;
        }

        private static T FindOrAdd<T>(string objectName) where T : Component
        {
            var existing = UnityEngine.Object.FindAnyObjectByType<T>();
            return existing != null ? existing : new GameObject(objectName).AddComponent<T>();
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new InvalidOperationException($"Missing {typeof(T).Name} at {path}");
        }
    }
}
