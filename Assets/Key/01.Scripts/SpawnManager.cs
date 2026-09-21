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
        [SerializeField] private SpawnEntry[] safePlantSpawns = Array.Empty<SpawnEntry>();
        [SerializeField] private Collider2D itemSpawnRange;
        [SerializeField] private Collider2D animalSpawnRange;
        [SerializeField] private Collider2D plantSpawnRange;
        [SerializeField] private Collider2D safePlantSpawnRange;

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
            Spawn(itemSpawns, itemSpawnRange);
            Spawn(animalSpawns, animalSpawnRange);
            Spawn(plantSpawns, plantSpawnRange);
            Spawn(safePlantSpawns, safePlantSpawnRange);
        }

        private void Spawn(SpawnEntry[] spawnEntries, Collider2D spawnRange) {
            foreach (SpawnEntry spawnEntry in spawnEntries) {
                for (int i = 0; i < spawnEntry.count; i++) {
                    PoolManager.Instance.RandomSpawn(spawnEntry.prefab, spawnRange);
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
