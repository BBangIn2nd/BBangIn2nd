using System.Collections.Generic;
using System.Linq;
using Bbang.FX;
using Key._01.Scripts;
using Key._01.Scripts.Animal;
using Key._01.Scripts.Item;
using Key._01.Scripts.MiniGame;
using Key._01.Scripts.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bbang.World {
    /// <summary>
    /// 매일 새로 흩뿌려지는 채집물 · 보급 상자와, 플레이어 주변을 돌아다니는 동물 무리를 관리합니다.
    /// 월드는 넓지만 실제 오브젝트는 활성 청크 안에서만 풀링해 꺼냅니다.
    /// </summary>
    public sealed class BbangForage : MonoBehaviour {
        /// <summary>같은 모양의 잎 덤불. 무엇이 나올지는 뒤져 봐야 압니다.</summary>
        public sealed class Node {
            public Vector2Int Cell;
            public ForageHabitat Habitat;
            public bool Rich, Collected;
            public BbangBush Instance;
            public int Chunk;
            public int Seed;
            /// <summary>7차: 이 덤불에서 나올 재료(그 구역 특산품). 만들 때 정해 둡니다.</summary>
            public ItemSO Drop;
        }

        private sealed class CacheNode {
            public int Id;
            public Vector2Int Cell;
            public bool Opened;
            public BbangCache Instance;
            public int Chunk;
            public int Seed;
        }

        private BbangDayWorld _world;
        private BbangWorldData _data;
        private RegionSpawnSO _region;
        private readonly List<Node> _nodes = new();
        private readonly Dictionary<int, List<Node>> _nodesByChunk = new();
        private readonly HashSet<Vector2Int> _usedCells = new();
        private readonly List<CacheNode> _caches = new();
        private readonly Dictionary<int, List<CacheNode>> _cachesByChunk = new();
        private readonly HashSet<int> _activeChunks = new();
        private readonly List<GameObject> _animals = new();
        /// <summary>지금 주변에 살아 있는 동물(미니맵 발자국 표시용).</summary>
        public IReadOnlyList<GameObject> Animals => _animals;
        private readonly List<GameObject> _plants = new();
        /// <summary>보급 상자의 덤: 덤불에서 안 나오는 식료품(우유 같은) · 짐승 고기.</summary>
        private readonly List<ItemSO> _lootPool = new();
        /// <summary>7차: 지역 특산품 구역표(구역마다 재료 두 가지).</summary>
        public BbangZones Zones { get; private set; }
        private GameObject[] _animalPrefabs = new GameObject[0];
        private GameObject[] _plantPrefabs = new GameObject[0];
        private float _populationAt;
        private int _date = 1;
        private bool _dayOver;

        public IEnumerable<Vector2Int> OpenCacheCells => _caches.Where(c => !c.Opened).Select(c => c.Cell);
        public IEnumerable<Vector2Int> RichCells => _nodes.Where(n => n.Rich && !n.Collected && !_dayOver).Select(n => n.Cell);
        public int RemainingCount => _nodes.Count(n => !n.Collected);


        public void Init(BbangDayWorld world) {
            _world = world;
            _data = world.Data;
            var spawner = FindFirstObjectByType<SpawnManager>(FindObjectsInactive.Include);
            _region = spawner != null ? spawner.RegionData : null;
            var game = GameManager.Instance;
            if (game != null) game.OnNightStage1Start += EndDay;
            _dayOver = game != null && game.IsNight;
            int date = game != null ? game.Date : 1;
            var settings = game != null ? game.Settings : null;
            Zones = BbangZones.Build(_data, settings != null ? settings.items : null, cell => (Vector2)_world.CellSurface(cell));
            BuildLoot(date);
            Generate(date);
#if UNITY_EDITOR
            Debug.Log($"[Bbang] 숲 준비 · {date}일차 · 특산품 구역 {Zones.Zones.Count}곳 · 상자 덤 {_lootPool.Count}종 · 주문서 " +
                      string.Join(", ", BbangRunState.TodayBounties.Select(b => b.Item != null ? b.Item.DisplayName + "×" + b.Count : "?")) +
                      $" · 단계 {(game != null ? game.Phase.ToString() : "-")}");
#endif
        }

        private void OnDestroy() {
            if (GameManager.Instance != null) GameManager.Instance.OnNightStage1Start -= EndDay;
        }

        // ── 보급 상자 덤 ─────────────────────────────────────────────
        // 7차: 날짜로 재료를 막던 규칙은 없앴어요. 어떤 재료가 어디서 나는지는 구역(BbangZones)이 정하고,
        // 흔한 재료는 식당 가까이, 귀한 재료는 멀리 있어서 "멀리 가는 것"이 곧 문턱입니다.
        private void BuildLoot(int date) {
            var settings = GameManager.Instance != null ? GameManager.Instance.Settings : null;
            if (settings != null && settings.items != null)
                foreach (var item in settings.items)
                    if (item != null && item.habitat == ForageHabitat.None && item.purchasePrice > 0 && item.itemID < 200 && item.itemID != 101
                        && !_lootPool.Contains(item)) _lootPool.Add(item);
            foreach (var species in BbangCreatures.All) {
                if (date < species.FromDay) continue;
                var meat = BbangCreatures.Item(species.MeatId);
                if (meat != null && !_lootPool.Contains(meat)) _lootPool.Add(meat);
                var bonus = BbangCreatures.Item(species.BonusId);
                if (bonus != null && !_lootPool.Contains(bonus)) _lootPool.Add(bonus);
            }
        }

        /// <summary>0(흔함) ~ 1(귀함). 늦게 풀리는 재료 · 희귀 등급일수록 높습니다.</summary>
        public static float Rarity01(ItemSO item) =>
            item == null ? 0f : Mathf.Clamp01((Mathf.Max(1, item.appearsFromDay) - 1) / 4f * .7f + (int)item.rarity * .3f);

        /// <summary>식당에서 얼마나 먼지(0 = 식당 앞, 1 = 숲 끝).</summary>
        public float Distance01(Vector2Int cell) =>
            Mathf.Clamp01(((cell - _data.Center).magnitude - 12f) / Mathf.Max(40f, _data.InnerRadius - 12f));

        /// <summary>
        /// 7차: 이 칸 구역의 특산품 중 하나. 한 구역에서는 재료가 두 가지만 나와서 가방이 덜 섞입니다.
        /// prefer: 장소가 원하는 서식지(고목 → 열매)가 있으면 그쪽 특산품을 먼저 줍니다.
        /// </summary>
        public ItemSO RollAt(Vector2Int cell, System.Random rng, bool rich = false, ForageHabitat prefer = ForageHabitat.None) {
            var item = Zones != null ? Zones.Roll(cell, rng, rich, prefer) : null;
            return item != null ? item : RandomLoot(rng);
        }

        /// <summary>이 칸이 속한 특산품 구역.</summary>
        public BbangZones.Zone ZoneAt(Vector2Int cell) => Zones?.At(cell);

        /// <summary>덤불 미니게임 난이도: 멀고 귀할수록 어렵습니다.</summary>
        public float GatherDifficulty(Node node, ItemSO item) =>
            node == null ? 0f : Mathf.Clamp(Distance01(node.Cell) * 1.1f + Rarity01(item) * .8f - .3f, 0f, 1.6f);

        public static string HabitatName(ForageHabitat habitat) => habitat switch {
            ForageHabitat.과수원 => "과수원 덤불",
            ForageHabitat.밭 => "밭 덤불",
            ForageHabitat.꽃밭 => "꽃밭 덤불",
            ForageHabitat.숲 => "숲 덤불",
            ForageHabitat.물가 => "물가 덤불",
            ForageHabitat.화산 => "잿더미",
            ForageHabitat.정글 => "정글 덤불",
            ForageHabitat.늪 => "늪 수풀",
            ForageHabitat.설원 => "눈 덮인 덤불",
            ForageHabitat.수정 => "수정 무더기",
            _ => "들판 덤불"
        };

        private bool NearWater(Vector2Int c) {
            for (int oy = -2; oy <= 2; oy++)
            for (int ox = -2; ox <= 2; ox++)
                if (_data.At(c.x + ox, c.y + oy) == Biome.Water) return true;
            return false;
        }

        // ── 생성 ────────────────────────────────────────────────────
        private void Generate(int date) {
            if (_region != null) {
                _animalPrefabs = (_region.animals ?? new RegionSpawnSO.Entry[0]).Where(e => e != null && e.prefab != null && e.prefab.GetComponent<Animal>() != null)
                    .Select(e => e.prefab).ToArray();
                _plantPrefabs = (_region.plants ?? new RegionSpawnSO.Entry[0]).Where(e => e != null && e.prefab != null).Select(e => e.prefab).ToArray();
            }
            var modifier = _world.Modifier ?? BbangRunState.ModifierFor(date);
            var rng = new System.Random(BbangRunState.Hash(_data.Seed, date, 404));
            void Scatter(System.Func<Vector2Int, bool> accept, int count) {
                for (int i = 0; i < count; i++)
                    for (int attempt = 0; attempt < 60; attempt++) {
                        int x = _data.Center.x + rng.Next(-_data.Half + 6, _data.Half - 6);
                        int y = _data.Center.y + rng.Next(-_data.Half + 6, _data.Half - 6);
                        var cell = new Vector2Int(x, y);
                        if ((cell - _data.Center).sqrMagnitude < 81 || !_data.IsOpen(x, y) || _usedCells.Contains(cell)) continue;
                        if (_data.At(cell) == Biome.Road || _data.At(cell) == Biome.Plaza || !accept(cell)) continue;
                        // 멀리 갈수록 탐스러운 덤불도 늘어납니다.
                        AddNode(cell, rng.NextDouble() < .07 * modifier.RichMultiplier * (.6f + Distance01(cell) * 1.2f), rng.Next());
                        break;
                    }
            }
            bool Village(Vector2Int c) => _data.RegionAt(c) == WorldRegion.Village;
            Scatter(c => Village(c) && _data.At(c) == Biome.Orchard, Mathf.RoundToInt(70 * modifier.FruitMultiplier));
            Scatter(c => Village(c) && (_data.At(c) == Biome.Farm || _data.At(c) == Biome.FarmPath), Mathf.RoundToInt(80 * modifier.FarmMultiplier));
            Scatter(c => Village(c) && _data.At(c) == Biome.Meadow, 60);
            Scatter(c => Village(c) && _data.At(c) == Biome.Flowers, 32);
            Scatter(c => Village(c) && _data.At(c) == Biome.Forest, 55);
            Scatter(c => Village(c) && NearWater(c), 34);
            // 바깥 네 지역: 땅이 넓은 만큼 덤불도 많고, 탐스러운 덤불 비율이 높습니다.
            foreach (var region in BbangRegions.Outer) {
                var here = region;
                Scatter(c => _data.RegionAt(c) == here, 170);
            }
            // 첫 동선에서 바로 보이도록 식당 가까이에 몇 개를 보장합니다.
            for (int i = 0; i < 8; i++)
                for (int attempt = 0; attempt < 40; attempt++) {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    float r = 8f + (float)rng.NextDouble() * 12f;
                    var cell = _data.Center + new Vector2Int(Mathf.RoundToInt(Mathf.Cos(a) * r), Mathf.RoundToInt(Mathf.Sin(a) * r));
                    if (!_data.IsOpen(cell.x, cell.y) || _usedCells.Contains(cell) || _data.At(cell) == Biome.Road) continue;
                    AddNode(cell, false, rng.Next());
                    break;
                }
            foreach (var prefab in _animalPrefabs) {
                var animal = prefab.GetComponent<Animal>();
                if (animal != null && animal.Data != null && animal.Data.dropItem != null && !_lootPool.Contains(animal.Data.dropItem))
                    _lootPool.Add(animal.Data.dropItem);
            }
            _date = date;
            // 보급 상자: 랜드마크 근처 절반, 나머지는 먼 들판.
            int caches = 5 + modifier.ExtraCaches;
            for (int i = 0; i < caches; i++) {
                Vector2Int cell;
                bool found;
                if (i % 2 == 0 && _data.Landmarks.Count > 0) {
                    var mark = _data.Landmarks[rng.Next(_data.Landmarks.Count)];
                    found = false;
                    cell = mark.Cell;
                    for (int attempt = 0; attempt < 30 && !found; attempt++) {
                        var c = mark.Cell + new Vector2Int(rng.Next(-9, 10), rng.Next(-9, 10));
                        if ((c - mark.Cell).sqrMagnitude < 16 || !_data.IsOpen(c.x, c.y) || _usedCells.Contains(c)) continue;
                        cell = c;
                        found = true;
                    }
                }
                else found = _data.FindOpenCell(rng, b => b != Biome.Road && b != Biome.Plaza, 24f, out cell);
                if (!found) continue;
                _usedCells.Add(cell);
                var node = new CacheNode { Id = i, Cell = cell, Chunk = _world.ChunkKeyOf(cell), Seed = rng.Next() };
                _caches.Add(node);
                if (!_cachesByChunk.TryGetValue(node.Chunk, out var list)) _cachesByChunk[node.Chunk] = list = new List<CacheNode>();
                list.Add(node);
            }
            // 주문서: 첫날은 식당 가까운 마을 구역 특산품만, 사흘째까지 마을 전체, 나흘째부터 바깥 지역 특산품도 부탁받습니다.
            BbangRunState.PrepareBounties(date, Zones.Specialties(z => z.Region == WorldRegion.Village ? date >= 3 || z.Distance01 <= .5f + date * .1f : date >= 4).ToList());
        }

        private void AddNode(Vector2Int cell, bool rich, int seed) {
            var node = new Node { Cell = cell, Rich = rich, Chunk = _world.ChunkKeyOf(cell), Seed = seed };
            node.Drop = RollAt(cell, new System.Random(seed), rich);
            var zone = ZoneAt(cell);
            // 덤불 겉모습 · 채집법은 안에 든 재료가 그 구역에서 자라는 땅을 따릅니다(생선이면 물가 덤불).
            node.Habitat = zone != null && node.Drop != null ? BbangZones.HabitatFor(node.Drop, zone) : BbangZones.HabitatAt(_data, cell);
            _usedCells.Add(cell);
            _nodes.Add(node);
            if (!_nodesByChunk.TryGetValue(node.Chunk, out var list)) _nodesByChunk[node.Chunk] = list = new List<Node>();
            list.Add(node);
        }

        public ItemSO RandomLoot(System.Random rng) => _lootPool.Count == 0 ? null : _lootPool[rng.Next(_lootPool.Count)];

        /// <summary>보급 상자 속 재료: 대개 그 구역 특산품, 가끔 우유 · 고기 같은 식료품.</summary>
        public ItemSO CacheLoot(Vector3 position, System.Random rng) {
            var cell = _world != null ? _world.WorldToCell(position) : Vector2Int.zero;
            if (_lootPool.Count > 0 && rng.NextDouble() < .3) return RandomLoot(rng);
            return RollAt(cell, rng);
        }

        // ── 청크 연동 ────────────────────────────────────────────────
        public void SetChunkActive(int chunk, bool active) {
            if (active ? !_activeChunks.Add(chunk) : !_activeChunks.Remove(chunk)) return;
            if (_nodesByChunk.TryGetValue(chunk, out var nodes))
                foreach (var node in nodes) {
                    if (node.Collected) continue;
                    if (active && node.Instance == null) node.Instance = BbangBush.Create(this, node, _world.CellSurface(node.Cell), transform);
                    if (node.Instance != null) node.Instance.gameObject.SetActive(active);
                }
            if (_cachesByChunk.TryGetValue(chunk, out var caches))
                foreach (var cache in caches) {
                    if (cache.Opened) continue;
                    if (active && cache.Instance == null) {
                        var go = new GameObject("Supply Cache");
                        go.transform.SetParent(transform, false);
                        go.transform.position = _world.CellSurface(cache.Cell);
                        cache.Instance = go.AddComponent<BbangCache>();
                        cache.Instance.Init(this, cache.Id, cache.Seed);
                    }
                    if (cache.Instance != null) cache.Instance.gameObject.SetActive(active);
                }
        }

        /// <summary>덤불을 다 뒤졌을 때 호출합니다.</summary>
        public void NotifyHarvested(Node node, ItemSO item, int count) {
            node.Collected = true;
            node.Instance = null;
        }

        public void NotifyCacheOpened(BbangCache cache) {
            foreach (var node in _caches)
                if (node.Instance == cache) { node.Opened = true; break; }
        }

        private void EndDay() {
            _dayOver = true;
        }

        // ── 동물 · 위험 식물 ──────────────────────────────────────────
        private void Update() {
            if (_world == null || _world.Player == null || Time.time < _populationAt) return;
            _populationAt = Time.time + .6f;
            var game = GameManager.Instance;
            if (game == null || !game.IsGameStarted || game.Phase != DailyPhase.Exploration) return;
            Vector3 player = _world.Player.position;
            Cull(_animals, player, 34f);
            Cull(_plants, player, 38f);
            float mul = _world.Modifier != null ? _world.Modifier.AnimalMultiplier : 1f;
            int wantedAnimals = Mathf.RoundToInt(7f * mul);
            if (_animals.Count < wantedAnimals) TrySpawnCreature(player, 11f, 20f);
            var here = _data.At(_world.PlayerCell);
            if (_plantPrefabs.Length > 0 && _plants.Count < 2 && here == Biome.Forest)
                TrySpawnNear(_plantPrefabs[Random.Range(0, _plantPrefabs.Length)], player, 10f, 18f, b => b == Biome.Forest, _plants);
        }

        private static void Cull(List<GameObject> list, Vector3 player, float range) {
            for (int i = list.Count - 1; i >= 0; i--) {
                var go = list[i];
                if (go == null || !go.activeInHierarchy) { list.RemoveAt(i); continue; }
                if (((Vector2)(go.transform.position - player)).sqrMagnitude < range * range) continue;
                if (go.GetComponent<BbangCreature>() != null) Destroy(go);
                else if (PoolManager.Instance != null) PoolManager.Instance.Return(go);
                else go.SetActive(false);
                list.RemoveAt(i);
            }
        }

        /// <summary>플레이어 둘레 땅에 맞는 짐승을 하나 풀어 놓습니다(초원엔 돼지 · 토끼, 화산엔 도마뱀, 늪엔 악어 …).</summary>
        private void TrySpawnCreature(Vector3 player, float min, float max) {
            for (int attempt = 0; attempt < 12; attempt++) {
                float a = Random.value * Mathf.PI * 2f;
                float r = Random.Range(min, max);
                var pos = player + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * .6f, 0f);
                var cell = _world.WorldToCell(pos);
                if (!_data.IsOpen(cell.x, cell.y) || (cell - _data.Center).sqrMagnitude < 100) continue;
                var species = BbangCreatures.Pick(_data.At(cell), _date, () => Random.value);
                if (species == null) continue;
                var creature = BbangCreature.Spawn(_world, species, _world.CellSurface(cell), transform);
                if (creature != null) _animals.Add(creature.gameObject);
                return;
            }
        }

        private void TrySpawnNear(GameObject prefab, Vector3 player, float min, float max, System.Func<Biome, bool> accept, List<GameObject> into) {
            if (PoolManager.Instance == null || prefab == null) return;
            for (int attempt = 0; attempt < 12; attempt++) {
                float a = Random.value * Mathf.PI * 2f;
                float r = Random.Range(min, max);
                var pos = player + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * .6f, 0f);
                var cell = _world.WorldToCell(pos);
                if (!_data.IsOpen(cell.x, cell.y) || !accept(_data.At(cell))) continue;
                var go = PoolManager.Instance.Spawn(prefab, _world.CellSurface(cell));
                if (go == null) return;
                if (go.GetComponent<Animal>() != null && go.GetComponent<BbangCatchable>() == null) go.AddComponent<BbangCatchable>();
                if (go.GetComponent<SortingGroup>() == null) go.AddComponent<SortingGroup>().sortingOrder = 0;
                into.Add(go);
                return;
            }
        }

        /// <summary>
        /// 자정의 추격자. 15차: 팀 폴더의 임시 돼지(물리 몸 · 임시 그림) 대신 새 밤 짐승(BbangNightBeast)을 풀어요.
        /// 플레이어에게서 12칸쯤 떨어진, 걸을 수 있고 등불이 없는 곳에서 어둠을 뚫고 올라와요.
        /// </summary>
        public void SpawnPursuer() {
            if (_world.Player == null || BbangNightBeast.Current != null) return;
            var night = _world.Nightfall;
            var player = _world.Player.position;
            for (int attempt = 0; attempt < 30; attempt++) {
                float a = Random.value * Mathf.PI * 2f;
                var pos = player + new Vector3(Mathf.Cos(a) * 11f, Mathf.Sin(a) * 6.5f, 0f);
                var cell = _world.WorldToCell(pos);
                if (!_data.Contains(cell.x, cell.y) || !_data.IsOpen(cell.x, cell.y)) continue;
                var at = _world.CellSurface(cell);
                if (night != null && night.IsLit(at, 2f)) continue;
                BbangNightBeast.Spawn(_world, at);
                GameManager.Instance?.Notify("무언가가 어둠 속에서 쫓아온다! 서둘러 식당이나 정류장으로!");
                return;
            }
        }
    }
}
