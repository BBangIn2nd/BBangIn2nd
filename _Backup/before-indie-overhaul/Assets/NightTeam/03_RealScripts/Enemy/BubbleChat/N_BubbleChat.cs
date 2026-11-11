using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightTeam._03_RealScripts.Enemy.BubbleChat
{
    public class N_BubbleChat : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private TMP_Text _text;
        private Sequence _seq;
        private RectTransform _fallback;
        private CanvasGroup _fade;
        private Camera _camera;
        private const float CanvasWidth = 540f;
        private const float WorldScale = 0.025f;

        public bool IsTyping => _seq != null && _seq.IsActive() && !_seq.IsComplete();
        
        private void OnEnable()
        {
            if (_text != null) return;
            _sr = GetComponentInChildren<SpriteRenderer>();
            _text = GetComponentInChildren<TextMeshPro>();
            if (_sr == null || _sr.sprite == null || _sr.sharedMaterial == null || _text == null)
                CreateFallback();
        }

        private void CreateFallback()
        {
            TMP_FontAsset font = _text != null ? _text.font : TMP_Settings.defaultFontAsset;
            if (GameManager.Instance != null && GameManager.Instance.Settings != null && GameManager.Instance.Settings.font != null)
                font = GameManager.Instance.Settings.font;
            if (_sr != null) _sr.enabled = false;
            if (_text != null) _text.enabled = false;

            var panel = new GameObject("Order bubble", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup), typeof(Image));
            _fallback = panel.GetComponent<RectTransform>();
            _fallback.SetParent(transform, false);
            _fallback.localScale = Vector3.one * WorldScale;
            _fallback.sizeDelta = new Vector2(CanvasWidth, 110f);
            var canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 105;
            var background = panel.GetComponent<Image>();
            background.color = new Color(0.98f, 0.97f, 0.93f, 0.98f);
            background.raycastTarget = false;
            var outline = panel.AddComponent<Outline>();
            outline.effectColor = new Color(0.07f, 0.07f, 0.07f, 0.95f);
            outline.effectDistance = new Vector2(3f, -3f);
            _fade = panel.GetComponent<CanvasGroup>();
            _fade.interactable = false;
            _fade.blocksRaycasts = false;
            var label = new GameObject("Dialogue", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(_fallback, false);
            var text = label.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.color = new Color(0.05f, 0.05f, 0.05f);
            text.fontSize = 32f;
            text.fontSizeMin = 20f;
            text.fontSizeMax = 32f;
            text.enableAutoSizing = true;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.alignment = TextAlignmentOptions.Midline;
            text.raycastTarget = false;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(24f, 16f);
            text.rectTransform.offsetMax = new Vector2(-24f, -16f);
            _text = text;
            _camera = Camera.main;
        }

        public void ShowBubbleChat(string enemyChat)
        {
            _seq?.Kill();
            if (_text == null) return;
            string dialogue = enemyChat ?? string.Empty;
            _text.text = string.Empty;
            if (_fallback != null)
            {
                float height = _text.GetPreferredValues(dialogue, CanvasWidth - 48f, 0f).y + 32f;
                _fallback.sizeDelta = new Vector2(CanvasWidth, Mathf.Clamp(height, 110f, 400f));
                _fade.alpha = 0f;
            }
            _seq = DOTween.Sequence();
            if (_fade != null) _seq.Append(_fade.DOFade(1f, 0.3f));
            else if (_sr != null) _seq.Append(_sr.DOFade(1f, 0.3f));
            _seq.AppendInterval(0.3f);
            _seq.Append(_text.DOText(dialogue, 1.5f));
        }

        private void LateUpdate()
        {
            if (_fallback == null) return;
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;
            _fallback.rotation = _camera.transform.rotation;
            _fallback.position = transform.position;
            Vector3 screen = _camera.WorldToScreenPoint(transform.position);
            if (screen.z <= 0f) return;
            float halfWidth = Mathf.Abs(_camera.WorldToScreenPoint(transform.position +
                _camera.transform.right * (_fallback.sizeDelta.x * WorldScale * 0.5f)).x - screen.x);
            float halfHeight = Mathf.Abs(_camera.WorldToScreenPoint(transform.position +
                _camera.transform.up * (_fallback.sizeDelta.y * WorldScale * 0.5f)).y - screen.y);
            Rect viewport = _camera.pixelRect;
            float minX = viewport.xMin + halfWidth + 12f;
            float maxX = viewport.xMax - halfWidth - 12f;
            float minY = viewport.yMin + halfHeight + 88f;
            float maxY = viewport.yMax - halfHeight - 88f;
            if (minX <= maxX) screen.x = Mathf.Clamp(screen.x, minX, maxX);
            if (minY <= maxY) screen.y = Mathf.Clamp(screen.y, minY, maxY);
            _fallback.position = _camera.ScreenToWorldPoint(screen);
        }

        private void OnDisable() => _seq?.Kill();

        private void OnDestroy()
        {
            _seq?.Kill();
        }
    }
}
