using Bbang.FX;
using Key._01.Scripts;
using Key._01.Scripts.Animal;
using Key._01.Scripts.Item;
using Key._01.Scripts.MiniGame;
using Key._01.Scripts.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bbang.World {
    /// <summary>상호작용 안내 문구를 직접 제공하는 대상.</summary>
    public interface IBbangHint {
        string HintVerb { get; }
        string HintName { get; }
    }

    /// <summary>상호작용 말풍선에 띄울 그림(BbangTheme.Icon 이름)을 직접 고르는 대상.</summary>
    public interface IBbangHintIcon {
        string HintIcon { get; }
    }

    /// <summary>
    /// 예전 동물(Animal) 사냥. 9차: E(올가미)로는 잡지 않고 좌클릭으로 두 번 때리면 쓰러져 고기를 떨어뜨립니다.
    /// 달리며 다가가면 놀라 도망갑니다.
    /// </summary>
    [RequireComponent(typeof(Animal))]
    public sealed class BbangCatchable : MonoBehaviour, IBbangHint, IBbangCatchTarget, IBbangHittable {
        private Animal _animal;
        private float _calmAt;
        private float _startleCheckAt, _noticeAt;
        public Animal Animal => _animal;
        public float Difficulty => Mathf.Clamp01((_animal != null && _animal.Data != null ? _animal.Data.fleeSpeed : 4f) / 8f);
        public bool Wary => Time.time < _calmAt;
        public string HintVerb => "때리기";
        public string HintName => _animal != null && _animal.Data != null && _animal.Data.dropItem != null
            ? DisplayNameOf(_animal) : "동물";

        public ItemSO CatchDrop => _animal != null && _animal.Data != null ? _animal.Data.dropItem : null;
        public int CatchCount => _animal != null && _animal.Data != null ? Mathf.Max(1, _animal.Data.dropCount) : 1;
        public Sprite CatchIcon => _visual != null ? _visual.sprite : null;
        public bool CanBeHit => isActiveAndEnabled && _animal != null;
        public Vector3 HitPoint => transform.position + Vector3.up * .35f;
        private int _hits;

        /// <summary>베기에 맞으면 달아나고, 두 번째 베기에 쓰러져 고기를 떨어뜨립니다.</summary>
        public void TakeHit(int damage, Vector3 from) {
            _hits += Mathf.Max(1, damage);
            BbangWorldFx.Burst(HitPoint, 6, .12f);
            BbangSfx.Play("hit", .9f);
            if (_hits < 2) { Escape(GameManager.Instance != null && BbangDayWorld.Instance != null ? BbangDayWorld.Instance.Player : null); return; }
            var drop = CatchDrop;
            if (drop != null) BbangDroppedItem.Drop(drop, transform.position, CatchCount);
            BbangWorldFx.FloatText(HitPoint + Vector3.up * .3f, drop != null ? drop.DisplayName + " 툭!" : "쓰러졌다", true);
            _hits = 0;
            if (PoolManager.Instance != null) PoolManager.Instance.Return(gameObject);
            else gameObject.SetActive(false);
        }

        private static string DisplayNameOf(Animal animal) {
            string n = animal.name.Replace("(Clone)", "").Trim();
            if (n.Contains("Pig") || n.Contains("pig")) return "돼지";
            if (n.Contains("Pursuer")) return "추격자";
            return n;
        }

        private void Awake() {
            _animal = GetComponent<Animal>();
            int layer = LayerMask.NameToLayer("Interactable");
            var zone = new GameObject("Catch Zone");
            zone.transform.SetParent(transform, false);
            if (layer >= 0) zone.layer = layer;
            var circle = zone.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = .55f / Mathf.Max(.01f, transform.lossyScale.x);
            if (GetComponent<SortingGroup>() == null) gameObject.AddComponent<SortingGroup>().sortingOrder = 0;
            if (GetComponent<BbangCharacterJuice>() == null) gameObject.AddComponent<BbangCharacterJuice>().Configure(false);
            CutoutVisuals();
        }

        // 임시 스케치처럼 흰 종이 배경이 붙은 그림은 바깥을 오려 냅니다.
        // Animal이 켜질 때마다 원본 그림을 다시 넣으므로 바뀔 때마다 다시 적용합니다.
        private Sprite _lastCut;
        private SpriteRenderer _visual;

        private void CutoutVisuals() {
            if (_visual == null) {
                foreach (var renderer in GetComponentsInChildren<SpriteRenderer>(true)) {
                    if (renderer.sprite == null || renderer.name.Contains("Attack") || renderer.name.Contains("Shadow") || !renderer.enabled) continue;
                    _visual = renderer;
                    break;
                }
            }
            if (_visual == null || _visual.sprite == null || _visual.sprite == _lastCut) return;
            _lastCut = BbangPixelArt.CutoutPaper(_visual.sprite);
            _visual.sprite = _lastCut;
        }

        private void LateUpdate() => CutoutVisuals();

        public static readonly System.Collections.Generic.List<BbangCatchable> Live = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLive() => Live.Clear();

        private void OnEnable() {
            _calmAt = 0f;
            if (_animal != null) _animal.Frozen = false;
            if (!Live.Contains(this)) Live.Add(this);
        }

        private void OnDisable() => Live.Remove(this);

        public void SetHeld(bool held) {
            if (_animal != null) _animal.Frozen = held;
        }

        public bool Capture(PlayerInventory inventory) {
            SetHeld(false);
            var data = _animal != null ? _animal.Data : null;
            var drop = data != null ? data.dropItem : null;
            if (drop == null || inventory == null) return false;
            int count = Mathf.Max(1, data.dropCount);
            if (!inventory.AddItem(drop, count)) {
                // 붙잡은 채로 가방을 정리할지 고르게 합니다. 놓아주면 동물은 달아납니다.
                SetHeld(true);
                var hud = GameFlowHUD.Instance;
                if (hud == null || !hud.OfferBagSwap(drop, count, () => FinishCapture(inventory, drop, count), () => Escape(inventory.transform))) {
                    GameManager.Instance?.Notify("가방이 가득 찼어요. 식당에서 재료를 보관한 뒤 다시 오세요.");
                    Escape(inventory.transform);
                }
                return false;
            }
            FinishCapture(inventory, drop, count);
            return true;
        }

        private void FinishCapture(PlayerInventory inventory, ItemSO drop, int count) {
            if (this == null) return;
            SetHeld(false);
            MinigameManager.Gain(drop);
            GameManager.Instance?.Notify($"{Bbang.UI.BbangKo.EulReul(HintName)} 붙잡아 {drop.DisplayName} {count}개를 얻었어요.");
            BbangWorldFx.Burst(transform.position + Vector3.up * .4f, 10);
            BbangWorldFx.FloatText(transform.position + Vector3.up * .5f, $"+{count} {drop.DisplayName}");
            if (PoolManager.Instance != null) PoolManager.Instance.Return(gameObject);
            else gameObject.SetActive(false);
        }

        public void Escape(Transform from) {
            SetHeld(false);
            _calmAt = Time.time + 5f;
            if (_animal != null && from != null) _animal.Startle(from);
        }

        private void Update() {
            if (_animal == null || _animal.Frozen || Time.time < _startleCheckAt) return;
            _startleCheckAt = Time.time + .15f;
            var world = BbangDayWorld.Instance;
            if (world == null || world.Player == null) return;
            // 경계 기준: 달리면(Shift) 3.6칸 안에서 놀라 도망가고, 걸어서는 부딪칠 만큼 붙지 않는 한 괜찮습니다.
            // 걸어서 가까이 오면 "?"로 눈치만 챕니다.
            var move = world.PlayerComponent != null ? world.PlayerComponent.MovementCompo : null;
            float distance = ((Vector2)(world.Player.position - transform.position)).magnitude;
            float mul = world.Modifier != null ? world.Modifier.StartleMultiplier : 1f;
            bool running = move != null ? move.IsRunning : world.Player.GetComponent<BbangCharacterJuice>() is { IsRunning: true };
            if (running && distance < 3.6f * mul || distance < .4f) {
                if (!Wary) BbangWorldFx.FloatText(transform.position + Vector3.up * .8f, "!", true);
                Escape(world.Player);
                _calmAt = Time.time + 2.5f;
            }
            else if (!Wary && distance < 1.8f && Time.time >= _noticeAt) {
                _noticeAt = Time.time + 4f;
                BbangWorldFx.FloatText(transform.position + Vector3.up * .8f, "?", false);
            }
        }
    }

    /// <summary>보급 상자: 자물쇠 미니게임을 풀면 돈과 재료를 줍니다.</summary>
    public sealed class BbangCache : MonoBehaviour, IInteractable, IBbangHint {
        public int Id { get; private set; }
        public bool Opened { get; private set; }
        private BbangForage _owner;
        private System.Random _rng;
        public string HintVerb => "열기";
        public string HintName => "보급 상자";

        public void Init(BbangForage owner, int id, int seed) {
            _owner = owner;
            Id = id;
            _rng = new System.Random(seed);
            int layer = LayerMask.NameToLayer("Interactable");
            if (layer >= 0) gameObject.layer = layer;
            var sprite = new GameObject("Crate").AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(transform, false);
            sprite.sprite = BbangPixelArt.Crate;
            sprite.spriteSortPoint = SpriteSortPoint.Pivot;
            sprite.transform.localScale = Vector3.one * 1.9f;
            BbangDayWorld.AddShadow(transform, .95f, .36f);
            var trigger = gameObject.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(.9f, .6f);
            trigger.offset = new Vector2(0f, .25f);
            var blocker = new GameObject("Body").AddComponent<CircleCollider2D>();
            blocker.transform.SetParent(transform, false);
            blocker.radius = .22f;
            blocker.offset = new Vector2(0f, .1f);
            var sparkle = new GameObject("Glint").AddComponent<SpriteRenderer>();
            sparkle.transform.SetParent(transform, false);
            sparkle.transform.localPosition = new Vector3(.3f, .75f, 0f);
            sparkle.sprite = BbangPixelArt.Sparkle;
            sparkle.sortingOrder = 1;
            sparkle.gameObject.AddComponent<BbangTwinkle>();
        }

        public void Interact(PlayerInventory inventory) {
            if (Opened) return;
            var game = GameManager.Instance;
            if (game == null || !game.IsGameStarted || game.Phase != DailyPhase.Exploration) return;
            MinigameManager.Instance?.OpenLockpick(this, inventory);
        }

        public void Open(PlayerInventory inventory) {
            if (Opened) return;
            Opened = true;
            int date = GameManager.Instance != null ? GameManager.Instance.Date : 1;
            int money = 40 + _rng.Next(0, 13) * 10 + date * 8;
            inventory.AddMoney(money);
            string loot = $"{money:N0}원";
            var item = _owner != null ? _owner.CacheLoot(transform.position, _rng) : null;
            if (item != null) {
                int count = 1 + _rng.Next(0, 2);
                if (inventory.AddItem(item, count)) loot += $" · {item.DisplayName} {count}개";
                else {
                    BbangDroppedItem.Drop(item, transform.position + new Vector3(.7f, -.25f, 0f), count);
                    loot += $" (가방이 가득 차 {item.DisplayName} {count}개는 상자 옆에 두었어요)";
                }
            }
            // 상자 속 레시피 쪽지(해금되지 않은 레시피가 남아 있으면 40%) — 큰 보상 카드로 알려 줍니다.
            string noteName = null;
            if (_rng.NextDouble() < .4) {
                Bbang.Kitchen.BbangRecipes.NextSource = "cache";
                var learned = Bbang.Kitchen.BbangRecipes.LearnFromNote(_rng);
                Bbang.Kitchen.BbangRecipes.NextSource = null;
                if (learned != null) noteName = learned.DisplayName;
                if (learned != null) loot += $" · 레시피 쪽지「{learned.DisplayName}」";
            }
            GameManager.Instance?.Notify("보급 상자에서 " + (noteName != null ? loot + Bbang.UI.BbangKo.Particle(noteName, "을", "를") : Bbang.UI.BbangKo.EulReul(loot)) + " 찾았어요.");
            BbangSfx.Play("coin");
            BbangWorldFx.Burst(transform.position + Vector3.up * .4f, 12);
            BbangWorldFx.FloatText(transform.position + Vector3.up * .6f, "+" + money.ToString("N0") + "원", true);
            _owner?.NotifyCacheOpened(this);
            gameObject.SetActive(false);
        }
    }

    public sealed class BbangTwinkle : MonoBehaviour {
        private SpriteRenderer _renderer;
        private float _phase;
        private Vector3 _base;
        private void Awake() { _renderer = GetComponent<SpriteRenderer>(); _phase = Random.value * 5f; _base = transform.localPosition; }
        private void Update() {
            _phase += Time.deltaTime;
            float t = Mathf.Repeat(_phase, 2.2f);
            float s = t < .5f ? Mathf.Sin(t / .5f * Mathf.PI) : 0f;
            transform.localScale = Vector3.one * (.4f + s * .9f);
            transform.localPosition = _base + new Vector3(0f, Mathf.Sin(_phase * 2f) * .05f, 0f);
            if (_renderer != null) _renderer.color = new Color(1f, 1f, 1f, .25f + s * .75f);
        }
    }
}
