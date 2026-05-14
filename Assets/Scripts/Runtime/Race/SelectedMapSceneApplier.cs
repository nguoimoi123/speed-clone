using System.Reflection;
using SpeedClone.Core;
using SpeedClone.Data;
using SpeedClone.Vehicle;
using UnityEngine.SceneManagement;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace SpeedClone.Race
{
    [ExecuteAlways]
    public class SelectedMapSceneApplier : MonoBehaviour
    {
        [SerializeField] private MapCatalog mapCatalog;
        [SerializeField] private string fallbackMapId = "map_1_1";
        [SerializeField] private Transform importedTrackRoot;
        [SerializeField] private bool suppressTemplateTrack = true;
        [SerializeField] private bool placeMapInSceneForEditing = true;
        [SerializeField] private bool saveSceneAfterPlacingMap = true;
        [SerializeField] private bool preferScenePlacedMap = true;
        [SerializeField] private bool buildProceduralRaceTrack = true;
        [SerializeField] private bool rebuildProceduralTrackInEditor = true;

        private static readonly string[] TemplateTrackNamePrefixes =
        {
            "Road_",
            "Lane_",
            "Barrier_",
            "Grass_",
            "Curb_",
            "Edge_",
            "StartLine_",
            "StartGate_",
            "CountdownLight_",
            "Checkpoint_"
        };

        private static readonly string[] TemplateTrackExactNames =
        {
            "TrackRoot",
            "TrackVisuals"
        };

        private static readonly FieldInfo CheckpointIndexField = typeof(Checkpoint)
            .GetField("checkpointIndex", BindingFlags.NonPublic | BindingFlags.Instance);

        private static readonly Vector3[] ProceduralTrackPoints =
        {
            new Vector3(-46f, 0f, -30f),
            new Vector3(-46f, 0f, -8f),
            new Vector3(-54f, 0f, -8f),
            new Vector3(-54f, 0f, 6f),
            new Vector3(-46f, 0f, 6f),
            new Vector3(-46f, 0f, 22f),
            new Vector3(-34f, 0f, 22f),
            new Vector3(-34f, 0f, 42f),
            new Vector3(-8f, 0f, 42f),
            new Vector3(-8f, 0f, 18f),
            new Vector3(4f, 0f, 18f),
            new Vector3(12f, 0f, 12f),
            new Vector3(18f, 0f, 18f),
            new Vector3(20f, 0f, 28f),
            new Vector3(24f, 0f, 12f),
            new Vector3(28f, 0f, 30f),
            new Vector3(32f, 0f, 10f),
            new Vector3(36f, 0f, 26f),
            new Vector3(42f, 0f, 18f),
            new Vector3(50f, 0f, 18f),
            new Vector3(50f, 0f, 24f),
            new Vector3(58f, 0f, 24f),
            new Vector3(58f, 0f, 4f),
            new Vector3(62f, 0f, 4f),
            new Vector3(62f, 0f, -10f),
            new Vector3(74f, 0f, -10f),
            new Vector3(80f, 0f, -18f),
            new Vector3(74f, 0f, -26f),
            new Vector3(56f, 0f, -26f),
            new Vector3(48f, 0f, -34f),
            new Vector3(18f, 0f, -34f),
            new Vector3(10f, 0f, -40f),
            new Vector3(-12f, 0f, -40f),
            new Vector3(-20f, 0f, -30f),
            new Vector3(-46f, 0f, -30f)
        };

        private void OnEnable()
        {
            if (!gameObject.scene.IsValid() || !gameObject.scene.isLoaded)
            {
                return;
            }

            if (mapCatalog == null)
            {
                mapCatalog = Resources.Load<MapCatalog>("MapCatalog");
            }

            if (importedTrackRoot == null)
            {
                Transform existing = transform.Find("ImportedTrackRoot");
                if (existing != null)
                {
                    importedTrackRoot = existing;
                }
            }

            if (importedTrackRoot == null)
            {
                GameObject root = new GameObject("ImportedTrackRoot");
                root.transform.SetParent(transform, false);
                importedTrackRoot = root.transform;
            }

            if (!Application.isPlaying)
            {
#if UNITY_EDITOR
                if (buildProceduralRaceTrack)
                {
                    EnsureAuthoringProceduralTrackPlaced();
                    return;
                }

                EnsureAuthoringMapPlaced();
#endif
                return;
            }

            ApplySelectedMap();
        }

        public void ApplySelectedMap()
        {
            if (!gameObject.scene.IsValid() || !gameObject.scene.isLoaded)
            {
                return;
            }

            if (suppressTemplateTrack)
            {
                SuppressTemplateTrackRoots();
            }

            if (buildProceduralRaceTrack)
            {
                EnsureProceduralTrackPlaced();
                return;
            }

            if (mapCatalog == null || mapCatalog.Maps.Count == 0)
            {
                return;
            }

            if (preferScenePlacedMap && importedTrackRoot.childCount > 0)
            {
                return;
            }

            MapCatalogEntry entry = GetTargetMapEntry();
            if (entry == null || entry.MapPrefab == null)
            {
                return;
            }

            InstantiateMapIntoRoot(entry);
        }

        private MapCatalogEntry GetTargetMapEntry()
        {
            while (importedTrackRoot.childCount > 0)
            {
                DestroyImmediate(importedTrackRoot.GetChild(0).gameObject);
            }

            string selectedMapId = string.IsNullOrWhiteSpace(GameFlowState.SelectedMapId)
                ? fallbackMapId
                : GameFlowState.SelectedMapId;

            MapCatalogEntry entry = mapCatalog.GetById(selectedMapId);
            if (entry == null || entry.MapPrefab == null)
            {
                entry = GetFirstImportedMapEntry();
            }

            return entry;
        }

        private void InstantiateMapIntoRoot(MapCatalogEntry entry)
        {
            if (entry == null || entry.MapPrefab == null)
            {
                return;
            }

            GameObject instance = Instantiate(entry.MapPrefab, importedTrackRoot);
            instance.name = entry.DisplayName;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            ImportedCarCleanupUtility.RemoveEditorOnlyChildren(instance);
        }

        private void EnsureProceduralTrackPlaced()
        {
            if (importedTrackRoot == null)
            {
                return;
            }

            Transform existing = importedTrackRoot.Find("ProceduralRaceTrack");
            if (existing != null)
            {
                return;
            }

            ClearImportedTrackRoot();
            BuildProceduralTrack();
        }

        private void ClearImportedTrackRoot()
        {
            for (int i = importedTrackRoot.childCount - 1; i >= 0; i--)
            {
                GameObject child = importedTrackRoot.GetChild(i).gameObject;
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }
        }

        private void BuildProceduralTrack()
        {
            GameObject trackRoot = new GameObject("ProceduralRaceTrack");
            trackRoot.transform.SetParent(importedTrackRoot, false);

            Transform roadRoot = new GameObject("RoadSegments").transform;
            roadRoot.SetParent(trackRoot.transform, false);

            Transform barrierRoot = new GameObject("BarrierSegments").transform;
            barrierRoot.SetParent(trackRoot.transform, false);

            Transform checkpointRoot = new GameObject("CheckpointSegments").transform;
            checkpointRoot.SetParent(trackRoot.transform, false);

            Transform decoRoot = new GameObject("TrackDecor").transform;
            decoRoot.SetParent(trackRoot.transform, false);

            CreateGroundPlane(decoRoot);

            Material roadMaterial = LoadTrackMaterial("Road_Asphalt");
            Material barrierRed = LoadTrackMaterial("Barrier_Red");
            Material barrierWhite = LoadTrackMaterial("Barrier_White");

            const float roadWidth = 12f;
            const float roadThickness = 0.6f;
            const float barrierWidth = 0.8f;
            const float barrierHeight = 1.8f;
            float barrierOffset = roadWidth * 0.55f + barrierWidth * 0.75f;

            int checkpointIndex = 0;
            for (int i = 0; i < ProceduralTrackPoints.Length - 1; i++)
            {
                Vector3 start = ProceduralTrackPoints[i];
                Vector3 end = ProceduralTrackPoints[i + 1];
                Vector3 direction = end - start;
                float length = direction.magnitude;
                if (length < 0.1f)
                {
                    continue;
                }

                Vector3 midpoint = (start + end) * 0.5f;
                Quaternion rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
                Vector3 right = rotation * Vector3.right;

                CreateSegment(
                    $"Road_{i:00}",
                    roadRoot,
                    midpoint + Vector3.down * 0.2f,
                    rotation,
                    new Vector3(roadWidth, roadThickness, length + 3.2f),
                    roadMaterial);

                CreateSegment(
                    $"Barrier_L_{i:00}",
                    barrierRoot,
                    midpoint - right * barrierOffset + Vector3.up * 0.75f,
                    rotation,
                    new Vector3(barrierWidth, barrierHeight, length + 2.8f),
                    i % 2 == 0 ? barrierRed : barrierWhite);

                CreateSegment(
                    $"Barrier_R_{i:00}",
                    barrierRoot,
                    midpoint + right * barrierOffset + Vector3.up * 0.75f,
                    rotation,
                    new Vector3(barrierWidth, barrierHeight, length + 2.8f),
                    i % 2 == 0 ? barrierWhite : barrierRed);

                if (i % 4 == 0)
                {
                    CreateCheckpoint(
                        checkpointRoot,
                        checkpointIndex == 0 ? "Checkpoint_0_StartFinish" : $"Checkpoint_{checkpointIndex}",
                        checkpointIndex,
                        midpoint + Vector3.up * 1.2f,
                        rotation,
                        new Vector3(roadWidth * 0.9f, 3f, 4f));
                    checkpointIndex++;
                }
            }

            if (checkpointRoot.childCount == 0)
            {
                CreateCheckpoint(
                    checkpointRoot,
                    "Checkpoint_0_StartFinish",
                    0,
                    ProceduralTrackPoints[0] + Vector3.up * 1.2f,
                    Quaternion.LookRotation((ProceduralTrackPoints[1] - ProceduralTrackPoints[0]).normalized, Vector3.up),
                    new Vector3(roadWidth * 0.9f, 3f, 4f));
            }
        }

        private void CreateGroundPlane(Transform parent)
        {
            Material grassMaterial = LoadTrackMaterial("Grass_Infield");
            CreateSegment(
                "GrassField",
                parent,
                new Vector3(8f, -0.75f, 0f),
                Quaternion.identity,
                new Vector3(180f, 0.6f, 120f),
                grassMaterial);
        }

        private static GameObject CreateSegment(string name, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale, Material material)
        {
            GameObject segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
            segment.name = name;
            segment.transform.SetParent(parent, false);
            segment.transform.localPosition = position;
            segment.transform.localRotation = rotation;
            segment.transform.localScale = scale;

            MeshRenderer renderer = segment.GetComponent<MeshRenderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            return segment;
        }

        private static void CreateCheckpoint(Transform parent, string name, int checkpointIndex, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            GameObject checkpointObject = new GameObject(name);
            checkpointObject.transform.SetParent(parent, false);
            checkpointObject.transform.localPosition = position;
            checkpointObject.transform.localRotation = rotation;
            checkpointObject.transform.localScale = scale;

            BoxCollider collider = checkpointObject.AddComponent<BoxCollider>();
            collider.isTrigger = true;

            Checkpoint checkpoint = checkpointObject.AddComponent<Checkpoint>();
            if (CheckpointIndexField != null)
            {
                CheckpointIndexField.SetValue(checkpoint, checkpointIndex);
            }
        }

        private static Material LoadTrackMaterial(string materialName)
        {
#if UNITY_EDITOR
            return AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/Track/{materialName}.mat");
#else
            return null;
#endif
        }

#if UNITY_EDITOR
        private void EnsureAuthoringProceduralTrackPlaced()
        {
            if (!gameObject.scene.IsValid() || !gameObject.scene.isLoaded || Application.isPlaying || importedTrackRoot == null)
            {
                return;
            }

            if (suppressTemplateTrack)
            {
                SuppressTemplateTrackRoots();
            }

            Transform existing = importedTrackRoot.Find("ProceduralRaceTrack");
            if (existing != null && !rebuildProceduralTrackInEditor)
            {
                return;
            }

            ClearImportedTrackRoot();
            BuildProceduralTrack();
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
            if (saveSceneAfterPlacingMap)
            {
                EditorSceneManager.SaveScene(gameObject.scene);
            }
        }

        private void EnsureAuthoringMapPlaced()
        {
            if (!gameObject.scene.IsValid() || !gameObject.scene.isLoaded)
            {
                return;
            }

            if (Application.isPlaying || !placeMapInSceneForEditing || importedTrackRoot == null)
            {
                return;
            }

            if (suppressTemplateTrack)
            {
                SuppressTemplateTrackRoots();
            }

            if (importedTrackRoot.childCount > 0)
            {
                return;
            }

            MapCatalogEntry entry = GetTargetMapEntry();
            if (entry == null || entry.MapPrefab == null)
            {
                return;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(entry.MapPrefab, gameObject.scene);
            instance.name = entry.DisplayName;
            instance.transform.SetParent(importedTrackRoot, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            ImportedCarCleanupUtility.RemoveEditorOnlyChildren(instance);

            EditorSceneManager.MarkSceneDirty(gameObject.scene);
            if (saveSceneAfterPlacingMap)
            {
                EditorSceneManager.SaveScene(gameObject.scene);
            }
        }
#endif

        private MapCatalogEntry GetFirstImportedMapEntry()
        {
            for (int i = 0; i < mapCatalog.Maps.Count; i++)
            {
                MapCatalogEntry entry = mapCatalog.GetAt(i);
                if (entry != null && entry.MapPrefab != null)
                {
                    return entry;
                }
            }

            return null;
        }

        private void SuppressTemplateTrackRoots()
        {
            Scene activeScene = gameObject.scene;
            if (!activeScene.IsValid() || !activeScene.isLoaded)
            {
                return;
            }

            GameObject[] roots = activeScene.GetRootGameObjects();
            foreach (GameObject root in roots)
            {
                if (root == null || root == gameObject)
                {
                    continue;
                }

                string rootName = root.name;
                if (MatchesTemplateTrackName(rootName))
                {
                    root.SetActive(false);
                }
            }
        }

        private static bool MatchesTemplateTrackName(string objectName)
        {
            for (int i = 0; i < TemplateTrackExactNames.Length; i++)
            {
                if (objectName == TemplateTrackExactNames[i])
                {
                    return true;
                }
            }

            for (int i = 0; i < TemplateTrackNamePrefixes.Length; i++)
            {
                if (objectName.StartsWith(TemplateTrackNamePrefixes[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
