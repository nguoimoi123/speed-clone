#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SpeedClone.EditorTools
{
    [InitializeOnLoad]
    internal static class TrackVisualAssetBootstrap
    {
        private const string RootFolder = "Assets/Materials";
        private const string TrackFolder = "Assets/Materials/Track";

        static TrackVisualAssetBootstrap()
        {
            EnsureTrackMaterials();
        }

        [MenuItem("Speed Clone/Generate Track Materials")]
        private static void GenerateTrackMaterialsMenu()
        {
            EnsureTrackMaterials();
            AssetDatabase.Refresh();
            Debug.Log("[SpeedClone] Track materials generated/refreshed.");
        }

        private static void EnsureTrackMaterials()
        {
            EnsureFolder("Assets", "Materials");
            EnsureFolder(RootFolder, "Track");

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (shader == null)
            {
                Debug.LogWarning("[SpeedClone] Could not find a supported shader for track materials.");
                return;
            }

            CreateOrUpdateMaterial("Road_Asphalt", shader, new Color(0.14f, 0.15f, 0.17f), 0f, 0f);
            CreateOrUpdateMaterial("Grass_Infield", shader, new Color(0.20f, 0.46f, 0.18f), 0f, 0f);
            CreateOrUpdateMaterial("Barrier_Red", shader, new Color(0.82f, 0.11f, 0.12f), 0f, 0f);
            CreateOrUpdateMaterial("Barrier_White", shader, new Color(0.93f, 0.93f, 0.91f), 0f, 0f);
            CreateOrUpdateMaterial("StartLine_Black", shader, new Color(0.04f, 0.04f, 0.05f), 0f, 0f);
            CreateOrUpdateMaterial("StartLine_White", shader, new Color(0.95f, 0.95f, 0.95f), 0f, 0f);
            CreateOrUpdateMaterial("Road_Shoulder", shader, new Color(0.60f, 0.14f, 0.12f), 0f, 0f);
            CreateOrUpdateMaterial("Road_Marking", shader, new Color(0.92f, 0.92f, 0.85f), 0f, 0f);
            CreateOrUpdateMaterial("Countdown_Red", shader, new Color(0.90f, 0.18f, 0.15f), 0f, 0.1f);
            CreateOrUpdateMaterial("Countdown_Yellow", shader, new Color(0.94f, 0.72f, 0.16f), 0f, 0.1f);
            CreateOrUpdateMaterial("Countdown_Green", shader, new Color(0.18f, 0.75f, 0.28f), 0f, 0.1f);
            CreateOrUpdateMaterial("Countdown_Off", shader, new Color(0.13f, 0.13f, 0.14f), 0f, 0f);

            AssetDatabase.SaveAssets();
        }

        private static void CreateOrUpdateMaterial(string materialName, Shader shader, Color baseColor, float metallic, float smoothness)
        {
            string path = $"{TrackFolder}/{materialName}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            ApplyColor(material, baseColor);
            ApplyFloatIfPresent(material, "_Metallic", metallic);
            ApplyFloatIfPresent(material, "_Smoothness", smoothness);
            ApplyFloatIfPresent(material, "_Glossiness", smoothness);
            EditorUtility.SetDirty(material);
        }

        private static void ApplyColor(Material material, Color color)
        {
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
        }

        private static void ApplyFloatIfPresent(Material material, string propertyName, float value)
        {
            if (material.HasProperty(propertyName))
            {
                material.SetFloat(propertyName, value);
            }
        }

        private static void EnsureFolder(string parentFolder, string childFolder)
        {
            string fullPath = $"{parentFolder}/{childFolder}";
            if (AssetDatabase.IsValidFolder(fullPath))
            {
                return;
            }

            AssetDatabase.CreateFolder(parentFolder, childFolder);
        }
    }
}
#endif
