#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;
using UnityEditor.Build;

namespace Bhabhi.Editor
{
    /// <summary>The game is offline, but Unity asks for internet access by default. "remove" also covers bundled libraries.</summary>
    internal sealed class OfflineManifest : IPostGenerateGradleAndroidProject
    {
        private const string Permission = "<uses-permission android:name=\"android.permission.INTERNET\"";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src/main/AndroidManifest.xml");
            string manifest = File.ReadAllText(file);
            if (manifest.Contains(Permission + " tools:node=\"remove\"")) return;
            if (!manifest.Contains(Permission)) throw new BuildFailedException("Unity no longer adds the INTERNET permission this way; check " + file);
            File.WriteAllText(file, manifest.Replace(Permission, Permission + " tools:node=\"remove\""));
        }
    }
}
#endif
