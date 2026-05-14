#if UNITY_EDITOR
using System.IO;
using SpeedClone.Cameras;
using SpeedClone.Input;
using SpeedClone.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpeedClone.EditorTools
{
    [InitializeOnLoad]
    public static class IntroTestSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/IntroTestScene.unity";

        static IntroTestSceneBuilder()
        {
            EditorApplication.delayCall += EnsureIntroTestSceneExists;
        }

        [MenuItem("Speed Clone/Build Intro Test Scene")]
        public static void BuildIntroTestSceneMenu()
        {
            BuildIntroTestScene();
            Debug.Log("[SpeedClone] IntroTestScene is ready.");
        }

        private static void EnsureIntroTestSceneExists()
        {
            if (Application.isPlaying || EditorApplication.isCompiling || File.Exists(ScenePath))
            {
                return;
            }

            BuildIntroTestScene();
        }

        private static void BuildIntroTestScene()
        {
            EnsureFolder("Assets", "Scenes");

            Scene previouslyActiveScene = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(scene);

            GameObject lightObject = new GameObject("Directional Light", typeof(Light));
            lightObject.transform.rotation = Quaternion.Euler(38f, -28f, 0f);
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;

            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(FollowCameraController), typeof(RaceIntroCameraController));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(-2.5f, 0.4f, 3.4f);
            cameraObject.transform.rotation = Quaternion.Euler(5f, 210f, 0f);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.22f, 0.31f, 0.44f, 1f);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "IntroTestGround";
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(80f, 1f, 80f);
            TryAssignMaterial(ground, "Assets/Materials/Track/Road_Asphalt.mat");

            GameObject playerCar = new GameObject("PlayerCar", typeof(Rigidbody), typeof(BoxCollider), typeof(PlayerInputReader), typeof(CarController), typeof(SelectedCarVisualApplier));
            playerCar.transform.position = new Vector3(0f, 0.5f, 0f);
            playerCar.transform.rotation = Quaternion.identity;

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

            SerializedObject carController = new SerializedObject(playerCar.GetComponent<CarController>());
            carController.FindProperty("inputReader").objectReferenceValue = playerCar.GetComponent<PlayerInputReader>();
            carController.FindProperty("visualRoot").objectReferenceValue = visualRoot.transform;
            carController.FindProperty("cameraTarget").objectReferenceValue = cameraTarget.transform;
            carController.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject visualApplier = new SerializedObject(playerCar.GetComponent<SelectedCarVisualApplier>());
            visualApplier.FindProperty("visualRoot").objectReferenceValue = visualRoot.transform;
            visualApplier.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject followCamera = new SerializedObject(cameraObject.GetComponent<FollowCameraController>());
            followCamera.FindProperty("targetCar").objectReferenceValue = playerCar.GetComponent<CarController>();
            followCamera.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject introCamera = new SerializedObject(cameraObject.GetComponent<RaceIntroCameraController>());
            introCamera.FindProperty("playOnStart").boolValue = true;
            introCamera.FindProperty("previewTargetCar").objectReferenceValue = playerCar.GetComponent<CarController>();
            introCamera.FindProperty("introDuration").floatValue = 3.2f;
            introCamera.FindProperty("introFov").floatValue = 56f;
            introCamera.FindProperty("shotAOffset").vector3Value = new Vector3(-3.2f, 0.14f, 2.8f);
            introCamera.FindProperty("shotBOffset").vector3Value = new Vector3(2.2f, 0.12f, 1.6f);
            introCamera.FindProperty("shotCOffset").vector3Value = new Vector3(0f, 0.18f, -3.1f);
            introCamera.FindProperty("shotDOffset").vector3Value = new Vector3(0f, 0.23f, -3.45f);
            introCamera.FindProperty("lookHeight").floatValue = 0.08f;
            introCamera.FindProperty("lookRotationLerp").floatValue = 10f;
            introCamera.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            if (previouslyActiveScene.IsValid() && previouslyActiveScene.isLoaded)
            {
                EditorSceneManager.SetActiveScene(previouslyActiveScene);
            }

            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.Refresh();
        }

        private static void TryAssignMaterial(GameObject target, string materialPath)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            MeshRenderer renderer = target.GetComponent<MeshRenderer>();
            if (material != null && renderer != null)
            {
                renderer.sharedMaterial = material;
            }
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
