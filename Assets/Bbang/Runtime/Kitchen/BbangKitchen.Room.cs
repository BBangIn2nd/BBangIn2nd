using System.Collections.Generic;
using Bbang.FX;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bbang.Kitchen {
    /// <summary>식당 방 짓기: 바닥 · 벽 · 조리대 · 식탁 · 조명. 모든 좌표는 BbangIso 격자 기준입니다.</summary>
    public sealed partial class BbangKitchen {
        /// <summary>식당 가로(gx) · 세로(gy) 칸 수. 비둘기 부동산에서 넓히면 커집니다(12×10 → 18×13).</summary>
        public int W { get; private set; } = 12;
        public int D { get; private set; } = 10;
        private const int FloorOrder = -3000, RugOrder = -2900, WallOrder = -2500, DecalOrder = -2400;
        /// <summary>손님이 드나드는 문(뒤-왼쪽 벽, 왼쪽 끝).</summary>
        public Vector2Int DoorCell => new(1, D - 1);
        /// <summary>방 크기 · 테이블 수가 바뀌었을 때(주방을 다시 지은 뒤).</summary>
        public event System.Action RoomRebuilt;

        private BbangKitchenPalette _palette;
        private Transform _room, _lightsRoot;
        private bool[,] _blocked = new bool[12, 10];
        private int _builtRoomLevel = -1, _builtTables = -1;
        private string _builtExtra = "";
        private readonly List<BbangGlowLight> _warmLights = new();
        private BbangGlowLight _moonLight, _kitchenLight;
        private float _ambientDark;

        // 번들 그림의 아이소 치수(px): 바닥 꼭짓점 x, 오른쪽 면(gx) 폭, 왼쪽 면(gy) 폭, 윗면 높이
        private readonly struct Shape {
            public readonly float Bx, Rgx, Lgy, Top;
            public Shape(float bx, float rgx, float lgy, float top) { Bx = bx; Rgx = rgx; Lgy = lgy; Top = top; }
        }
        private static readonly Shape CounterShape = new(360, 315, 360, 255);
        private static readonly Shape LongCounterShape = new(642, 337, 642, 253);
        private static readonly Shape CookerShape = new(316, 258, 316, 264);
        private static readonly Shape FridgeShape = new(312, 242, 312, 0);
        private static readonly Shape TableShape = new(325, 278, 325, 330);
        private static readonly Shape StoolShape = new(221, 214, 221, 200);
        private static readonly Shape CabinetShape = new(179, 309, 179, 0);
        private static readonly Shape VaseShape = new(214, 200, 214, 0);

        public bool IsBlocked(int x, int y) => x < 0 || y < 0 || x >= W || y >= D || _blocked[x, y] || MerchantBlocks(x, y) || RealtorBlocks(x, y);
        public Sprite PlateSprite => _palette != null ? _palette.plate : null;

        // ── 기본 도구 ─────────────────────────────────────────────────
        private SpriteRenderer Renderer(Transform parent, Sprite sprite, int order, bool flip = false, float scale = 1f, string name = null) {
            var sr = new GameObject(name ?? (sprite != null ? sprite.name : "Sprite")).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent, false);
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.flipX = flip;
            sr.transform.localScale = Vector3.one * scale;
            return sr;
        }

        /// <summary>그림의 px 위치(왼쪽 아래 기준, 뒤집기 전)가 world 지점에 오도록 놓습니다.</summary>
        private static void Anchor(SpriteRenderer sr, Vector2 px, Vector3 world, float scale = 1f) {
            var s = sr.sprite;
            if (s == null) { sr.transform.position = world; return; }
            float ppu = s.pixelsPerUnit;
            Vector2 pivot = s.pivot;
            float dx = sr.flipX ? pivot.x - px.x : px.x - pivot.x;
            sr.transform.position = world - new Vector3(dx / ppu * scale, (px.y - pivot.y) / ppu * scale, 0f);
        }

        private sealed class Placed {
            public Transform Root;
            public Vector3 Center;
            public float Top;
            public float Ex, Ey;
            public SpriteRenderer Renderer;
        }

        /// <summary>fx, fy = 발자국(바닥 면)의 앞쪽 꼭짓점 격자 좌표.</summary>
        /// <param name="sortAt">
        /// 앞뒤를 가리는 기준점(월드). 비우면 발자국 한가운데.
        /// 10차: 벽에 붙은 조리대 · 배식대는 벽선을 기준점으로 씁니다. 발자국 가운데를 쓰면 옆 칸 조리대 앞에 선 요리사 · 알바보다
        /// 기준점이 앞(아래)에 놓여, 키 큰 화덕 · 오븐이 사람을 덮어 잘린 것처럼 보였습니다. 벽에 붙은 가구 뒤로는 아무도 못 들어가니
        /// 벽선으로 밀어도 가구끼리의 순서(같은 벽을 따라 같은 만큼 밀림)는 그대로입니다.
        /// </param>
        private Placed Prop(string name, Sprite sprite, Shape shape, float fx, float fy, bool flip, float scale = 1f, float sortLift = 0f, Vector3? sortAt = null) {
            float ex = (flip ? shape.Lgy : shape.Rgx) / 319f * scale, ey = (flip ? shape.Rgx : shape.Lgy) / 319f * scale;
            Vector3 bottom = BbangIso.World(fx, fy);
            Vector3 center = BbangIso.World(fx + ex * .5f, fy + ey * .5f);
            var root = new GameObject(name).transform;
            root.SetParent(_room, false);
            root.position = (sortAt ?? center) + new Vector3(0f, sortLift, 0f);
            root.gameObject.AddComponent<SortingGroup>();
            var sr = Renderer(root, sprite, 0, flip, scale, "Art");
            Anchor(sr, new Vector2(shape.Bx, 0f), bottom, scale);
            return new Placed { Root = root, Center = center, Top = shape.Top / 640f * scale, Ex = ex, Ey = ey, Renderer = sr };
        }

        /// <summary>뒤-오른쪽 벽(gx 끝)에 붙여, -gx(왼쪽 아래)를 바라보게 놓습니다.</summary>
        private Placed AgainstRight(string name, Sprite sprite, Shape shape, int cellGy, int span = 1) {
            float ex = shape.Rgx / 319f, ey = shape.Lgy / 319f;
            float fy = cellGy - .5f + (span - ey) * .5f;
            return Prop(name, sprite, shape, W - .5f - ex, fy, false, 1f, 0f, BbangIso.World(W - .5f, fy + ey * .5f));
        }

        /// <summary>뒤-왼쪽 벽(gy 끝)에 붙여, -gy(오른쪽 아래)를 바라보게 놓습니다(번들 그림은 좌우 반전).</summary>
        private Placed AgainstLeft(string name, Sprite sprite, Shape shape, int cellGx, bool flip = true, int span = 1) {
            float ex = (flip ? shape.Lgy : shape.Rgx) / 319f, ey = (flip ? shape.Rgx : shape.Lgy) / 319f;
            float fx = cellGx - .5f + (span - ex) * .5f;
            return Prop(name, sprite, shape, fx, D - .5f - ey, flip, 1f, 0f, BbangIso.World(fx + ex * .5f, D - .5f));
        }

        private Placed Free(string name, Sprite sprite, Shape shape, float gx, float gy, bool flip = false, float scale = 1f, float sortLift = 0f) {
            float ex = (flip ? shape.Lgy : shape.Rgx) / 319f * scale, ey = (flip ? shape.Rgx : shape.Lgy) / 319f * scale;
            return Prop(name, sprite, shape, gx - ex * .5f, gy - ey * .5f, flip, scale, sortLift);
        }

        private SpriteRenderer OnTop(Placed prop, Sprite sprite, float scale = 1f, Vector2 offset = default, int order = 5, string name = null) {
            var sr = Renderer(prop.Root, sprite, order, false, scale, name);
            sr.transform.position = prop.Center + new Vector3(offset.x, prop.Top + offset.y, 0f);
            return sr;
        }

        private void WallDecal(Sprite sprite, bool rightWall, float from, float height, int order = DecalOrder, Color? tint = null) {
            if (sprite == null) return;
            var sr = Renderer(_room, sprite, order, rightWall, 1f, sprite.name);
            Vector3 corner = rightWall ? BbangIso.World(W - .5f, from - .5f) : BbangIso.World(from - .5f, D - .5f);
            Anchor(sr, Vector2.zero, corner + new Vector3(0f, height, 0f));
            if (tint.HasValue) sr.color = tint.Value;
        }

        // ── 방 짓기 ──────────────────────────────────────────────────
        private bool IsKitchenCell(int gx, int gy) => BbangKitchenLayout.IsKitchenCell(new Vector2Int(W, D), gx, gy)
                                                      || BbangKitchenLayout.IsStationAisle(_builtRoomLevel, gx, gy);

        /// <summary>부동산 단계에 맞춰 방 크기를 정합니다.</summary>
        private void ApplyRoomSize() {
            int level = BbangUpgrades.Level(UpgradeKind.Room);
            var size = BbangKitchenLayout.RoomSize(level);
            W = size.x;
            D = size.y;
            _blocked = new bool[W, D];
            _builtRoomLevel = level;
            _builtTables = BbangUpgrades.Tables;
            _builtExtra = BbangUpgrades.ExtraKey;
        }

        /// <summary>영업 준비 중에 식당을 넓히거나 테이블을 들이면 방을 새로 짓습니다.</summary>
        private void OnUpgradesChanged() {
            if (this == null || _room == null) return;
            if (BbangUpgrades.Level(UpgradeKind.Room) == _builtRoomLevel && BbangUpgrades.Tables == _builtTables
                && BbangUpgrades.ExtraKey == _builtExtra) return;
            if (Serving) { _rebuildPending = true; return; }
            RebuildRoom();
        }

        private bool _rebuildPending;

        public void RebuildRoom() {
            _rebuildPending = false;
            foreach (var station in Stations) if (station != null) station.ClearAll();
            Stations.Clear();
            Tables.Clear();
            _warmLights.Clear();
            _pools.Clear();
            BbangGlowLight.Active.Clear();
            if (_room != null) { _room.gameObject.SetActive(false); Destroy(_room.gameObject); }
            if (_lightsRoot != null) Destroy(_lightsRoot.gameObject);
            if (_shade != null) Destroy(_shade.gameObject);
            if (_shadeTex != null) Destroy(_shadeTex);
            _shade = null;
            _shadeTex = null;
            ApplyRoomSize();
            BuildRoom();
            PlaceCamera();
            if (Chef != null) Chef.Teleport(ChefStart);
            ResetHelpers();
            PlaceMerchant();
            PlaceRealtor();
            RoomRebuilt?.Invoke();
            Toast($"구구 씨가 공사를 마쳤어요! 식당 {W}×{D} · 테이블 {Tables.Count}개", "home", true);
            BbangSfx.Play("stamp", .7f);
            Punch(.8f);
        }

        /// <summary>요리사가 하루를 시작하는 자리(주방 가운데).</summary>
        public Vector2 ChefStart => new(W - 2.6f, D - 3.4f);

        private void BuildRoom() {
            _room = new GameObject("Room").transform;
            _room.SetParent(transform, false);
            var p = _palette;

            // 바닥: 주방은 밝은 타일, 홀은 무늬 타일. 앞쪽 가장자리는 두께가 드러나 디오라마처럼 보입니다.
            var floor = new GameObject("Floor").transform;
            floor.SetParent(_room, false);
            for (int gx = 0; gx < W; gx++)
                for (int gy = 0; gy < D; gy++) {
                    // 앞줄(깊이가 작은 칸)이 뒷줄의 옆면을 덮도록 깊이 순서를 직접 매깁니다.
                    int order = FloorOrder + (W + D - (gx + gy));
                    var tile = Renderer(floor, IsKitchenCell(gx, gy) ? p.tileKitchen : p.tileDining, order, false, 1.004f, $"Tile {gx},{gy}");
                    Anchor(tile, new Vector2(319f, 316f), BbangIso.World(gx, gy), 1.004f);
                }
            // 방 아래로 떨어지는 그림자(방이 허공에 떠 보이도록)
            var drop = Renderer(_room, BbangPixelArt.Glow, FloorOrder - 50, false, 1f, "Room Shadow");
            drop.transform.position = BbangIso.World((W - 1) * .5f, (D - 1) * .5f) + new Vector3(0f, -.6f, 0f);
            drop.transform.localScale = new Vector3(15f * (W + D) / 22f, 7f * (W + D) / 22f, 1f);
            drop.color = new Color(0f, 0f, 0f, .55f);

            if (p.rug != null) {
                var rug = Renderer(_room, p.rug, RugOrder, false, 1f, "Rug");
                rug.transform.position = BbangIso.World(1.6f, 3.6f);
            }

            // 벽
            int kitchenX = W - BbangKitchenLayout.KitchenWidth, kitchenY = D - BbangKitchenLayout.KitchenDepth;
            for (int gx = 0; gx < W; gx++) {
                var wall = Renderer(_room, gx >= kitchenX ? p.wallKitchen : p.wallDining, WallOrder, false, 1f, "Wall L" + gx);
                Anchor(wall, Vector2.zero, BbangIso.World(gx - .5f, D - .5f));
            }
            int extraSlots = BbangKitchenLayout.ExtraStationSlots(_builtRoomLevel);
            for (int gy = 0; gy < D; gy++) {
                var wall = Renderer(_room, gy >= kitchenY - extraSlots ? p.wallKitchen : p.wallDining, WallOrder, true, 1f, "Wall R" + gy);
                Anchor(wall, Vector2.zero, BbangIso.World(W - .5f, gy - .5f));
            }

            // 벽 장식: 넓어진 식당은 창문이 늘어납니다.
            WallDecal(p.door, false, DoorCell.x, 0f, DecalOrder, new Color(.62f, .62f, .62f));
            WallDecal(p.windowNight, false, 3, .05f);
            WallDecal(p.menuBoard, false, 5, .55f);
            for (int gx = 6; gx <= kitchenX - 2; gx += 3) WallDecal(p.windowNight, false, gx, .05f);
            WallDecal(p.garland, false, 2.6f, 1.32f, DecalOrder + 1);
            if (W >= 16) WallDecal(p.garland, false, 8.6f, 1.32f, DecalOrder + 1);
            WallDecal(p.potRack, false, kitchenX, .78f);
            WallDecal(p.knifeRack, true, D - 3, .74f);
            WallDecal(p.menuStrip, true, 1, .52f);
            if (kitchenY - extraSlots >= 5) WallDecal(p.windowNight, true, kitchenY - extraSlots - 2, .05f);
            WallDecal(p.garland, true, 0, 1.28f);

            // 주방 라인(뒤-오른쪽 벽)
            AgainstRight("Fridge", p.fridge, FridgeShape, D - 1);
            var board = AgainstRight("Station 도마", p.counterLong, LongCounterShape, D - 3, 2);
            OnTop(board, p.board, 1f, new Vector2(-.02f, 0f), 5, "Cutting Board");
            var stove = AgainstRight("Station 화덕", p.cooker, CookerShape, D - 4);
            var pan = OnTop(stove, p.pan, .95f, new Vector2(-.04f, -.01f), 5, "Pan");
            var oven = AgainstRight("Station 오븐", p.cooker, CookerShape, D - 5);
            var drinks = AgainstRight("Station 음료대", p.counter, CounterShape, D - 6);
            OnTop(drinks, p.pitcher, 1f, new Vector2(.02f, 0f), 5, "Pitcher");
            for (int gy = kitchenY; gy <= D - 1; gy++) _blocked[W - 1, gy] = true;

            AddStation(StationKind.Board, "도마", board, D - 2.5f);
            AddStation(StationKind.Stove, "화덕", stove, D - 4f);
            AddStation(StationKind.Oven, "오븐", oven, D - 5f);
            AddStation(StationKind.Drinks, "음료대", drinks, D - 6f);
            // 15차: 넓힌 만큼 주방 줄 아래로 조리대를 한 자리씩 더(종류는 부동산 창에서 고름).
            for (int i = 0; i < extraSlots; i++) {
                var cell = BbangKitchenLayout.ExtraStationCell(new Vector2Int(W, D), i);
                var kind = BbangUpgrades.ExtraStation(i);
                Placed extra;
                string label;
                switch (kind) {
                    case StationKind.Board:
                        extra = AgainstRight("Station 도마+" + (i + 1), p.counter, CounterShape, cell.y);
                        OnTop(extra, p.board, .8f, new Vector2(-.02f, 0f), 5, "Cutting Board");
                        label = "도마";
                        break;
                    case StationKind.Oven:
                        extra = AgainstRight("Station 오븐+" + (i + 1), p.cooker, CookerShape, cell.y);
                        label = "오븐";
                        break;
                    case StationKind.Drinks:
                        extra = AgainstRight("Station 음료대+" + (i + 1), p.counter, CounterShape, cell.y);
                        OnTop(extra, p.pitcher, 1f, new Vector2(.02f, 0f), 5, "Pitcher");
                        label = "음료대";
                        break;
                    default:
                        extra = AgainstRight("Station 화덕+" + (i + 1), p.cooker, CookerShape, cell.y);
                        OnTop(extra, p.pan, .95f, new Vector2(-.04f, -.01f), 5, "Pan");
                        label = "화덕";
                        kind = StationKind.Stove;
                        break;
                }
                _blocked[cell.x, cell.y] = true;
                AddStation(kind, label, extra, cell.y);
            }

            // 배식대(뒤-왼쪽 벽, 주방 쪽)
            for (int i = 0; i < 3; i++) {
                int gx = W - 2 - i;
                var pass = AgainstLeft("Pass " + (i + 1), p.counter, CounterShape, gx);
                _blocked[gx, D - 1] = true;
                var station = AddPass(pass, gx, i);
                station.Number = i + 1;
            }
            // 홀 장식
            AgainstLeft("Cabinet", p.cabinet, CabinetShape, 0, false);
            _blocked[0, D - 1] = true;
            if (p.vase != null) {
                Free("Vase", p.vase, VaseShape, kitchenX - 1, D - 1, false, .9f);
                _blocked[kitchenX - 1, D - 1] = true;
            }

            // 식탁: 부동산 단계 · 테이블 수에 맞춰 자리를 채웁니다(식탁 칸, 의자 칸).
            var slots = BbangKitchenLayout.Slots(BbangUpgrades.Level(UpgradeKind.Room));
            int tableCount = Mathf.Min(BbangUpgrades.Tables, slots.Count);
            var layout = slots.GetRange(0, tableCount).ToArray();
            for (int i = 0; i < layout.Length; i++) {
                var (t, s) = layout[i];
                var table = Free("Table " + (i + 1), p.table, TableShape, t.x, t.y);
                var stool = Free("Stool " + (i + 1), p.stool, StoolShape, s.x, s.y, false, .86f, .03f);
                _blocked[t.x, t.y] = _blocked[s.x, s.y] = true;
                AddFootShadow(table.Root, table.Center, 1.05f);
                AddFootShadow(stool.Root, BbangIso.World(s.x, s.y), .55f);
                var lantern = OnTop(table, p.lantern, .82f, new Vector2(.12f, -.02f), 6, "Lantern");
                var flame = Renderer(table.Root, BbangPixelArt.Glow, 7, false, 1f, "Flame Glow");
                flame.transform.position = lantern.transform.position + new Vector3(0f, .21f, 0f);
                flame.color = new Color(1f, 1f, 1f, 0f);
                var light = BbangLight.Create(table.Root, "Lantern Light", table.Center + new Vector3(0f, .15f, 0f), 0f, 2.1f);
                _warmLights.Add(light);
                // 등불 아래 바닥에 번지는 빛 웅덩이
                var pool = Renderer(_room, BbangPixelArt.Glow, RugOrder + 5, false, 1f, "Light Pool " + (i + 1));
                pool.transform.position = table.Center + new Vector3(0f, -.05f, 0f);
                pool.transform.localScale = new Vector3(3.4f, 2f, 1f);
                pool.color = new Color(1f, 1f, 1f, 0f);
                _pools.Add(pool);
                var top = new GameObject("Top").transform;
                top.SetParent(table.Root, false);
                top.position = table.Center + new Vector3(-.08f, table.Top, 0f);
                Tables.Add(new KitchenTable {
                    Index = i, Table = t, Seat = s, FaceLeft = t.y > s.y, Top = top, Light = light, LanternFlame = flame
                });
            }

            BuildLights();
        }

        private BbangStation AddStation(StationKind kind, string label, Placed prop, float midGy, SpriteRenderer tool = null) {
            var station = prop.Root.gameObject.AddComponent<BbangStation>();
            float front = W - .5f - prop.Ex;
            station.Init(this, kind, label, new Vector2(front, midGy), prop.Center, prop.Top, tool);
            Stations.Add(station);
            return station;
        }

        private BbangStation AddPass(Placed prop, int gx, int index) {
            var station = prop.Root.gameObject.AddComponent<BbangStation>();
            float front = D - .5f - prop.Ey;
            station.Init(this, StationKind.Pass, "배식대", new Vector2(gx, front), prop.Center, prop.Top, null);
            Stations.Add(station);
            return station;
        }

        // ── 조명 ─────────────────────────────────────────────────────
        private void BuildLights() {
            var lights = new GameObject("Lights").transform;
            lights.SetParent(transform, false);
            _lightsRoot = lights;
            _kitchenLight = BbangLight.Create(lights, "Kitchen Lamp", BbangIso.World(W - 2.4f, D - 3.4f) + new Vector3(0f, .5f, 0f), 1f, 4.6f);
            _moonLight = BbangLight.Create(lights, "Moonlight", BbangIso.World(W * .38f, D - 1.4f) + new Vector3(0f, .6f, 0f), .45f, 2.8f);
            var door = BbangLight.Create(lights, "Door Lamp", BbangIso.World(1f, D - 1.3f) + new Vector3(0f, .6f, 0f), .6f, 1.7f);
            BuildShade();
            _warmLights.Add(door);
        }

        /// <summary>가구 밑에 깔리는 둥근 그림자(바닥에 붙어 보이게).</summary>
        private void AddFootShadow(Transform parent, Vector3 center, float width) {
            var shadow = Renderer(_room, BbangPixelArt.Shadow, RugOrder + 20, false, 1f, parent.name + " Shadow");
            shadow.transform.position = center + new Vector3(0f, -.02f, 0f);
            shadow.transform.localScale = new Vector3(width * 1.6f, width * 1.6f, 1f);
            shadow.color = new Color(0f, 0f, 0f, .38f);
        }

        private readonly List<SpriteRenderer> _pools = new();

        private void UpdateAmbience(float dt) {
            float lit = Serving || _lanternsOn ? 1f : 0f;
            _lanternLevel = Mathf.MoveTowards(_lanternLevel, lit, dt * .8f);
            for (int i = 0; i < Tables.Count; i++) {
                var table = Tables[i];
                // 한 식탁씩 차례로 불이 켜집니다.
                float stagger = Mathf.Clamp01(_lanternLevel * (Tables.Count + 1) - i);
                // 8차: 불빛이 일렁이는 연출 · 떠다니는 먼지는 뺐습니다(가만한 불빛).
                const float flicker = 1f;
                if (table.Light != null) table.Light.intensity = 1.15f * stagger * flicker;
                if (table.LanternFlame != null) table.LanternFlame.color = new Color(1f, 1f, 1f, .55f * stagger * flicker);
                if (i < _pools.Count && _pools[i] != null) _pools[i].color = new Color(1f, 1f, 1f, .1f * stagger * flicker);
            }
            if (_warmLights.Count > Tables.Count) _warmLights[Tables.Count].intensity = .55f * (.6f + .4f * _lanternLevel);
            _ambientDark = Mathf.Lerp(.32f, .6f, _lanternLevel);
            if (_moonLight != null) _moonLight.intensity = .42f;
        }

        private bool _lanternsOn;
        private float _lanternLevel;
    
        // ── 어둠 막: 화면을 덮는 저해상도 그림에 불빛 자리만 구멍을 뚫습니다 ───────
        private const int ShadeW = 160, ShadeH = 90;
        private SpriteRenderer _shade;
        private Texture2D _shadeTex;
        private Color32[] _shadePx;
        private float _shadeAt;

        private void BuildShade() {
            _shadeTex = new Texture2D(ShadeW, ShadeH, TextureFormat.RGBA32, false) {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave, name = "Bbang Kitchen Shade"
            };
            _shadePx = new Color32[ShadeW * ShadeH];
            var sprite = Sprite.Create(_shadeTex, new Rect(0, 0, ShadeW, ShadeH), new Vector2(.5f, .5f), ShadeW, 0, SpriteMeshType.FullRect);
            sprite.name = "Bbang Kitchen Shade";
            _shade = new GameObject("Night Shade").AddComponent<SpriteRenderer>();
            _shade.transform.SetParent(transform, false);
            _shade.sprite = sprite;
            _shade.sortingOrder = 3990;
        }

        private void UpdateShade() {
            if (_shade == null || Camera == null) return;
            float h = Camera.orthographicSize * 2f, w = h * Camera.aspect;
            Vector3 c = Camera.transform.position;
            _shade.transform.position = new Vector3(c.x, c.y, 0f);
            _shade.transform.localScale = new Vector3(w, h / ((float)ShadeH / ShadeW), 1f);
            if (Time.unscaledTime < _shadeAt) return;
            _shadeAt = Time.unscaledTime + 1f / 30f;
            var lights = BbangGlowLight.Active;
            float baseDark = _ambientDark;
            float x0 = c.x - w * .5f, y0 = c.y - h * .5f;
            float sx = w / ShadeW, sy = h / ShadeH;
            int n = 0;
            for (int j = 0; j < ShadeH; j++) {
                float y = y0 + (j + .5f) * sy;
                for (int i = 0; i < ShadeW; i++) {
                    float x = x0 + (i + .5f) * sx;
                    float lit = 0f;
                    for (int k = 0; k < lights.Count; k++) {
                        var l = lights[k];
                        if (l.intensity <= .001f) continue;
                        float dx = (x - l.Position.x) / l.Radius, dy = (y - l.Position.y) / (l.Radius * .62f);
                        float d2 = dx * dx + dy * dy;
                        if (d2 >= 1f) continue;
                        float f = 1f - d2;
                        lit += l.intensity * f * f;
                    }
                    float a = baseDark * (1f - Mathf.Clamp01(lit));
                    _shadePx[n++] = new Color32(6, 6, 9, (byte)(a * 255f));
                }
            }
            _shadeTex.SetPixels32(_shadePx);
            _shadeTex.Apply(false);
        }
    }
}
