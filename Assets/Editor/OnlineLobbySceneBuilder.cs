#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using SpeedClone.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpeedClone.EditorTools
{
    [InitializeOnLoad]
    public static class OnlineLobbySceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/OnlineLobbyScene.unity";

        static OnlineLobbySceneBuilder()
        {
            EditorApplication.delayCall += EnsureSceneExists;
        }

        [MenuItem("Speed Clone/Build Online Lobby Scene")]
        public static void BuildSceneMenu()
        {
            BuildScene();
            Debug.Log("[SpeedClone] OnlineLobbyScene is ready.");
        }

        private static void EnsureSceneExists()
        {
            if (Application.isPlaying || EditorApplication.isCompiling)
            {
                return;
            }

            if (!File.Exists(ScenePath))
            {
                BuildScene();
            }
            else
            {
                EnsureBuildSettings();
            }
        }

        private static void BuildScene()
        {
            Scene previousScene = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(scene);

            GameObject root = new GameObject("OnlineLobbyFlow", typeof(OnlineLobbySceneController));

            SerializedObject controller = new SerializedObject(root.GetComponent<OnlineLobbySceneController>());
            controller.FindProperty("loadingSceneName").stringValue = "LoadingScene";
            controller.FindProperty("mainMenuSceneName").stringValue = "MainMenuScene";
            controller.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);

            if (previousScene.IsValid() && previousScene.isLoaded)
            {
                EditorSceneManager.SetActiveScene(previousScene);
            }

            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.Refresh();
            EnsureBuildSettings();
        }

        private static void EnsureBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(scene => scene.path == ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }
    }
}
#endif
