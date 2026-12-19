#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TigerRush.Editor
{
    /// <summary>
    /// Unity Editor utilities for previewing/baking the city in Edit Mode and building the Windows .exe.
    /// </summary>
    [InitializeOnLoad]
    public static class TigerRushEditorTools
    {
        static TigerRushEditorTools()
        {
            EditorApplication.delayCall += EnsureMainSceneOpenedOnce;
        }

        private static void EnsureMainSceneOpenedOnce()
        {
            if (SessionState.GetBool("TigerRush_OpenedMainScene", false)) return;
            SessionState.SetBool("TigerRush_OpenedMainScene", true);

            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (!Directory.Exists("Assets/TextMesh Pro"))
            {
                string tmpPkg = Path.GetFullPath("Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage");
                if (File.Exists(tmpPkg))
                {
                    AssetDatabase.ImportPackage(tmpPkg, false);
                }
            }

            var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(activeScene.path))
            {
                if (File.Exists("Assets/Scenes/MainCity.unity"))
                {
                    EditorSceneManager.OpenScene("Assets/Scenes/MainCity.unity");
                }
            }
        }

        [MenuItem("Tiger Rush/Open MainCity Scene")]
        public static void OpenMainScene()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/MainCity.unity");
        }

        [MenuItem("Tiger Rush/Preview City In Editor")]
        public static void PreviewCityInEditor()
        {
            GameObject existing = GameObject.Find("EditorCityPreview");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject previewRoot = new GameObject("EditorCityPreview");
            LocationManager loc = previewRoot.AddComponent<LocationManager>();
            loc.InitializeDefaultChennaiLocations();
            SafeZoneManager sz = previewRoot.AddComponent<SafeZoneManager>();
            ChennaiCityBuilder builder = previewRoot.AddComponent<ChennaiCityBuilder>();
            builder.BuildCityIfNeeded(loc, sz);

            Debug.Log("[Tiger Rush] Generated 20-location Chennai City preview + NavMesh in Editor. Remove 'EditorCityPreview' or keep it clean before Play since TigerRushBootstrap generates live at runtime.");
        }

        [MenuItem("Tiger Rush/Clear City Preview")]
        public static void ClearPreview()
        {
            GameObject existing = GameObject.Find("EditorCityPreview");
            if (existing != null)
            {
                Object.DestroyImmediate(existing);
                Debug.Log("[Tiger Rush] Cleared EditorCityPreview.");
            }
        }

        [MenuItem("Tiger Rush/Build Windows x64 Executable")]
        public static void BuildWindowsExecutable()
        {
            string buildDir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "Windows");
            Directory.CreateDirectory(buildDir);
            string exePath = Path.Combine(buildDir, "TigerRush.exe");

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/MainCity.unity" },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log($"[Tiger Rush] Windows build succeeded: {exePath} ({report.summary.totalSize / (1024f * 1024f):F1} MB)");
            }
            else
            {
                Debug.LogError($"[Tiger Rush] Windows build failed: {report.summary.result}");
            }
        }
    }
}
#endif
