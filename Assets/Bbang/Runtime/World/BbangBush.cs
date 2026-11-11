using Bbang.FX;
using Bbang.UI;
using Key._01.Scripts.Item;
using Key._01.Scripts.MiniGame;
using Key._01.Scripts.Player;
using UnityEngine;

namespace Bbang.World {
    /// <summary>
    /// 낮 숲의 모든 채집 지점. 겉모습은 모두 같은 잎 덤불이고, 뒤져 봐야(미니게임) 무엇이 나올지 알 수 있습니다.
    /// 7차: 나오는 재료는 덤불이 있는 구역의 특산품 두 가지 중 하나입니다(BbangZones).
    /// </summary>
    public sealed class BbangBush : MonoBehaviour, IInteractable, IBbangHint {
        private BbangForage _owner;
        private BbangForage.Node _node;
        private SpriteRenderer _body;
        private ItemSO _pending;
        private float _shake, _phase, _vanish = -1f;
        private bool _harvested;

        public string HintVerb => _solved && _pending != null ? $"{_pending.DisplayName} 챙기기" : "뒤지기";
        public string HintName => (Remote ? "외딴 " : "") + BbangForage.HabitatName(_node != null ? _node.Habitat : ForageHabitat.들판);
        /// <summary>식당에서 멀리 떨어진 덤불: 귀한 재료가 잘 나오지만 미니게임이 어렵습니다.</summary>
        private bool Remote => _owner != null && _node != null && _owner.Distance01(_node.Cell) > .6f;

        /// <summary>지금 살아 있는 덤불(튜토리얼 화살표 등에서 가장 가까운 덤불을 찾을 때 씁니다).</summary>
        public static readonly System.Collections.Generic.List<BbangBush> Live = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLive() => Live.Clear();
        private void OnEnable() { if (!Live.Contains(this)) Live.Add(this); }
        private void OnDisable() => Live.Remove(this);
        public bool Available => !_harvested && _vanish < 0f;

        public static BbangBush Create(BbangForage owner, BbangForage.Node node, Vector3 position, Transform parent) {
            var go = new GameObject("Forage Bush");
            go.transform.SetParent(parent, false);
            go.transform.position = position + new Vector3((((node.Cell.x * 37 + node.Cell.y * 17) & 7) - 3.5f) * .03f, 0f, 0f);
            int layer = LayerMask.NameToLayer("Interactable");
            if (layer >= 0) go.layer = layer;
            var bush = go.AddComponent<BbangBush>();
            bush._owner = owner;
            bush._node = node;
            bush.Build();
            return bush;
        }

        private void Build() {
            _phase = (_node.Seed & 1023) / 100f;
            var trigger = gameObject.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = .5f;
            trigger.offset = new Vector2(0f, .25f);

            var shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            shadow.transform.SetParent(transform, false);
            shadow.sprite = BbangPixelArt.Shadow;
            shadow.sortingOrder = -60;
            shadow.transform.localScale = new Vector3(1.05f, .8f, 1f);

            _body = new GameObject("Leaves").AddComponent<SpriteRenderer>();
            _body.transform.SetParent(transform, false);
            _body.sprite = BbangPixelArt.Bush(_node.Rich, BbangRegions.RegionOf(_node.Habitat));
            _body.spriteSortPoint = SpriteSortPoint.Pivot;
            _body.flipX = (_node.Seed & 2) != 0;
            _body.transform.localScale = Vector3.one * 1.2f;

            if (_node.Rich) {
                var sparkle = new GameObject("Rich Sparkle").AddComponent<SpriteRenderer>();
                sparkle.transform.SetParent(transform, false);
                sparkle.transform.localPosition = new Vector3(.3f, 1f, 0f);
                sparkle.sprite = BbangPixelArt.Sparkle;
                sparkle.sortingOrder = 3800;
                sparkle.gameObject.AddComponent<BbangTwinkle>();
            }
        }

        private void Update() {
            if (_body == null) return;
            float t = Time.time * 1.6f + _phase;
            _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * 2.5f);
            float sway = Mathf.Sin(t) * .03f + Mathf.Sin(Time.time * 38f) * _shake * .12f;
            float squash = 1f + Mathf.Sin(t * 1.3f) * .015f;
            if (_vanish >= 0f) {
                _vanish += Time.deltaTime * 3f;
                float k = Mathf.Clamp01(1f - _vanish);
                _body.transform.localScale = new Vector3(1.2f * (1f + _vanish * .4f), 1.2f * k, 1f);
                _body.color = new Color(1f, 1f, 1f, k);
                if (_vanish >= 1f) Destroy(gameObject);
                return;
            }
            _body.transform.localScale = new Vector3(1.2f * (1f + sway), 1.2f * squash, 1f);
        }

        private MinigameType TypeFor(ForageHabitat habitat) => habitat switch {
            ForageHabitat.과수원 => MinigameType.Catching,
            ForageHabitat.숲 => MinigameType.Catching,
            ForageHabitat.밭 => MinigameType.Jack,
            ForageHabitat.물가 => MinigameType.Jack,
            _ => MinigameType.Wasd
        };

        private string Verb(ForageHabitat habitat) => habitat switch {
            ForageHabitat.과수원 => "가지를 흔들어 떨어뜨리기",
            ForageHabitat.숲 => "그늘 속을 살살 헤치기",
            ForageHabitat.밭 => "힘껏 뽑아내기",
            ForageHabitat.물가 => "물속을 재빨리 휘젓기",
            _ => "잎을 차례로 헤치기"
        };

        public void Interact(PlayerInventory inventory) {
            if (_harvested || inventory == null || _owner == null) return;
            var game = GameManager.Instance;
            if (game == null || !game.CanFarm) {
                game?.Notify("날이 저물어 덤불을 뒤질 수 없어요. 서둘러 돌아가세요!");
                return;
            }
            if (_pending == null) _pending = _node.Drop != null ? _node.Drop : _owner.RollAt(_node.Cell, new System.Random(_node.Seed), _node.Rich);
            if (_pending == null) return;
            if (MinigameManager.Instance == null || _solved) { Harvest(inventory); return; }
            _shake = 1f;
            BbangSfx.Play("step", .8f, .7f);
            float difficulty = _owner.GatherDifficulty(_node, _pending);
            // 미니게임 종류는 안에 든 재료가 정합니다(재료마다 채집법이 다름). 결과는 끝나야 보입니다.
            var style = BbangGather.StyleOf(_pending);
            // 9차: 미니게임 제목에 "· 어려움" 같은 난이도 표시는 붙이지 않아요(난이도는 그대로 적용).
            MinigameManager.Instance.OpenGather(HintName, BbangGather.StyleName(style),
                BbangTheme.Icon(BbangGather.StyleIcon(style)), _pending, TypeFor(_node.Habitat), inventory,
                () => Harvest(inventory), () => _shake = 1f, null, difficulty);
        }

        private void Harvest(PlayerInventory inventory) {
            if (_harvested || _pending == null || inventory == null) return;
            int count = _node.Rich ? 2 : 1;
            // 돌무덤에 빈 소원: 다음 덤불 몇 곳은 하나 더.
            int date = GameManager.Instance != null ? GameManager.Instance.Date : 1;
            bool lucky = BbangRunState.LuckyBushes(date) > 0;
            if (lucky) count++;
            if (!inventory.AddItem(_pending, count)) {
                // 가방이 가득: 가방에서 하나를 내려놓고 담을지, 두고 갈지 고르게 합니다.
                // 두고 가면 덤불은 이미 뒤진 상태로 남아, 나중에 E만 누르면 미니게임 없이 바로 챙길 수 있어요.
                _solved = true;
                var hud = GameFlowHUD.Instance;
                if (hud == null || !hud.OfferBagSwap(_pending, count, () => AfterHarvest(inventory, count, lucky, date),
                        () => GameManager.Instance?.Notify("덤불에 두고 왔어요. 가방을 비우고 다시 E를 누르면 바로 챙길 수 있어요.")))
                    GameManager.Instance?.Notify("가방이 가득 찼어요. 식당에 재료를 맡기거나, 오후에 오는 떠돌이 상인에게 가방을 늘려 보세요.");
                return;
            }
            AfterHarvest(inventory, count, lucky, date);
        }

        private bool _solved;

        private void AfterHarvest(PlayerInventory inventory, int count, bool lucky, int date) {
            if (_harvested || this == null) return;
            _harvested = true;
            if (lucky) BbangRunState.ConsumeLuck(date);
            var pos = transform.position;
            BbangWorldFx.Burst(pos + Vector3.up * .4f, _node.Rich ? 14 : 9);
            BbangWorldFx.FloatText(pos + Vector3.up * 1.1f, (lucky ? "행운! " : "") + $"{_pending.DisplayName} +{count}", _node.Rich || lucky);
            BbangItemPop.Launch(_pending.Icon, pos + Vector3.up * .5f, inventory.transform);
            BbangSfx.Play(_node.Rich ? "discover" : "pop");
            int money = _pending.GetGatheringMoneyReward(Random.value, Random.value);
            if (money > 0) inventory.AddMoney(money);
            string line = _node.Rich
                ? $"탐스러운 {HintName}! {_pending.DisplayName} {count}개를 찾았어요."
                : count > 1 ? $"{HintName}에서 {_pending.DisplayName} {count}개를 찾았어요."
                : $"{HintName}에서 {Bbang.UI.BbangKo.EulReul(_pending.DisplayName)} 찾았어요.";
            if (lucky) {
                int left = BbangRunState.LuckyBushes(date);
                line += left > 0 ? $" 소원 덕분에 하나 더! (행운 {left}번 남음)" : " 소원 덕분에 하나 더! (행운 끝)";
            }
            if (money > 0) line += $" 덤으로 {money:N0}원도!";
            GameManager.Instance?.Notify(line);
            _owner.NotifyHarvested(_node, _pending, count);
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
            foreach (Transform child in transform) if (child.name == "Rich Sparkle") child.gameObject.SetActive(false);
            _vanish = 0f;
        }
    }

    /// <summary>덤불에서 튀어나온 재료가 플레이어 쪽으로 날아가 사라지는 연출.</summary>
    public sealed class BbangItemPop : MonoBehaviour {
        private SpriteRenderer _renderer;
        private Vector3 _from;
        private Transform _to;
        private float _t;

        public static void Launch(Sprite icon, Vector3 from, Transform to) {
            if (icon == null) return;
            var go = new GameObject("Item Pop");
            go.transform.position = from;
            var pop = go.AddComponent<BbangItemPop>();
            pop._renderer = go.AddComponent<SpriteRenderer>();
            pop._renderer.sprite = icon;
            pop._renderer.sortingOrder = 4050;
            float size = Mathf.Max(icon.bounds.size.x, icon.bounds.size.y);
            go.transform.localScale = Vector3.one * (.7f / Mathf.Max(.01f, size));
            pop._from = from;
            pop._to = to;
        }

        private void Update() {
            _t += Time.deltaTime * 1.4f;
            Vector3 target = _to != null ? _to.position + Vector3.up * 1.1f : _from + Vector3.up;
            float rise = _t < .45f ? _t / .45f : 1f;
            float fly = _t < .45f ? 0f : Mathf.Clamp01((_t - .45f) / .55f);
            Vector3 peak = _from + Vector3.up * 1.4f;
            Vector3 p = Vector3.Lerp(Vector3.Lerp(_from, peak, 1f - (1f - rise) * (1f - rise)), target, fly * fly);
            transform.position = p;
            transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_t * 12f) * 10f * (1f - fly));
            _renderer.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((fly - .7f) / .3f));
            if (_t >= 1f) Destroy(gameObject);
        }
    }
}
