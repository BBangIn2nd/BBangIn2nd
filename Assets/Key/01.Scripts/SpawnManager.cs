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

        [Serializable]
        private class ItemSpawnEntry {
            public GameObject prefab;
            [Min(0)] public int count = 1;
            public Collider2D spawnRange;
        }

        [Serializable]
        private class FixedSpawnEntry {
            public GameObject prefab;
            public Transform point;
        }

        [Tooltip("첫 동선에서 반드시 보일 위치입니다. 지역 SO의 총 수량에 포함됩니다.")]
        [SerializeField] private FixedSpawnEntry[] fixedItemSpawns = Array.Empty<FixedSpawnEntry>();
        private readonly Dictionary<GameObject, int> fixedItemCounts = new Dictionary<GameObject, int>();
        [SerializeField] private ItemSpawnEntry[] itemSpawns = Array.Empty<ItemSpawnEntry>();
        [SerializeField] private SpawnEntry[] animalSpawns = Array.Empty<SpawnEntry>();
        [SerializeField] private SpawnEntry[] plantSpawns = Array.Empty<SpawnEntry>();
        [SerializeField] private SpawnEntry[] safePlantSpawns = Array.Empty<SpawnEntry>();
        [SerializeField] private Collider2D animalSpawnRange;
        [SerializeField] private Collider2D plantSpawnRange;
        [SerializeField] private Collider2D safePlantSpawnRange;
        [Header("지역별 생성 데이터")]
        [Tooltip("비워 두면 현재 씬의 기존 생성 목록을 그대로 사용합니다.")]
        [SerializeField] private RegionSpawnSO regionData;
        [Tooltip("지역 SO에 새로 추가한 재료가 생성될 범위입니다. 기존 재료는 개별 범위를 우선 사용합니다.")]
        [SerializeField] private Collider2D defaultItemSpawnRange;
        [Tooltip("작은 밭에서도 SO 수량을 채울 수 있도록 재료를 일정 간격으로 배치합니다.")]
        [SerializeField] private bool orderedItemSpawns;
        [Header("야외 마지막 위험 단계")]
        [Tooltip("기획에서 확정한 추격자의 프리팹. 미지정이면 새 적을 임의로 생성하지 않습니다.")]
        [SerializeField] private GameObject nightPursuerPrefab;
        [SerializeField] private Transform nightPursuerSpawnPoint;

        /// <summary>새 낮 월드(Bbang.World)가 채집물을 직접 관리할 때 기존 구역 생성을 끕니다.</summary>
        public static bool Suppressed;
        public RegionSpawnSO RegionData => regionData;
        public GameObject NightPursuerPrefab => nightPursuerPrefab;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Suppressed = false;

        private void Start() {
            if (Suppressed) { enabled = false; return; }
            if (GameManager.Instance == null) return;
            GameManager.Instance.OnDayStart += SpawnForNewDay;
            GameManager.Instance.OnNightStage1Start += EndDay;
            GameManager.Instance.OnNightStage3Start += SpawnNightPursuer;
            if (GameManager.Instance.IsGameStarted) {
                SpawnForNewDay();
                if (GameManager.Instance.IsNight) EndDay();
                if (GameManager.Instance.CurrentGameState == GameState.NightStage3) SpawnNightPursuer();
            }
        }

        private void OnDestroy() {
            if (GameManager.Instance != null) {
                GameManager.Instance.OnDayStart -= SpawnForNewDay;
                GameManager.Instance.OnNightStage1Start -= EndDay;
                GameManager.Instance.OnNightStage3Start -= SpawnNightPursuer;
            }
        }

        public void SpawnForNewDay() {
            if (Suppressed || PoolManager.Instance == null) return;
            PoolManager.Instance.ReturnAll();
            SpawnFixedItems();
            if (regionData != null) {
                SpawnRegionItems();
                SpawnRegion(regionData.animals, animalSpawnRange);
                SpawnRegion(regionData.plants, plantSpawnRange);
                SpawnRegion(regionData.safePlants, safePlantSpawnRange);
                return;
            }
            SpawnItems();
            Spawn(animalSpawns, animalSpawnRange);
            Spawn(plantSpawns, plantSpawnRange);
            Spawn(safePlantSpawns, safePlantSpawnRange);
        }

        private void SpawnItems() {
            foreach (ItemSpawnEntry spawnEntry in itemSpawns) {
                if (spawnEntry == null || spawnEntry.prefab == null || spawnEntry.spawnRange == null) continue;
                SpawnItemGroup(spawnEntry.prefab, spawnEntry.spawnRange,
                    spawnEntry.count - ConsumeFixedCount(spawnEntry.prefab, spawnEntry.count));
            }
        }

        private void Spawn(SpawnEntry[] spawnEntries, Collider2D spawnRange) {
            foreach (SpawnEntry spawnEntry in spawnEntries) {
                if (spawnEntry == null || spawnEntry.prefab == null || spawnRange == null) continue;
                for (int i = 0; i < spawnEntry.count; i++) {
                    PoolManager.Instance.RandomSpawn(spawnEntry.prefab, spawnRange);
                }
            }
        }

        private void EndDay() {
            if (PoolManager.Instance == null) return;
            if (regionData != null) {
                if (regionData.items != null) foreach (var entry in regionData.items)
                    if (entry != null && entry.prefab != null) PoolManager.Instance.ReturnAll(entry.prefab);
                return;
            }
            foreach (ItemSpawnEntry spawnEntry in itemSpawns) {
                if (spawnEntry != null && spawnEntry.prefab != null) PoolManager.Instance.ReturnAll(spawnEntry.prefab);
            }
        }

        private void SpawnNightPursuer() {
            if (nightPursuerPrefab == null || nightPursuerSpawnPoint == null || PoolManager.Instance == null) return;
            PoolManager.Instance.Spawn(nightPursuerPrefab, nightPursuerSpawnPoint.position);
        }

        private void SpawnRegionItems() {
            if (regionData.items == null) return;
            foreach (var entry in regionData.items) {
                if (entry == null || entry.prefab == null || entry.count <= 0) continue;
                Collider2D range = defaultItemSpawnRange;
                foreach (var existing in itemSpawns) {
                    if (existing == null || existing.spawnRange == null) continue;
                    if (range == null) range = existing.spawnRange;
                    if (existing.prefab == entry.prefab) {
                        range = existing.spawnRange;
                        break;
                    }
                }
                if (range == null) continue;
                SpawnItemGroup(entry.prefab, range, entry.count - ConsumeFixedCount(entry.prefab, entry.count));
            }
        }

        private void SpawnItemGroup(GameObject prefab, Collider2D range, int count) {
            if (orderedItemSpawns) PoolManager.Instance.SpawnGrid(prefab, range, count);
            else for (int i = 0; i < count; i++) PoolManager.Instance.RandomSpawn(prefab, range);
        }

        private int FixedCount(GameObject prefab) => fixedItemCounts.TryGetValue(prefab, out int count) ? count : 0;

        private int ConsumeFixedCount(GameObject prefab, int entryCount) {
            int used = Mathf.Min(Mathf.Max(0, entryCount), FixedCount(prefab));
            if (used > 0) fixedItemCounts[prefab] -= used;
            return used;
        }

        private void SpawnFixedItems() {
            fixedItemCounts.Clear();
            if (fixedItemSpawns == null) return;
            foreach (var fixedEntry in fixedItemSpawns) {
                if (fixedEntry == null || fixedEntry.prefab == null || fixedEntry.point == null) continue;
                int configuredCount = 0;
                if (regionData != null) {
                    if (regionData.items != null) foreach (var entry in regionData.items)
                        if (entry != null && entry.prefab == fixedEntry.prefab) configuredCount += entry.count;
                } else {
                    foreach (var entry in itemSpawns)
                        if (entry != null && entry.prefab == fixedEntry.prefab) configuredCount += entry.count;
                }
                int alreadySpawned = FixedCount(fixedEntry.prefab);
                if (alreadySpawned >= configuredCount) continue;
                if (PoolManager.Instance.Spawn(fixedEntry.prefab, fixedEntry.point.position) != null)
                    fixedItemCounts[fixedEntry.prefab] = alreadySpawned + 1;
            }
        }

        private static void SpawnRegion(RegionSpawnSO.Entry[] entries, Collider2D range) {
            if (entries == null || range == null) return;
            foreach (var entry in entries) {
                if (entry == null || entry.prefab == null) continue;
                for (int i = 0; i < entry.count; i++) PoolManager.Instance.RandomSpawn(entry.prefab, range);
            }
        }
    }
}
