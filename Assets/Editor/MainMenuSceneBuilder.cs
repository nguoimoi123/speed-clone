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
    public static class MainMenuSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MainMenuScene.unity";

        static MainMenuSceneBuilder()
        {
            EditorApplication.delayCall += EnsureMainMenuSceneExists;
        }

        [MenuItem("Speed Clone/Build Main Menu Scene")]
        public static void BuildMainMenuSceneMenu()
        {
            BuildMainMenuScene();
            Debug.Log("[SpeedClone] MainMenuScene is ready.");
        }

        private static void EnsureMainMenuSceneExists()
        {
            if (Application.isPlaying || EditorApplication.isCompiling)
            {
                return;
            }

            if (!File.Exists(ScenePath))
            {
                BuildMainMenuScene();
            }
            else
            {
                EnsureBuildSettings();
            }
        }

        private static void BuildMainMenuScene()
        {
            EnsureFolder("Assets", "Scenes");

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(scene);

            GameObject root = new GameObject("MainMenuFlow", typeof(MainMenuSceneController));

            SerializedObject controller = new SerializedObject(root.GetComponent<MainMenuSceneController>());
            controller.FindProperty("offlineSceneName").stringValue = "CarSelectScene";
            controller.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);

            if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
            {
                EditorSceneManager.SetActiveScene(previousActiveScene);
            }

            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.Refresh();
            EnsureBuildSettings();
        }

        private static void EnsureBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;

            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == ScenePath)
                {
                    scenes[i] = new EditorBuildSettingsScene(ScenePath, true);
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureFolder(string parent, string child)
        {
            string target = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(target))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
#endif
