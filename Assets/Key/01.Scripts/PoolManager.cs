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
        [SerializeField] private Collider2D spawnRange;
        [SerializeField, Min(0f)] private float minSpawnDistance = 0.5f;
        [SerializeField, Min(1)] private int maxSpawnAttempts = 30;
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
            if (spawnRange == null)
                throw new MissingReferenceException($"{name}: Spawn Range가 연결되지 않았습니다.");

            _poolRoot = new GameObject("Inactive Pool").transform;
            _poolRoot.SetParent(transform, false);
            _poolRoot.gameObject.SetActive(false);

            foreach (var pool in pools) {
                GetPool(pool.prefab);
                foreach (var instance in pool.sceneObjects) {
                    Register(pool.prefab, instance);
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
            var pool = GetPool(prefab);
            while (pool.Count < count) {
                pool.Enqueue(Create(prefab));
            }
        }

        public void Register(GameObject prefab, GameObject instance) {
            var pool = GetPool(prefab);
            _prefabs.Add(instance, prefab);
            instance.SetActive(false);
            instance.transform.SetParent(_poolRoot, false);
            pool.Enqueue(instance);
        }

        public GameObject Spawn(GameObject prefab, Vector3 position) {
            var pool = GetPool(prefab);
            GameObject instance = null;
            while (pool.Count > 0 && instance == null) {
                instance = pool.Dequeue();
                if (instance == null) _prefabs.Remove(instance);
            }
            if (instance == null) instance = Create(prefab);

            instance.transform.SetParent(transform, false);
            instance.transform.SetPositionAndRotation(position, Quaternion.identity);
            instance.transform.localScale = prefab.transform.localScale;
            _activeObjects.Add(instance);
            instance.SetActive(true);
            
            return instance;
        }

        public GameObject RandomSpawn(GameObject prefab) {
            return RandomSpawn(prefab, spawnRange);
        }

        public GameObject RandomSpawn(GameObject prefab, Collider2D targetSpawnRange) {
            if (prefab == null) throw new ArgumentNullException(nameof(prefab));
            if (targetSpawnRange == null) throw new ArgumentNullException(nameof(targetSpawnRange));

            Bounds bounds = targetSpawnRange.bounds;
            Vector2? fallbackPosition = null;
            for (int i = 0; i < maxSpawnAttempts; i++) {
                float posX = Random.Range(bounds.min.x, bounds.max.x);
                float posY = Random.Range(bounds.min.y, bounds.max.y);
                Vector2 position = new Vector2(posX, posY);

                if (!targetSpawnRange.OverlapPoint(position)) continue;

                fallbackPosition = position;
                if (IsPositionAvailable(position))
                    return Spawn(prefab, new Vector3(position.x, position.y, targetSpawnRange.transform.position.z));
            }

            if (fallbackPosition.HasValue) {
                Vector2 position = fallbackPosition.Value;
                return Spawn(prefab, new Vector3(position.x, position.y, targetSpawnRange.transform.position.z));
            }

            throw new InvalidOperationException($"{targetSpawnRange.name}: 스폰 구역 내부 위치를 찾을 수 없습니다.");
        }

        private bool IsPositionAvailable(Vector2 position) {
            float minDistanceSqr = minSpawnDistance * minSpawnDistance;
            foreach (GameObject instance in _activeObjects) {
                if (instance == null) continue;
                if (((Vector2)instance.transform.position - position).sqrMagnitude < minDistanceSqr) return false;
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
                if (instance != null && _prefabs[instance] == prefab) Return(instance);
            }
        }

        public void Return(GameObject instance) {
            if (!_prefabs.TryGetValue(instance, out var prefab))
                throw new InvalidOperationException("풀에 등록이 안 되어잇음.");
            if (!_activeObjects.Remove(instance)) return;

            instance.SetActive(false);
            instance.transform.SetParent(_poolRoot, false);
            _pools[prefab].Enqueue(instance);
        }
    }
}
