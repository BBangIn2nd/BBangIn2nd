using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bbang.UI {
    /// <summary>
    /// 아이콘만 있는 버튼 · 칸에 마우스를 올리면 작은 이름표를 띄웁니다.
    /// 화면에는 그림만 두고, 뜻이 궁금할 때만 글자를 보여 주기 위한 장치입니다.
    /// </summary>
    public sealed class BbangTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
        public string Text;
        private static RectTransform _tip;
        private static TextMeshProUGUI _label;
        private static BbangTip _owner;

        public static BbangTip Attach(Component target, string text) {
            if (target == null) return null;
            var tip = BbangUI.GetOrAdd<BbangTip>(target.gameObject);
            tip.Text = text;
            var graphic = target.GetComponent<Graphic>();
            if (graphic != null) graphic.raycastTarget = true;
            return tip;
        }

        public void OnPointerEnter(PointerEventData eventData) {
            if (string.IsNullOrEmpty(Text)) return;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            canvas = canvas.rootCanvas;
            if (_tip == null || _tip.transform.parent != canvas.transform) Build(canvas.transform);
            _owner = this;
            _label.text = Text;
            _tip.gameObject.SetActive(true);
            _tip.SetAsLastSibling();
            Place();
        }

        public void OnPointerExit(PointerEventData eventData) => Hide(this);

        private void OnDisable() => Hide(this);

        private static void Hide(BbangTip who) {
            if (_owner != who) return;
            _owner = null;
            if (_tip != null) _tip.gameObject.SetActive(false);
        }

        private void Update() {
            if (_owner == this && _tip != null && _tip.gameObject.activeSelf) Place();
        }

        private void Place() {
            var rt = (RectTransform)transform;
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            // 대상 바로 아래 가운데(화면 아래쪽 대상이면 위)에 붙입니다.
            Vector3 bottom = (corners[0] + corners[3]) * .5f;
            Vector3 top = (corners[1] + corners[2]) * .5f;
            bool below = bottom.y > Screen.height * .22f;
            _tip.pivot = new Vector2(.5f, below ? 1f : 0f);
            _tip.position = below ? bottom + Vector3.down * 6f : top + Vector3.up * 6f;
            // 화면 밖으로 삐져나가지 않게 가로만 당겨 줍니다.
            var tipCorners = new Vector3[4];
            _tip.GetWorldCorners(tipCorners);
            float shift = 0f;
            if (tipCorners[0].x < 8f) shift = 8f - tipCorners[0].x;
            else if (tipCorners[2].x > Screen.width - 8f) shift = Screen.width - 8f - tipCorners[2].x;
            if (shift != 0f) _tip.position += new Vector3(shift, 0f, 0f);
        }

        private static void Build(Transform root) {
            if (_tip != null) Destroy(_tip.gameObject);
            var image = BbangUI.Image(root, BbangTheme.Chip, Color.white, "Tooltip");
            _tip = image.rectTransform;
            _tip.anchorMin = _tip.anchorMax = new Vector2(.5f, .5f);
            BbangUI.HStack(image, 0, BbangUI.Pad(BbangTheme.S3, BbangTheme.S3, BbangTheme.S1 + 2, BbangTheme.S2), TextAnchor.MiddleCenter);
            BbangUI.Fit(image, true, true);
            BbangUI.AddShadow(image, 3f);
            _label = BbangUI.Text(_tip, "", BbangTheme.TextXS, BbangTheme.Paper, TextStyle.Bold, TextAlignmentOptions.Center);
            _label.textWrappingMode = TextWrappingModes.NoWrap;
            var group = image.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            _tip.gameObject.SetActive(false);
        }
    }
}
