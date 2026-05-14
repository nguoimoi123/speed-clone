#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;

namespace SpeedClone.EditorTools
{
    public class CatalogAutoRebuilder : AssetPostprocessor
    {
        private const string CarsRoot = "Assets/Modals/";
        private const string MapsRoot = "Assets/Modals/Map/";

        private static bool carRefreshQueued;
        private static bool mapRefreshQueued;

        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            bool shouldRefreshCars = ContainsRelevantCarChange(importedAssets)
                || ContainsRelevantCarChange(deletedAssets)
                || ContainsRelevantCarChange(movedAssets)
                || ContainsRelevantCarChange(movedFromAssetPaths);

            bool shouldRefreshMaps = ContainsRelevantMapChange(importedAssets)
                || ContainsRelevantMapChange(deletedAssets)
                || ContainsRelevantMapChange(movedAssets)
                || ContainsRelevantMapChange(movedFromAssetPaths);

            if (shouldRefreshCars)
            {
                QueueCarRefresh();
            }

            if (shouldRefreshMaps)
            {
                QueueMapRefresh();
            }
        }

        private static bool ContainsRelevantCarChange(IEnumerable<string> assetPaths)
        {
            foreach (string assetPath in assetPaths)
            {
                if (!IsFbx(assetPath))
                {
                    continue;
                }

                if (!assetPath.Replace('\\', '/').StartsWith(CarsRoot, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (assetPath.Replace('\\', '/').StartsWith(MapsRoot, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private static bool ContainsRelevantMapChange(IEnumerable<string> assetPaths)
        {
            foreach (string assetPath in assetPaths)
            {
                string normalized = assetPath.Replace('\\', '/');
                if (IsFbx(normalized) && normalized.StartsWith(MapsRoot, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsFbx(string assetPath)
        {
            return assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);
        }

        private static void QueueCarRefresh()
        {
            if (carRefreshQueued)
            {
                return;
            }

            carRefreshQueued = true;
            EditorApplication.delayCall += RefreshCarsDelayed;
        }

        private static void QueueMapRefresh()
        {
            if (mapRefreshQueued)
            {
                return;
            }

            mapRefreshQueued = true;
            EditorApplication.delayCall += RefreshMapsDelayed;
        }

        private static void RefreshCarsDelayed()
        {
            carRefreshQueued = false;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                QueueCarRefresh();
                return;
            }

            CarCatalogBuilder.RefreshCarCatalog();
        }

        private static void RefreshMapsDelayed()
        {
            mapRefreshQueued = false;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                QueueMapRefresh();
                return;
            }

            MapCatalogBuilder.RefreshMapCatalog();
        }
    }
}
#endif
