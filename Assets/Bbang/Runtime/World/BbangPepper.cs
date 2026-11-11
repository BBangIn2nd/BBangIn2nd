using Bbang.FX;
using Bbang.UI;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using TMPro;
using UnityEngine;

namespace Bbang.World {
    /// <summary>
    /// 옆집 이웃 피퍼 타커. 아침마다 식당 문 옆에 서 있다가 말을 걸면 그날의 숲 이야기나 요령을 들려줍니다.
    /// 첫날에는 새 사장님(춘팔)을 맞이하며 기본을 알려 줍니다(대사는 GameFlowHUD.Talk).
    /// </summary>
    public sealed class BbangPepper : MonoBehaviour, IInteractable, IBbangHint {
        public static BbangPepper Instance { get; private set; }

        private BbangDayWorld _world;
        private SpriteRenderer _body;
        private Transform _bubble;
        private TextMeshPro _bubbleText;
        private float _baseScale = 1f, _hop, _talkUntil;
        /// <summary>머리 위 말풍선 기호: "!" 할 말이 있음, "…" 이야기 중, 없으면 숨김.</summary>
        public string Mark { get; set; } = "";

        public string HintName => "피퍼 타커";
        public string HintVerb => "· 말 걸기";

        public static BbangPepper Spawn(BbangDayWorld world, Vector3 position) {
            var go = new GameObject("Pepper Tucker");
            go.transform.SetParent(world.transform, false);
            go.transform.position = position;
            int layer = LayerMask.NameToLayer("Interactable");
            if (layer >= 0) go.layer = layer;
            var pepper = go.AddComponent<BbangPepper>();
            pepper.Build(world);
            return pepper;
        }

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Build(BbangDayWorld world) {
            _world = world;
            var trigger = gameObject.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = .75f;
            trigger.offset = new Vector2(0f, .3f);

            // 부딪히는 몸(플레이어가 통과하지 않게). 상호작용 층과 분리하려고 자식에 둡니다.
            var solid = new GameObject("Body Collider");
            solid.transform.SetParent(transform, false);
            var circle = solid.AddComponent<CircleCollider2D>();
            circle.radius = .22f;
            circle.offset = new Vector2(0f, .08f);

            var shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            shadow.transform.SetParent(transform, false);
            shadow.sprite = BbangPixelArt.Shadow;
            shadow.sortingOrder = -60;
            shadow.transform.localScale = new Vector3(.9f, .7f, 1f);

            _body = new GameObject("Pepper").AddComponent<SpriteRenderer>();
            _body.transform.SetParent(transform, false);
            _body.sprite = world.Palette != null ? world.Palette.pepper : null;
            _body.spriteSortPoint = SpriteSortPoint.Pivot;
            // 플레이어와 같은 그림체라 플레이어 키에 맞춥니다(모자만큼 조금 더 큼).
            float playerHeight = PlayerHeight(world);
            if (_body.sprite != null && playerHeight > .1f) {
                float native = _body.sprite.rect.height / _body.sprite.pixelsPerUnit;
                _baseScale = playerHeight * (718f / 568f) / Mathf.Max(.01f, native);
            }
            _body.transform.localScale = Vector3.one * _baseScale;

            _bubble = new GameObject("Bubble").transform;
            _bubble.SetParent(transform, false);
            _bubble.localPosition = new Vector3(.05f, (_body.sprite != null ? _body.bounds.size.y : 1.2f) + .35f, 0f);
            var board = new GameObject("Board").AddComponent<SpriteRenderer>();
            board.transform.SetParent(_bubble, false);
            board.sprite = BbangTheme.WorldNote;
            board.drawMode = SpriteDrawMode.Sliced;
            board.size = new Vector2(.62f, .56f);
            board.sortingOrder = 3901;
            var ink = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            ink.transform.SetParent(_bubble, false);
            ink.transform.localPosition = new Vector3(.05f, -.05f, 0f);
            ink.sprite = BbangTheme.WorldNote;
            ink.drawMode = SpriteDrawMode.Sliced;
            ink.size = board.size;
            ink.color = BbangTheme.ShadowTint;
            ink.sortingOrder = 3900;
            _bubbleText = new GameObject("Mark").AddComponent<TextMeshPro>();
            _bubbleText.transform.SetParent(_bubble, false);
            _bubbleText.font = BbangTheme.Bold;
            _bubbleText.fontSize = 4f;
            _bubbleText.color = BbangTheme.Ink;
            _bubbleText.alignment = TextAlignmentOptions.Center;
            _bubbleText.textWrappingMode = TextWrappingModes.NoWrap;
            _bubbleText.rectTransform.sizeDelta = new Vector2(1f, .6f);
            _bubbleText.GetComponent<MeshRenderer>().sortingOrder = 3902;
            _bubble.gameObject.SetActive(false);
        }

        private static float PlayerHeight(BbangDayWorld world) {
            if (world.PlayerComponent == null) return 0f;
            float best = 0f;
            foreach (var r in world.PlayerComponent.GetComponentsInChildren<SpriteRenderer>()) {
                if (r == null || r.sprite == null || !r.enabled) continue;
                string n = r.name;
                if (n.Contains("Minimap") || n.Contains("Attack") || n.Contains("Shadow")) continue;
                best = Mathf.Max(best, r.bounds.size.y);
            }
            return best;
        }

        /// <summary>말하는 동안 살짝 들썩입니다.</summary>
        public void Talking(float seconds = .4f) => _talkUntil = Mathf.Max(_talkUntil, Time.unscaledTime + seconds);
        public void Hop() => _hop = 1f;

        private void Update() {
            if (_body == null) return;
            var player = _world != null ? _world.Player : null;
            if (player != null) {
                float dx = player.position.x - transform.position.x;
                // 그림은 오른쪽을 봅니다. 플레이어 쪽으로 고개를 돌립니다.
                if (Mathf.Abs(dx) > .15f) _body.flipX = dx < 0f;
            }
            float t = Time.unscaledTime;
            bool talking = t < _talkUntil;
            _hop = Mathf.MoveTowards(_hop, 0f, Time.unscaledDeltaTime * 3.5f);
            float breathe = Mathf.Sin(t * 2.2f) * .012f;
            float chatter = talking ? Mathf.Abs(Mathf.Sin(t * 16f)) * .03f : 0f;
            float hop = Mathf.Sin(_hop * Mathf.PI) * .18f;
            _body.transform.localScale = new Vector3(_baseScale * (1f - breathe * .6f), _baseScale * (1f + breathe + chatter), 1f);
            _body.transform.localPosition = new Vector3(0f, hop, 0f);

            bool show = !string.IsNullOrEmpty(Mark);
            if (_bubble.gameObject.activeSelf != show) _bubble.gameObject.SetActive(show);
            if (show) {
                if (_bubbleText.text != Mark) _bubbleText.text = Mark;
                _bubble.localPosition = new Vector3(_bubble.localPosition.x, _bubble.localPosition.y, 0f);
                float bob = Mathf.Sin(t * 4f) * .05f;
                _bubble.GetChild(0).localPosition = new Vector3(0f, bob, 0f);
                _bubble.GetChild(1).localPosition = new Vector3(.05f, bob - .05f, 0f);
                _bubbleText.transform.localPosition = new Vector3(0f, bob + .02f, 0f);
            }
        }

        public void Interact(PlayerInventory inventory) {
            var hud = GameFlowHUD.Instance;
            if (hud == null) return;
            Hop();
            hud.TalkToPepper();
        }
    }
}
