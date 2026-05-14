#if UNITY_EDITOR
using System.IO;
using Fusion;
using SpeedClone.Online;
using SpeedClone.Vehicle;
using UnityEditor;
using UnityEngine;

namespace SpeedClone.Editor
{
    [InitializeOnLoad]
    public static class OnlineNetworkAssetsBootstrap
    {
        private const string PrefabDirectory = "Assets/Resources/Online";
        private const string PrefabPath = PrefabDirectory + "/OnlineCarPlayer.prefab";

        static OnlineNetworkAssetsBootstrap()
        {
            EditorApplication.delayCall += EnsureAssets;
        }

        [MenuItem("Speed Clone/Build Online Network Car Prefab")]
        public static void EnsureAssets()
        {
            if (Application.isPlaying)
            {
                return;
            }

            Directory.CreateDirectory(PrefabDirectory);

            GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            GameObject workingRoot = root != null
                ? PrefabUtility.LoadPrefabContents(PrefabPath)
                : new GameObject("OnlineCarPlayer");
            Rigidbody rigidbody = workingRoot.GetComponent<Rigidbody>();
            if (rigidbody == null)
            {
                rigidbody = workingRoot.AddComponent<Rigidbody>();
            }
            rigidbody.mass = 1200f;
            rigidbody.linearDamping = 0f;
            rigidbody.angularDamping = 0f;
            rigidbody.useGravity = false;
            rigidbody.isKinematic = true;
            rigidbody.interpolation = RigidbodyInterpolation.None;
            rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            EnsureComponent<BoxCollider>(workingRoot);
            EnsureComponent<NetworkObject>(workingRoot);
            EnsureComponent<SpeedClone.Input.PlayerInputReader>(workingRoot);
            EnsureComponent<OnlineCarController>(workingRoot);
            EnsureComponent<CarEffectsController>(workingRoot);
            EnsureComponent<OnlineNetworkCarAvatar>(workingRoot);

            CarController offlineController = workingRoot.GetComponent<CarController>();
            if (offlineController != null)
            {
                Object.DestroyImmediate(offlineController, true);
            }

            NetworkTransform networkTransform = workingRoot.GetComponent<NetworkTransform>();
            if (networkTransform != null)
            {
                Object.DestroyImmediate(networkTransform, true);
            }

            SelectedCarVisualApplier applier = EnsureComponent<SelectedCarVisualApplier>(workingRoot);

            Transform visualRoot = workingRoot.transform.Find("SelectedCarVisualRoot");
            if (visualRoot == null)
            {
                GameObject visualRootObject = new GameObject("SelectedCarVisualRoot");
                visualRootObject.transform.SetParent(workingRoot.transform, false);
                visualRoot = visualRootObject.transform;
            }

            SerializedObject applierSerialized = new SerializedObject(applier);
            applierSerialized.FindProperty("applyOnAwake").boolValue = false;
            applierSerialized.FindProperty("visualRoot").objectReferenceValue = visualRoot;
            applierSerialized.ApplyModifiedPropertiesWithoutUndo();

            if (root != null)
            {
                PrefabUtility.SaveAsPrefabAsset(workingRoot, PrefabPath);
                PrefabUtility.UnloadPrefabContents(workingRoot);
            }
            else
            {
                PrefabUtility.SaveAsPrefabAsset(workingRoot, PrefabPath);
                Object.DestroyImmediate(workingRoot);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static T EnsureComponent<T>(GameObject root) where T : Component
        {
            T component = root.GetComponent<T>();
            if (component == null)
            {
                component = root.AddComponent<T>();
            }

            return component;
        }
    }
}
#endif
