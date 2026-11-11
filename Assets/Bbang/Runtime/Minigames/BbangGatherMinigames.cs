using System.Collections.Generic;
using Bbang.FX;
using Bbang.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using InputKey = UnityEngine.InputSystem.Key;

namespace Bbang.Minigames {
    // 6차 피드백: 채집 미니게임 6종(연타 · 타이밍 · 순서 + 받기 · 당기기 · 캐기).
    // 숙련도(SkillLevel)가 오를수록 필요한 횟수가 줄고 판정이 넉넉해집니다(채집 속도 향상).

    /// <summary>받기: A/D로 바구니를 움직여 떨어지는 열매를 받아요.</summary>
    public sealed class CatchMinigame : BbangMinigame {
        private sealed class Drop { public RectTransform Rect; public float Speed, Spin; public bool Bad; }
        private readonly List<Drop> _drops = new();
        private RectTransform _field, _basket;
        private TextMeshProUGUI _count;
        private float _basketX, _basketV, _spawnAt, _basketW, _lastX;
        private float BasketSpeed => 560f + SkillLevel * 12f;
        private int _required, _caught, _missed, _missesAllowed;
        private const float FieldW = 520f, FieldH = 230f;
        public override string Instruction => "바구니로 떨어지는 열매 받기";
        protected override string[] Keys => new[] { "A", "D" };
        // 9차: 횟수 글자를 받는 칸 위(나뭇가지 · 먹색 테와 겹치던 자리)에서 칸 바깥 위쪽 줄로 옮기느라 36px 늘림.
        protected override float BodyHeight => 296f;

        // 15차: 난이도를 낮췄어요(사람 손으로 해 보면 멀고 귀한 덤불은 거의 못 받았음).
        // - 받을 개수 5~8 → 4~6, 놓쳐도 되는 개수 1~2 → 2~3
        // - 바구니 넓게(96 → 116, 최소 90), 조금 더 빠르게
        // - 열매가 천천히(초당 150~210 → 115~150px) · 덜 자주 떨어지고, 다음 열매는 바구니가 닿을 수 있는 거리 안에서 떨어져요
        // - 가시(받으면 안 되는 것)는 먼 덤불(난이도 0.8 이상)에서만, 덜 자주
        protected override void BuildBody(RectTransform body) {
            _required = Mastered ? 1 : Mathf.Clamp(4 + Mathf.RoundToInt(Hard * 1.2f) - SkillLevel / 3, 3, 6);
            _missesAllowed = Hard >= 1.2f ? 2 : 3;
            _basketW = Mathf.Clamp(116f + SkillLevel * 4f - Hard * 12f, 90f, 150f);
            var frame = Box(body, BbangTheme.Shape, BbangTheme.Ink, new Vector2(.5f, 0f), new Vector2(0f, 4f + (FieldH + 16f) * .5f), new Vector2(FieldW + 16f, FieldH + 16f), "Frame");
            _field = Box((RectTransform)frame.transform, BbangTheme.ShapeSmall, BbangTheme.PaperShade, new Vector2(.5f, .5f), Vector2.zero, new Vector2(FieldW, FieldH), "Field").rectTransform;
            _field.gameObject.AddComponent<RectMask2D>();
            // 나뭇가지(위)
            Box(_field, BbangTheme.Square, BbangTheme.Graphite, new Vector2(.5f, 1f), new Vector2(0f, -10f), new Vector2(FieldW, 10f), "Branch");
            var basket = Box(_field, BbangTheme.Icon("basket"), BbangTheme.Ink, new Vector2(.5f, 0f), new Vector2(0f, 26f), new Vector2(_basketW, _basketW * .7f), "Basket");
            basket.type = Image.Type.Simple;
            _basket = basket.rectTransform;
            _count = Label(body, $"0 / {_required}", BbangTheme.TextL, BbangTheme.Ink, new Vector2(.86f, 1f), new Vector2(0f, -20f), new Vector2(150f, 40f), TextStyle.Display);
            _spawnAt = Time.time + .4f;
        }

        protected override void Tick(float dt) {
            float half = FieldW * .5f - _basketW * .5f;
            float input = (Held(InputKey.D) || Held(InputKey.RightArrow) ? 1f : 0f) - (Held(InputKey.A) || Held(InputKey.LeftArrow) ? 1f : 0f);
            _basketV = Mathf.Lerp(_basketV, input * BasketSpeed, dt * 14f);
            _basketX = Mathf.Clamp(_basketX + _basketV * dt, -half, half);
            _basket.anchoredPosition = new Vector2(_basketX, 26f);
            if (Time.time >= _spawnAt) {
                float gap = Random.Range(.85f, 1.25f) / (1f + Hard * .15f);
                _spawnAt = Time.time + gap;
                bool bad = Hard >= .8f && Random.value < .12f + Hard * .06f;
                // 다음 열매는 바구니가 그사이 갈 수 있는 거리(여유 70%) 안에 떨어뜨려요. 가시는 아무 데나.
                float reach = BasketSpeed * gap * .7f;
                float x = bad ? Random.Range(-FieldW * .45f, FieldW * .45f)
                    : Mathf.Clamp(_lastX + Random.Range(-reach, reach), -FieldW * .45f, FieldW * .45f);
                if (!bad) _lastX = x;
                var img = Box(_field, bad ? BbangTheme.Icon("cross") : Setup.Icon != null ? Setup.Icon : BbangTheme.Icon("apple"),
                    bad ? BbangTheme.Ink : Color.white, new Vector2(.5f, 1f), new Vector2(x, -24f), new Vector2(48f, 48f), "Drop");
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                _drops.Add(new Drop { Rect = img.rectTransform, Speed = Random.Range(115f, 150f) * (1f + Hard * .15f), Spin = Random.Range(-100f, 100f), Bad = bad });
            }
            for (int i = _drops.Count - 1; i >= 0; i--) {
                var d = _drops[i];
                var p = d.Rect.anchoredPosition;
                p.y -= d.Speed * dt;
                d.Rect.anchoredPosition = p;
                d.Rect.localRotation = Quaternion.Euler(0f, 0f, d.Rect.localEulerAngles.z + d.Spin * dt);
                // 바구니 높이(아래에서 약 60px)에 닿으면 받았는지 봅니다.
                float fromBottom = FieldH + p.y;
                if (fromBottom > 62f) continue;
                bool inBasket = Mathf.Abs(p.x - _basketX) < _basketW * .5f;
                Destroy(d.Rect.gameObject);
                _drops.RemoveAt(i);
                if (d.Bad) {
                    if (inBasket) Miss();
                    continue;
                }
                if (inBasket) {
                    _caught++;
                    BbangSfx.Play("pop", .8f, 1f + _caught * .06f);
                    _count.text = $"{_caught} / {_required}";
                    _basket.localScale = Vector3.one * 1.12f;
                    if (_caught >= _required) { Succeed(); return; }
                }
                else Miss();
                if (!IsRunning) return;
            }
            _basket.localScale = Vector3.one * Mathf.MoveTowards(_basket.localScale.x, 1f, dt * 2f);
        }

        private void Miss() {
            _missed++;
            Shake(8f);
            if (_missed > _missesAllowed) Fail("다 떨어뜨렸다!");
        }
    }

    /// <summary>
    /// 당기기(물가 · 늪 덤불): A · D를 번갈아 눌러 뿌리를 당겨요. 뿌리가 버틸 때(!)는 손을 멈추세요.
    /// 9차: 너무 어려웠던 것(사람 반응 속도로 시험해 보면 가까운 덤불도 거의 못 뽑음)을 고쳤어요.
    /// - 손을 멈추면 게이지가 그대로(저절로 줄지 않음). "!" 동안 가만히 있어도 안 줄어요
    /// - "!"가 뜬 뒤 0.3초는 반응할 틈(그사이 누른 건 없던 일로), 그 뒤에 누르면 -10
    /// - 한 번 당길 때 7(멀고 귀한 덤불일수록 조금씩 줄어 최소 4), "!"는 1.3~2.3초마다 0.6초
    /// </summary>
    public sealed class TugMinigame : BbangMinigame {
        private RectTransform _root, _rope, _warn;
        private Image _fill;
        private TextMeshProUGUI _state;
        private float _value, _perPress, _yankAt, _yankUntil, _graceUntil, _stretch;
        private int _last = -1;
        public override string Instruction => "A · D 번갈아 당기기 · ! 일 땐 멈추기";
        protected override string[] Keys => new[] { "A", "D" };
        protected override float BodyHeight => 250f;

        private bool Yanking => Time.time < _yankUntil;

        protected override void BuildBody(RectTransform body) {
            _perPress = Mastered ? 100f : Mathf.Max(4f, 7f + SkillLevel * .9f - Hard * 1.6f);
            Box(body, BbangTheme.Square, BbangTheme.Graphite, new Vector2(.5f, .3f), Vector2.zero, new Vector2(540f, 8f), "Ground");
            _rope = Box(body, BbangTheme.Square, BbangTheme.Ink, new Vector2(.5f, .3f), new Vector2(0f, 60f), new Vector2(6f, 120f), "Rope").rectTransform;
            _rope.pivot = new Vector2(.5f, 0f);
            var root = Box(body, Setup.Icon != null ? Setup.Icon : BbangTheme.Icon("sprout"), Color.white, new Vector2(.5f, .3f), new Vector2(0f, -30f), new Vector2(90f, 90f), "Root");
            root.type = Image.Type.Simple;
            root.preserveAspect = true;
            _root = root.rectTransform;
            var hand = Box(body, BbangTheme.Icon("hand"), BbangTheme.Ink, new Vector2(.5f, .3f), new Vector2(0f, 170f), new Vector2(46f, 46f), "Hand");
            hand.type = Image.Type.Simple;
            _warn = Label(body, "!", BbangTheme.TextXXL, BbangTheme.Ink, new Vector2(.22f, .7f), Vector2.zero, new Vector2(80f, 80f), TextStyle.Display).rectTransform;
            _warn.gameObject.SetActive(false);
            var track = Box(body, BbangTheme.Shape, BbangTheme.Ink, new Vector2(.86f, .52f), Vector2.zero, new Vector2(50f, 200f), "Gauge");
            var inner = Box((RectTransform)track.transform, BbangTheme.ShapeSmall, BbangTheme.PaperDeep, new Vector2(.5f, .5f), Vector2.zero, new Vector2(36f, 184f), "Track");
            _fill = Box((RectTransform)inner.transform, BbangTheme.Square, BbangTheme.Paper, new Vector2(.5f, .5f), Vector2.zero, new Vector2(28f, 176f), "Fill");
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Vertical;
            _fill.fillOrigin = 0;
            _state = Label(body, "끄응…", BbangTheme.TextM, BbangTheme.Ink, new Vector2(.22f, .42f), Vector2.zero, new Vector2(160f, 36f));
            _yankAt = Time.time + Random.Range(1.2f, 2.2f);
        }

        protected override void Tick(float dt) {
            if (!Mastered && Time.time >= _yankAt) {
                _yankUntil = Time.time + .6f;
                _graceUntil = Time.time + .3f;
                _yankAt = _yankUntil + Random.Range(1.3f, 2.3f) / (1f + Hard * .3f);
                BbangSfx.Play("warn", .35f, 1.4f);
            }
            _warn.gameObject.SetActive(Yanking);
            int side = Pressed(InputKey.A) || Pressed(InputKey.LeftArrow) ? 0 : Pressed(InputKey.D) || Pressed(InputKey.RightArrow) ? 1 : -1;
            if (side >= 0) {
                if (Yanking && Time.time < _graceUntil) {
                    // "!"를 본 직후 손이 멈출 틈: 눌러도 오르지도 깎이지도 않아요.
                }
                else if (Yanking) {
                    _value = Mathf.Max(0f, _value - 10f);
                    _state.text = "쑥 빠졌다!";
                    Shake(10f);
                }
                else if (side != _last) {
                    _value += _perPress;
                    _stretch = 1f;
                    _state.text = "영차!";
                    BbangSfx.Play("mash", .5f, .8f + _value / 280f);
                }
                _last = side;
            }
            // 9차: 손을 멈춰도 게이지는 줄지 않아요(예전엔 초당 12, "!" 동안은 36씩 빠졌음).
            _stretch = Mathf.MoveTowards(_stretch, 0f, dt * 4f);
            float lift = _value / 100f;
            _root.anchoredPosition = new Vector2(Mathf.Sin(Time.time * 40f) * (Yanking ? 5f : _stretch * 2f), -30f + lift * 70f);
            _rope.sizeDelta = new Vector2(6f, 120f - lift * 60f + _stretch * 6f);
            _fill.fillAmount = Mathf.Clamp01(lift);
            if (_value >= 100f) Succeed();
        }
    }

    /// <summary>캐기: SPACE를 눌러 삽을 밀어 넣고, 표시된 깊이에서 떼면 한 삽 떠요.</summary>
    public sealed class DigMinigame : BbangMinigame {
        private RectTransform _shovel, _band;
        private TextMeshProUGUI _count;
        private readonly List<Image> _pips = new();
        private float _depth, _lo, _hi, _speed;
        private int _required, _scoops, _misses, _missesAllowed;
        private bool _pushing;
        private const float SoilH = 190f;
        public override string Instruction => "누르고 있다가 표시된 깊이에서 떼기";
        protected override string[] Keys => new[] { "SPACE" };
        protected override float BodyHeight => 260f;

        protected override void BuildBody(RectTransform body) {
            _required = Mastered ? 1 : Mathf.Clamp(3 + Mathf.RoundToInt(Hard) - SkillLevel / 4, 2, 5);
            _missesAllowed = Hard >= 1f ? 1 : 2;
            _speed = .55f + Hard * .15f;
            var soil = Box(body, BbangTheme.Shape, BbangTheme.Graphite, new Vector2(.36f, 0f), new Vector2(0f, 10f + SoilH * .5f), new Vector2(240f, SoilH), "Soil");
            for (int i = 0; i < 18; i++) {
                var pebble = Box((RectTransform)soil.transform, BbangTheme.Circle, BbangTheme.Ink.WithAlpha(.4f), new Vector2(.5f, .5f),
                    new Vector2(Random.Range(-100f, 100f), Random.Range(-80f, 80f)), Vector2.one * Random.Range(6f, 12f), "Pebble");
                pebble.raycastTarget = false;
            }
            _band = Box(body, BbangTheme.Square, BbangTheme.Paper.WithAlpha(.45f), new Vector2(.36f, 0f), Vector2.zero, new Vector2(240f, 10f), "Band").rectTransform;
            _band.pivot = new Vector2(.5f, .5f);
            var shovel = Box(body, BbangTheme.Icon("shovel"), BbangTheme.Ink, new Vector2(.36f, 0f), Vector2.zero, new Vector2(90f, 90f), "Shovel");
            shovel.type = Image.Type.Simple;
            _shovel = shovel.rectTransform;
            _shovel.pivot = new Vector2(.5f, 0f);
            if (Setup.Icon != null) {
                var treasure = Box(body, Setup.Icon, Color.white, new Vector2(.36f, 0f), Vector2.zero, new Vector2(44f, 44f), "Treasure");
                treasure.type = Image.Type.Simple;
                treasure.preserveAspect = true;
                treasure.color = new Color(1f, 1f, 1f, .5f);
                _treasure = treasure.rectTransform;
            }
            var pips = BbangUI.Rect("Pips", body);
            BbangUI.Place(pips, new Vector2(.8f, .66f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(200f, 32f));
            BbangUI.HStack(pips, BbangTheme.S2, null, TextAnchor.MiddleCenter);
            for (int i = 0; i < _required; i++) {
                var pip = BbangUI.Image(pips, BbangTheme.Circle, BbangTheme.PaperDeep, "Pip");
                BbangUI.Size(pip, 26, 26, 26, 26);
                _pips.Add(pip);
            }
            _count = Label(body, "푹!", BbangTheme.TextL, BbangTheme.Ink, new Vector2(.8f, .42f), Vector2.zero, new Vector2(200f, 44f));
            NewBand();
        }

        private RectTransform _treasure;

        private void NewBand() {
            float band = Mastered ? .3f : Mathf.Clamp(.16f + SkillLevel * .01f - Hard * .03f, .08f, .28f);
            _lo = Random.Range(.35f, .9f - band);
            _hi = _lo + band;
            float top = 10f + SoilH;
            _band.anchoredPosition = new Vector2(0f, top - (_lo + _hi) * .5f * SoilH);
            _band.sizeDelta = new Vector2(240f, (_hi - _lo) * SoilH);
            if (_treasure != null) _treasure.anchoredPosition = new Vector2(34f, top - (_lo + _hi) * .5f * SoilH);
        }

        protected override void Tick(float dt) {
            float top = 10f + SoilH;
            if (Held(InputKey.Space)) {
                if (!_pushing) BbangSfx.Play("step", .6f, .7f);
                _pushing = true;
                _depth += _speed * dt;
                if (_depth >= 1f) { _depth = 0f; _pushing = false; Miss("돌에 걸렸다!"); if (!IsRunning) return; }
            }
            else if (_pushing) {
                _pushing = false;
                if (_depth >= _lo && _depth <= _hi) {
                    _pips[_scoops].color = BbangTheme.Ink;
                    _scoops++;
                    _count.text = "한 삽!";
                    BbangSfx.Play("pop", .8f, 1f + _scoops * .1f);
                    _depth = 0f;
                    if (_scoops >= _required) { Succeed(); return; }
                    NewBand();
                }
                else Miss(_depth < _lo ? "더 깊이!" : "너무 깊어요!");
                if (!IsRunning) return;
            }
            else _depth = Mathf.MoveTowards(_depth, 0f, dt * 1.5f);
            _shovel.anchoredPosition = new Vector2(0f, top - _depth * SoilH - 10f);
        }

        private void Miss(string text) {
            _misses++;
            _count.text = text;
            _depth = 0f;
            Shake(9f);
            if (_misses > _missesAllowed) Fail("흙만 팠어요");
        }
    }
}
