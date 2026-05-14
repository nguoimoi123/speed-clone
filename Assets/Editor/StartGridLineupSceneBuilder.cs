#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using SpeedClone.Data;
using SpeedClone.Race;
using SpeedClone.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpeedClone.EditorTools
{
    [InitializeOnLoad]
    public static class StartGridLineupSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/StartGridLineupScene.unity";
        private const string CatalogPath = "Assets/Resources/CarCatalog.asset";

        static StartGridLineupSceneBuilder()
        {
            EditorApplication.delayCall += EnsureSceneExists;
        }

        [MenuItem("Speed Clone/Build Start Grid Lineup Scene")]
        public static void BuildSceneMenu()
        {
            BuildScene();
            Debug.Log("[SpeedClone] StartGridLineupScene is ready.");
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

            Material roadMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Track/Road_Asphalt.mat");
            Material grassMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Track/Grass.mat");
            CarCatalog catalog = AssetDatabase.LoadAssetAtPath<CarCatalog>(CatalogPath);

            CreateDirectionalLight();
            CreatePreviewCamera();
            CreateGround(roadMaterial, grassMaterial);

            int desiredSlots = catalog != null ? Mathf.Max(4, catalog.Cars.Count) : 4;
            StartGridDefinition grid = CreateStartGrid(desiredSlots);
            PopulateCars(catalog, grid);

            EditorSceneManager.SaveScene(scene, ScenePath);

            if (previousScene.IsValid() && previousScene.isLoaded)
            {
                EditorSceneManager.SetActiveScene(previousScene);
            }

            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.Refresh();
            EnsureBuildSettings();
        }

        private static void CreateDirectionalLight()
        {
            GameObject lightObject = new GameObject("Directional Light", typeof(Light));
            lightObject.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.color = new Color(1f, 0.96f, 0.9f);
        }

        private static void CreatePreviewCamera()
        {
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 14.5f, -23f);
            cameraObject.transform.rotation = Quaternion.Euler(28f, 0f, 0f);

            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.76f, 0.88f, 1f);
            camera.fieldOfView = 52f;
        }

        private static void CreateGround(Material roadMaterial, Material grassMaterial)
        {
            GameObject grass = GameObject.CreatePrimitive(PrimitiveType.Cube);
            grass.name = "PreviewField";
            grass.transform.position = new Vector3(0f, -1.5f, 0f);
            grass.transform.localScale = new Vector3(120f, 1.5f, 120f);
            TryAssignMaterial(grass, grassMaterial);

            GameObject road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "StartRoad";
            road.transform.position = new Vector3(0f, 0f, 4f);
            road.transform.localScale = new Vector3(28f, 0.6f, 28f);
            TryAssignMaterial(road, roadMaterial);
        }

        private static StartGridDefinition CreateStartGrid(int desiredSlots)
        {
            GameObject startGridObject = new GameObject("StartGrid", typeof(StartGridDefinition));
            startGridObject.transform.position = Vector3.zero;
            StartGridDefinition definition = startGridObject.GetComponent<StartGridDefinition>();

            int totalSlots = Mathf.Max(4, desiredSlots);
            int maxPerRow = 4;
            int rows = Mathf.Min(2, Mathf.CeilToInt(totalSlots / (float)maxPerRow));
            float columnSpacing = 4.0f;
            float rowSpacing = 5.8f;
            float zFront = 7.5f;

            for (int i = 0; i < totalSlots; i++)
            {
                int row = i / maxPerRow;
                if (row >= rows)
                {
                    break;
                }

                int column = i % maxPerRow;
                int carsInThisRow = Mathf.Min(maxPerRow, totalSlots - row * maxPerRow);
                float xOrigin = -((carsInThisRow - 1) * columnSpacing) * 0.5f;
                float x = xOrigin + column * columnSpacing;
                float z = zFront - row * rowSpacing;

                GameObject spawn = new GameObject($"Spawn_{i + 1:00}");
                spawn.transform.SetParent(startGridObject.transform, false);
                spawn.transform.localPosition = new Vector3(x, 0.5f, z);
                spawn.transform.localRotation = Quaternion.identity;
            }

            definition.AutoCollectSpawnPoints();
            return definition;
        }

        private static void PopulateCars(CarCatalog catalog, StartGridDefinition grid)
        {
            if (catalog == null || catalog.Cars.Count == 0 || grid == null)
            {
                return;
            }

            GameObject carsRoot = new GameObject("PreviewCars");
            int count = Mathf.Min(catalog.Cars.Count, grid.SpawnPointCount);
            for (int i = 0; i < count; i++)
            {
                CarCatalogEntry entry = catalog.GetAt(i);
                Transform spawnPoint = grid.GetSpawnPoint(i);
                if (entry == null || entry.ModelPrefab == null || spawnPoint == null)
                {
                    continue;
                }

                GameObject carRoot = new GameObject(entry.DisplayName);
                carRoot.transform.SetParent(carsRoot.transform, false);
                carRoot.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);

                GameObject visualRoot = new GameObject("VisualRoot");
                visualRoot.transform.SetParent(carRoot.transform, false);

                GameObject visual = PrefabUtility.InstantiatePrefab(entry.ModelPrefab) as GameObject;
                if (visual == null)
                {
                    continue;
                }

                visual.transform.SetParent(visualRoot.transform, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one;

                ImportedCarCleanupUtility.RemoveEditorOnlyChildren(visual);
                ImportedCarCleanupUtility.ApplyStandardCarPresentation(visual, true, entry.SourceAssetPath ?? entry.DisplayName);
                DisableAllColliders(visual);
            }
        }

        private static void DisableAllColliders(GameObject root)
        {
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
            }
        }

        private static void TryAssignMaterial(GameObject target, Material material)
        {
            MeshRenderer renderer = target.GetComponent<MeshRenderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }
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
