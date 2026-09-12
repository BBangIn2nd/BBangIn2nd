using System;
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
        [SerializeField] private SpawnEntry[] plantSpawns = Array.Empty<SpawnEntry>();

        private void Start() {
            GameManager.Instance.OnDayStart += SpawnForNewDay;
            GameManager.Instance.OnNightStage1Start += EndDay;
        }

        private void OnDestroy() {
            if (GameManager.Instance != null) {
                GameManager.Instance.OnDayStart -= SpawnForNewDay;
                GameManager.Instance.OnNightStage1Start -= EndDay;
            }
        }

        public void SpawnForNewDay() {
            PoolManager.Instance.ReturnAll();
            Spawn(itemSpawns);
            Spawn(animalSpawns);
            Spawn(plantSpawns);
        }

        private void Spawn(SpawnEntry[] spawnEntries) {
            foreach (SpawnEntry spawnEntry in spawnEntries) {
                for (int i = 0; i < spawnEntry.count; i++) {
                    PoolManager.Instance.RandomSpawn(spawnEntry.prefab);
                }
            }
        }

        private void EndDay() {
            foreach (SpawnEntry spawnEntry in itemSpawns) {
                PoolManager.Instance.ReturnAll(spawnEntry.prefab);
            }
        }
    }
}
