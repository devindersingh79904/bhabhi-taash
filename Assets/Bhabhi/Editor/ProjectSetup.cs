using System.IO;
using System.Linq;
using Bhabhi.Core.Config;
using Bhabhi.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Bhabhi.Editor
{
    /// <summary>Creates generated project assets and builds. Run from the menu or with -executeMethod.</summary>
    public static class ProjectSetup
    {
        private const string ScenePath = "Assets/Bhabhi/Main.unity";
        private const string PanelPath = "Assets/Bhabhi/UI/Resources/Panel.asset";
        private const string IconFolder = "Assets/Bhabhi/Icons/";
        private const string PipelineFolder = "Assets/Bhabhi/Rendering";

        [MenuItem("Bhabhi/Set up project")]
        public static void Run()
        {
            CreatePanel();
            CreatePipeline();
            CreateScene();
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Bhabhi/Build Android APK (test)")]
        public static void BuildApk() => Build(false);

        [MenuItem("Bhabhi/Build Android App Bundle")]
        public static void BuildBundle() => Build(true);

        private static void CreatePanel()
        {
            if (AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath) != null) return;
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Bhabhi/UI/Resources/App.tss");
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            AssetDatabase.CreateAsset(panel, PanelPath);
        }

        private static void CreatePipeline()
        {
            string assetPath = PipelineFolder + "/Pipeline.asset";
            if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath) != null) return;
            Directory.CreateDirectory(PipelineFolder);
            var renderer = ScriptableObject.CreateInstance<Renderer2DData>();
            AssetDatabase.CreateAsset(renderer, PipelineFolder + "/Renderer2D.asset");
            UniversalRenderPipelineAsset pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, assetPath);
            GraphicsSettings.defaultRenderPipeline = pipeline;
        }

        private static void CreateScene()
        {
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camera = new GameObject("Camera").AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(0x07, 0x24, 0x16, 255);
                camera.cullingMask = 0;
                camera.orthographic = true;
                camera.gameObject.AddComponent<AudioListener>();
                new GameObject("App").AddComponent<App>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void ConfigurePlayer()
        {
            AppConfig config = AppConfig.Load(".env");
            PlayerSettings.companyName = "Devinder Singh Panesar";
            PlayerSettings.productName = "Bhabhi";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, config.PackageId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)config.MinSdk;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SplashScreen.backgroundColor = new Color32(0x07, 0x24, 0x16, 255);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { Icon("Icon") }, IconKind.Any);
#if UNITY_ANDROID
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
            foreach (PlatformIcon icon in icons) icon.SetTextures(Icon("IconBackground"), Icon("IconForeground"));
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, icons);
#endif
        }

        private static Texture2D Icon(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(IconFolder + name + ".png");

        private static void Build(bool bundle)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch the platform to Android first (or start Unity with -buildTarget Android).");
            ConfigurePlayer();
            EditorUserBuildSettings.buildAppBundle = bundle;
            Directory.CreateDirectory("Builds");
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Select(s => s.path).ToArray(),
                locationPathName = "Builds/bhabhi." + (bundle ? "aab" : "apk"),
                target = BuildTarget.Android,
            });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Android build failed: " + report.summary.result);
        }
    }
}
