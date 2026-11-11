using Bbang.FX;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bbang.UI {
    /// <summary>버튼 반응: 마우스를 올리면 나무판이 밝아지고, 누르면 살짝 눌리는 느낌을 줍니다.</summary>
    [DisallowMultipleComponent]
    public sealed class BbangButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, ISubmitHandler {
        public Button Button { get; private set; }
        public TextMeshProUGUI Label { get; private set; }
        private Image _background, _icon;
        private Shadow _shadow;
        private ButtonStyle _style;
        private bool _hover, _pressed, _selected;
        private float _lift;
        private Vector2 _baseShadow;

        public void Init(Button button, Image background, TextMeshProUGUI label, Image icon, Shadow shadow, ButtonStyle style) {
            Button = button;
            _background = background;
            Label = label;
            _icon = icon;
            _shadow = shadow;
            _style = style;
            _baseShadow = shadow != null ? shadow.effectDistance : Vector2.zero;
            button.onClick.AddListener(() => BbangSfx.Play("click"));
            Apply(true);
        }

        public void SetInteractable(bool value) {
            if (Button == null) return;
            Button.interactable = value;
            Apply(true);
        }

        public void SetLabel(string value) {
            if (Label != null) Label.text = value;
        }

        public void OnPointerEnter(PointerEventData eventData) {
            if (!IsInteractable) return;
            _hover = true;
            BbangSfx.Play("hover", .35f);
            Apply(false);
        }

        public void OnPointerExit(PointerEventData eventData) { _hover = false; _pressed = false; Apply(false); }
        public void OnPointerDown(PointerEventData eventData) { if (IsInteractable) { _pressed = true; Apply(false); } }
        public void OnPointerUp(PointerEventData eventData) { _pressed = false; Apply(false); }
        public void OnSelect(BaseEventData eventData) { _selected = true; Apply(false); }
        public void OnDeselect(BaseEventData eventData) { _selected = false; Apply(false); }
        public void OnSubmit(BaseEventData eventData) { _pressed = false; Apply(false); }

        private bool IsInteractable => Button != null && Button.IsInteractable();

        private void OnDisable() {
            _hover = _pressed = _selected = false;
            _lift = 0f;
            Apply(true);
        }

        private void Update() {
            float target = !IsInteractable ? 0f : _pressed ? -2f : (_hover || _selected) ? 2f : 0f;
            if (Mathf.Abs(_lift - target) < .01f) return;
            _lift = Mathf.MoveTowards(_lift, target, Time.unscaledDeltaTime * 60f);
            // 레이아웃 위치는 건드리지 않고 그림자 길이와 크기로만 눌림을 표현합니다.
            if (_shadow != null) _shadow.effectDistance = _baseShadow + new Vector2(_lift, -_lift) * .5f;
            _background.rectTransform.localScale = Vector3.one * (1f + _lift * .006f);
        }

        private void Apply(bool instant) {
            if (_background == null) return;
            bool active = IsInteractable && (_hover || _selected || _pressed);
            Sprite sprite;
            Color bg = Color.white, fg = BbangTheme.Ink;
            switch (_style) {
                case ButtonStyle.Primary:
                    // 흑백 UI: 주요 버튼은 먹색 판 + 흰 글씨로 가장 눈에 띄게 합니다.
                    sprite = active ? BbangTheme.ButtonPrimaryHover : BbangTheme.ButtonPrimary;
                    fg = BbangTheme.Paper;
                    break;
                case ButtonStyle.Chip:
                    // HUD 그림 단추: 중간 밝기 나무판 + 짙은 그림
                    sprite = active ? BbangTheme.ButtonDarkHover : BbangTheme.ButtonDark;
                    fg = BbangTheme.Ink;
                    break;
                case ButtonStyle.Danger:
                    sprite = active ? BbangTheme.ButtonDangerHover : BbangTheme.ButtonDanger;
                    fg = BbangTheme.Paper;
                    break;
                case ButtonStyle.Quiet:
                    sprite = BbangTheme.Shape;
                    bg = active ? BbangTheme.Ink.WithAlpha(.12f) : BbangTheme.Clear;
                    fg = BbangTheme.Ink;
                    break;
                case ButtonStyle.Tile:
                    // 칸(도감 · 목록)은 제 모양을 그대로 두고 올렸을 때만 살짝 어둡게 합니다.
                    sprite = _background.sprite;
                    bg = active ? new Color(1f, .9f, .78f, 1f) : Color.white;
                    fg = BbangTheme.Ink;
                    break;
                default:
                    sprite = active ? BbangTheme.ButtonNormalHover : BbangTheme.ButtonNormal;
                    fg = BbangTheme.Ink;
                    break;
            }
            _background.sprite = sprite;
            if (_style != ButtonStyle.Tile) {
                _background.type = BbangTheme.TypeFor(sprite);
                _background.pixelsPerUnitMultiplier = 1f;
            }
            if (!IsInteractable) {
                bg = new Color(bg.r * .8f, bg.g * .8f, bg.b * .8f, bg.a * .7f);
                fg = fg.WithAlpha(.5f);
            }
            _background.color = bg;
            if (Label != null) Label.color = fg;
            if (_icon != null) _icon.color = fg;
            if (_shadow != null) _shadow.enabled = IsInteractable;
            if (instant) _lift = 0f;
        }
    }
}
