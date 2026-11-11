using System;
using System.Collections.Generic;
using System.Linq;
using Bbang.FX;
using Key._01.Scripts;
using Key._01.Scripts.MonsterTaxi;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;
using PlayerComponent = Key._01.Scripts.Player.Player;

namespace Bbang.World {
    /// <summary>
    /// 낮 탐험 장면을 새로 짓는 관리자. 기존 좁은 첫 지역을 끄고, 캠페인 시드로 약 50배 넓은
    /// 아이소메트릭 숲을 만든 뒤 장식 · 안개 · 채집물 · 랜드마크를 플레이어 주변에서만 살려 둡니다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class BbangDayWorld : MonoBehaviour {
        public static BbangDayWorld Instance { get; private set; }
        public BbangWorldData Data { get; private set; }
        public Grid Grid { get; private set; }
        public Transform Player { get; private set; }
        public PlayerComponent PlayerComponent { get; private set; }
        public BbangFog Fog { get; private set; }
        public BbangForage Forage { get; private set; }
        public BbangNightfall Nightfall { get; private set; }
        public DayModifier Modifier { get; private set; }
        public BbangWorldPalette Palette { get; private set; }
        public Vector3 HomePosition { get; private set; }
        /// <summary>하루를 시작할 때 플레이어가 서 있던 곳(식당 문 앞).</summary>
        public Vector3 PlayerStart { get; private set; }
        public bool Ready { get; private set; }
        /// <summary>1:1 마름모 바닥으로 그리는 중인지.</summary>
        public bool Flat { get; private set; }
        public readonly List<BbangLandmark> LandmarkObjects = new();
        public event Action<Landmark> LandmarkDiscovered;

        private const int ChunkSize = 16;
        private const int ActiveRadius = 2;
        private readonly Dictionary<int, GameObject> _chunks = new();
        private readonly Dictionary<int, Tile> _tiles = new();
        private readonly List<int> _scratch = new();
        private Transform _chunkRoot;
        private Vector2Int _lastChunk = new(int.MinValue, int.MinValue);
        private Vector3 _surface;
        private Vector2 _basisX, _basisY, _origin;
        private float _det;

        public static BbangDayWorld Create(UnityEngine.SceneManagement.Scene scene) {
            var go = new GameObject("Bbang Day World");
            if (scene.IsValid() && go.scene != scene) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            return go.AddComponent<BbangDayWorld>();
        }

        private void Awake() {
            Instance = this;
            CleanLegacy();
        }

        private void OnDestroy() {
            if (Instance == this) Instance = null;
            if (_atlas != null) Destroy(_atlas);
            _ground?.Dispose();
            foreach (var tile in _tiles.Values) if (tile != null) Destroy(tile);
            var game = GameManager.Instance;
            if (game != null) {
                game.OnNightStage1Start -= HandleNight;
                game.OnNightStage3Start -= HandleDeepNight;
            }
        }

        private void Start() {
            try { Build(); }
            catch (Exception error) {
                Debug.LogError("[Bbang] 낮 월드를 만드는 중 오류: " + error);
            }
        }

        // ── 좌표 ─────────────────────────────────────────────────────
        public Vector3 CellSurface(Vector2Int cell) => Grid.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0)) + _surface;

        public Vector2Int WorldToCell(Vector3 world) {
            // 아이소메트릭 기저로 역변환(빠른 버전). 블록 윗면 기준으로 맞춥니다.
            Vector2 p = (Vector2)(world - _surface) - _origin;
            float fx = (p.x * _basisY.y - p.y * _basisY.x) / _det;
            float fy = (_basisX.x * p.y - _basisX.y * p.x) / _det;
            return new Vector2Int(Mathf.FloorToInt(fx), Mathf.FloorToInt(fy));
        }

        public Vector2Int PlayerCell => Player != null ? WorldToCell(Player.position) : Data.Center;

        /// <summary>이 칸이 속한 큰 지역(마을 숲 · 화산 · 정글 · 설원 · 수정 협곡).</summary>
        public WorldRegion RegionAt(Vector2Int cell) => Data != null ? Data.RegionAt(cell) : WorldRegion.Village;

        // ── 빌드 ─────────────────────────────────────────────────────
        private void Build() {
            Palette = BbangWorldPalette.Load() ?? BbangWorldPalette.FromScene();
            Grid = FindGrid();
            // 1:1 마름모(정사각형을 45° 돌린 칸) 바닥. 6차부터 바닥 그림은 실행 중에 만들어 경계를 자연스럽게 섞습니다.
            Flat = true;
            if (Flat) Grid.cellSize = new Vector3(1f, 1f, 1f);
            _surface = Flat ? Vector3.zero : new Vector3(0f, Grid.cellSize.y * .5f, 0f);
            Vector3 o = Grid.CellToWorld(Vector3Int.zero);
            _origin = o;
            _basisX = (Vector2)(Grid.CellToWorld(new Vector3Int(1, 0, 0)) - o);
            _basisY = (Vector2)(Grid.CellToWorld(new Vector3Int(0, 1, 0)) - o);
            _det = _basisX.x * _basisY.y - _basisX.y * _basisY.x;
            if (Mathf.Abs(_det) < 1e-5f) _det = 1f;

            var house = FindFirstObjectByType<House>();
            PlayerComponent = FindFirstObjectByType<PlayerComponent>();
            Player = PlayerComponent != null ? PlayerComponent.transform : null;
            HomePosition = house != null ? house.transform.position : Player != null ? Player.position : Vector3.zero;
            PlayerStart = Player != null ? Player.position : HomePosition;
            _houseRenderers = house != null ? house.GetComponentsInChildren<SpriteRenderer>() : Array.Empty<SpriteRenderer>();
            // 식당 블록 바로 아래(앞)를 지도 중심으로 삼습니다.
            Vector2Int center = WorldToCell(HomePosition + _surface);

            BbangRunState.EnsureSeed();
            int date = GameManager.Instance != null ? GameManager.Instance.Date : 1;
            Modifier = BbangRunState.ModifierFor(date);
            Data = new BbangWorldData(BbangRunState.WorldSeed, BbangRunState.WorldHalf, center);

            BuildTiles();
            _chunkRoot = new GameObject("Decor Chunks").transform;
            _chunkRoot.SetParent(transform, false);

            Fog = gameObject.AddComponent<BbangFog>();
            Fog.RevealRadius = 9f * Modifier.RevealMultiplier;
            Fog.Init(this);
            Fog.RevealAround(center, 12f);

            BuildLandmarks();
            SetupPlayer();
            SetupCamera();
            // 옆집 피퍼 타커는 첫날 튜토리얼에만 식당 문 옆에 서 있습니다(8차: 둘째 날부터는 나오지 않음, 튜토리얼을 건너뛰면 안 나옴).
            if (date <= 1 && BbangRunState.TutorialFlags != -1)
                BbangPepper.Spawn(this, PlayerStart + new Vector3(1.35f, -.2f, 0f));
            Forage = gameObject.AddComponent<BbangForage>();
            Forage.Init(this);
            Nightfall = gameObject.AddComponent<BbangNightfall>();
            Nightfall.Init(this);

            var game = GameManager.Instance;
            if (game != null) {
                game.OnNightStage1Start += HandleNight;
                game.OnNightStage3Start += HandleDeepNight;
            }
            BbangSfx.Ambience(game != null && game.IsNight ? "night" : "wind", game != null && game.IsNight ? .3f : .35f);
            Ready = true;
            UpdateChunks(true);
        }

        private Grid FindGrid() {
            foreach (var renderer in FindObjectsByType<TilemapRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                if (renderer.name == "Isometric Map" && renderer.transform.parent != null) {
                    var g = renderer.GetComponentInParent<Grid>(true);
                    if (g != null) return g;
                }
            }
            var any = FindFirstObjectByType<Grid>(FindObjectsInactive.Include);
            if (any != null) return any;
            var created = new GameObject("Bbang Grid").AddComponent<Grid>();
            created.cellLayout = GridLayout.CellLayout.Isometric;
            created.cellSize = new Vector3(1f, .5f, 1f);
            return created;
        }

        private TilemapRenderer _referenceRenderer;

        private void CleanLegacy() {
            SpawnManager.Suppressed = true;
            var scene = gameObject.scene;
            foreach (var spawner in FindObjectsByType<SpawnManager>(FindObjectsInactive.Include, FindObjectsSortMode.None)) spawner.enabled = false;
            foreach (var reveal in FindObjectsByType<RevealPainter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) reveal.enabled = false;
            foreach (var reveal in FindObjectsByType<ShadowReveal>(FindObjectsInactive.Include, FindObjectsSortMode.None)) reveal.enabled = false;
            // 밤 어둠은 새 어둠 지도(BbangNightfall)가 그립니다. 예전 밤 볼륨과 겹치면 너무 어두워집니다.
            foreach (var nightVolume in FindObjectsByType<NightVolumeController>(FindObjectsInactive.Include, FindObjectsSortMode.None)) nightVolume.enabled = false;
            foreach (var volume in FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (volume.sharedProfile != null && volume.sharedProfile.name.ToLowerInvariant().Contains("night")) volume.gameObject.SetActive(false);
            foreach (var renderer in FindObjectsByType<TilemapRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                if (renderer.name == "Isometric Map") _referenceRenderer = renderer;
                renderer.enabled = false;
                var collider = renderer.GetComponent<TilemapCollider2D>();
                if (collider != null) collider.enabled = false;
            }
            foreach (var root in scene.GetRootGameObjects()) {
                switch (root.name) {
                    case "Map":
                    case "ShadowOverlay":
                    case "Minimap Camera":
                    case "ExTile":
                    case "Dredge":
                    case "식당 주변 탐험 배치":
                        root.SetActive(false);
                        break;
                }
                // 예전 화면 UI(체력 글자 · 원형 미니맵 · 질문 창)는 새 HUD가 대신합니다. 화면 전환용 BlackUI만 남깁니다.
                var canvas = root.GetComponent<Canvas>();
                if (canvas != null && root.scene == scene)
                    foreach (Transform child in root.transform)
                        if (child.name != "BlackUI") child.gameObject.SetActive(false);
            }
            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = new Color(.07f, .065f, .06f);
        }

        // ── 타일 아틀라스 ─────────────────────────────────────────────
        // 타일마다 텍스처가 따로면 Chunk 렌더러가 텍스처별로 묶어 그리면서 앞뒤 순서가 깨집니다
        // (뒤 칸의 옆면이 앞 칸 위로 튀어나와 계단처럼 보임). 쓰는 타일만 한 장의 아틀라스로 모읍니다.
        private Texture2D _atlas;
        private readonly Dictionary<int, Sprite> _atlasSprites = new();

        private static readonly int[] AtlasSlices = {
            1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 29, 30, 31,
            33, 34, 35, 42, 74, 84
        };

        private void BuildTileAtlas() {
            if (Palette == null) return;
            const int cell = 36, cols = 8;
            var sources = new List<(int slice, Sprite sprite)>();
            if (Flat) {
                for (int g = 0; g < Palette.ground.Length; g++) sources.Add((FlatKey(g), Palette.ground[g]));
            }
            else
                foreach (int slice in AtlasSlices) {
                    var sprite = Palette.Tile(slice);
                    if (sprite != null) sources.Add((slice, sprite));
                }
            if (sources.Count == 0) return;
            int rows = Mathf.CeilToInt(sources.Count / (float)cols);
            int width = cols * cell, height = rows * cell;
            try {
                _atlas = new Texture2D(width, height, TextureFormat.RGBA32, false) {
                    name = "Bbang Tile Atlas", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                };
                var clear = new Color32[width * height];
                _atlas.SetPixels32(clear);
                var previous = RenderTexture.active;
                var rects = new RectInt[sources.Count];
                for (int i = 0; i < sources.Count; i++) {
                    var sprite = sources[i].sprite;
                    var tex = sprite.texture;
                    var r = sprite.packed ? sprite.textureRect : sprite.rect;
                    int w = Mathf.Min(cell - 4, Mathf.RoundToInt(r.width)), h = Mathf.Min(cell - 4, Mathf.RoundToInt(r.height));
                    int dx = (i % cols) * cell + 2, dy = (i / cols) * cell + 2;
                    var tmp = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    tmp.filterMode = FilterMode.Point;
                    Graphics.Blit(tex, tmp);
                    RenderTexture.active = tmp;
                    _atlas.ReadPixels(new Rect(r.x, r.y, w, h), dx, dy, false);
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(tmp);
                    rects[i] = new RectInt(dx, dy, w, h);
                }
                // 가장자리 픽셀을 2px 늘려 확대 시 이웃 칸이 비치지 않게 합니다.
                var px = _atlas.GetPixels32();
                foreach (var r in rects) {
                    for (int y = r.yMin - 2; y < r.yMax + 2; y++)
                    for (int x = r.xMin - 2; x < r.xMax + 2; x++) {
                        if (x >= r.xMin && x < r.xMax && y >= r.yMin && y < r.yMax) continue;
                        if (x < 0 || y < 0 || x >= width || y >= height) continue;
                        int sx = Mathf.Clamp(x, r.xMin, r.xMax - 1), sy = Mathf.Clamp(y, r.yMin, r.yMax - 1);
                        px[y * width + x] = px[sy * width + sx];
                    }
                }
                _atlas.SetPixels32(px);
                _atlas.Apply(false, true);
                for (int i = 0; i < sources.Count; i++) {
                    var source = sources[i].sprite;
                    var r = rects[i];
                    var pivot = new Vector2(source.pivot.x / source.rect.width, source.pivot.y / source.rect.height);
                    var sprite = Sprite.Create(_atlas, new Rect(r.x, r.y, r.width, r.height), pivot, source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    sprite.name = source.name + " (atlas)";
                    _atlasSprites[sources[i].slice] = sprite;
                }
            }
            catch (Exception error) {
                Debug.LogWarning("[Bbang] 타일 아틀라스를 만들지 못해 개별 타일로 그립니다: " + error.Message);
                _atlasSprites.Clear();
            }
        }

        /// <summary>1:1 바닥 타일은 아틀라스 열쇠를 1000번대로 둡니다(숲 팩 슬라이스 번호와 겹치지 않게).</summary>
        private static int FlatKey(int ground) => 1000 + ground;

        private Tile TileFor(int slice, bool blocker = false) {
            int key = blocker ? -slice : slice;
            if (_tiles.TryGetValue(key, out var tile)) return tile;
            tile = ScriptableObject.CreateInstance<Tile>();
            Sprite fallback = null;
            if (Palette != null) fallback = slice >= 1000 ? (slice - 1000 < Palette.ground.Length ? Palette.ground[slice - 1000] : null) : Palette.Tile(slice);
            tile.sprite = _atlasSprites.TryGetValue(slice, out var packed) ? packed : fallback;
            tile.colliderType = blocker ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            tile.hideFlags = HideFlags.DontSave;
            _tiles[key] = tile;
            return tile;
        }

        private static int Pick(byte v, params int[] slices) => slices[v % slices.Length];

        /// <summary>지역마다 주 타일 한 종류 + 큰 덩어리 변주 하나. 길 · 밭은 한 가지 타일로 반듯하게.</summary>
        private int SliceFor(Biome biome, byte patch) {
            switch (biome) {
                case Biome.Plaza: return 15;
                case Biome.Meadow: return patch > 228 ? 19 : patch > 175 ? 2 : 1;
                case Biome.Flowers: return patch < 70 ? 2 : 3;
                case Biome.Orchard: return patch > 190 ? 1 : 18;
                case Biome.Farm: return 34;
                case Biome.FarmPath: return 24;
                case Biome.Forest: return patch > 170 ? 23 : patch < 45 ? 22 : 21;
                case Biome.Water: return 74;
                case Biome.Road: return 24;
                default: return patch > 150 ? 23 : 21;
            }
        }

        private BbangGroundTiles _ground;

        private void BuildTiles() {
            var groundGo = new GameObject("Bbang Ground", typeof(Tilemap), typeof(TilemapRenderer));
            groundGo.transform.SetParent(Grid.transform, false);
            var ground = groundGo.GetComponent<Tilemap>();
            var groundRenderer = groundGo.GetComponent<TilemapRenderer>();
            if (_referenceRenderer != null) {
                groundRenderer.sharedMaterial = _referenceRenderer.sharedMaterial;
                groundRenderer.sortingLayerID = _referenceRenderer.sortingLayerID;
            }
            // 납작한 마름모 타일: 순서가 상관없어 한 덩어리(Chunk)로 빠르게 그립니다.
            ground.tileAnchor = new Vector3(.5f, .5f, 0f);
            groundRenderer.mode = TilemapRenderer.Mode.Chunk;
            groundRenderer.sortOrder = TilemapRenderer.SortOrder.TopRight;
            groundRenderer.sortingOrder = -110;

            var blockGo = new GameObject("Bbang Blockers", typeof(Tilemap), typeof(Rigidbody2D), typeof(TilemapCollider2D), typeof(CompositeCollider2D));
            blockGo.transform.SetParent(Grid.transform, false);
            var blockers = blockGo.GetComponent<Tilemap>();
            var body = blockGo.GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            var tileCollider = blockGo.GetComponent<TilemapCollider2D>();
            tileCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
            var composite = blockGo.GetComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;

            // 꼭짓점 재질 = 그 꼭짓점을 공유하는 네 칸의 다수결 → 칸마다 (남 · 동 · 서 · 북) 네 꼭짓점 조합이 그림 열쇠가 됩니다.
            int size = Data.Size, v = size + 1;
            var vertex = new GroundKind[v * v];
            GroundKind K(int lx, int ly) => Data.Kinds[Mathf.Clamp(ly, 0, size - 1) * size + Mathf.Clamp(lx, 0, size - 1)];
            for (int j = 0; j < v; j++)
            for (int i = 0; i < v; i++)
                vertex[j * v + i] = BbangGroundTiles.VertexTerrain(K(i - 1, j - 1), K(i, j - 1), K(i - 1, j), K(i, j));
            int n = size * size;
            var keys = new int[n];
            for (int ly = 0; ly < size; ly++)
            for (int lx = 0; lx < size; lx++) {
                int i = ly * size + lx;
                var sK = vertex[ly * v + lx];
                var eK = vertex[ly * v + lx + 1];
                var wK = vertex[(ly + 1) * v + lx];
                var nK = vertex[(ly + 1) * v + lx + 1];
                bool uniform = sK == eK && eK == wK && wK == nK;
                // 한 재질로 가득한 칸은 큰 덩어리(Patch)로 변주를 고릅니다(자잘한 반복 무늬 방지).
                int variant = uniform ? (Data.Patch[i] > 190 ? 2 : Data.Patch[i] > 110 ? 1 : 0) : 0;
                keys[i] = BbangGroundTiles.Key(sK, eK, wK, nK, variant);
            }
            _ground = new BbangGroundTiles();
            _ground.Build(keys);
            var tileOf = new Dictionary<int, Tile>();
            var positions = new Vector3Int[n];
            var tiles = new TileBase[n];
            var blockPositions = new List<Vector3Int>(n / 5);
            var blockTiles = new List<TileBase>(n / 5);
            var blockerTile = ScriptableObject.CreateInstance<Tile>();
            blockerTile.colliderType = Tile.ColliderType.Grid;
            blockerTile.hideFlags = HideFlags.DontSave;
            _tiles[-1] = blockerTile;
            int k = 0;
            for (int ly = 0; ly < size; ly++)
            for (int lx = 0; lx < size; lx++) {
                int x = lx - Data.Half + Data.Center.x, y = ly - Data.Half + Data.Center.y;
                int i = ly * size + lx;
                positions[k] = new Vector3Int(x, y, 0);
                if (!tileOf.TryGetValue(keys[i], out var tile)) {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.sprite = _ground.SpriteFor(keys[i]);
                    tile.colliderType = Tile.ColliderType.None;
                    tile.hideFlags = HideFlags.DontSave;
                    tileOf[keys[i]] = tile;
                    _tiles[1000000 + tileOf.Count] = tile;
                }
                tiles[k] = tile;
                k++;
                var biome = Data.Biomes[i];
                if (biome == Biome.Water || biome == Biome.Lava || biome == Biome.Bog || biome == Biome.Border && Data.EdgeDistance(x, y) < 3) {
                    blockPositions.Add(new Vector3Int(x, y, 0));
                    blockTiles.Add(blockerTile);
                }
            }
            ground.SetTiles(positions, tiles);
            blockers.SetTiles(blockPositions.ToArray(), blockTiles.ToArray());
            // 가장 바깥은 셀 경계와 상관없이 확실히 막습니다.
            var edge = new GameObject("World Edge").AddComponent<EdgeCollider2D>();
            edge.transform.SetParent(transform, false);
            int e = Data.Half - 2;
            var c = Data.Center;
            Vector2 P(int dx, int dy) => Grid.CellToWorld(new Vector3Int(c.x + dx, c.y + dy, 0)) + _surface;
            edge.points = new[] { P(-e, -e), P(e, -e), P(e, e), P(-e, e), P(-e, -e) };
            edge.edgeRadius = .2f;
#if UNITY_EDITOR
            Debug.Log($"[Bbang] 바닥 그림 {_ground.Count}종 · 아틀라스 {_ground.Atlas.width}x{_ground.Atlas.height} · 지도 {size}x{size}");
#endif
        }

        // ── 장식 청크 ────────────────────────────────────────────────
        private void Update() {
            if (!Ready) return;
            UpdateChunks(false);
            FadeOccluders();
        }

        private void UpdateChunks(bool force) {
            if (Player == null) return;
            var cell = PlayerCell;
            var chunk = new Vector2Int(
                Mathf.FloorToInt((cell.x - Data.Center.x + Data.Half) / (float)ChunkSize),
                Mathf.FloorToInt((cell.y - Data.Center.y + Data.Half) / (float)ChunkSize));
            if (!force && chunk == _lastChunk) return;
            _lastChunk = chunk;
            int count = Mathf.CeilToInt(Data.Size / (float)ChunkSize);
            for (int dy = -ActiveRadius; dy <= ActiveRadius; dy++)
            for (int dx = -ActiveRadius; dx <= ActiveRadius; dx++) {
                int cx = chunk.x + dx, cy = chunk.y + dy;
                if (cx < 0 || cy < 0 || cx >= count || cy >= count) continue;
                int key = cy * count + cx;
                if (!_chunks.TryGetValue(key, out var go)) {
                    go = BuildChunk(cx, cy);
                    _chunks[key] = go;
                }
                if (!go.activeSelf) go.SetActive(true);
                Forage?.SetChunkActive(key, true);
            }
            _scratch.Clear();
            foreach (var pair in _chunks) {
                int cx = pair.Key % count, cy = pair.Key / count;
                if (Mathf.Abs(cx - chunk.x) > ActiveRadius + 1 || Mathf.Abs(cy - chunk.y) > ActiveRadius + 1) _scratch.Add(pair.Key);
            }
            foreach (int key in _scratch) {
                if (_chunks[key].activeSelf) _chunks[key].SetActive(false);
                Forage?.SetChunkActive(key, false);
            }
        }

        public int ChunkKeyOf(Vector2Int cell) {
            int count = Mathf.CeilToInt(Data.Size / (float)ChunkSize);
            int cx = Mathf.Clamp((cell.x - Data.Center.x + Data.Half) / ChunkSize, 0, count - 1);
            int cy = Mathf.Clamp((cell.y - Data.Center.y + Data.Half) / ChunkSize, 0, count - 1);
            return cy * count + cx;
        }

        // 플레이어가 큰 나무 뒤로 들어가면 나무를 반투명하게 비춰 줍니다.
        private readonly Dictionary<int, List<SpriteRenderer>> _chunkTrees = new();
        private List<SpriteRenderer> _buildingTrees;

        private void FadeOccluders() {
            if (Player == null || _lastChunk.x == int.MinValue) return;
            int count = Mathf.CeilToInt(Data.Size / (float)ChunkSize);
            var p = Player.position;
            float step = Time.deltaTime * 4f;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++) {
                int cx = _lastChunk.x + dx, cy = _lastChunk.y + dy;
                if (cx < 0 || cy < 0 || cx >= count || cy >= count) continue;
                if (!_chunkTrees.TryGetValue(cy * count + cx, out var list)) continue;
                foreach (var tree in list) {
                    if (tree == null) continue;
                    var foot = tree.transform.position;
                    float ox = p.x - foot.x, oy = p.y - foot.y;
                    if (ox * ox + oy * oy > 16f && tree.color.a >= 1f) continue;
                    var b = tree.bounds;
                    bool behind = oy > .04f && p.y < b.max.y - .25f && Mathf.Abs(ox) < b.extents.x * .75f;
                    float target = behind ? .4f : 1f;
                    var c = tree.color;
                    if (Mathf.Abs(c.a - target) < .005f) continue;
                    c.a = Mathf.MoveTowards(c.a, target, step);
                    tree.color = c;
                }
            }
        }

        private GameObject BuildChunk(int cx, int cy) {
            int count = Mathf.CeilToInt(Data.Size / (float)ChunkSize);
            _buildingTrees = new List<SpriteRenderer>();
            _chunkTrees[cy * count + cx] = _buildingTrees;
            var root = new GameObject($"Chunk {cx},{cy}");
            root.transform.SetParent(_chunkRoot, false);
            for (int ly = cy * ChunkSize; ly < Mathf.Min(Data.Size, (cy + 1) * ChunkSize); ly++)
            for (int lx = cx * ChunkSize; lx < Mathf.Min(Data.Size, (cx + 1) * ChunkSize); lx++) {
                int i = ly * Data.Size + lx;
                var decor = Data.Decors[i];
                if (decor == Decor.None) continue;
                int x = lx - Data.Half + Data.Center.x, y = ly - Data.Half + Data.Center.y;
                SpawnDecor(root.transform, decor, x, y, Data.Variant[i], Data.Style[i]);
            }
            return root;
        }

        private static readonly Dictionary<string, Sprite> RegionArt = new();

        /// <summary>바깥 지역 장식 그림(Resources/Bbang/World). 없으면 null.</summary>
        private static Sprite Art(string name) {
            if (RegionArt.TryGetValue(name, out var s) && s != null) return s;
            s = Resources.Load<Sprite>("Bbang/World/" + name);
            RegionArt[name] = s;
            return s;
        }

        private void SpawnDecor(Transform parent, Decor decor, int x, int y, byte v, byte style) {
            if (Palette == null) return;
            if (decor == Decor.Prop || decor == Decor.Fence) { SpawnProp(parent, decor, x, y, v, style); return; }
            Sprite sprite = null;
            float height = 1f;
            bool solid = false;
            float r = BbangRunState.Hash(Data.Seed, x * 3 + 1, y * 7 + 2) / (float)int.MaxValue;
            var region = Data.RegionAt(x, y);
            int size = style >> 4;
            switch (decor) {
                case Decor.Palm:
                    sprite = Art(v % 3 == 0 ? "jungle_tree" : "palm");
                    height = 2.1f + size / 15f * .9f;
                    solid = true;
                    break;
                case Decor.SnowPine:
                    sprite = Art("snow_pine");
                    height = 1.9f + size / 15f * 1f;
                    solid = true;
                    break;
                case Decor.Charred:
                    sprite = Art("charred_tree");
                    height = 1.6f + size / 15f * .7f;
                    solid = true;
                    break;
                case Decor.Crystal:
                    sprite = Art(v % 2 == 0 ? "crystal_big" : "crystal_tall");
                    height = 1.1f + size / 15f * 1.1f;
                    solid = true;
                    break;
                case Decor.IceRock:
                    sprite = Art("ice_rock");
                    height = .6f + r * .4f;
                    solid = true;
                    break;
                case Decor.Fern:
                    sprite = Art(v % 2 == 0 ? "fern" : "fern2");
                    height = .55f + r * .3f;
                    break;
                case Decor.Vent:
                    sprite = Art("vent");
                    height = .5f;
                    break;
                case Decor.Rock when region == WorldRegion.Volcano:
                    sprite = Art("basalt_rock");
                    height = .55f + r * .45f;
                    solid = true;
                    break;
                case Decor.Rock when region == WorldRegion.Crystal:
                    sprite = Art("crystal_small");
                    height = .5f + r * .35f;
                    solid = true;
                    break;
                case Decor.Tuft when region == WorldRegion.Volcano:
                    sprite = Art("tuft_ash");
                    height = .3f;
                    break;
                case Decor.Tuft when region == WorldRegion.Frost:
                    sprite = Art("tuft_snow");
                    height = .32f;
                    break;
                case Decor.Tuft when region == WorldRegion.Crystal:
                    sprite = Art("crystal_small");
                    height = .32f + r * .1f;
                    break;
            }
            if (sprite == null) switch (decor) {
                case Decor.Tree: {
                    // 수종은 무리 지어(한 숲엔 한 가지 나무가 주로), 크기는 숲 한가운데일수록 크게.
                    bool pine = (style & 1) == 0;
                    var trees = Palette.trees;
                    sprite = trees == null || trees.Length == 0 ? null : pine ? trees[0] : trees[Mathf.Min(trees.Length - 1, 1 + (v & 1))];
                    height = 1.75f + size / 15f * .8f + r * .25f;
                    solid = true;
                    break;
                }
                case Decor.FruitTree:
                    sprite = Palette.trees.Length > 1 ? Palette.trees[1 + v % Mathf.Max(1, Palette.trees.Length - 1)] : Pick(Palette.trees, v);
                    height = 1.75f + r * .4f;
                    solid = true;
                    break;
                case Decor.DeadTree:
                    sprite = Pick(Palette.deadTrees, v);
                    if (sprite == null) sprite = Pick(Palette.trees, v);
                    height = 1.9f + r * .5f;
                    solid = true;
                    break;
                case Decor.Rock:
                    sprite = Pick(Palette.rocks, v);
                    height = .45f + r * .35f;
                    solid = true;
                    break;
                case Decor.Tuft:
                case Decor.Flower:
                    sprite = Pick(Palette.tufts, v);
                    height = decor == Decor.Flower ? .38f : .32f + r * .12f;
                    break;
            }
            if (sprite == null) return;
            var go = new GameObject(decor.ToString());
            go.transform.SetParent(parent, false);
            float jx = (r - .5f) * .35f, jy = ((v / 255f) - .5f) * .15f;
            bool vent = decor == Decor.Vent;
            go.transform.position = CellSurface(new Vector2Int(x, y)) + new Vector3(jx, jy, 0f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = BbangPixelArt.FootPivot(sprite);
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
            renderer.sortingOrder = 0;
            renderer.flipX = (v & 1) == 1;
            float nativeHeight = sprite.rect.height / sprite.pixelsPerUnit;
            float scale = height / Mathf.Max(.01f, nativeHeight);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            if (decor == Decor.Tuft || decor == Decor.Flower) renderer.color = new Color(1f, 1f, 1f, .9f);
            if (vent) go.AddComponent<BbangSteam>();
            // 6차 피드백: 오브젝트 하단 그림자. 나무 · 바위 · 수정은 밑동 아래 둥근 그림자를 깝니다.
            if (solid || decor == Decor.Fern) AddShadow(go.transform, sprite.rect.width / sprite.pixelsPerUnit * scale * (decor == Decor.Rock || decor == Decor.IceRock ? .95f : .6f));
            if (solid) {
                // 줄기 · 바위 밑동만 막습니다(작은 원). 수관은 통과해 뒤로 지나갈 수 있습니다.
                var collider = go.AddComponent<CircleCollider2D>();
                collider.radius = (decor == Decor.Rock ? .22f : .13f) / scale;
                collider.offset = new Vector2(0f, .05f / scale);
            }
            if (decor == Decor.Tree || decor == Decor.FruitTree || decor == Decor.DeadTree || decor == Decor.Palm || decor == Decor.SnowPine
                || decor == Decor.Charred || decor == Decor.Crystal) _buildingTrees?.Add(renderer);
        }

        /// <summary>발밑 그림자(월드 폭 width). 부모 크기와 상관없이 같은 크기로 보입니다.</summary>
        public static SpriteRenderer AddShadow(Transform owner, float width, float alpha = .38f) {
            var shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            shadow.transform.SetParent(owner, false);
            shadow.sprite = BbangPixelArt.Shadow;
            shadow.sortingOrder = -60;
            shadow.color = new Color(0f, 0f, 0f, alpha / .45f * .45f);
            var ls = owner.lossyScale;
            float w = Mathf.Clamp(width, .25f, 3f);
            shadow.transform.localScale = new Vector3(w / Mathf.Max(.001f, Mathf.Abs(ls.x)), w / Mathf.Max(.001f, Mathf.Abs(ls.y)), 1f);
            shadow.transform.localPosition = new Vector3(0f, .02f / Mathf.Max(.001f, Mathf.Abs(ls.y)), 0f);
            return shadow;
        }

        /// <summary>손으로 그린 소품(쉼터 벤치 · 건초 · 울타리 등). 32px = 1칸 크기 그대로 놓습니다.</summary>
        private void SpawnProp(Transform parent, Decor decor, int x, int y, byte v, byte style) {
            bool fence = decor == Decor.Fence;
            int id = fence ? BbangWorldData.PropId("fence") : style;
            var sprite = Palette.Prop(id);
            if (sprite == null) return;
            var go = new GameObject(fence ? "Fence" : BbangWorldData.PropNames[Mathf.Clamp(id, 0, BbangWorldData.PropNames.Length - 1)]);
            go.transform.SetParent(parent, false);
            var center = CellSurface(new Vector2Int(x, y));
            bool flip = fence ? (style & 1) == 1 : (v & 1) == 1 && !BbangWorldData.IsSoftProp((byte)id) && id != BbangWorldData.PropId("lamppost") && id != BbangWorldData.PropId("signpost");
            // 울타리는 밭 쪽 셀 모서리(↗: 남동쪽 변, ↖: 남서쪽 변) 가운데에 세웁니다.
            float hx = Grid.cellSize.x * .5f, hy = Grid.cellSize.y * .5f;
            Vector3 offset = fence ? new Vector3(flip ? -hx * .5f : hx * .5f, -hy * .5f, 0f)
                : new Vector3(((v & 7) - 3.5f) * .03f, (((v >> 3) & 3) - 1.5f) * .02f, 0f);
            go.transform.position = center + offset;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
            renderer.flipX = flip;
            if (fence) {
                var edge = go.AddComponent<EdgeCollider2D>();
                float s = flip ? -1f : 1f;
                // 변을 따라 조금 길게(이웃 울타리와 틈이 없도록) 막습니다.
                edge.points = new[] { new Vector2(-hx * .88f * s, -hy * .86f + .1f), new Vector2(hx * .88f * s, hy * .86f + .1f) };
                edge.edgeRadius = .06f;
                return;
            }
            if (BbangWorldData.IsSoftProp((byte)id)) return;
            string name = BbangWorldData.PropNames[id];
            // 소품 밑에도 그림자(가로등 · 표지판처럼 가는 것은 작게)
            AddShadow(go.transform, name switch { "lamppost" or "signpost" => .35f, "well" or "tent" or "cart" => 1.1f, _ => .75f });
            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = name switch { "well" => .45f, "tent" => .5f, "cart" => .4f, "haystack" => .38f, "bench" => .3f, "log" => .3f,
                "lamppost" => .08f, "signpost" => .1f, _ => .22f };
            collider.offset = new Vector2(0f, .06f);
        }

        private static Sprite Pick(Sprite[] sprites, byte v) =>
            sprites == null || sprites.Length == 0 ? null : sprites[v % sprites.Length];

        // ── 랜드마크 ─────────────────────────────────────────────────
        private void BuildLandmarks() {
            var root = new GameObject("Landmarks").transform;
            root.SetParent(transform, false);
            var taxi = FindFirstObjectByType<MonsterTaxi>();
            foreach (var mark in Data.Landmarks) {
                var go = new GameObject("Landmark · " + mark.Name);
                go.transform.SetParent(root, false);
                go.transform.position = CellSurface(mark.Cell);
                var landmark = go.AddComponent<BbangLandmark>();
                landmark.Init(this, mark, taxi);
                LandmarkObjects.Add(landmark);
                if (BbangRunState.DiscoveredLandmarks.Contains(mark.Id)) Fog.RevealAround(mark.Cell, 5f);
            }
            // 식당 옆에 있던 테스트 택시는 새 정류장으로 대체합니다.
            if (taxi != null) taxi.gameObject.SetActive(false);
        }

        internal void NotifyDiscovered(BbangLandmark landmark) {
            Fog.RevealAround(landmark.Mark.Cell, 9f);
            LandmarkDiscovered?.Invoke(landmark.Mark);
        }

        // ── 플레이어 / 카메라 ─────────────────────────────────────────
        private SpriteRenderer[] _houseRenderers = Array.Empty<SpriteRenderer>();

        private void SetupPlayer() {
            if (PlayerComponent == null) return;
            // 하루는 식당 문 앞에서 시작합니다(건물 그림 뒤에 가려지지 않도록 바로 앞 칸).
            bool any = false;
            var bounds = new Bounds();
            foreach (var r in _houseRenderers) {
                if (r == null || !r.enabled) continue;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (any) {
                var start = new Vector3(bounds.center.x, bounds.min.y - .45f, Player.position.z);
                SortHouseByFootprint(bounds);
                // 10차: 새 외관은 문이 왼쪽 앞 벽에 있어서, 하루를 그 문 앞 디딤돌에서 시작합니다.
                if (ReplaceHouseArt(bounds, out var door)) start = new Vector3(door.x, door.y, Player.position.z);
                var body = PlayerComponent.GetComponent<Rigidbody2D>();
                if (body != null) body.position = start;
                Player.position = start;
            }
            var group = Bbang.UI.BbangUI.GetOrAdd<SortingGroup>(PlayerComponent.gameObject);
            group.sortingOrder = 0;
            // 10차: 식당 건물도 주인공과 같은 정렬 층에 둡니다. 층이 다르면 건물 뒤로 돌아가도 주인공이 지붕 위에 그려졌어요.
            var houseGroup = _houseRenderers.Length > 0 && _houseRenderers[0] != null ? _houseRenderers[0].GetComponentInParent<SortingGroup>() : null;
            if (houseGroup != null) houseGroup.sortingLayerID = group.sortingLayerID;
            // 낮 공격(6차): 기존 공격 컴포넌트 대신 마우스 방향 베기(BbangMelee)를 씁니다. 9차부터 짐승은 베기로만 잡습니다.
            var attack = PlayerComponent.GetComponent<Key._01.Scripts.Player.PlayerAttack>();
            if (attack != null) attack.enabled = false;
            var melee = Bbang.UI.BbangUI.GetOrAdd<BbangMelee>(PlayerComponent.gameObject);
            melee.Init(this, PlayerComponent);
            var juice = PlayerComponent.GetComponent<BbangCharacterJuice>();
            if (juice == null) {
                juice = PlayerComponent.gameObject.AddComponent<BbangCharacterJuice>();
                juice.Configure(true);
            }
            var move = PlayerComponent.MovementCompo;
            if (move != null) juice.RunningOverride = () => move != null && move.IsRunning;
            // 걷기 그림(다리를 번갈아 내딛는 4장). 통통 튀는 효과는 줄여 발걸음과 겹치지 않게 합니다.
            var bodyArt = MainRenderer(PlayerComponent.gameObject);
            if (BbangWalkAnimator.Attach(PlayerComponent.gameObject, bodyArt, "Bbang/Characters/player_walk_") != null) juice.BobScale = .45f;
            // 9차: 맞았을 때 깜빡 · 멈칫 · 화면 가장자리 어둡게(BbangHurtFlash).
            Bbang.UI.BbangUI.GetOrAdd<Bbang.FX.BbangHurtFlash>(PlayerComponent.gameObject).Init(bodyArt);
            PlayerStart = Player.position;
        }

        // 10차: 식당 외관(Resources/Bbang/World/restaurant.png, ClaudeTools/restaurant_art.py).
        // 낮 바닥이 1:1 마름모(45°)라 건물도 같은 각도로 그렸어요. 그림의 기준점(pivot)은 발자국 마름모의 앞 꼭짓점이고,
        // 마름모 반너비가 HouseFootprintPx(그림 px)예요. 그림을 바꾸면 이 두 값(과 문 자리)도 같이 맞추세요.
        private const float HouseFootprintPx = 204f;
        /// <summary>문 앞 디딤돌 바깥(발자국 좌표 u, v: 앞 꼭짓점 기준, 1 = 마름모 한 변).</summary>
        private static readonly Vector2 HouseDoorUV = new(-.2f, .23f);

        /// <summary>
        /// 6차 피드백(식당 에셋 2D 정돈): 회색 상자 모양 식당 대신 캐릭터와 같은 먹선으로 그린 2D 건물을 씌웁니다.
        /// 10차: 새 그림은 45° 발자국이라, 건물 충돌 모양 · 앞뒤 정렬 기준점도 그 발자국에 맞춥니다. 문 앞 자리를 door로 돌려줘요.
        /// </summary>
        private bool ReplaceHouseArt(Bounds bounds, out Vector3 door) {
            door = default;
            var art = Resources.Load<Sprite>("Bbang/World/restaurant");
            if (art == null || _houseRenderers.Length == 0 || _houseRenderers[0] == null) return false;
            var first = _houseRenderers[0];
            var parent = first.transform.parent;
            var go = new GameObject("Restaurant Art");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(bounds.center.x, bounds.min.y, first.transform.position.z);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = art;
            r.sortingLayerID = first.sortingLayerID;
            r.sortingOrder = first.sortingOrder;
            r.spriteSortPoint = SpriteSortPoint.Pivot;
            float k = bounds.size.x * 1.04f / Mathf.Max(.01f, art.rect.width / art.pixelsPerUnit);
            var ls = parent != null ? parent.lossyScale : Vector3.one;
            go.transform.localScale = new Vector3(k / Mathf.Max(.001f, Mathf.Abs(ls.x)), k / Mathf.Max(.001f, Mathf.Abs(ls.y)), 1f);
            foreach (var old in _houseRenderers) if (old != null) old.enabled = false;
            _houseRenderers = new[] { r };

            // 발자국(월드): 앞 꼭짓점 f, 반너비 a. 화면에서 u 방향 = (+a, +a), v 방향 = (-a, +a).
            float a = HouseFootprintPx / art.pixelsPerUnit * k;
            Vector3 f = go.transform.position;
            Vector3 At(float u, float v) => f + new Vector3((u - v) * a, (u + v) * a, 0f);
            var house = first.GetComponentInParent<House>();
            if (house != null) {
                // 부딪히는 모양을 새 발자국으로(조금 안쪽으로 줄여 처마 밑까지 다가갈 수 있게).
                foreach (var poly in house.GetComponents<PolygonCollider2D>()) {
                    if (poly.isTrigger) continue;
                    const float m = .04f;
                    poly.points = new[] { At(m, m), At(1f - m, m), At(1f - m, 1f - m), At(m, 1f - m) }
                        .Select(w => (Vector2)house.transform.InverseTransformPoint(w)).ToArray();
                }
                // 앞뒤 정렬 기준점 = 발자국 한가운데.
                var sorting = house.GetComponentInChildren<SortingGroup>();
                if (sorting != null) {
                    var sp = sorting.transform.position;
                    var center = At(.5f, .5f);
                    // 자식(그림)은 제자리에 두고 기준점만 옮깁니다.
                    var kids = new List<(Transform t, Vector3 p)>();
                    foreach (Transform c in sorting.transform) kids.Add((c, c.position));
                    sorting.transform.position = new Vector3(center.x, center.y, sp.z);
                    foreach (var (t, p) in kids) t.position = p;
                }
            }
            door = At(HouseDoorUV.x, HouseDoorUV.y) + new Vector3(0f, -.22f, 0f);
            return true;
        }

        /// <summary>캐릭터의 몸 그림(가장 큰 스프라이트).</summary>
        public static SpriteRenderer MainRenderer(GameObject owner) {
            SpriteRenderer best = null;
            float area = 0f;
            foreach (var r in owner.GetComponentsInChildren<SpriteRenderer>(true)) {
                string n = r.name;
                if (r.sprite == null || n.Contains("Minimap") || n.Contains("Attack") || n.Contains("Weapon") || n.Contains("Shadow")) continue;
                float a = r.sprite.rect.width * r.sprite.rect.height;
                if (a > area) { area = a; best = r; }
            }
            return best;
        }

        /// <summary>
        /// 식당 건물은 키가 커서 그림 한가운데를 기준으로 앞뒤를 가리면 문 앞에 선 캐릭터 머리가 건물 밑단에 가려집니다.
        /// 바닥 마름모의 한가운데를 기준점으로 삼는 정렬 묶음으로 옮겨, 건물 앞에 서면 앞에, 뒤로 돌아가면 뒤에 그려지게 합니다.
        /// </summary>
        private void SortHouseByFootprint(Bounds bounds) {
            if (_houseRenderers.Length == 0 || _houseRenderers[0] == null) return;
            var house = _houseRenderers[0].GetComponentInParent<House>();
            if (house == null || house.GetComponentInChildren<SortingGroup>() != null) return;
            var root = new GameObject("House Sorting").transform;
            root.SetParent(house.transform, false);
            root.position = new Vector3(bounds.center.x, bounds.min.y + bounds.size.x * .25f, house.transform.position.z);
            var group = root.gameObject.AddComponent<SortingGroup>();
            group.sortingLayerID = _houseRenderers[0].sortingLayerID;
            group.sortingOrder = 0;
            foreach (var r in _houseRenderers)
                if (r != null) r.transform.SetParent(root, true);
#if UNITY_EDITOR
            Debug.Log($"[Bbang] 식당 건물 정렬 기준 y={root.position.y:0.00} (건물 아래 {bounds.min.y:0.00} · 폭 {bounds.size.x:0.00}) · 층 {group.sortingLayerName}");
#endif
        }

        private void SetupCamera() {
            // 10차: 앞뒤 정렬을 화면 위아래(y)로. 프로젝트가 실제로 쓰는 파이프라인은 3D용 UniversalRenderer라서
            // Renderer2D 에셋의 "사용자 축 (0,1,0)" 설정이 적용되지 않았어요(카메라와의 거리순 → 카메라가 따라다니는 주인공이 늘 맨 위).
            // 카메라에 직접 걸어 두면 건물 · 나무 뒤로 가면 가려지고 앞에 서면 앞에 그려져요.
            var main = Camera.main;
            if (main != null) {
                main.transparencySortMode = TransparencySortMode.CustomAxis;
                main.transparencySortAxis = new Vector3(0f, 1f, 0f);
            }
            var cam = FindFirstObjectByType<CinemachineCamera>();
            if (cam == null) return;
            var lens = cam.Lens;
            lens.OrthographicSize = 5.2f;
            cam.Lens = lens;
            // 8차: 카메라가 혼자 흔들리거나 늦게 미끄러지는 느낌을 없앱니다(흔들림 소음 끔 · 앞질러 보기 끔 · 따라가는 지연 짧게).
            var composer = cam.GetComponent<CinemachinePositionComposer>();
            if (composer != null) {
                composer.Damping = new Vector3(.15f, .15f, .15f);
                var look = composer.Lookahead;
                look.Enabled = false;
                composer.Lookahead = look;
            }
            foreach (var noise in cam.GetComponents<CinemachineBasicMultiChannelPerlin>()) noise.enabled = false;
        }

        private void HandleNight() {
            BbangSfx.Ambience("night", .3f);
        }

        private void HandleDeepNight() {
            Forage?.SpawnPursuer();
        }

        /// <summary>
        /// 지금 있는 곳 이름. 7차: 특산품 구역 이름(사과 과수원 · 불꽃 고추 비탈 …)을 그대로 보여 줘서
        /// 어디서 무엇이 나는지 걸으면서 익히게 합니다. 발견한 장소 바로 옆이면 그 장소 이름을 씁니다.
        /// </summary>
        public string AreaLabel(Vector2Int cell) {
            var biome = Data.At(cell);
            if (biome == Biome.Border) return BbangRegions.Title(Data.RegionAt(cell)) + " 끝자락";
            if ((cell - Data.Center).sqrMagnitude < 11 * 11) return "식당 앞마당";
            var near = Data.NearestLandmark(cell, 6f);
            if (near != null && BbangRunState.DiscoveredLandmarks.Contains(near.Id)) return near.Name;
            var zone = Forage != null ? Forage.ZoneAt(cell) : null;
            return zone != null && !string.IsNullOrEmpty(zone.Name) ? zone.Name : Data.BiomeName(biome);
        }

        /// <summary>지금 있는 구역의 특산품(HUD 위치 표시 옆 아이콘).</summary>
        public BbangZones.Zone ZoneHere => Forage != null ? Forage.ZoneAt(PlayerCell) : null;
    }
}
