using System.IO;
using UnityEditor.Android;

namespace NuggetCreek.Editor
{
    /// <summary>
    /// A portrait-only Unity build declares android.hardware.screen.portrait as a required
    /// feature, so Play filters out devices that do not report it (some tablets, Chromebooks).
    /// The game runs fine on them, so the launcher manifest, which has the highest merge
    /// priority, overrides the flag to required="false".
    /// </summary>
    sealed class ScreenFeatureFix : IPostGenerateGradleAndroidProject
    {
        const string Feature =
            "<uses-feature android:name=\"android.hardware.screen.portrait\" android:required=\"false\" tools:replace=\"android:required\" />";

        public int callbackOrder => 2;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            string manifest = Path.Combine(unityLibraryPath, "..", "launcher", "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifest))
                return;
            string text = File.ReadAllText(manifest);
            if (text.Contains("android.hardware.screen.portrait"))
                return;
            if (!text.Contains("xmlns:tools="))
                text = text.Replace("<manifest ", "<manifest xmlns:tools=\"http://schemas.android.com/tools\" ");
            int application = text.IndexOf("<application");
            if (application < 0)
                return;
            File.WriteAllText(manifest, text.Insert(application, Feature + "\n  "));
        }
    }
}
