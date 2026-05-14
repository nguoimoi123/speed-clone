#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpeedClone.Data;
using UnityEditor;
using UnityEngine;

namespace SpeedClone.EditorTools
{
    public static class CarCatalogBuilder
    {
        private const string ModalsRoot = "Assets/Modals";
        private const string ResourcesFolder = "Assets/Resources";
        private const string CatalogAssetPath = "Assets/Resources/CarCatalog.asset";

        [MenuItem("Speed Clone/Refresh Car Catalog")]
        public static void RefreshCarCatalogMenu()
        {
            CarCatalog catalog = RefreshCarCatalog();
            Debug.Log($"[SpeedClone] Car catalog refreshed with {catalog.Cars.Count} cars.");
        }

        public static CarCatalog RefreshCarCatalog()
        {
            EnsureFolder("Assets", "Resources");

            CarCatalog catalog = AssetDatabase.LoadAssetAtPath<CarCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CarCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            SerializedObject serializedCatalog = new SerializedObject(catalog);
            SerializedProperty carsProperty = serializedCatalog.FindProperty("cars");
            carsProperty.ClearArray();

            List<string> modelPaths = Directory
                .GetFiles(Path.Combine(Application.dataPath, "Modals"), "*.fbx", SearchOption.AllDirectories)
                .Select(ToAssetPath)
                .Where(path => !path.Contains("/Map/"))
                .OrderBy(path => path)
                .ToList();

            for (int i = 0; i < modelPaths.Count; i++)
            {
                GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPaths[i]);
                if (modelPrefab == null)
                {
                    continue;
                }

                carsProperty.InsertArrayElementAtIndex(carsProperty.arraySize);
                SerializedProperty entryProperty = carsProperty.GetArrayElementAtIndex(carsProperty.arraySize - 1);
                entryProperty.FindPropertyRelative("id").stringValue = BuildId(modelPaths[i], i);
                entryProperty.FindPropertyRelative("displayName").stringValue = BuildDisplayName(modelPaths[i], i);
                entryProperty.FindPropertyRelative("sourceAssetPath").stringValue = modelPaths[i];
                entryProperty.FindPropertyRelative("modelPrefab").objectReferenceValue = modelPrefab;
                ApplyHandlingPreset(entryProperty.FindPropertyRelative("handling"), i);
                ApplyColor(entryProperty.FindPropertyRelative("nitroColor"), GetNitroColor(i));
                ApplyColor(entryProperty.FindPropertyRelative("driftSmokeColor"), GetDriftColor(i));
            }

            serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return catalog;
        }

        private static string BuildId(string assetPath, int index)
        {
            string folderName = Path.GetFileName(Path.GetDirectoryName(assetPath) ?? string.Empty);
            return $"car_{index + 1}_{folderName}".ToLowerInvariant();
        }

        private static string BuildDisplayName(string assetPath, int index)
        {
            string folderName = Path.GetFileName(Path.GetDirectoryName(assetPath) ?? string.Empty);
            return $"Car {folderName}";
        }

        private static string ToAssetPath(string fullPath)
        {
            return "Assets" + fullPath.Replace(Application.dataPath, string.Empty).Replace("\\", "/");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string target = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(target))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static void ApplyHandlingPreset(SerializedProperty handlingProperty, int index)
        {
            switch (index % 4)
            {
                case 0:
                    SetHandling(
                        handlingProperty, 34f, 11f, 19f, 10.5f, 25f, 112f, 50f, 4.8f, 1.95f, 1.2f, 8f,
                        105f, 18f, 30f, 5f, 10f, 8f, 12f, 8f);
                    break;
                case 1:
                    SetHandling(
                        handlingProperty, 32.5f, 10f, 18f, 10f, 24f, 118f, 54f, 4.2f, 1.45f, 1.35f, 7f,
                        95f, 20f, 28f, 4f, 9f, 7f, 14f, 9f);
                    break;
                case 2:
                    SetHandling(
                        handlingProperty, 35.5f, 10f, 20f, 10f, 24f, 104f, 46f, 5f, 2.1f, 1.15f, 8.5f,
                        90f, 16f, 34f, 5f, 12f, 10f, 11f, 8f);
                    break;
                default:
                    SetHandling(
                        handlingProperty, 37f, 10.5f, 17.5f, 9f, 23f, 98f, 42f, 5.4f, 2.4f, 1.05f, 9f,
                        110f, 15f, 26f, 6f, 9f, 11f, 10f, 7f);
                    break;
            }
        }

        private static void SetHandling(
            SerializedProperty handlingProperty,
            float maxForwardSpeed,
            float maxReverseSpeed,
            float acceleration,
            float reverseAcceleration,
            float brakeForce,
            float steerAngleAtLowSpeed,
            float steerAngleAtHighSpeed,
            float normalLateralGrip,
            float driftLateralGrip,
            float driftSteerMultiplier,
            float minimumDriftSpeed,
            float maxNitro,
            float nitroGainPerSecond,
            float nitroDrainPerSecond,
            float minimumNitroToBoost,
            float nitroAccelerationBonus,
            float nitroTopSpeedBonus,
            float visualDriftLeanAngle,
            float visualLeanSmoothing)
        {
            handlingProperty.FindPropertyRelative("maxForwardSpeed").floatValue = maxForwardSpeed;
            handlingProperty.FindPropertyRelative("maxReverseSpeed").floatValue = maxReverseSpeed;
            handlingProperty.FindPropertyRelative("acceleration").floatValue = acceleration;
            handlingProperty.FindPropertyRelative("reverseAcceleration").floatValue = reverseAcceleration;
            handlingProperty.FindPropertyRelative("brakeForce").floatValue = brakeForce;
            handlingProperty.FindPropertyRelative("steerAngleAtLowSpeed").floatValue = steerAngleAtLowSpeed;
            handlingProperty.FindPropertyRelative("steerAngleAtHighSpeed").floatValue = steerAngleAtHighSpeed;
            handlingProperty.FindPropertyRelative("normalLateralGrip").floatValue = normalLateralGrip;
            handlingProperty.FindPropertyRelative("driftLateralGrip").floatValue = driftLateralGrip;
            handlingProperty.FindPropertyRelative("driftSteerMultiplier").floatValue = driftSteerMultiplier;
            handlingProperty.FindPropertyRelative("minimumDriftSpeed").floatValue = minimumDriftSpeed;
            handlingProperty.FindPropertyRelative("maxNitro").floatValue = maxNitro;
            handlingProperty.FindPropertyRelative("nitroGainPerSecond").floatValue = nitroGainPerSecond;
            handlingProperty.FindPropertyRelative("nitroDrainPerSecond").floatValue = nitroDrainPerSecond;
            handlingProperty.FindPropertyRelative("minimumNitroToBoost").floatValue = minimumNitroToBoost;
            handlingProperty.FindPropertyRelative("nitroAccelerationBonus").floatValue = nitroAccelerationBonus;
            handlingProperty.FindPropertyRelative("nitroTopSpeedBonus").floatValue = nitroTopSpeedBonus;
            handlingProperty.FindPropertyRelative("visualDriftLeanAngle").floatValue = visualDriftLeanAngle;
            handlingProperty.FindPropertyRelative("visualLeanSmoothing").floatValue = visualLeanSmoothing;
        }

        private static void ApplyColor(SerializedProperty colorProperty, Color color)
        {
            colorProperty.colorValue = color;
        }

        private static Color GetNitroColor(int index)
        {
            switch (index % 4)
            {
                case 0: return new Color(0.35f, 0.85f, 1f, 1f);
                case 1: return new Color(1f, 0.55f, 0.22f, 1f);
                case 2: return new Color(0.55f, 1f, 0.42f, 1f);
                default: return new Color(0.9f, 0.42f, 1f, 1f);
            }
        }

        private static Color GetDriftColor(int index)
        {
            switch (index % 4)
            {
                case 0: return new Color(0.82f, 0.9f, 1f, 0.9f);
                case 1: return new Color(1f, 0.88f, 0.76f, 0.9f);
                case 2: return new Color(0.86f, 1f, 0.82f, 0.9f);
                default: return new Color(0.95f, 0.82f, 1f, 0.9f);
            }
        }
    }
}
#endif
