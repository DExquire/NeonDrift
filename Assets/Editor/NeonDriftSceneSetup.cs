using NeonDrift.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NeonDrift.EditorTools
{
    /// <summary>Creates Assets/Scenes/Main.unity (empty scene + Bootstrap) on first import and sets PC player settings.</summary>
    [InitializeOnLoad]
    public static class NeonDriftSceneSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        static NeonDriftSceneSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!System.IO.File.Exists(ScenePath)) CreateScene();
            };
        }

        [MenuItem("NeonDrift/Rebuild Main Scene")]
        public static void CreateScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Bootstrap").AddComponent<Bootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("NeonDrift: Main scene created at " + ScenePath);
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.productName = "Neon Drift";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
        }
    }
}
