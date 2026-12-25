#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;
using UnityEditor.Build;

namespace Bhabhi.Editor
{
    /// <summary>Changes Unity's generated Android project where there is no player setting: three places in the manifest and one library.</summary>
    internal sealed class ManifestChanges : IPostGenerateGradleAndroidProject
    {
        // The game is offline, but Unity asks for internet access by default. "remove" also covers bundled libraries.
        private const string Permission = "<uses-permission android:name=\"android.permission.INTERNET\"";
        private const string OfflinePermission = Permission + " tools:node=\"remove\"";

        // Switching between gesture and button navigation changes the asset paths. Unless the app says it handles that, Android closes it.
        private const string HandledChanges = "android:configChanges=\"";
        private const string AssetPaths = "assetsPaths|";

        private const string UnityActivity = "android:name=\"com.unity3d.player.UnityPlayerGameActivity\"";
        private const string RotatingActivity = "android:name=\"com.devinder.bhabhitaash.RotatingActivity\"";

        // Google Play in-app updates, used by StoreUpdate.java.
        private const string Libraries = "dependencies {";
        private const string UpdateLibrary = Libraries + "\n    implementation 'com.google.android.play:app-update:2.1.0'";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src/main/AndroidManifest.xml");
            string manifest = File.ReadAllText(file);
            manifest = ReplaceOnce(manifest, Permission, OfflinePermission, file);
            manifest = ReplaceOnce(manifest, HandledChanges, HandledChanges + AssetPaths, file);
            manifest = ReplaceOnce(manifest, UnityActivity, RotatingActivity, file);
            File.WriteAllText(file, manifest);

            string gradle = Path.Combine(path, "build.gradle");
            File.WriteAllText(gradle, ReplaceOnce(File.ReadAllText(gradle), Libraries, UpdateLibrary, gradle));
        }

        /// <summary>Unity may hand over a file that was already changed by the previous build.</summary>
        private static string ReplaceOnce(string manifest, string from, string to, string file)
        {
            if (manifest.Contains(to)) return manifest;
            if (!manifest.Contains(from)) throw new BuildFailedException("Unity no longer writes " + from + "; check " + file);
            return manifest.Replace(from, to);
        }
    }
}
#endif
