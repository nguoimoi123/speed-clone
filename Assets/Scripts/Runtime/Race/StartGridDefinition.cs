using System.Collections.Generic;
using UnityEngine;

namespace SpeedClone.Race
{
    public class StartGridDefinition : MonoBehaviour
    {
        [SerializeField] private List<Transform> spawnPoints = new List<Transform>();

        public IReadOnlyList<Transform> SpawnPoints => spawnPoints;
        public int SpawnPointCount => spawnPoints.Count;

        public Transform GetSpawnPoint(int index)
        {
            if (index < 0 || index >= spawnPoints.Count)
            {
                return null;
            }

            return spawnPoints[index];
        }

        private void Reset()
        {
            AutoCollectSpawnPoints();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            RemoveNullEntries();
        }
#endif

        [ContextMenu("Auto Collect Spawn Points")]
        public void AutoCollectSpawnPoints()
        {
            spawnPoints.Clear();
            List<Transform> children = new List<Transform>();
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                if (child != null)
                {
                    children.Add(child);
                }
            }

            children.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            spawnPoints.AddRange(children);
        }

        private void RemoveNullEntries()
        {
            for (int i = spawnPoints.Count - 1; i >= 0; i--)
            {
                if (spawnPoints[i] == null)
                {
                    spawnPoints.RemoveAt(i);
                }
            }
        }
    }
}
