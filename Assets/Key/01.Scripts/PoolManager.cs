using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Key._01.Scripts {
    [DefaultExecutionOrder(-100)]
    public class PoolManager : MonoBehaviour {
        [Serializable]
        private class PoolEntry {
            public GameObject prefab;
            [Min(0)] public int initialSize = 5;
            public GameObject[] sceneObjects = Array.Empty<GameObject>();
        }

        public static PoolManager Instance { get; private set; }

        [SerializeField] private PoolEntry[] pools = Array.Empty<PoolEntry>();
        [SerializeField, Min(0f)] private float minSpawnDistance = 0.5f;
        [SerializeField, Min(1)] private int maxSpawnAttempts = 30;
        [Tooltip("집이나 벽처럼 재료를 생성하면 안 되는 고정 장애물입니다.")]
        [SerializeField] private Collider2D[] spawnBlockers = Array.Empty<Collider2D>();
        private readonly Dictionary<GameObject, Queue<GameObject>> _pools = new Dictionary<GameObject, Queue<GameObject>>();
        private readonly Dictionary<GameObject, GameObject> _prefabs = new Dictionary<GameObject, GameObject>();
        private readonly HashSet<GameObject> _activeObjects = new HashSet<GameObject>();
        
        private Transform _poolRoot;

        private void Awake() {
            if (Instance != null && Instance != this) {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            _poolRoot = new GameObject("Inactive Pool").transform;
            _poolRoot.SetParent(transform, false);
            _poolRoot.gameObject.SetActive(false);

            foreach (var pool in pools) {
                if (pool == null || pool.prefab == null) continue;
                GetPool(pool.prefab);
                foreach (var instance in pool.sceneObjects) {
                    if (instance != null) Register(pool.prefab, instance);
                }
                Prewarm(pool.prefab, pool.initialSize);
            }
        }

        private void OnDestroy() {
            if (Instance == this) Instance = null;
        }

        private Queue<GameObject> GetPool(GameObject prefab) {
            if (!_pools.TryGetValue(prefab, out var pool)) {
                pool = new Queue<GameObject>();
                _pools.Add(prefab, pool);
            }
            return pool;
        }

        private GameObject Create(GameObject prefab) {
            GameObject instance = Instantiate(prefab, _poolRoot);
            instance.SetActive(false);
            _prefabs.Add(instance, prefab);
            
            return instance;
        }

        public void Prewarm(GameObject prefab, int count) {
            if (prefab == null) return;
            var pool = GetPool(prefab);
            while (pool.Count < count) {
                pool.Enqueue(Create(prefab));
            }
        }

        public void Register(GameObject prefab, GameObject instance) {
            if (prefab == null || instance == null || _prefabs.ContainsKey(instance)) return;
            var pool = GetPool(prefab);
            _prefabs.Add(instance, prefab);
            instance.SetActive(false);
            instance.transform.SetParent(_poolRoot, false);
            pool.Enqueue(instance);
        }

        public GameObject Spawn(GameObject prefab, Vector3 position) {
            if (prefab == null) return null;
            var pool = GetPool(prefab);
            GameObject instance = null;
            while (pool.Count > 0 && instance == null) {
                instance = pool.Dequeue();
            }
            if (instance == null) instance = Create(prefab);

            instance.transform.SetParent(transform, false);
            instance.transform.SetPositionAndRotation(position, Quaternion.identity);
            instance.transform.localScale = prefab.transform.localScale;
            _activeObjects.Add(instance);
            instance.SetActive(true);
            
            return instance;
        }

        public GameObject RandomSpawn(GameObject prefab, Collider2D spawnRange) {
            if (prefab == null) throw new ArgumentNullException(nameof(prefab));
            if (spawnRange == null) throw new ArgumentNullException(nameof(spawnRange));

            Bounds bounds = spawnRange.bounds;
            for (int i = 0; i < maxSpawnAttempts; i++) {
                float posX = Random.Range(bounds.min.x, bounds.max.x);
                float posY = Random.Range(bounds.min.y, bounds.max.y);
                Vector2 position = new Vector2(posX, posY);

                if (!spawnRange.OverlapPoint(position)) continue;
                if (IsPositionAvailable(prefab, position))
                    return Spawn(prefab, new Vector3(position.x, position.y, spawnRange.transform.position.z));
            }

            // 작은 밭에서 무작위 시도가 겹쳐도 남은 빈 공간을 한 번 확인합니다.
            const int gridSize = 12;
            for (int y = 0; y < gridSize; y++) {
                for (int x = 0; x < gridSize; x++) {
                    var position = new Vector2(Mathf.Lerp(bounds.min.x, bounds.max.x, (x + .5f) / gridSize),
                        Mathf.Lerp(bounds.min.y, bounds.max.y, (y + .5f) / gridSize));
                    if (spawnRange.OverlapPoint(position) && IsPositionAvailable(prefab, position))
                        return Spawn(prefab, new Vector3(position.x, position.y, spawnRange.transform.position.z));
                }
            }
            Debug.LogWarning($"'{prefab.name}'을 '{spawnRange.name}'에 생성할 빈 공간이 없습니다. 생성 수량이나 구역 크기를 확인해 주세요.", spawnRange);
            return null;
        }

        public int SpawnGrid(GameObject prefab, Collider2D spawnRange, int count) {
            if (prefab == null || spawnRange == null || count <= 0) return 0;
            Bounds area = spawnRange.bounds;
            var sprite = VisibleSprite(prefab);
            Vector2 size = sprite != null ? (Vector2)VisualBounds(sprite).size : Vector2.zero;
            float stepX = Mathf.Max(minSpawnDistance + .05f, size.x + .08f);
            float stepY = Mathf.Max(minSpawnDistance + .05f, size.y + .08f);
            int columns = Mathf.Max(1, Mathf.FloorToInt((area.size.x - .1f) / stepX) + 1);
            int rows = Mathf.Max(1, Mathf.FloorToInt((area.size.y - .1f) / stepY) + 1);
            float left = area.center.x - (columns - 1) * stepX * .5f;
            float bottom = area.center.y - (rows - 1) * stepY * .5f;
            int spawned = 0;
            for (int y = 0; y < rows && spawned < count; y++) {
                for (int x = 0; x < columns && spawned < count; x++) {
                    var point = new Vector2(left + x * stepX, bottom + y * stepY);
                    if (!spawnRange.OverlapPoint(point) || !IsPositionAvailable(prefab, point)) continue;
                    Spawn(prefab, new Vector3(point.x, point.y, spawnRange.transform.position.z));
                    spawned++;
                }
            }
            for (int i = spawned; i < count; i++) if (RandomSpawn(prefab, spawnRange) != null) spawned++;
            return spawned;
        }

        private static SpriteRenderer VisibleSprite(GameObject instance) {
            foreach (var sprite in instance.GetComponentsInChildren<SpriteRenderer>(true))
                if (sprite.enabled && sprite.sprite != null && sprite.gameObject.activeSelf) return sprite;
            return null;
        }

        private static Bounds VisualBounds(SpriteRenderer sprite) {
            // Prefab asset renderer.bounds can be stale; use the sprite and actual transform hierarchy.
            Bounds local = sprite.sprite.bounds;
            Vector3 center = sprite.transform.TransformPoint(local.center);
            Vector3 x = sprite.transform.TransformVector(new Vector3(local.extents.x, 0f, 0f));
            Vector3 y = sprite.transform.TransformVector(new Vector3(0f, local.extents.y, 0f));
            return new Bounds(center, new Vector3(2f * (Mathf.Abs(x.x) + Mathf.Abs(y.x)),
                2f * (Mathf.Abs(x.y) + Mathf.Abs(y.y)), .01f));
        }

        private bool IsPositionAvailable(GameObject prefab, Vector2 position) {
            float minDistanceSqr = minSpawnDistance * minSpawnDistance;
            SpriteRenderer candidateRenderer = VisibleSprite(prefab);
            Bounds candidateBounds = default;
            if (candidateRenderer != null) {
                candidateBounds = VisualBounds(candidateRenderer);
                candidateBounds.center += (Vector3)position - prefab.transform.position;
            }

            if (spawnBlockers != null) foreach (var blocker in spawnBlockers) {
                if (blocker == null || !blocker.enabled || !blocker.gameObject.activeInHierarchy) continue;
                if (blocker.OverlapPoint(position)) return false;
                if (candidateRenderer != null && candidateBounds.Intersects(blocker.bounds)) return false;
            }

            foreach (GameObject instance in _activeObjects) {
                if (instance == null) continue;
                if (((Vector2)instance.transform.position - position).sqrMagnitude < minDistanceSqr) return false;

                SpriteRenderer activeRenderer = VisibleSprite(instance);
                if (candidateRenderer != null && activeRenderer != null
                    && candidateBounds.Intersects(VisualBounds(activeRenderer))) return false;
            }

            return true;
        }

        public void ReturnAll() {
            GameObject[] activeObjects = new GameObject[_activeObjects.Count];
            _activeObjects.CopyTo(activeObjects);

            foreach (GameObject instance in activeObjects) {
                if (instance != null) Return(instance);
            }
        }

        public void ReturnAll(GameObject prefab) {
            GameObject[] activeObjects = new GameObject[_activeObjects.Count];
            _activeObjects.CopyTo(activeObjects);

            foreach (GameObject instance in activeObjects) {
                if (instance != null && _prefabs.TryGetValue(instance, out var source) && source == prefab) Return(instance);
            }
        }

        public void Return(GameObject instance) {
            if (instance == null) return;
            if (!_prefabs.TryGetValue(instance, out var prefab)) {
                instance.SetActive(false);
                return;
            }
            if (!_activeObjects.Remove(instance)) return;

            instance.SetActive(false);
            instance.transform.SetParent(_poolRoot, false);
            _pools[prefab].Enqueue(instance);
        }
    }
}
