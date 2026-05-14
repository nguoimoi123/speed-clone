#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpeedClone.Data;
using UnityEditor;
using UnityEngine;

namespace SpeedClone.EditorTools
{
    public static class MapCatalogBuilder
    {
        private const string MapsRoot = "Assets/Modals/Map";
        private const string CatalogAssetPath = "Assets/Resources/MapCatalog.asset";
        private const string TrainingMapId = "training_map";
        private const string TrainingMapName = "Training Map";
        private const string TrainingSceneName = "SampleScene";
        private const string RaceSceneName = "RaceMapScene";
        private const string RaceMap2Id = "race_map_2";
        private const string RaceMap2Name = "Race Map 2";
        private const string RaceMap2SceneName = "RaceMapScene2";

        [MenuItem("Speed Clone/Refresh Map Catalog")]
        public static void RefreshMapCatalogMenu()
        {
            MapCatalog catalog = RefreshMapCatalog();
            Debug.Log($"[SpeedClone] Map catalog refreshed with {catalog.Maps.Count} maps.");
        }

        public static MapCatalog RefreshMapCatalog()
        {
            EnsureFolder("Assets", "Resources");

            MapCatalog catalog = AssetDatabase.LoadAssetAtPath<MapCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<MapCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            SerializedObject serializedCatalog = new SerializedObject(catalog);
            SerializedProperty mapsProperty = serializedCatalog.FindProperty("maps");
            mapsProperty.ClearArray();

            AddTrainingEntry(mapsProperty);
            AddBuiltInRaceMap2Entry(mapsProperty);

            List<string> mapPaths = GetMapAssetPaths();

            for (int i = 0; i < mapPaths.Count; i++)
            {
                GameObject mapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(mapPaths[i]);
                if (mapPrefab == null)
                {
                    continue;
                }

                mapsProperty.InsertArrayElementAtIndex(mapsProperty.arraySize);
                SerializedProperty entryProperty = mapsProperty.GetArrayElementAtIndex(mapsProperty.arraySize - 1);
                entryProperty.FindPropertyRelative("id").stringValue = BuildId(mapPaths[i], i);
                entryProperty.FindPropertyRelative("displayName").stringValue = BuildDisplayName(mapPaths[i], i);
                entryProperty.FindPropertyRelative("sourceAssetPath").stringValue = mapPaths[i];
                entryProperty.FindPropertyRelative("raceSceneName").stringValue = RaceSceneName;
                entryProperty.FindPropertyRelative("mapPrefab").objectReferenceValue = mapPrefab;
            }

            serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return catalog;
        }

        private static List<string> GetMapAssetPaths()
        {
            string absoluteMapRoot = Path.Combine(Application.dataPath, "Modals/Map");
            if (!Directory.Exists(absoluteMapRoot))
            {
                return new List<string>();
            }

            return Directory
                .GetFiles(absoluteMapRoot, "*.fbx", SearchOption.AllDirectories)
                .Select(ToAssetPath)
                .OrderBy(path => path)
                .ToList();
        }

        private static void AddTrainingEntry(SerializedProperty mapsProperty)
        {
            mapsProperty.InsertArrayElementAtIndex(mapsProperty.arraySize);
            SerializedProperty entryProperty = mapsProperty.GetArrayElementAtIndex(mapsProperty.arraySize - 1);
            entryProperty.FindPropertyRelative("id").stringValue = TrainingMapId;
            entryProperty.FindPropertyRelative("displayName").stringValue = TrainingMapName;
            entryProperty.FindPropertyRelative("sourceAssetPath").stringValue = string.Empty;
            entryProperty.FindPropertyRelative("raceSceneName").stringValue = TrainingSceneName;
            entryProperty.FindPropertyRelative("mapPrefab").objectReferenceValue = null;
        }

        private static void AddBuiltInRaceMap2Entry(SerializedProperty mapsProperty)
        {
            mapsProperty.InsertArrayElementAtIndex(mapsProperty.arraySize);
            SerializedProperty entryProperty = mapsProperty.GetArrayElementAtIndex(mapsProperty.arraySize - 1);
            entryProperty.FindPropertyRelative("id").stringValue = RaceMap2Id;
            entryProperty.FindPropertyRelative("displayName").stringValue = RaceMap2Name;
            entryProperty.FindPropertyRelative("sourceAssetPath").stringValue = string.Empty;
            entryProperty.FindPropertyRelative("raceSceneName").stringValue = RaceMap2SceneName;
            entryProperty.FindPropertyRelative("mapPrefab").objectReferenceValue = null;
        }

        private static string BuildId(string assetPath, int index)
        {
            string folderName = Path.GetFileName(Path.GetDirectoryName(assetPath) ?? string.Empty);
            return $"map_{index + 1}_{folderName}".ToLowerInvariant();
        }

        private static string BuildDisplayName(string assetPath, int index)
        {
            string folderName = Path.GetFileName(Path.GetDirectoryName(assetPath) ?? string.Empty);
            return $"Map {folderName}";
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
    }
}
#endif
