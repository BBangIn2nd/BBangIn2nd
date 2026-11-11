using Bbang.FX;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bbang.Kitchen {
    /// <summary>
    /// 오후(영업 준비 시간)에만 식당에 들르는 떠돌이 상인. 다가가 E를 누르면 물건(가방 · 시계 · 장화 · 칼)을 팝니다.
    /// </summary>
    public sealed partial class BbangKitchen {
        public Vector2Int MerchantCell => new(3, D - 2);
        private static readonly object MerchantTarget = new();
        private static readonly string[] MerchantLines = {
            "좋은 도구 들여왔어요~", "가방이 좁으면 말만 해요!", "칼이 무디면 사냥이 힘들죠.",
            "숲이 넓다지요? 장화 한 켤레 어때요?", "해가 짧다고요? 느림보 시계 하나 들이세요.", "재료요? 그건 숲에서 직접 구하셔야죠."
        };

        private Transform _merchant;
        private SpriteRenderer _merchantBody;
        private float _merchantAlpha, _merchantTalkAt;
        public bool MerchantHere { get; private set; }
        public string MerchantLine { get; private set; } = "";
        public float MerchantLineUntil { get; private set; }
        public Vector3 MerchantPosition => BbangIso.World(MerchantCell);

        private void PlaceMerchant() {
            if (_merchant != null) _merchant.position = MerchantPosition;
        }

        private void BuildMerchant() {
            if (_palette.merchant == null) return;
            var go = new GameObject("Merchant");
            go.transform.SetParent(transform, false);
            go.transform.position = MerchantPosition;
            go.AddComponent<SortingGroup>();
            _merchantBody = new GameObject("Body").AddComponent<SpriteRenderer>();
            _merchantBody.transform.SetParent(go.transform, false);
            _merchantBody.sprite = _palette.merchant;
            _merchantBody.color = new Color(1f, 1f, 1f, 0f);
            go.AddComponent<BbangCharacterJuice>().Configure(false);
            _merchant = go.transform;
            _merchantTalkAt = Time.unscaledTime + 1.5f;
        }

        private void UpdateMerchant(float dt) {
            if (_merchant == null) return;
            var game = Game;
            MerchantHere = game != null && game.IsGameStarted && game.Phase == DailyPhase.Preparation;
            _merchantAlpha = Mathf.MoveTowards(_merchantAlpha, MerchantHere ? 1f : 0f, Time.unscaledDeltaTime * 2f);
            bool visible = _merchantAlpha > .01f;
            if (_merchant.gameObject.activeSelf != visible) _merchant.gameObject.SetActive(visible);
            if (_merchantBody != null) {
                _merchantBody.color = new Color(1f, 1f, 1f, _merchantAlpha);
                // 손님 쪽(오른쪽)을 보다가 요리사가 가까이 오면 그쪽을 봅니다.
                if (Chef != null) _merchantBody.flipX = Chef.transform.position.x < _merchant.position.x - .3f;
            }
            if (MerchantHere && Time.unscaledTime >= _merchantTalkAt) {
                _merchantTalkAt = Time.unscaledTime + Random.Range(7f, 11f);
                MerchantLine = MerchantLines[Random.Range(0, MerchantLines.Length)];
                MerchantLineUntil = Time.unscaledTime + 3.2f;
            }
        }

        private bool MerchantBlocks(int x, int y) => MerchantHere && x == MerchantCell.x && y == MerchantCell.y;

        private void OpenMerchant() {
            BbangSfx.Play("bell", .5f, 1.2f);
            MerchantLine = "어서 와요! 천천히 둘러봐요.";
            MerchantLineUntil = Time.unscaledTime + 2.5f;
            GameFlowHUD.Instance?.OpenShopFromWorld();
        }
    }
}
