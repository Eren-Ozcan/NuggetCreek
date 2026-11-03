using GooglePlayGames.Editor;
using UnityEditor;
using UnityEngine;

namespace NuggetCreek.Editor
{
    /// <summary>
    /// Writes the Play Games services configuration (manifest meta-data and
    /// PlayGamesSettings.asset) without the plugin's setup window, so it can run in batch mode:
    /// Unity.exe -batchmode -quit -projectPath . -executeMethod NuggetCreek.Editor.PlayGamesSetup.Run
    /// The values are the resources XML from Play Console > Play Games services > Configuration.
    /// The app ID is public: it ships in the APK manifest.
    /// </summary>
    public static class PlayGamesSetup
    {
        const string ResourcesXml =
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
            "<resources>\n" +
            "  <string name=\"app_id\" translatable=\"false\">314132189856</string>\n" +
            "  <string name=\"package_name\" translatable=\"false\">com.yilkgames.nuggetcreek</string>\n" +
            "</resources>\n";

        [MenuItem("Nugget Creek/Android/Apply Play Games Setup")]
        public static void Run()
        {
            // No web client ID: the game only signs in and uses Saved Games, no server auth codes.
            bool ok = GPGSAndroidSetupUI.PerformSetup(
                clientId: null,
                classDirectory: "Assets/GooglePlayGames",
                className: "GPGSIds",
                resourceXmlData: ResourcesXml,
                nearbySvcId: null);
            if (!ok)
            {
                Debug.LogError("[PlayGamesSetup] Play Games setup failed.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[PlayGamesSetup] Play Games setup applied (app id 314132189856).");
        }
    }
}
