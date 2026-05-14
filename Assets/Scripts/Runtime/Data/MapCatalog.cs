using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpeedClone.Data
{
    [CreateAssetMenu(fileName = "MapCatalog", menuName = "Speed Clone/Map Catalog")]
    public class MapCatalog : ScriptableObject
    {
        [SerializeField] private List<MapCatalogEntry> maps = new List<MapCatalogEntry>();

        public IReadOnlyList<MapCatalogEntry> Maps => maps;

        public MapCatalogEntry GetById(string mapId)
        {
            if (string.IsNullOrWhiteSpace(mapId))
            {
                return null;
            }

            return maps.Find(entry => string.Equals(entry.Id, mapId, StringComparison.OrdinalIgnoreCase));
        }

        public MapCatalogEntry GetAt(int index)
        {
            if (index < 0 || index >= maps.Count)
            {
                return null;
            }

            return maps[index];
        }
    }

    [Serializable]
    public class MapCatalogEntry
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private string sourceAssetPath;
        [SerializeField] private string raceSceneName;
        [SerializeField] private GameObject mapPrefab;

        public string Id => id;
        public string DisplayName => displayName;
        public string SourceAssetPath => sourceAssetPath;
        public string RaceSceneName => raceSceneName;
        public GameObject MapPrefab => mapPrefab;
    }
}
