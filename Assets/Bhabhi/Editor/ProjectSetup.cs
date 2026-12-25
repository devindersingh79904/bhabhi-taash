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

        [MenuItem("Bhabhi Taash/Set up project")]
        public static void Run()
        {
            CreatePanel();
            CreatePipeline();
            CreateScene();
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Bhabhi Taash/Build Android APK (test)")]
        public static void BuildApk() => Build(false);

        [MenuItem("Bhabhi Taash/Build Android App Bundle")]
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
            PlayerSettings.productName = "Bhabhi Taash";
            PlayerSettings.bundleVersion = Argument("-buildVersion") ?? PlayerSettings.bundleVersion;
            // Android takes the focus away while it turns the screen and gives it back once the app has drawn. An app that stops drawing without focus never gets it back.
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, config.PackageId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)config.MinSdk;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.Android.bundleVersionCode = Argument("-androidVersionCode") is string code ? int.Parse(code) : config.VersionCode;
            ShowSystemBars();
            PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(2, SplashLogo()) };
            PlayerSettings.SplashScreen.backgroundColor = new Color32(0x07, 0x24, 0x16, 255);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { Icon("Icon") }, IconKind.Any);
#if UNITY_ANDROID
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
            foreach (PlatformIcon icon in icons) icon.SetTextures(Icon("IconBackground"), Icon("IconForeground"), Icon("IconMonochrome"));
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, icons);
#endif
        }

        /// <summary>
        /// A hidden navigation bar slides in over the cards, and Screen.safeArea does not count it. A visible bar is counted,
        /// so the page background runs behind both bars and everything else stays clear of them.
        /// </summary>
        private static void ShowSystemBars()
        {
            const AndroidWindowInsetsType bars = AndroidWindowInsetsType.StatusBars | AndroidWindowInsetsType.NavigationBars;
            PlayerSettings.Android.startInFullscreen = false;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.requestedVisibleInsets = bars;
            PlayerSettings.Android.requestedOverlappingInsets = bars;
            PlayerSettings.Android.systemBarsBehavior = AndroidSystemBarsBehavior.Default;
            PlayerSettings.Android.systemBarsBackground = AndroidSystemBarsBackground.Transparent;
            PlayerSettings.Android.SetInsetsAppearance(AndroidWindowInsetsType.StatusBars, AndroidWindowInsetsAppearance.Light);
            PlayerSettings.Android.SetInsetsAppearance(AndroidWindowInsetsType.NavigationBars, AndroidWindowInsetsAppearance.Light);
        }

        private static Sprite SplashLogo()
        {
            const string path = IconFolder + "Splash.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Texture2D Icon(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(IconFolder + name + ".png");

        private static void Build(bool bundle)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch the platform to Android first (or start Unity with -buildTarget Android).");
            ConfigurePlayer();
            EditorUserBuildSettings.buildAppBundle = bundle;
            Directory.CreateDirectory("Builds");
            try
            {
                if (bundle) UseReleaseKey();
                BuildPlayer(bundle);
            }
            finally
            {
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = PlayerSettings.Android.keyaliasName = string.Empty;
                PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = string.Empty;
            }
        }

        /// <summary>Release bundles must be signed with the upload key, whose details stay out of the project.</summary>
        private static void UseReleaseKey()
        {
            string Need(string name, string argument)
            {
                string value = System.Environment.GetEnvironmentVariable(name);
                if (string.IsNullOrEmpty(value)) value = Argument(argument);
                return value ?? throw new BuildFailedException("Set " + name + " to sign the release bundle (see .env.example).");
            }
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Need("BHABHI_KEYSTORE", "-androidKeystoreName");
            PlayerSettings.Android.keystorePass = Need("BHABHI_KEYSTORE_PASSWORD", "-androidKeystorePass");
            PlayerSettings.Android.keyaliasName = Need("BHABHI_KEY_ALIAS", "-androidKeyaliasName");
            PlayerSettings.Android.keyaliasPass = Need("BHABHI_KEY_PASSWORD", "-androidKeyaliasPass");
        }

        /// <summary>A value from Unity's command line, which is how the GitHub release build passes its settings. Null when absent or empty.</summary>
        private static string Argument(string name)
        {
            string[] all = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(all, name);
            return at < 0 || at + 1 >= all.Length || all[at + 1].Length == 0 ? null : all[at + 1];
        }

        private static void BuildPlayer(bool bundle)
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Select(s => s.path).ToArray(),
                locationPathName = Argument("-customBuildPath") ?? "Builds/bhabhi-taash." + (bundle ? "aab" : "apk"),
                target = BuildTarget.Android,
            });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Android build failed: " + report.summary.result);
        }
    }
}
