using Bbang.FX;
using Bbang.Kitchen;
using Bbang.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using InputKey = UnityEngine.InputSystem.Key;

namespace Bbang.Minigames {
    /// <summary>
    /// 따르기: SPACE를 누르고 있으면 잔이 차오릅니다. 표시된 선 사이에서 떼면 성공.
    /// 음료마다 잔 모양(긴잔 · 머그 · 와인잔 · 찻잔 · 병 · 칵테일잔 · 사발)이 달라, 넓은 잔은 천천히 · 좁은 잔은 빨리 찹니다.
    /// </summary>
    public sealed class PourMinigame : BbangMinigame {
        /// <summary>다음에 열 따르기 게임의 잔(요리 방식 쪽에서 정해 둡니다).</summary>
        public static DrinkGlass NextGlass = DrinkGlass.긴잔;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetGlass() => NextGlass = DrinkGlass.긴잔;

        private BbangCooking.GlassArt _art;
        private RectTransform _glassRoot, _band;
        private Image _liquid, _foam;
        private TextMeshProUGUI _state;
        private RectTransform _key, _stream;
        private float _level, _lo, _hi, _speed, _wobble;
        private bool _pouring;
        private float _scale, _interiorH, _interiorBottom;
        private readonly Image[] _bubbles = new Image[6];
        private readonly float[] _bubbleT = new float[6];

        public override string Instruction => "누르고 있다가 선 사이에서 떼세요";
        protected override string[] Keys => new[] { "SPACE" };
        protected override float BodyHeight => 280f;

        protected override void BuildBody(RectTransform body) {
            var glass = NextGlass;
            NextGlass = DrinkGlass.긴잔;
            _art = BbangCooking.Glass(glass);
            float band = Mastered ? .3f : Mathf.Clamp(.15f + SkillLevel * .012f - Hard * .035f, .085f, .26f);
            _lo = Random.Range(.45f, .82f - band);
            _hi = _lo + band;
            // 입구가 넓은 잔(사발 · 찻잔)은 천천히, 좁은 잔(병)은 빠르게 찹니다.
            float width = _art.HalfWidthAt(.5f);
            _speed = (.38f + Hard * .09f) * Mathf.Clamp(20f / width, .7f, 1.8f);

            _scale = Mathf.Min(250f / _art.Height, 200f / _art.Width);
            float w = _art.Width * _scale, h = _art.Height * _scale;
            _glassRoot = BbangUI.Rect("Glass", body);
            BbangUI.Place(_glassRoot, new Vector2(.3f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 8f), new Vector2(w, h));
            var ir = _art.InteriorRect;
            _interiorBottom = ir.y * h;
            _interiorH = ir.height * h;
            // 안쪽(액체): 아래에서 위로 채워지는 그림
            _liquid = BbangUI.Image(_glassRoot, _art.Interior, BbangTheme.Graphite, "Liquid");
            _liquid.type = Image.Type.Filled;
            _liquid.fillMethod = Image.FillMethod.Vertical;
            _liquid.fillOrigin = 0;
            _liquid.fillAmount = 0f;
            var lrt = _liquid.rectTransform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0f, 0f);
            lrt.pivot = new Vector2(0f, 0f);
            lrt.anchoredPosition = new Vector2(ir.x * w, _interiorBottom);
            lrt.sizeDelta = new Vector2(ir.width * w, _interiorH);
            _foam = BbangUI.Image(_glassRoot, BbangTheme.Pill, BbangTheme.PaperShade, "Foam");
            _foam.rectTransform.anchorMin = _foam.rectTransform.anchorMax = new Vector2(.5f, 0f);
            for (int i = 0; i < _bubbles.Length; i++) {
                _bubbles[i] = BbangUI.Image(_glassRoot, BbangTheme.Circle, BbangTheme.Paper.WithAlpha(.8f), "Bubble");
                _bubbles[i].rectTransform.anchorMin = _bubbles[i].rectTransform.anchorMax = new Vector2(.5f, 0f);
                _bubbles[i].rectTransform.sizeDelta = new Vector2(9, 9);
                _bubbleT[i] = Random.value;
            }
            // 잔 테두리(먹선)를 액체 위에 그립니다.
            var outline = BbangUI.Image(_glassRoot, _art.Outline, Color.white, "Outline");
            outline.type = Image.Type.Simple;
            BbangUI.Stretch(outline.rectTransform);
            // 목표 구간
            _band = BbangUI.Image(_glassRoot, BbangTheme.Square, BbangTheme.Stamp.WithAlpha(.18f), "Band").rectTransform;
            _band.anchorMin = _band.anchorMax = new Vector2(.5f, 0f);
            _band.pivot = new Vector2(.5f, 0f);
            _band.anchoredPosition = new Vector2(0f, _interiorBottom + _lo * _interiorH);
            _band.sizeDelta = new Vector2(w + 30f, (_hi - _lo) * _interiorH);
            foreach (float edge in new[] { _lo, _hi }) {
                var line = BbangUI.Image(_glassRoot, BbangTheme.Square, BbangTheme.Stamp, "Line");
                line.rectTransform.anchorMin = line.rectTransform.anchorMax = new Vector2(.5f, 0f);
                line.rectTransform.anchoredPosition = new Vector2(0f, _interiorBottom + edge * _interiorH);
                line.rectTransform.sizeDelta = new Vector2(w + 36f, 4f);
            }
            // 위에서 떨어지는 음료 줄기
            _stream = BbangUI.Image(_glassRoot, BbangTheme.Square, BbangTheme.Graphite, "Stream").rectTransform;
            _stream.anchorMin = _stream.anchorMax = new Vector2(.5f, 0f);
            _stream.pivot = new Vector2(.5f, 0f);
            _stream.gameObject.SetActive(false);

            var nameRow = BbangUI.Rect("Glass Name", body);
            BbangUI.Place(nameRow, new Vector2(.72f, .8f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(300, 40));
            BbangUI.HStack(nameRow, BbangTheme.S2, null, TextAnchor.MiddleCenter);
            BbangUI.Icon(nameRow, "glass", 26f, BbangTheme.Ink);
            BbangUI.Text(nameRow, BbangCooking.GlassName(glass), BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
            _state = Label(body, "잔을 채우세요", BbangTheme.TextL, BbangTheme.Ink, new Vector2(.72f, .58f), Vector2.zero, new Vector2(300, 48));
            // 7차: 아래 안내 줄과 같은 말이 겹쳐서 가운데 설명은 뺐어요.
            _key = BbangUI.KeyCap(body, "SPACE 꾹", 50f);
            _key.anchorMin = _key.anchorMax = new Vector2(.72f, .16f);
            _key.pivot = new Vector2(.5f, .5f);
            _key.anchoredPosition = Vector2.zero;
            _key.sizeDelta = new Vector2(190, 50);
            Refresh();
        }

        private void Refresh() {
            float level = Mathf.Clamp01(_level);
            _liquid.fillAmount = level;
            float y = _interiorBottom + level * _interiorH;
            float half = _art.HalfWidthAt(level) * _scale;
            _foam.gameObject.SetActive(_level > .02f);
            _foam.rectTransform.sizeDelta = new Vector2(Mathf.Max(8f, half * 2f - 6f), 10f);
            _foam.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 9f) * _wobble * 2f, y - 4f);
            for (int i = 0; i < _bubbles.Length; i++) {
                bool show = _level > .08f;
                _bubbles[i].gameObject.SetActive(show);
                if (!show) continue;
                float by = _interiorBottom + 6f + _bubbleT[i] * Mathf.Max(0f, y - _interiorBottom - 14f);
                float bl = Mathf.Clamp01((by - _interiorBottom) / Mathf.Max(1f, _interiorH));
                float bx = Mathf.Sin(_bubbleT[i] * 9f + i * 2f) * _art.HalfWidthAt(bl) * _scale * .55f;
                _bubbles[i].rectTransform.anchoredPosition = new Vector2(bx, by);
            }
            if (_stream.gameObject.activeSelf) {
                float top = _glassRoot.rect.height + 40f;
                _stream.anchoredPosition = new Vector2(0f, y);
                _stream.sizeDelta = new Vector2(6f + Mathf.Sin(Time.unscaledTime * 30f) * 1.2f, Mathf.Max(0f, top - y));
            }
        }

        protected override void Tick(float dt) {
            bool held = Held(InputKey.Space);
            if (held) {
                if (!_pouring) BbangSfx.Play("pour", .7f);
                _pouring = true;
                _level += _speed * dt * (1f + _level * .35f);
                _wobble = Mathf.MoveTowards(_wobble, 1f, dt * 4f);
                _key.localScale = Vector3.one * .93f;
                _state.text = _level < _lo ? "졸졸…" : _level <= _hi ? "지금!" : "넘친다!";
                _state.color = _level >= _lo && _level <= _hi ? BbangTheme.Stamp : BbangTheme.Ink;
                _stream.gameObject.SetActive(true);
            }
            else {
                _key.localScale = Vector3.one;
                _wobble = Mathf.MoveTowards(_wobble, 0f, dt * 2f);
                _stream.gameObject.SetActive(false);
                if (_pouring) {
                    _pouring = false;
                    if (_level >= _lo && _level <= _hi) { Refresh(); Succeed(); return; }
                    if (_level > _hi) { Refresh(); Fail("너무 많이!"); return; }
                    Shake(9f);
                    _state.text = "조금 더!";
                    _state.color = BbangTheme.Ink;
                }
            }
            for (int i = 0; i < _bubbleT.Length; i++) _bubbleT[i] = Mathf.Repeat(_bubbleT[i] + dt * (.35f + i * .07f), 1f);
            if (_level >= 1f) { Refresh(); Fail("넘쳤다!"); return; }
            Refresh();
        }
    }
}
