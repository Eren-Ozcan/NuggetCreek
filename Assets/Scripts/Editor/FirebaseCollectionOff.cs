using System.IO;
using UnityEditor.Android;

namespace NuggetCreek.Editor
{
    /// <summary>
    /// Keeps Firebase's native side from collecting before the first-launch age answer (design
    /// doc 14.2): its content provider starts with the process, ahead of any game code. The game
    /// turns collection on itself once the answer allows it (FirebaseServices.ApplyCollection).
    /// </summary>
    sealed class FirebaseCollectionOff : IPostGenerateGradleAndroidProject
    {
        static readonly string[] Flags = { "firebase_analytics_collection_enabled", "firebase_crashlytics_collection_enabled" };

        public int callbackOrder => 2;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            string manifest = Path.Combine(unityLibraryPath, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifest))
                throw new FileNotFoundException("No unityLibrary manifest to turn early Firebase collection off in.", manifest);
            string text = File.ReadAllText(manifest);
            foreach (string flag in Flags)
            {
                if (text.Contains(flag))
                    continue;
                int end = text.IndexOf("</application>");
                if (end < 0)
                    throw new InvalidDataException("The unityLibrary manifest has no application element.");
                text = text.Insert(end, $"<meta-data android:name=\"{flag}\" android:value=\"false\" />\n  ");
            }
            File.WriteAllText(manifest, text);
        }
    }
}
