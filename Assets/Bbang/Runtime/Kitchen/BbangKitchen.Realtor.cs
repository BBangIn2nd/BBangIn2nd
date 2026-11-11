using Bbang.FX;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bbang.Kitchen {
    /// <summary>
    /// 비둘기 부동산 구구 씨. 오후(영업 준비 시간)에 식당 뒤편에 들러, 돈을 받고 식당을 넓히거나 테이블을 들여 줍니다.
    /// 공사는 거래하는 즉시 끝납니다(방을 새로 짓습니다).
    /// </summary>
    public sealed partial class BbangKitchen {
        public Vector2Int RealtorCell => new(Mathf.Min(6, W - 6), D - 2);
        private static readonly object RealtorTarget = new();
        private static readonly string[] RealtorLines = {
            "구구~ 벽 하나만 트면 훨씬 넓어져요.", "손님이 줄 서면 테이블부터 들이세요, 구구.", "도면은 늘 품에 있지요. 구구.",
            "이 동네 땅값? 아직은 착해요. 구구구.", "넓힐 때마다 조리대 자리도 하나씩 내 드려요. 구구."
        };

        private Transform _realtor;
        private SpriteRenderer _realtorBody;
        private float _realtorAlpha, _realtorTalkAt;
        public bool RealtorHere { get; private set; }
        public string RealtorLine { get; private set; } = "";
        public float RealtorLineUntil { get; private set; }
        public Vector3 RealtorPosition => BbangIso.World(RealtorCell);
        private string RealtorPrompt => BbangUpgrades.IsMaxed(UpgradeKind.Room) && BbangUpgrades.IsMaxed(UpgradeKind.Seats)
            ? "구구 씨와 인사하기" : "비둘기 부동산 · 식당 넓히기";

        private void BuildRealtor() {
            var sprite = Resources.Load<Sprite>("Bbang/Characters/realtor");
            if (sprite == null) sprite = _palette.merchant;
            if (sprite == null) return;
            var go = new GameObject("Realtor");
            go.transform.SetParent(transform, false);
            go.transform.position = RealtorPosition;
            go.AddComponent<SortingGroup>();
            _realtorBody = new GameObject("Body").AddComponent<SpriteRenderer>();
            _realtorBody.transform.SetParent(go.transform, false);
            _realtorBody.sprite = sprite;
            _realtorBody.color = new Color(1f, 1f, 1f, 0f);
            go.AddComponent<BbangCharacterJuice>().Configure(false);
            _realtor = go.transform;
            _realtorTalkAt = Time.unscaledTime + 4f;
        }

        private void PlaceRealtor() {
            if (_realtor != null) _realtor.position = RealtorPosition;
        }

        private void UpdateRealtor(float dt) {
            if (_realtor == null) return;
            var game = Game;
            RealtorHere = game != null && game.IsGameStarted && game.Phase == DailyPhase.Preparation;
            _realtorAlpha = Mathf.MoveTowards(_realtorAlpha, RealtorHere ? 1f : 0f, Time.unscaledDeltaTime * 2f);
            bool visible = _realtorAlpha > .01f;
            if (_realtor.gameObject.activeSelf != visible) _realtor.gameObject.SetActive(visible);
            if (_realtorBody != null) {
                _realtorBody.color = new Color(1f, 1f, 1f, _realtorAlpha);
                if (Chef != null) _realtorBody.flipX = Chef.transform.position.x < _realtor.position.x - .3f;
            }
            if (RealtorHere && Time.unscaledTime >= _realtorTalkAt) {
                _realtorTalkAt = Time.unscaledTime + Random.Range(9f, 14f);
                RealtorLine = RealtorLines[Random.Range(0, RealtorLines.Length)];
                RealtorLineUntil = Time.unscaledTime + 3.4f;
            }
        }

        private bool RealtorBlocks(int x, int y) => RealtorHere && x == RealtorCell.x && y == RealtorCell.y;

        private void OpenRealtor() {
            BbangSfx.Play("bell", .5f, 1.4f);
            RealtorLine = "구구! 어디를 넓혀 볼까요?";
            RealtorLineUntil = Time.unscaledTime + 2.5f;
            GameFlowHUD.Instance?.OpenRealtyFromWorld();
        }
    }
}
