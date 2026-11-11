using System.Collections.Generic;
using Bbang.FX;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using PlayerComponent = Key._01.Scripts.Player.Player;

namespace Bbang.World {
    /// <summary>
    /// 해가 기울면 화면이 어두워지고, 밤에는 그림자 괴물이 깨어나 플레이어를 쫓습니다.
    /// 식당 · 택시 정류장 · 발견한 랜드마크의 등불 근처는 안전지대이고, F 등불로 괴물을 쫓아낼 수 있습니다.
    /// </summary>
    public sealed class BbangNightfall : MonoBehaviour {
        public static BbangNightfall Instance { get; private set; }

        // 어둠 지도(카메라 화면을 덮는 저해상도 텍스처)
        private const int TexW = 128, TexH = 72;
        private Texture2D _darkTex;
        private Color32[] _darkPx;
        private SpriteRenderer _dark;
        private float _darkAt;
        private Camera _camera;

        private BbangDayWorld _world;
        private PlayerComponent _player;
        private readonly List<BbangShade> _shades = new();
        private readonly List<Vector3> _lightPos = new();
        private readonly List<float> _lightRadius = new();
        private float _spawnAt;
        private float _flashUntil, _flashReadyAt;
        private float _flashRadiusBoost;
        private int _lastWarnStep = -1;

        public static float FlashCooldown => Bbang.Kitchen.BbangUpgrades.LanternCooldown;
        /// <summary>16차: 그림자를 쓰러뜨리면 떨어지는 "그림자 먹물", 자정의 밤 짐승을 쓰러뜨리면 떨어지는 "칠흑 고기"(재료 번호).</summary>
        public const int ShadowInkId = 301, BeastMeatId = 302;
        public float FlashCooldown01 => Mathf.Clamp01((_flashReadyAt - Time.time) / FlashCooldown);
        public bool FlashReady => Time.time >= _flashReadyAt;
        public float Darkness { get; private set; }
        public bool PlayerSafe { get; private set; }
        public int ShadeCount => _shades.Count;
        public IReadOnlyList<BbangShade> Shades => _shades;

        public void Init(BbangDayWorld world) {
            Instance = this;
            _world = world;
            _player = world.PlayerComponent;
            _camera = Camera.main;
            _darkTex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false) {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Bbang Darkness"
            };
            _darkPx = new Color32[TexW * TexH];
            var go = new GameObject("Bbang Darkness");
            _dark = go.AddComponent<SpriteRenderer>();
            _dark.sprite = Sprite.Create(_darkTex, new Rect(0, 0, TexW, TexH), new Vector2(.5f, .5f), 1f);
            _dark.sortingOrder = 3990;
            _dark.enabled = false;
        }

        private void OnDestroy() {
            if (Instance == this) Instance = null;
            if (_darkTex != null) Destroy(_darkTex);
            if (_dark != null) Destroy(_dark.gameObject);
            foreach (var shade in _shades) if (shade != null) Destroy(shade.gameObject);
        }

        private GameManager Game => GameManager.Instance;

        // ── 빛 ──────────────────────────────────────────────────────
        private void CollectLights() {
            _lightPos.Clear();
            _lightRadius.Clear();
            void Add(Vector3 p, float r) { _lightPos.Add(p); _lightRadius.Add(r); }
            Add(_world.HomePosition + new Vector3(0f, -.4f, 0f), 7.5f);
            foreach (var mark in _world.LandmarkObjects) {
                if (mark == null) continue;
                bool taxi = mark.Mark.Kind == LandmarkKind.TaxiStop;
                if (!taxi && !mark.Discovered) continue;
                Add(mark.transform.position, taxi ? 5.5f : 4f);
            }
        }

        /// <summary>그 위치가 등불(안전지대) 안인지. 괴물은 들어오지 않습니다.</summary>
        public bool IsLit(Vector3 position, float margin = 0f) {
            for (int i = 0; i < _lightPos.Count; i++) {
                float r = _lightRadius[i] * .8f + margin;
                if (((Vector2)(position - _lightPos[i])).sqrMagnitude < r * r) return true;
            }
            return false;
        }

        private float PlayerLightRadius {
            get {
                if (Game == null || !Game.IsNight) return 12f;
                float r = Game.CurrentGameState == GameState.NightStage1 ? 3.6f : Game.CurrentGameState == GameState.NightStage2 ? 3.1f : 2.7f;
                return r + _flashRadiusBoost;
            }
        }

        // ── 매 프레임 ───────────────────────────────────────────────
        private void Update() {
            if (_world == null || !_world.Ready || _player == null || Game == null) return;
            CollectLights();
            PlayerSafe = IsLit(_player.transform.position);
            UpdateDarknessLevel();
            UpdateWarnings();
            HandleFlash();
            UpdateShades();
            if (Time.unscaledTime >= _darkAt) {
                _darkAt = Time.unscaledTime + .04f;
                RenderDarkness();
            }
        }

        private void UpdateDarknessLevel() {
            float target;
            if (!Game.IsNight) target = Game.Dusk01 * .55f;
            else target = Game.CurrentGameState == GameState.NightStage1 ? .82f : Game.CurrentGameState == GameState.NightStage2 ? .88f : .92f;
            Darkness = Mathf.MoveTowards(Darkness, target, Time.deltaTime * .25f);
            _flashRadiusBoost = Mathf.MoveTowards(_flashRadiusBoost, Time.time < _flashUntil ? Bbang.Kitchen.BbangUpgrades.LanternFlashBoost : 0f, Time.deltaTime * 8f);
        }

        private void UpdateWarnings() {
            if (Game.Phase != DailyPhase.Exploration) return;
            // 0: 해질녘 30분 전, 1: 해질녘, 2: 밤 30분 전
            int step = Game.GameTime >= Game.NightStartMinutes - 30f ? 2 : Game.GameTime >= Game.DuskMinutes ? 1
                : Game.GameTime >= Game.DuskMinutes - 30f ? 0 : -1;
            if (step <= _lastWarnStep) { if (step < _lastWarnStep) _lastWarnStep = step; return; }
            _lastWarnStep = step;
            var hud = GameFlowHUD.Instance;
            if (hud == null) return;
            if (step == 0) hud.Toast("해가 기울기 시작했어요. 슬슬 돌아갈 길을 생각해 두세요.", "sun");
            else if (step == 1) { hud.Banner("해질녘", null, 2.4f); BbangSfx.Play("warn", .6f); }
            else if (step == 2) hud.Toast("곧 밤이에요! 식당이나 등불 켜진 정류장으로.", "warning", true);
        }

        private void HandleFlash() {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.fKey.wasPressedThisFrame) return;
            if (Game.IsGamePaused || Key._01.Scripts.MiniGame.MinigameManager.Instance != null && Key._01.Scripts.MiniGame.MinigameManager.Instance.IsPlaying) return;
            if (Game.Dusk01 <= 0f && !Game.IsNight) { GameFlowHUD.Instance?.Toast("등불은 해가 진 뒤에 쓰는 게 좋아요.", "sun"); return; }
            if (!FlashReady) { BbangSfx.Play("miss", .5f); return; }
            _flashReadyAt = Time.time + FlashCooldown;
            _flashUntil = Time.time + .7f;
            BbangSfx.Play("whoosh", 1f, .8f);
            BbangSfx.Play("discover", .6f, 1.4f);
            BbangWorldFx.Burst(_player.transform.position + Vector3.up * .5f, 18);
            foreach (var shade in _shades)
                if (shade != null && ((Vector2)(shade.transform.position - _player.transform.position)).sqrMagnitude <
                    Bbang.Kitchen.BbangUpgrades.LanternRadius * Bbang.Kitchen.BbangUpgrades.LanternRadius)
                    shade.Stun(_player.transform.position, 2.8f);
            // 15차: 밤 짐승도 등불 빛에 움찔 달아나요.
            var beast = BbangNightBeast.Current;
            if (beast != null && ((Vector2)(beast.transform.position - _player.transform.position)).sqrMagnitude <
                Bbang.Kitchen.BbangUpgrades.LanternRadius * Bbang.Kitchen.BbangUpgrades.LanternRadius)
                beast.Scare(_player.transform.position, 2.2f);
        }

        // ── 괴물 무리 ────────────────────────────────────────────────
        private void UpdateShades() {
            for (int i = _shades.Count - 1; i >= 0; i--) {
                var shade = _shades[i];
                if (shade == null) { _shades.RemoveAt(i); continue; }
                if (!Game.IsNight || ((Vector2)(shade.transform.position - _player.transform.position)).sqrMagnitude > 26f * 26f) {
                    shade.Vanish();
                    _shades.RemoveAt(i);
                }
            }
            if (!Game.IsNight || Game.Phase != DailyPhase.Exploration || Time.time < _spawnAt) return;
            _spawnAt = Time.time + 1.6f;
            int wanted = Game.CurrentGameState == GameState.NightStage1 ? 3 : Game.CurrentGameState == GameState.NightStage2 ? 5 : 8;
            if (_world.Modifier != null && _world.Modifier.Id == "fog") wanted += 1;
            if (_shades.Count >= wanted) return;
            var p = _player.transform.position;
            for (int attempt = 0; attempt < 10; attempt++) {
                float a = Random.value * Mathf.PI * 2f;
                float r = Random.Range(10f, 14f);
                var pos = p + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * .6f, 0f);
                if (IsLit(pos, 2f)) continue;
                var cell = _world.WorldToCell(pos);
                if (!_world.Data.Contains(cell.x, cell.y) || _world.Data.At(cell) == Biome.Border) continue;
                _shades.Add(BbangShade.Spawn(this, pos));
                return;
            }
        }

        public Transform PlayerTransform => _player != null ? _player.transform : null;
        public bool PlayerRunning => _player != null && _player.MovementCompo != null && _player.MovementCompo.IsRunning;
        public float ChaseSpeed => Game == null ? 2.6f : Game.CurrentGameState == GameState.NightStage1 ? 2.6f
            : Game.CurrentGameState == GameState.NightStage2 ? 3.0f : 3.5f;

        /// <summary>괴물에게 닿았을 때: 체력 감소 + 가방에서 재료 하나를 떨어뜨립니다.</summary>
        public void HitPlayer(BbangShade shade) {
            HitPlayerBy(shade.transform.position, Game != null && Game.CurrentGameState == GameState.NightStage3 ? 26 : 18, "그림자에 부딪혀");
        }

        /// <summary>15차: 그림자 · 밤 짐승이 함께 쓰는 "맞음" 처리(안전지대 · 무적 · 쓰러짐 확인, 재료 하나 떨어뜨리기).</summary>
        public void HitPlayerBy(Vector3 from, int damage, string cause) {
            if (_player == null || _player.HealthCompo == null || _player.HealthCompo.IsDead || _player.HealthCompo.IsInvincible) return;
            if (PlayerSafe) return;
            _player.HealthCompo.TakeDamage(damage, from);
            BbangSfx.Play("hit", 1f, .7f);
            // 쓰러졌으면 가방은 이미 비었어요(쓰러짐 처리).
            if (_player.HealthCompo.IsDead) return;
            var inventory = _player.InventoryCompo;
            if (inventory == null || inventory.InventoryDict.Count == 0) return;
            var items = new List<ItemSO>(inventory.InventoryDict.Keys);
            var lost = items[Random.Range(0, items.Count)];
            if (!inventory.UseItem(lost)) return;
            var away = ((Vector2)(_player.transform.position - from)).normalized;
            BbangDroppedItem.Drop(lost, _player.transform.position + (Vector3)(away * 1.1f));
            GameFlowHUD.Instance?.Toast($"{cause} {Bbang.UI.BbangKo.EulReul(lost.DisplayName)} 떨어뜨렸어요!", "warning", true);
        }

        // ── 어둠 그리기 ──────────────────────────────────────────────
        /// <summary>
        /// 어둠 막은 화면보다 넉넉하게(가장자리 여유) 그립니다. 20분의 1초마다 다시 그리는 사이에 카메라가 움직여도
        /// 화면 구석이 드러나지 않고, 막은 그린 자리(월드)에 고정되어 빛 구멍도 어긋나지 않습니다.
        /// </summary>
        private const float Overscan = 1.45f;

        private void RenderDarkness() {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;
            bool visible = Darkness > .01f;
            _dark.enabled = visible;
            if (!visible) return;
            float screenH = _camera.orthographicSize * 2f, screenW = screenH * _camera.aspect;
            float viewH = screenH * Overscan, viewW = screenW * Overscan;
            var center = _camera.transform.position;
            _dark.transform.position = new Vector3(center.x, center.y, 0f);
            _dark.transform.localScale = new Vector3(viewW / TexW, viewH / TexH, 1f);
            var player = _player.transform.position + new Vector3(0f, .5f, 0f);
            float pr = PlayerLightRadius;
            byte baseA = (byte)(Darkness * 255f);
            for (int y = 0; y < TexH; y++) {
                float wy = center.y + ((y + .5f) / TexH - .5f) * viewH;
                for (int x = 0; x < TexW; x++) {
                    float wx = center.x + ((x + .5f) / TexW - .5f) * viewW;
                    float light = Falloff(wx, wy, player, pr);
                    for (int i = 0; i < _lightPos.Count && light < 1f; i++)
                        light = Mathf.Max(light, Falloff(wx, wy, _lightPos[i], _lightRadius[i]));
                    // 가장자리는 조금 더 어둡게(비네트) — 실제 화면 크기 기준으로 계산합니다.
                    float ex = ((x + .5f) / TexW - .5f) * Overscan, ey = ((y + .5f) / TexH - .5f) * Overscan;
                    float vignette = Mathf.Clamp01((ex * ex + ey * ey) * 1.6f);
                    float a = Mathf.Clamp01(Darkness * (1f - light) + vignette * Darkness * .25f);
                    _darkPx[y * TexW + x] = new Color32(8, 8, 14, (byte)(a * 255f));
                }
            }
            _darkTex.SetPixels32(_darkPx);
            _darkTex.Apply(false, false);
        }

        private static float Falloff(float wx, float wy, Vector3 p, float radius) {
            float dx = wx - p.x, dy = (wy - p.y) * 1.25f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            return Mathf.Clamp01(Mathf.InverseLerp(radius, radius * .4f, d));
        }
    }

    /// <summary>
    /// 밤에 깨어나는 먹물 그림자. 떠다니다가 플레이어를 발견하면 쫓아옵니다.
    /// 16차: 체력 30(예전엔 두 대면 흩어졌어요). 맞으면 머리 위에 체력 막대가 잠깐 보이고, 쓰러뜨리면 그림자 먹물을 떨어뜨려요.
    /// </summary>
    public sealed class BbangShade : MonoBehaviour, IBbangHittable {
        private enum Mode { Lurk, Chase, Retreat, Stunned }
        private BbangNightfall _night;
        private Mode _mode;
        private Vector3 _wanderTarget;
        private float _modeUntil, _thinkAt, _alpha, _targetAlpha = 1f, _phase;
        private SpriteRenderer _body, _eyes, _shadow;
        private Vector3 _stunFrom;
        private bool _vanishing;

        public static BbangShade Spawn(BbangNightfall night, Vector3 position) {
            var go = new GameObject("Night Shade");
            go.transform.position = position;
            var shade = go.AddComponent<BbangShade>();
            shade._night = night;
            shade.Build();
            return shade;
        }

        private void Build() {
            _phase = Random.value * 10f;
            _shadow = Part("Shadow", BbangPixelArt.Shadow, -60);
            _shadow.transform.localScale = new Vector3(1.4f, 1f, 1f);
            _shadow.color = new Color(0f, 0f, 0f, .5f);
            _body = Part("Body", BbangPixelArt.ShadeBody, 0);
            _eyes = Part("Eyes", BbangPixelArt.ShadeEyes, 3995);
            _body.spriteSortPoint = SpriteSortPoint.Pivot;
            transform.localScale = Vector3.one * Random.Range(1.05f, 1.35f);
            _wanderTarget = transform.position;
            _alpha = 0f;
            Apply();
            BbangSfx.Play("whoosh", .35f, .6f);
        }

        private SpriteRenderer Part(string name, Sprite sprite, int order) {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }

        public const int MaxHp = 30;
        private int _hp = MaxHp;
        private BbangHpBar _bar;
        public bool CanBeHit => !_vanishing && isActiveAndEnabled;
        public Vector3 HitPoint => transform.position + new Vector3(0f, .45f, 0f);
        public int Hp => _hp;

        /// <summary>베기에 맞으면 흠칫 물러나고, 체력이 다하면 흩어지며 그림자 먹물을 떨어뜨립니다.</summary>
        public void TakeHit(int damage, Vector3 from) {
            if (_vanishing) return;
            _hp -= Mathf.Max(1, damage);
            BbangWorldFx.Burst(HitPoint, 8, .16f);
            BbangSfx.Play("hit", .8f, 1.25f);
            if (_bar == null) _bar = BbangHpBar.Attach(transform, new Vector3(0f, 1.3f, 0f), .9f);
            _bar.Set(_hp / (float)MaxHp);
            if (_hp <= 0) { Die(); return; }
            Stun(from, 1.4f);
        }

        private void Die() {
            Vanish();
            BbangSfx.Play("whoosh", .7f, .7f);
            BbangSfx.Play("stamp", .5f, 1.4f);
            BbangWorldFx.Burst(HitPoint, 16, .24f);
            var ink = BbangCreatures.Item(BbangNightfall.ShadowInkId);
            if (ink == null) return;
            BbangDroppedItem.Drop(ink, transform.position + new Vector3(0f, -.05f, 0f), 1);
            BbangWorldFx.FloatText(HitPoint + Vector3.up * .5f, $"{ink.DisplayName} 툭!", true);
        }

        public void Stun(Vector3 from, float seconds) {
            _mode = Mode.Stunned;
            _stunFrom = from;
            _modeUntil = Time.time + seconds;
        }

        public void Vanish() {
            _vanishing = true;
            _targetAlpha = 0f;
            Destroy(gameObject, 1.2f);
        }

        private void Update() {
            if (_night == null) { Destroy(gameObject); return; }
            var player = _night.PlayerTransform;
            if (player == null) return;
            float dt = Time.deltaTime;
            Vector3 pos = transform.position;
            Vector2 toPlayer = player.position - pos;
            float dist = toPlayer.magnitude;
            bool lit = _night.IsLit(pos);

            if (!_vanishing) {
                if (lit && _mode != Mode.Stunned) { _mode = Mode.Retreat; _modeUntil = Time.time + 2.5f; }
                switch (_mode) {
                    case Mode.Lurk: {
                        float sight = _night.PlayerRunning ? 7f : 4.4f;
                        if (dist < sight && !_night.PlayerSafe) { _mode = Mode.Chase; BbangSfx.Play("warn", .35f, 1.6f); break; }
                        if (Time.time >= _thinkAt || ((Vector2)(_wanderTarget - pos)).sqrMagnitude < .1f) {
                            _thinkAt = Time.time + Random.Range(1.5f, 3.5f);
                            // 플레이어 쪽으로 조금씩 다가가며 서성입니다.
                            Vector2 drift = toPlayer.normalized * Random.Range(.5f, 2.5f) + Random.insideUnitCircle * 2.5f;
                            _wanderTarget = pos + (Vector3)drift;
                        }
                        Move(_wanderTarget, 1.1f, dt);
                        break;
                    }
                    case Mode.Chase:
                        if (_night.PlayerSafe || dist > 11f) { _mode = Mode.Lurk; break; }
                        Move(player.position, _night.ChaseSpeed, dt);
                        if (dist < .6f) {
                            _night.HitPlayer(this);
                            _mode = Mode.Retreat;
                            _modeUntil = Time.time + 3f;
                        }
                        break;
                    case Mode.Retreat:
                    case Mode.Stunned: {
                        Vector3 from = _mode == Mode.Stunned ? _stunFrom : player.position;
                        Vector2 away = ((Vector2)(pos - from)).normalized;
                        if (away.sqrMagnitude < .01f) away = Random.insideUnitCircle.normalized;
                        float speed = _mode == Mode.Stunned ? (Time.time < _modeUntil - 1.8f ? 4.5f : .4f) : 2.2f;
                        Move(pos + (Vector3)away * 3f, speed, dt);
                        if (Time.time >= _modeUntil) _mode = Mode.Lurk;
                        break;
                    }
                }
            }
            _targetAlpha = _vanishing ? 0f : lit ? .35f : _mode == Mode.Stunned ? .55f : 1f;
            _alpha = Mathf.MoveTowards(_alpha, _targetAlpha, dt * 1.6f);
            Apply();
        }

        private void Move(Vector3 target, float speed, float dt) {
            Vector3 pos = transform.position;
            Vector3 next = Vector3.MoveTowards(pos, target, speed * dt);
            transform.position = new Vector3(next.x, next.y, 0f);
            if (Mathf.Abs(target.x - pos.x) > .05f) _body.flipX = _eyes.flipX = target.x < pos.x;
        }

        private void Apply() {
            float t = Time.time * 3f + _phase;
            float wobble = 1f + Mathf.Sin(t) * .05f;
            _body.transform.localScale = new Vector3(1f / wobble, wobble, 1f);
            _eyes.transform.localScale = _body.transform.localScale;
            _body.transform.localPosition = new Vector3(0f, .12f + Mathf.Sin(t * .7f) * .06f, 0f);
            _eyes.transform.localPosition = _body.transform.localPosition;
            _body.color = new Color(1f, 1f, 1f, _alpha * .95f);
            bool blink = Mathf.Repeat(t * .35f, 6f) < .12f;
            _eyes.color = new Color(1f, 1f, 1f, blink ? 0f : _alpha);
            _shadow.color = new Color(0f, 0f, 0f, _alpha * .45f);
        }
    }

    /// <summary>16차: 그림자 · 밤 짐승 머리 위 체력 막대. 맞으면 몇 초 보였다가 사라져요(밤 어둠 위에 그려요).</summary>
    public sealed class BbangHpBar : MonoBehaviour {
        private static Sprite _square;
        private SpriteRenderer _rim, _back, _fill;
        private Vector3 _offset;
        private float _width, _value = 1f, _shownUntil, _alpha;

        private static Sprite Square {
            get {
                if (_square != null) return _square;
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
                var px = new Color32[16];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 4f);
                _square.hideFlags = HideFlags.DontSave;
                return _square;
            }
        }

        public static BbangHpBar Attach(Transform owner, Vector3 offset, float width) {
            var go = new GameObject("Hp Bar");
            go.transform.SetParent(owner, false);
            var bar = go.AddComponent<BbangHpBar>();
            bar._offset = offset;
            bar._width = width;
            bar._rim = bar.Part("Rim", 3996);
            bar._back = bar.Part("Back", 3997);
            bar._fill = bar.Part("Fill", 3998);
            bar.Apply();
            return bar;
        }

        private SpriteRenderer Part(string name, int order) {
            var r = new GameObject(name).AddComponent<SpriteRenderer>();
            r.transform.SetParent(transform, false);
            r.sprite = Square;
            r.sortingOrder = order;
            return r;
        }

        public void Set(float value01) {
            _value = Mathf.Clamp01(value01);
            _shownUntil = Time.time + 4f;
        }

        private void LateUpdate() {
            _alpha = Mathf.MoveTowards(_alpha, Time.time < _shownUntil && _value > 0f ? 1f : 0f, Time.deltaTime * 5f);
            Apply();
        }

        private void Apply() {
            // 주인 크기(그림자마다 조금씩 다름)와 상관없이 같은 크기로 보이게 되돌립니다.
            var parent = transform.parent;
            Vector3 ps = parent != null ? parent.lossyScale : Vector3.one;
            float sx = Mathf.Max(.01f, Mathf.Abs(ps.x)), sy = Mathf.Max(.01f, Mathf.Abs(ps.y));
            transform.localScale = new Vector3(1f / sx, 1f / sy, 1f);
            transform.localPosition = new Vector3(_offset.x / sx, _offset.y / sy, 0f);
            const float h = .13f;
            _rim.transform.localScale = new Vector3(_width + .1f, h + .1f, 1f);
            _back.transform.localScale = new Vector3(_width, h, 1f);
            float w = _width * _value;
            _fill.transform.localScale = new Vector3(w, h, 1f);
            _fill.transform.localPosition = new Vector3((w - _width) * .5f, 0f, 0f);
            _rim.color = new Color(1f, .96f, .86f, _alpha * .9f);
            _back.color = new Color(.08f, .07f, .09f, _alpha);
            _fill.color = new Color(1f, .97f, .9f, _alpha);
            _fill.enabled = _value > 0f;
        }
    }

    /// <summary>괴물에게 부딪혀 떨어뜨린 재료. 다시 주울 수 있습니다.</summary>
    public sealed class BbangDroppedItem : MonoBehaviour, IInteractable, IBbangHint {
        private ItemSO _item;
        private int _count = 1;
        private SpriteRenderer _icon;
        private Vector3 _from, _to;
        private float _t;
        public string HintVerb => "줍기";
        public string HintName => _item != null ? _item.DisplayName + (_count > 1 ? $" ×{_count}" : "") : "재료";

        public static void Drop(ItemSO item, Vector3 position, int count = 1) {
            if (item == null || count <= 0) return;
            var go = new GameObject("Dropped " + item.DisplayName);
            // 낮 장면에 둬야 다음 장면으로 넘어갈 때 함께 정리됩니다.
            var world = BbangDayWorld.Instance;
            if (world != null && go.scene != world.gameObject.scene) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, world.gameObject.scene);
            int layer = LayerMask.NameToLayer("Interactable");
            if (layer >= 0) go.layer = layer;
            var drop = go.AddComponent<BbangDroppedItem>();
            drop._item = item;
            drop._count = count;
            drop._to = position;
            drop._from = position + new Vector3(0f, .8f, 0f);
            go.transform.position = drop._from;
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = .45f;
            var shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            shadow.transform.SetParent(go.transform, false);
            shadow.sprite = BbangPixelArt.Shadow;
            shadow.sortingOrder = -60;
            shadow.transform.localScale = new Vector3(.7f, .7f, 1f);
            drop._icon = new GameObject("Icon").AddComponent<SpriteRenderer>();
            drop._icon.transform.SetParent(go.transform, false);
            drop._icon.sprite = item.Icon;
            drop._icon.sortingOrder = 5;
            float size = item.Icon != null ? Mathf.Max(item.Icon.bounds.size.x, item.Icon.bounds.size.y) : 1f;
            drop._icon.transform.localScale = Vector3.one * (.55f / Mathf.Max(.01f, size));
            // 떨어뜨린 재료는 그날 낮 동안 그 자리에 남습니다(장면이 바뀌면 함께 사라집니다).
        }

        private void Update() {
            _t = Mathf.Min(1f, _t + Time.deltaTime * 2.5f);
            float arc = Mathf.Sin(_t * Mathf.PI) * .6f;
            transform.position = Vector3.Lerp(_from, _to, _t) + new Vector3(0f, arc, 0f);
            if (_icon != null) _icon.transform.localPosition = new Vector3(0f, .35f + Mathf.Sin(Time.time * 3f) * .06f, 0f);
        }

        public void Interact(PlayerInventory inventory) {
            if (inventory == null || _item == null) return;
            if (!inventory.AddItem(_item, _count)) {
                var hud = GameFlowHUD.Instance;
                if (hud == null || !hud.OfferBagSwap(_item, _count, PickedUp)) GameManager.Instance?.Notify("가방이 가득 찼어요.");
                return;
            }
            PickedUp();
        }

        private void PickedUp() {
            if (this == null) return;
            BbangSfx.Play("pop");
            GameFlowHUD.Instance?.Toast(Bbang.UI.BbangKo.EulReul(_item.DisplayName) + (_count > 1 ? $" {_count}개" : "") + " 주웠어요.", "bag");
            Destroy(gameObject);
        }
    }
}
