#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using SpeedClone.Cameras;
using SpeedClone.Input;
using SpeedClone.Race;
using SpeedClone.UI;
using SpeedClone.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpeedClone.EditorTools
{
    [InitializeOnLoad]
    public static class RaceMapScene2Builder
    {
        private const string ScenePath = "Assets/Scenes/RaceMapScene2.unity";
        private const float RoadWidth = 10f;
        private const float RoadThickness = 1f;
        private const float BarrierHeight = 2.4f;
        private const float BarrierThickness = 1f;
        private const float BarrierOffset = 5.8f;

        private static readonly FieldInfo CheckpointIndexField = typeof(Checkpoint)
            .GetField("checkpointIndex", BindingFlags.NonPublic | BindingFlags.Instance);

        private static readonly Vector3[] TrackPoints =
        {
            new Vector3(-14f, 0f, -46f),
            new Vector3(-14f, 0f, -8f),
            new Vector3(-20f, 0f, -8f),
            new Vector3(-20f, 0f, 6f),
            new Vector3(-14f, 0f, 6f),
            new Vector3(-14f, 0f, 42f),
            new Vector3(0f, 0f, 42f),
            new Vector3(0f, 0f, 20f),
            new Vector3(8f, 0f, 20f),
            new Vector3(8f, 0f, 10f),
            new Vector3(14f, 0f, 10f),
            new Vector3(16f, 0f, 4f),
            new Vector3(18f, 0f, 10f),
            new Vector3(20f, 0f, 2f),
            new Vector3(22f, 0f, 10f),
            new Vector3(24f, 0f, 4f),
            new Vector3(26f, 0f, 10f),
            new Vector3(28f, 0f, 8f),
            new Vector3(28f, 0f, -10f),
            new Vector3(20f, 0f, -10f),
            new Vector3(20f, 0f, -24f),
            new Vector3(10f, 0f, -24f),
            new Vector3(10f, 0f, -48f),
            new Vector3(-14f, 0f, -48f),
            new Vector3(-14f, 0f, -46f)
        };

        static RaceMapScene2Builder()
        {
            EditorApplication.delayCall += EnsureSceneExists;
        }

        [MenuItem("Speed Clone/Build Race Map Scene 2")]
        public static void BuildSceneMenu()
        {
            BuildScene();
            Debug.Log("[SpeedClone] RaceMapScene2 is ready.");
        }

        private static void EnsureSceneExists()
        {
            if (Application.isPlaying || EditorApplication.isCompiling)
            {
                return;
            }

            if (!System.IO.File.Exists(ScenePath))
            {
                BuildScene();
            }
            else
            {
                EnsureBuildSettings();
                MapCatalogBuilder.RefreshMapCatalog();
            }
        }

        private static void BuildScene()
        {
            Scene previousScene = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(scene);

            Material roadMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Track/Road_Asphalt.mat");
            Material barrierRed = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Track/Barrier_Red.mat");
            Material barrierWhite = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Track/Barrier_White.mat");
            Material grassMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Track/Grass.mat");
            Material markingMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Track/Road_Marking.mat");

            CreateDirectionalLight();
            CreateTrack(roadMaterial, barrierRed, barrierWhite, grassMaterial, markingMaterial, out Transform startAnchor);
            CarController playerCar = CreatePlayerCar(startAnchor);
            RaceManager raceManager = CreateRaceManager(playerCar);
            CreateCameraRig(playerCar, raceManager);

            EditorSceneManager.SaveScene(scene, ScenePath);

            if (previousScene.IsValid() && previousScene.isLoaded)
            {
                EditorSceneManager.SetActiveScene(previousScene);
            }

            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.Refresh();
            EnsureBuildSettings();
            MapCatalogBuilder.RefreshMapCatalog();
        }

        private static void CreateDirectionalLight()
        {
            GameObject lightObject = new GameObject("Directional Light", typeof(Light));
            lightObject.transform.rotation = Quaternion.Euler(42f, -30f, 0f);
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.22f;
            light.color = new Color(1f, 0.96f, 0.9f);
        }

        private static void CreateTrack(Material roadMaterial, Material barrierRed, Material barrierWhite, Material grassMaterial, Material markingMaterial, out Transform startAnchor)
        {
            GameObject trackRoot = new GameObject("TrackRoot");
            Transform roadRoot = new GameObject("RoadSegments").transform;
            roadRoot.SetParent(trackRoot.transform, false);

            Transform barrierRoot = new GameObject("BarrierSegments").transform;
            barrierRoot.SetParent(trackRoot.transform, false);

            Transform checkpointRoot = new GameObject("CheckpointSegments").transform;
            checkpointRoot.SetParent(trackRoot.transform, false);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.SetParent(trackRoot.transform, false);
            ground.transform.position = new Vector3(4f, -1.25f, -2f);
            ground.transform.localScale = new Vector3(120f, 1.5f, 128f);
            TryAssignMaterial(ground, grassMaterial);

            startAnchor = new GameObject("StartAnchor").transform;
            startAnchor.SetParent(trackRoot.transform, false);

            int checkpointCounter = 0;
            int[] checkpointSegmentIndices = { 0, 5, 9, 14, 19 };

            for (int i = 0; i < TrackPoints.Length - 1; i++)
            {
                Vector3 from = TrackPoints[i];
                Vector3 to = TrackPoints[i + 1];
                Vector3 center = (from + to) * 0.5f;
                Vector3 delta = to - from;
                float length = delta.magnitude;
                if (length <= 0.01f)
                {
                    continue;
                }

                Quaternion rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
                Vector3 right = rotation * Vector3.right;

                GameObject road = GameObject.CreatePrimitive(PrimitiveType.Cube);
                road.name = $"Road_{i:00}";
                road.transform.SetParent(roadRoot, false);
                road.transform.SetPositionAndRotation(center + Vector3.down * 0.05f, rotation);
                road.transform.localScale = new Vector3(RoadWidth, RoadThickness, length);
                TryAssignMaterial(road, roadMaterial);

                GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
                line.name = $"Lane_{i:00}";
                line.transform.SetParent(roadRoot, false);
                line.transform.SetPositionAndRotation(center + Vector3.up * 0.48f, rotation);
                line.transform.localScale = new Vector3(0.28f, 0.02f, Mathf.Max(2f, length - 1.2f));
                TryAssignMaterial(line, markingMaterial);
                DisableCollider(line);

                CreateBarrier($"Barrier_L_{i:00}", barrierRoot, center + right * -BarrierOffset + Vector3.up * 0.85f, rotation, length, i % 2 == 0 ? barrierRed : barrierWhite);
                CreateBarrier($"Barrier_R_{i:00}", barrierRoot, center + right * BarrierOffset + Vector3.up * 0.85f, rotation, length, i % 2 == 0 ? barrierWhite : barrierRed);

                if (i == 0)
                {
                    startAnchor.SetPositionAndRotation(from + delta.normalized * 3f + Vector3.up * 0.5f, rotation);
                    CreateStartLine(roadRoot, from + delta.normalized * 2f, rotation);
                }

                if (System.Array.IndexOf(checkpointSegmentIndices, i) >= 0)
                {
                    CreateCheckpoint(checkpointRoot, checkpointCounter, center, rotation);
                    checkpointCounter++;
                }
            }
        }

        private static void CreateBarrier(string name, Transform parent, Vector3 position, Quaternion rotation, float length, Material material)
        {
            GameObject barrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrier.name = name;
            barrier.transform.SetParent(parent, false);
            barrier.transform.SetPositionAndRotation(position, rotation);
            barrier.transform.localScale = new Vector3(BarrierThickness, BarrierHeight, length + 0.35f);
            TryAssignMaterial(barrier, material);
        }

        private static void CreateStartLine(Transform parent, Vector3 position, Quaternion rotation)
        {
            GameObject startLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
            startLine.name = "StartLine";
            startLine.transform.SetParent(parent, false);
            startLine.transform.SetPositionAndRotation(position + Vector3.up * 0.5f, rotation);
            startLine.transform.localScale = new Vector3(RoadWidth * 0.92f, 0.04f, 1f);
            DisableCollider(startLine);
        }

        private static void CreateCheckpoint(Transform parent, int checkpointIndex, Vector3 center, Quaternion rotation)
        {
            GameObject checkpointObject = new GameObject(checkpointIndex == 0 ? "Checkpoint_0_StartFinish" : $"Checkpoint_{checkpointIndex}", typeof(BoxCollider), typeof(Checkpoint));
            checkpointObject.transform.SetParent(parent, false);
            checkpointObject.transform.SetPositionAndRotation(center + Vector3.up * 1.4f, rotation);

            BoxCollider boxCollider = checkpointObject.GetComponent<BoxCollider>();
            boxCollider.isTrigger = true;
            boxCollider.size = new Vector3(RoadWidth * 0.92f, 3f, 3f);

            Checkpoint checkpoint = checkpointObject.GetComponent<Checkpoint>();
            if (CheckpointIndexField != null)
            {
                CheckpointIndexField.SetValue(checkpoint, checkpointIndex);
            }
            else
            {
                SerializedObject serializedCheckpoint = new SerializedObject(checkpoint);
                serializedCheckpoint.FindProperty("checkpointIndex").intValue = checkpointIndex;
                serializedCheckpoint.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static CarController CreatePlayerCar(Transform startAnchor)
        {
            GameObject playerCar = new GameObject("PlayerCar", typeof(Rigidbody), typeof(BoxCollider), typeof(PlayerInputReader), typeof(CarController), typeof(SelectedCarVisualApplier));
            playerCar.transform.SetPositionAndRotation(startAnchor.position, startAnchor.rotation);

            Rigidbody rigidbody = playerCar.GetComponent<Rigidbody>();
            rigidbody.mass = 1200f;
            rigidbody.linearDamping = 0.05f;
            rigidbody.angularDamping = 2f;
            rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            GameObject cameraTarget = new GameObject("CameraTarget");
            cameraTarget.transform.SetParent(playerCar.transform, false);
            cameraTarget.transform.localPosition = new Vector3(0f, 1.45f, 0f);

            GameObject visualRoot = new GameObject("SelectedCarVisualRoot");
            visualRoot.transform.SetParent(playerCar.transform, false);
            visualRoot.transform.localPosition = Vector3.zero;

            CarController carController = playerCar.GetComponent<CarController>();
            SerializedObject serializedCar = new SerializedObject(carController);
            serializedCar.FindProperty("inputReader").objectReferenceValue = playerCar.GetComponent<PlayerInputReader>();
            serializedCar.FindProperty("visualRoot").objectReferenceValue = visualRoot.transform;
            serializedCar.FindProperty("cameraTarget").objectReferenceValue = cameraTarget.transform;
            serializedCar.ApplyModifiedPropertiesWithoutUndo();

            SelectedCarVisualApplier visualApplier = playerCar.GetComponent<SelectedCarVisualApplier>();
            SerializedObject serializedApplier = new SerializedObject(visualApplier);
            serializedApplier.FindProperty("visualRoot").objectReferenceValue = visualRoot.transform;
            serializedApplier.ApplyModifiedPropertiesWithoutUndo();

            return carController;
        }

        private static RaceManager CreateRaceManager(CarController playerCar)
        {
            GameObject raceManagerObject = new GameObject("RaceManager", typeof(RaceManager));
            RaceManager raceManager = raceManagerObject.GetComponent<RaceManager>();
            SerializedObject serialized = new SerializedObject(raceManager);
            serialized.FindProperty("playerCar").objectReferenceValue = playerCar;
            serialized.FindProperty("totalLaps").intValue = 3;
            serialized.FindProperty("countdownDuration").floatValue = 3f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return raceManager;
        }

        private static void CreateCameraRig(CarController playerCar, RaceManager raceManager)
        {
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(FollowCameraController), typeof(RaceIntroCameraController), typeof(DrivingHud));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 1.4f, -4.2f);
            cameraObject.transform.rotation = Quaternion.Euler(10f, 0f, 0f);

            Camera camera = cameraObject.GetComponent<Camera>();
            camera.fieldOfView = 74f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.76f, 0.88f, 1f);

            SerializedObject followSerialized = new SerializedObject(cameraObject.GetComponent<FollowCameraController>());
            followSerialized.FindProperty("targetCar").objectReferenceValue = playerCar;
            followSerialized.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject hudSerialized = new SerializedObject(cameraObject.GetComponent<DrivingHud>());
            hudSerialized.FindProperty("targetCar").objectReferenceValue = playerCar;
            hudSerialized.FindProperty("raceManager").objectReferenceValue = raceManager;
            hudSerialized.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject introSerialized = new SerializedObject(cameraObject.GetComponent<RaceIntroCameraController>());
            introSerialized.FindProperty("playOnStart").boolValue = false;
            introSerialized.FindProperty("previewTargetCar").objectReferenceValue = playerCar;
            introSerialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void TryAssignMaterial(GameObject target, Material material)
        {
            MeshRenderer renderer = target.GetComponent<MeshRenderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        private static void DisableCollider(GameObject target)
        {
            Collider collider = target.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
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
