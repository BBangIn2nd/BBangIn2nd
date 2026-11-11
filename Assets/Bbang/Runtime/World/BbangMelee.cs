using System.Collections.Generic;
using Bbang.FX;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Bbang.World {
    /// <summary>
    /// 낮 공격(기획서: "마우스 왼쪽 클릭 · 낮에는 공격"). 마우스 쪽(J는 바라보는 쪽)으로 칼을 휘둘러
    /// 앞쪽 부채꼴 안의 짐승 · 밤 그림자를 벱니다. 칼 업그레이드(떠돌이 상인)로 공격력 · 사거리가 늘어납니다.
    /// </summary>
    public sealed class BbangMelee : MonoBehaviour {
        public const float Cooldown = .38f;
        private BbangDayWorld _world;
        private Key._01.Scripts.Player.Player _player;
        private float _readyAt;
        private Vector2 _facing = Vector2.right;
        private static readonly List<IBbangHittable> Targets = new();

        public void Init(BbangDayWorld world, Key._01.Scripts.Player.Player player) {
            _world = world;
            _player = player;
        }

        private bool CanAttack {
            get {
                var game = GameManager.Instance;
                if (game == null || !game.IsGameStarted || game.IsGamePaused || game.Phase != DailyPhase.Exploration) return false;
                if (Bbang.Minigames.BbangMinigame.Active != null) return false;
                var mini = Key._01.Scripts.MiniGame.MinigameManager.Instance;
                if (mini != null && mini.IsPlaying) return false;
                var hud = GameFlowHUD.Instance;
                if (hud != null && (hud.PageOpen || hud.InteractLocked)) return false;
                if (_player != null && _player.HealthCompo != null && _player.HealthCompo.IsDead) return false;
                return Time.time >= _readyAt;
            }
        }

        private void Update() {
            if (_player != null && _player.MovementCompo != null) {
                var move = _player.MovementCompo.MoveDirection;
                if (move.sqrMagnitude > .01f) _facing = move.normalized;
            }
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame
                         && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
            bool key = keyboard != null && keyboard.jKey.wasPressedThisFrame;
            // 8차: 보상 카드를 좌클릭으로 넘긴 클릭은 공격으로 치지 않습니다.
            if (click && GameFlowHUD.Instance != null && GameFlowHUD.Instance.ClickSwallowed) click = false;
            if (!click && !key) return;
            if (!CanAttack) return;
            Vector2 dir = _facing;
            if (click) {
                var cam = Camera.main;
                if (cam != null) {
                    Vector3 aim = cam.ScreenToWorldPoint(mouse.position.ReadValue());
                    Vector2 d = (Vector2)(aim - (transform.position + Vector3.up * .45f));
                    if (d.sqrMagnitude > .0001f) dir = d.normalized;
                }
            }
            Swing(dir);
        }

        public void Swing(Vector2 dir) {
            _readyAt = Time.time + Cooldown;
            int damage = Bbang.Kitchen.BbangUpgrades.BladeDamage;
            float reach = Bbang.Kitchen.BbangUpgrades.BladeReach;
            Vector3 origin = transform.position + Vector3.up * .4f;
            BbangSlashFx.Spawn(origin + (Vector3)(dir * reach * .55f), dir, reach);
            BbangSfx.Play("whoosh", .7f, Random.Range(1.15f, 1.35f));
            var juice = GetComponent<BbangCharacterJuice>();
            if (juice != null) juice.Lunge(dir * .12f);
            if (Mathf.Abs(dir.x) > .15f) {
                foreach (var r in GetComponentsInChildren<SpriteRenderer>())
                    if (r.name != "Shadow" && r.sprite != null && !r.name.Contains("Minimap")) { r.flipX = dir.x < 0f; break; }
            }
            // 앞쪽 부채꼴(±70°) 안의 대상을 모두 벱니다. 가장 가까운 것부터.
            Targets.Clear();
            foreach (var c in BbangCreature.Live) if (c != null && c.CanBeHit) Targets.Add(c);
            foreach (var c in BbangCatchable.Live) if (c != null && c.CanBeHit) Targets.Add(c);
            if (_world != null && _world.Nightfall != null)
                foreach (var shade in _world.Nightfall.Shades) if (shade != null && shade.CanBeHit) Targets.Add(shade);
            if (BbangNightBeast.Current != null && BbangNightBeast.Current.CanBeHit) Targets.Add(BbangNightBeast.Current);
            int hits = 0;
            int maxHits = Bbang.Kitchen.BbangUpgrades.Level(Bbang.Kitchen.UpgradeKind.Blade) >= 3 ? 3 : 2;
            Targets.Sort((a, b) => ((Vector2)(a.HitPoint - origin)).sqrMagnitude.CompareTo(((Vector2)(b.HitPoint - origin)).sqrMagnitude));
            foreach (var target in Targets) {
                Vector2 to = (Vector2)(target.HitPoint - origin);
                float dist = to.magnitude;
                if (dist > reach + .35f) continue;
                if (dist > .35f && Vector2.Angle(dir, to) > 70f) continue;
                target.TakeHit(damage, transform.position);
                if (++hits >= maxHits) break;
            }
            if (hits > 0) {
                BbangHitStop.Trigger(.045f);
                BbangCameraShake.Kick(.08f);
            }
        }
    }

    /// <summary>베기 궤적: 먹으로 그은 초승달 모양이 짧게 번졌다 사라집니다.</summary>
    public sealed class BbangSlashFx : MonoBehaviour {
        private SpriteRenderer _renderer;
        private float _t;
        private static Sprite _sprite;

        public static void Spawn(Vector3 position, Vector2 dir, float reach) {
            var go = new GameObject("Slash");
            var world = BbangDayWorld.Instance;
            if (world != null && go.scene != world.gameObject.scene) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, world.gameObject.scene);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            go.transform.localScale = Vector3.one * (reach / .9f);
            var fx = go.AddComponent<BbangSlashFx>();
            fx._renderer = go.AddComponent<SpriteRenderer>();
            fx._renderer.sprite = SlashSprite;
            fx._renderer.sortingOrder = 4020;
        }

        private static Sprite SlashSprite {
            get {
                if (_sprite != null) return _sprite;
                const int w = 64, h = 64;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
                var px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) {
                    float dx = (x - 18f) / 30f, dy = (y - 32f) / 30f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    // 바깥 원 - 안쪽 원(오른쪽으로 치우침) = 초승달
                    float ddx = (x - 10f) / 30f;
                    float inner = Mathf.Sqrt(ddx * ddx + dy * dy);
                    bool crescent = r <= 1f && inner > .92f && Mathf.Abs(ang) < 1.35f;
                    float edge = Mathf.Clamp01((1f - r) * 8f) * Mathf.Clamp01((inner - .92f) * 12f);
                    byte a = crescent ? (byte)(Mathf.Clamp01(edge * 1.6f) * 255f) : (byte)0;
                    px[y * w + x] = new Color32(20, 20, 20, a);
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.35f, .5f), 64f, 0, SpriteMeshType.FullRect);
                _sprite.hideFlags = HideFlags.DontSave;
                return _sprite;
            }
        }

        private void Update() {
            _t += Time.unscaledDeltaTime * 7f;
            float k = Mathf.Clamp01(_t);
            if (_renderer != null) _renderer.color = new Color(1f, 1f, 1f, 1f - k);
            transform.localScale *= 1f + Time.unscaledDeltaTime * 1.2f;
            if (_t >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>맞힌 순간 아주 잠깐 시간을 멈춰 타격감을 줍니다.</summary>
    public sealed class BbangHitStop : MonoBehaviour {
        private static BbangHitStop _instance;
        private float _until;
        private float _restore = 1f;

        private static void Ensure() {
            if (_instance != null) return;
            var go = new GameObject("Bbang Hit Stop");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<BbangHitStop>();
        }

        /// <summary>15차: 게임을 켜자마자 지킴이를 세워 둡니다(아래 Update의 느린 빠르기 되돌리기).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() {
            if (Time.timeScale > 0f && Time.timeScale < .5f) Time.timeScale = 1f;
            Ensure();
        }

        public static void Trigger(float seconds) {
            if (Time.timeScale <= 0f) return;
            Ensure();
            // 15차: 멈칫이 끝난 바로 그 프레임(아직 되돌리기 전)에 또 맞으면 예전엔 0.05배를 "원래 빠르기"로 잡아
            // 그 뒤로 게임이 계속 아주 느리게 돌았어요(울타리에 끼어 유령에게 연달아 맞을 때).
            // 이제 멈칫이 걸려 있는 동안엔 처음 잡은 빠르기를 그대로 쓰고, 느린 값은 원래 빠르기로 치지 않아요.
            if (_instance._until <= 0f) _instance._restore = Time.timeScale < .5f ? 1f : Time.timeScale;
            _instance._until = Mathf.Max(_instance._until, Time.unscaledTime + seconds);
            Time.timeScale = .05f;
        }

        private void Update() {
            if (_until > 0f) {
                if (Time.unscaledTime < _until) return;
                _until = 0f;
                // 그사이 게임이 멈췄다면(일시정지 창) 건드리지 않습니다.
                if (Time.timeScale > 0f) Time.timeScale = _restore < .5f ? 1f : _restore;
                return;
            }
            // 15차: 멈칫 중이 아닌데 느린 빠르기가 남아 있으면 1배로 되돌려요. 이 게임에 계속 느리게 도는 구간은 없어요(일시정지 0은 그대로).
            if (Time.timeScale > 0f && Time.timeScale < .5f) Time.timeScale = 1f;
        }

        /// <summary>
        /// 14차: 멈칫(0.05배속) 중에 일시정지 창이 열리면, 창을 닫을 때 0.05배속이 그대로 되살아나
        /// 밤 식당이 아주 느리게 움직였어요(유령에게 맞아 쓰러진 직후 "쓰러졌다" 창 → 식당). 일시정지하는 쪽에서
        /// 이 함수로 "원래 빠르기"를 받아 가고, 멈칫은 그 자리에서 끝냅니다.
        /// </summary>
        public static float SettleForPause() {
            if (_instance == null || _instance._until <= 0f) return Time.timeScale < .5f ? 1f : Time.timeScale;
            _instance._until = 0f;
            return _instance._restore < .5f ? 1f : _instance._restore;
        }
    }

    /// <summary>
    /// 화면 흔들림(설정 창의 "화면 흔들림" 배율을 따릅니다). 카메라가 자리를 잡은 뒤(가장 마지막)에 살짝 밀어 줍니다.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public sealed class BbangCameraShake : MonoBehaviour {
        private static float _amount;
        private Vector3 _applied;

        public static void Kick(float amount) {
            _amount = Mathf.Max(_amount, amount * BbangOptions.Shake);
            var cam = Camera.main;
            if (cam != null && cam.GetComponent<BbangCameraShake>() == null) cam.gameObject.AddComponent<BbangCameraShake>();
        }

        private Vector3 _lastSet;

        private void LateUpdate() {
            // 카메라 조종(Cinemachine)이 이번 프레임에 자리를 다시 잡았으면 지난 흔들림은 이미 사라진 것입니다.
            if (transform.position == _lastSet) transform.position -= _applied;
            _applied = Vector3.zero;
            _lastSet = transform.position;
            if (_amount <= .001f) return;
            _applied = new Vector3(Random.Range(-_amount, _amount), Random.Range(-_amount, _amount), 0f);
            transform.position += _applied;
            _lastSet = transform.position;
            _amount = Mathf.MoveTowards(_amount, 0f, Time.unscaledDeltaTime * .9f);
        }
    }
}
