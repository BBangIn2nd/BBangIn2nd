using System;
using System.Collections.Generic;
using UnityEngine;

namespace Key._01.Scripts {
    public class SpawnManager : MonoBehaviour {
        [Serializable]
        private class SpawnEntry {
            public GameObject prefab;
            [Min(0)] public int count = 1;
        }

        [SerializeField] private SpawnEntry[] itemSpawns = Array.Empty<SpawnEntry>();
        [SerializeField] private SpawnEntry[] animalSpawns = Array.Empty<SpawnEntry>();

        private readonly List<GameObject> _spawnedObjects = new List<GameObject>();

        private void Start() {
            GameManager.Instance.OnDayStart += SpawnForNewDay;
            SpawnForNewDay();
        }

        private void OnDestroy() {
            if (GameManager.Instance != null) {
                GameManager.Instance.OnDayStart -= SpawnForNewDay;
            }
        }

        public void SpawnForNewDay() {
            ReturnPreviousSpawns();
            Spawn(itemSpawns);
            Spawn(animalSpawns);
        }

        private void Spawn(SpawnEntry[] spawnEntries) {
            foreach (SpawnEntry spawnEntry in spawnEntries) {
                for (int i = 0; i < spawnEntry.count; i++) {
                    GameObject instance = PoolManager.Instance.RandomSpawn(spawnEntry.prefab);
                    _spawnedObjects.Add(instance);
                }
            }
        }

        private void ReturnPreviousSpawns() {
            foreach (GameObject instance in _spawnedObjects) {
                if (instance != null && instance.activeSelf) {
                    PoolManager.Instance.Return(instance);
                }
            }

            _spawnedObjects.Clear();
        }
    }
}
