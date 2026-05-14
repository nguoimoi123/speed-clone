#if UNITY_EDITOR
using System.Collections.Generic;
using SpeedClone.UI;
using SpeedClone.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpeedClone.EditorTools
{
    public static class RaceFlowSceneBuilder
    {
        private const string CarSelectScenePath = "Assets/Scenes/CarSelectScene.unity";
        private const string LoadingScenePath = "Assets/Scenes/LoadingScene.unity";
        private const string TrainingScenePath = "Assets/Scenes/SampleScene.unity";
        private const string RaceMapScenePath = "Assets/Scenes/RaceMapScene.unity";

        [MenuItem("Speed Clone/Build Car Select Flow")]
        public static void BuildCarSelectFlow()
        {
            CarCatalogBuilder.RefreshCarCatalog();
            MapCatalogBuilder.RefreshMapCatalog();
            BuildCarSelectScene();
            BuildLoadingScene();
            PatchTrainingScene();
            EnsureBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SpeedClone] Car select flow scenes are ready.");
        }

        private static void BuildCarSelectScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject controller = new GameObject("CarSelectionFlow");
            controller.AddComponent<CarSelectionSceneController>();

            EditorSceneManager.SaveScene(scene, CarSelectScenePath);
        }

        private static void BuildLoadingScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject controller = new GameObject("LoadingFlow");
            controller.AddComponent<LoadingSceneController>();

            EditorSceneManager.SaveScene(scene, LoadingScenePath);
        }

        private static void PatchTrainingScene()
        {
            Scene raceScene = EditorSceneManager.OpenScene(TrainingScenePath, OpenSceneMode.Single);
            GameObject playerCar = GameObject.Find("PlayerCar");
            if (playerCar == null)
            {
                Debug.LogWarning("[SpeedClone] PlayerCar not found in SampleScene; skipped race scene patch.");
                return;
            }

            Transform visualRoot = playerCar.transform.Find("SelectedCarVisualRoot");
            if (visualRoot == null)
            {
                GameObject visualRootObject = new GameObject("SelectedCarVisualRoot");
                visualRootObject.transform.SetParent(playerCar.transform, false);
                visualRootObject.transform.localPosition = Vector3.zero;
                visualRootObject.transform.localRotation = Quaternion.identity;
                visualRootObject.transform.localScale = Vector3.one;
                visualRoot = visualRootObject.transform;
            }

            Transform oldVisual = playerCar.transform.Find("PlayerCarVisual");
            if (oldVisual != null)
            {
                oldVisual.gameObject.SetActive(false);
            }

            CarController carController = playerCar.GetComponent<CarController>();
            if (carController != null)
            {
                carController.SetVisualRoot(visualRoot);

                SerializedObject serializedCar = new SerializedObject(carController);
                serializedCar.FindProperty("visualRoot").objectReferenceValue = visualRoot;
                serializedCar.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(carController);
            }

            SelectedCarVisualApplier applier = playerCar.GetComponent<SelectedCarVisualApplier>();
            if (applier == null)
            {
                applier = playerCar.AddComponent<SelectedCarVisualApplier>();
            }

            SerializedObject serializedApplier = new SerializedObject(applier);
            serializedApplier.FindProperty("visualRoot").objectReferenceValue = visualRoot;
            serializedApplier.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(applier);

            EditorSceneManager.MarkSceneDirty(raceScene);
            EditorSceneManager.SaveScene(raceScene);
        }

        private static void EnsureBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            EnsureSceneInBuildSettings(scenes, CarSelectScenePath);
            EnsureSceneInBuildSettings(scenes, LoadingScenePath);
            EnsureSceneInBuildSettings(scenes, TrainingScenePath);
            EnsureSceneInBuildSettings(scenes, RaceMapScenePath);

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureSceneInBuildSettings(List<EditorBuildSettingsScene> scenes, string scenePath)
        {
            if (!scenes.Exists(scene => scene.path == scenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            }
        }
    }
}
#endif
