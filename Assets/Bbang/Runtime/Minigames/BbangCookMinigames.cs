using System.Collections.Generic;
using Bbang.FX;
using Bbang.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using InputKey = UnityEngine.InputSystem.Key;

namespace Bbang.Minigames {
    // 6차 피드백: 요리 방식별 미니게임. 기존 손질(순서) · 굽기(타이밍) · 따르기 · 으깨기(연타)에
    // 썰기 · 볶기 · 끓이기 · 젓기 · 반죽 · 담기를 더해 요리 방식이 10가지가 됩니다.

    /// <summary>썰기: 흘러가는 재료의 칼금이 칼날 아래에 올 때 SPACE.</summary>
    public sealed class ChopMinigame : BbangMinigame {
        private readonly List<RectTransform> _marks = new();
        private RectTransform _strip, _knife, _pieces;
        private TextMeshProUGUI _count;
        private int _required, _cuts, _misses, _missesAllowed;
        private float _speed, _tolerance, _nextGap, _knifeDrop;
        private const float StripW = 520f;
        public override string Instruction => "칼금이 칼날에 닿을 때 누르세요";
        protected override string[] Keys => new[] { "SPACE" };
        protected override float BodyHeight => 240f;

        protected override void BuildBody(RectTransform body) {
            _required = Mastered ? 2 : Mathf.Clamp(5 + Mathf.RoundToInt(Hard * 2f) - SkillLevel / 3, 3, 8);
            _missesAllowed = Hard >= 1f ? 1 : 2;
            _speed = 150f + Hard * 55f;
            _tolerance = Mathf.Clamp(24f + SkillLevel * 1.5f - Hard * 6f, 12f, 40f);
            // 도마
            Box(body, BbangTheme.Shape, BbangTheme.PaperDeep, new Vector2(.5f, .38f), Vector2.zero, new Vector2(StripW + 20f, 110f), "Board");
            var clip = BbangUI.Rect("Clip", body);
            BbangUI.Place(clip, new Vector2(.5f, .38f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(StripW, 90f));
            clip.gameObject.AddComponent<RectMask2D>();
            _strip = BbangUI.Rect("Strip", clip);
            BbangUI.Place(_strip, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(StripW, 90f));
            var food = Box(_strip, BbangTheme.Pill, BbangTheme.Graphite, new Vector2(.5f, .5f), Vector2.zero, new Vector2(StripW + 200f, 46f), "Food");
            food.raycastTarget = false;
            _pieces = BbangUI.Rect("Pieces", body);
            BbangUI.Place(_pieces, new Vector2(.5f, .38f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(StripW, 90f));
            // 칼(가운데 고정)
            _knife = BbangUI.Rect("Knife", body);
            BbangUI.Place(_knife, new Vector2(.5f, .38f), new Vector2(.5f, 0f), new Vector2(0f, 30f), new Vector2(40f, 120f));
            Box(_knife, BbangTheme.Square, BbangTheme.Ink, new Vector2(.5f, 0f), new Vector2(0f, 40f), new Vector2(6f, 80f), "Blade");
            var handle = Box(_knife, BbangTheme.Shape, BbangTheme.Ink, new Vector2(.5f, 1f), new Vector2(0f, -8f), new Vector2(18f, 30f), "Handle");
            handle.raycastTarget = false;
            var guide = Box(body, BbangTheme.Square, BbangTheme.Stamp.WithAlpha(.25f), new Vector2(.5f, .38f), Vector2.zero, new Vector2(_tolerance * 2f, 96f), "Zone");
            guide.raycastTarget = false;
            // 9차: 가운데 위에 두면 칼자루(먹색)와 겹쳐 " / "가 묻혀 보였어요 → 오른쪽 위로.
            _count = Label(body, $"0 / {_required}", BbangTheme.TextL, BbangTheme.Ink, new Vector2(.84f, .88f), Vector2.zero, new Vector2(170f, 44f), TextStyle.Display);
            if (Setup.Icon != null) {
                var icon = Box(body, Setup.Icon, Color.white, new Vector2(.12f, .86f), Vector2.zero, new Vector2(52f, 52f), "Ingredient");
                icon.type = Image.Type.Simple;
                icon.preserveAspect = true;
            }
            _nextGap = StripW * .5f + 60f;
            for (int i = 0; i < 3; i++) Spawn();
        }

        private void Spawn() {
            var mark = Box(_strip, BbangTheme.Square, BbangTheme.Paper, new Vector2(.5f, .5f), new Vector2(_nextGap, 0f), new Vector2(5f, 56f), "Mark");
            _marks.Add(mark.rectTransform);
            _nextGap += Random.Range(90f, 140f);
        }

        protected override void Tick(float dt) {
            float move = _speed * dt;
            _nextGap -= move;
            for (int i = _marks.Count - 1; i >= 0; i--) {
                var m = _marks[i];
                m.anchoredPosition -= new Vector2(move, 0f);
                if (m.anchoredPosition.x < -_tolerance - 4f) {
                    Destroy(m.gameObject);
                    _marks.RemoveAt(i);
                    Miss();
                    if (!IsRunning) return;
                }
            }
            while (_marks.Count < 4) Spawn();
            _knifeDrop = Mathf.MoveTowards(_knifeDrop, 0f, dt * 260f);
            _knife.anchoredPosition = new Vector2(0f, 30f - _knifeDrop);
            if (!Pressed(InputKey.Space)) return;
            _knifeDrop = 26f;
            RectTransform best = null;
            float bestD = float.MaxValue;
            foreach (var m in _marks) {
                float d = Mathf.Abs(m.anchoredPosition.x);
                if (d < bestD) { bestD = d; best = m; }
            }
            if (best != null && bestD <= _tolerance) {
                _marks.Remove(best);
                Destroy(best.gameObject);
                _cuts++;
                BbangSfx.Play("chop", .9f, 1f + _cuts * .05f);
                var piece = Box(_pieces, BbangTheme.Shape, BbangTheme.Graphite, new Vector2(.5f, .5f), new Vector2(-8f, 0f), new Vector2(18f, 44f), "Piece");
                piece.gameObject.AddComponent<BbangFallAway>();
                _count.text = $"{_cuts} / {_required}";
                if (_cuts >= _required) Succeed();
            }
            else Miss();
        }

        private void Miss() {
            _misses++;
            Shake(10f);
            if (_misses > _missesAllowed) Fail("삐뚤빼뚤!");
        }
    }

    /// <summary>볶기: 팬 위로 튀어 오른 재료가 팬에 닿을 때 SPACE로 다시 튕겨 올립니다.</summary>
    public sealed class TossMinigame : BbangMinigame {
        private RectTransform _pan, _food, _shadow;
        private Image _heat;
        private TextMeshProUGUI _count;
        private readonly List<Image> _pips = new();
        private int _required, _flips, _misses, _missesAllowed;
        private float _t, _period, _window, _drift, _foodX, _panKick;
        private bool _pressedThisArc;
        public override string Instruction => "재료가 팬에 떨어지는 순간 누르세요";
        protected override string[] Keys => new[] { "SPACE" };
        protected override float BodyHeight => 280f;

        protected override void BuildBody(RectTransform body) {
            _required = Mastered ? 2 : Mathf.Clamp(4 + Mathf.RoundToInt(Hard * 1.5f) - SkillLevel / 4, 3, 7);
            _missesAllowed = Hard >= 1f ? 1 : 2;
            _period = Mathf.Max(.75f, 1.15f - Hard * .12f);
            _window = Mathf.Clamp(.16f + SkillLevel * .01f - Hard * .03f, .08f, .26f);
            _heat = Box(body, BbangTheme.SoftCircle, BbangTheme.Graphite.WithAlpha(.35f), new Vector2(.36f, 0f), new Vector2(0f, 30f), new Vector2(260f, 80f), "Heat");
            _shadow = Box(body, BbangTheme.SoftCircle, BbangTheme.Ink.WithAlpha(.25f), new Vector2(.36f, 0f), new Vector2(0f, 46f), new Vector2(70f, 18f), "Shadow").rectTransform;
            var pan = Box(body, BbangTheme.Icon("pan"), BbangTheme.Ink, new Vector2(.36f, 0f), new Vector2(0f, 50f), new Vector2(170f, 170f), "Pan");
            pan.type = Image.Type.Simple;
            _pan = pan.rectTransform;
            var food = Box(body, Setup.Icon != null ? Setup.Icon : BbangTheme.Icon("meat"), Color.white, new Vector2(.36f, 0f), new Vector2(0f, 60f), new Vector2(64f, 64f), "Food");
            food.type = Image.Type.Simple;
            food.preserveAspect = true;
            _food = food.rectTransform;
            var pips = BbangUI.Rect("Pips", body);
            BbangUI.Place(pips, new Vector2(.8f, .66f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(220f, 34f));
            BbangUI.HStack(pips, BbangTheme.S2, null, TextAnchor.MiddleCenter);
            for (int i = 0; i < _required; i++) {
                var pip = BbangUI.Image(pips, BbangTheme.Circle, BbangTheme.PaperDeep, "Pip");
                BbangUI.Size(pip, 26, 26, 26, 26);
                _pips.Add(pip);
            }
            _count = Label(body, "치익…", BbangTheme.TextL, BbangTheme.Ink, new Vector2(.8f, .42f), Vector2.zero, new Vector2(220f, 44f));
            _t = _period * .35f;
        }

        protected override void Tick(float dt) {
            _t += dt;
            float phase = _t / _period;
            if (phase >= 1f) {
                // 한 번 떨어짐: 누르지 않았으면 눌어붙습니다.
                if (!_pressedThisArc) Miss("눌어붙어요!");
                if (!IsRunning) return;
                _t -= _period;
                phase = _t / _period;
                _pressedThisArc = false;
                _drift = Random.Range(-40f, 40f);
            }
            float height = 4f * phase * (1f - phase);      // 0 → 1 → 0
            _foodX = Mathf.Lerp(_foodX, _drift, dt * 2f);
            _food.anchoredPosition = new Vector2(_foodX, 66f + height * 150f);
            _food.localRotation = Quaternion.Euler(0f, 0f, phase * 360f);
            _shadow.anchoredPosition = new Vector2(_foodX, 46f);
            _shadow.localScale = Vector3.one * (1.2f - height * .6f);
            _panKick = Mathf.MoveTowards(_panKick, 0f, dt * 5f);
            _pan.anchoredPosition = new Vector2(_foodX * .6f, 50f + _panKick * 12f);
            _pan.localRotation = Quaternion.Euler(0f, 0f, _panKick * 10f);
            _heat.color = BbangTheme.Graphite.WithAlpha(.25f + Mathf.Sin(Time.time * 12f) * .08f);
            if (!Pressed(InputKey.Space)) return;
            bool landing = phase >= 1f - _window || phase <= _window * .5f;
            if (landing && !_pressedThisArc) {
                _pressedThisArc = true;
                _pips[_flips].color = BbangTheme.Ink;
                _flips++;
                _panKick = 1f;
                _count.text = "척!";
                BbangSfx.Play("sizzle", .7f, 1f + _flips * .08f);
                if (_flips >= _required) Succeed();
            }
            else Miss("너무 일러요!");
        }

        private void Miss(string text) {
            _misses++;
            _count.text = text;
            Shake(10f);
            if (_misses > _missesAllowed) Fail("다 탔다!");
        }
    }

    /// <summary>
    /// 끓이기: SPACE를 누르면 불이 세지고 떼면 약해집니다. 바늘을 밝은 구간에 두고 버티세요.
    /// 15차: 온도계가 잘 안 보인다는 피드백(조개 미역국 · 수정 조개 찜). 예전엔 밝은 홈(PaperDeep) 위에 더 밝은 구간(Paper)이라
    /// 흑백 화면에서 구간이 거의 안 보였어요. 이제 홈을 짙게 칠하고 구간은 밝게 · 굵은 먹 테를 두르고, 바늘은 온도계 밖으로
    /// 삐져나오는 먹 막대 + 밝은 테(어두운 홈 · 밝은 구간 어디서나 보임)로 바꿨어요. 진행 막대는 크게 · 밝게 채워요(먹색 채움이 짙은 홈에 묻혔음).
    /// </summary>
    public sealed class SimmerMinigame : BbangMinigame {
        private RectTransform _needle, _band;
        private Image _progress, _pot, _bandFill;
        private TextMeshProUGUI _state;
        private readonly List<RectTransform> _bubbles = new();
        private float _temp = .25f, _vel, _bandCenter = .6f, _bandHalf, _done, _need, _over;
        private const float ThermoH = 224f, TrackW = 50f;
        public override string Instruction => "누르면 불이 세져요 · 구간 안에서 버티기";
        protected override string[] Keys => new[] { "SPACE" };
        protected override float BodyHeight => 270f;

        protected override void BuildBody(RectTransform body) {
            _bandHalf = Mastered ? .22f : Mathf.Clamp(.12f + SkillLevel * .008f - Hard * .025f, .06f, .2f);
            _need = Mastered ? 1f : Mathf.Clamp(3.2f + Hard * .8f - SkillLevel * .08f, 2f, 4.5f);
            // 온도계: 먹 테 → 짙은 홈 → 밝은 목표 구간(먹 테) → 바늘
            var thermo = Box(body, BbangTheme.Shape, BbangTheme.Ink, new Vector2(.14f, .5f), new Vector2(0f, 8f), new Vector2(TrackW + 16f, ThermoH + 16f), "Thermo");
            var track = Box((RectTransform)thermo.transform, BbangTheme.Square, BbangTheme.Graphite, new Vector2(.5f, .5f), Vector2.zero, new Vector2(TrackW, ThermoH), "Track");
            var bandEdge = Box((RectTransform)track.transform, BbangTheme.Square, BbangTheme.Ink, new Vector2(.5f, 0f), Vector2.zero, new Vector2(TrackW, _bandHalf * 2f * ThermoH), "Band");
            _band = bandEdge.rectTransform;
            _band.pivot = new Vector2(.5f, .5f);
            _bandFill = Box(_band, BbangTheme.Square, BbangTheme.Paper, new Vector2(.5f, .5f), Vector2.zero, new Vector2(TrackW - 8f, _bandHalf * 2f * ThermoH - 8f), "Band Fill");
            var needle = BbangUI.Rect("Needle", (RectTransform)track.transform);
            BbangUI.Place(needle, new Vector2(.5f, 0f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(TrackW + 44f, 16f));
            Box(needle, BbangTheme.Square, BbangTheme.Paper, new Vector2(.5f, .5f), Vector2.zero, new Vector2(TrackW + 44f, 16f), "Needle Rim");
            Box(needle, BbangTheme.Square, BbangTheme.Ink, new Vector2(.5f, .5f), Vector2.zero, new Vector2(TrackW + 38f, 8f), "Needle Core");
            _needle = needle;
            Box(body, BbangTheme.Icon("flame"), BbangTheme.Ink, new Vector2(.14f, 0f), new Vector2(0f, -4f), new Vector2(30f, 30f), "Flame").type = Image.Type.Simple;
            // 냄비
            _pot = Box(body, BbangTheme.Icon("pot"), BbangTheme.Ink, new Vector2(.48f, .42f), Vector2.zero, new Vector2(180f, 180f), "Pot");
            _pot.type = Image.Type.Simple;
            for (int i = 0; i < 5; i++) {
                var b = Box(body, BbangTheme.Ring, BbangTheme.Ink, new Vector2(.48f, .42f), Vector2.zero, new Vector2(14f, 14f), "Bubble").rectTransform;
                _bubbles.Add(b);
            }
            // 짙은 홈에 먹색 채움은 흑백 화면에서 거의 안 보였어요(15차). 시간 게이지처럼 밝게 채워요.
            var bar = BbangUI.Bar(body, 240f, 28f, new Color(1f, .97f, .88f), BbangTheme.PaperDeep, out var trackBar, "Progress");
            BbangUI.Place(trackBar.rectTransform, new Vector2(.8f, .62f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(240f, 28f));
            _progress = bar;
            _progress.fillAmount = 0f;
            _state = Label(body, "보글보글", BbangTheme.TextL, BbangTheme.Ink, new Vector2(.8f, .38f), Vector2.zero, new Vector2(220f, 44f));
            Label(body, "뭉근히 끓이기", BbangTheme.TextS, BbangTheme.Graphite, new Vector2(.8f, .8f), Vector2.zero, new Vector2(220f, 30f), TextStyle.Body);
        }

        protected override void Tick(float dt) {
            bool heat = Held(InputKey.Space);
            float accel = heat ? 1.25f + Hard * .25f : -1.05f;
            _vel = Mathf.Clamp(_vel + accel * dt, -.55f, .6f + Hard * .1f);
            _temp = Mathf.Clamp01(_temp + _vel * dt);
            if (_temp <= 0f) _vel = Mathf.Max(0f, _vel);
            // 목표 구간이 천천히 움직여 계속 손을 쓰게 합니다.
            _bandCenter = .55f + Mathf.Sin(Time.time * (.6f + Hard * .3f)) * (.12f + Hard * .05f);
            bool inside = Mathf.Abs(_temp - _bandCenter) <= _bandHalf;
            if (inside) _done += dt;
            else _done = Mathf.Max(0f, _done - dt * .35f);
            if (_temp >= .98f) {
                _over += dt;
                if (_over > .25f) {
                    _over = 0f;
                    _temp = .7f;
                    _vel = -.3f;
                    _state.text = "넘쳤다!";
                    Shake(12f);
                    if (Mistakes > (Hard >= 1f ? 1 : 2)) { Fail("냄비가 넘쳤어요"); return; }
                }
            }
            else _over = 0f;
            _band.anchoredPosition = new Vector2(0f, _bandCenter * ThermoH);
            _needle.anchoredPosition = new Vector2(0f, _temp * ThermoH);
            // 구간 안이면 밝은 칸이 살짝 숨 쉬듯 밝아졌다 어두워져요(안에 있다는 표시).
            _bandFill.color = inside ? Color.Lerp(BbangTheme.Paper, Color.white, .5f + Mathf.Sin(Time.time * 10f) * .5f) : BbangTheme.Paper;
            _progress.fillAmount = Mathf.Clamp01(_done / _need);
            if (_over <= 0f) _state.text = inside ? "좋아요" : _temp < _bandCenter ? "더 세게" : "약하게";
            float boil = Mathf.Clamp01((_temp - .3f) / .6f);
            for (int i = 0; i < _bubbles.Count; i++) {
                float t = Mathf.Repeat(Time.time * (.8f + boil * 1.6f) + i * .23f, 1f);
                _bubbles[i].anchoredPosition = new Vector2(Mathf.Sin(i * 2.1f) * 50f, 30f + t * 60f * boil);
                _bubbles[i].localScale = Vector3.one * (boil * (1f - t) * 1.2f);
            }
            _pot.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 30f) * boil * boil * 3f);
            if (_done >= _need) Succeed();
        }
    }

    /// <summary>젓기: W → D → S → A 순서로 냄비를 빙글빙글 저어요.</summary>
    public sealed class StirMinigame : BbangMinigame {
        private static readonly InputKey[] Order = { InputKey.W, InputKey.D, InputKey.S, InputKey.A };
        private static readonly InputKey[] Arrows = { InputKey.UpArrow, InputKey.RightArrow, InputKey.DownArrow, InputKey.LeftArrow };
        private static readonly string[] Letters = { "W", "D", "S", "A" };
        private readonly Image[] _caps = new Image[4];
        private RectTransform _spoon, _swirl;
        private TextMeshProUGUI _count;
        private int _step, _rounds, _required;
        private float _angle, _targetAngle;
        public override string Instruction => "시계 방향으로 W D S A";
        protected override string[] Keys => new[] { "W", "D", "S", "A" };
        protected override float BodyHeight => 270f;

        protected override void BuildBody(RectTransform body) {
            _required = Mastered ? 1 : Mathf.Clamp(3 + Mathf.RoundToInt(Hard * 1.5f) - SkillLevel / 5, 2, 6);
            var pot = Box(body, BbangTheme.Circle, BbangTheme.Ink, new Vector2(.38f, .5f), Vector2.zero, new Vector2(210f, 210f), "Pot");
            var soup = Box((RectTransform)pot.transform, BbangTheme.Circle, BbangTheme.PaperDeep, new Vector2(.5f, .5f), Vector2.zero, new Vector2(186f, 186f), "Soup");
            _swirl = Box((RectTransform)soup.transform, BbangTheme.Icon("wave"), BbangTheme.Graphite, new Vector2(.5f, .5f), Vector2.zero, new Vector2(120f, 120f), "Swirl").rectTransform;
            _spoon = BbangUI.Rect("Spoon Pivot", (RectTransform)soup.transform);
            BbangUI.Place(_spoon, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            Box(_spoon, BbangTheme.Circle, BbangTheme.Ink, new Vector2(.5f, .5f), new Vector2(0f, 62f), new Vector2(34f, 34f), "Spoon");
            Vector2[] around = { new(0f, 136f), new(136f, 0f), new(0f, -136f), new(-136f, 0f) };
            for (int i = 0; i < 4; i++) {
                var cap = BbangUI.Image(pot.transform, BbangTheme.KeyCap, Color.white, "Cap " + Letters[i]);
                BbangUI.Place(cap.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), around[i] * .82f, new Vector2(46f, 50f));
                var t = BbangUI.Text(cap.transform, Letters[i], BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold, TextAlignmentOptions.Center);
                BbangUI.Stretch(t.rectTransform, 0, 6, 0, 0);
                _caps[i] = cap;
            }
            _count = Label(body, $"0 / {_required}바퀴", BbangTheme.TextL, BbangTheme.Ink, new Vector2(.82f, .56f), Vector2.zero, new Vector2(200f, 44f), TextStyle.Display);
            Label(body, "틀리면 다시 위에서", BbangTheme.TextS, BbangTheme.Graphite, new Vector2(.82f, .36f), Vector2.zero, new Vector2(200f, 30f), TextStyle.Body);
            Highlight();
        }

        private void Highlight() {
            for (int i = 0; i < 4; i++) {
                bool next = i == _step;
                _caps[i].color = next ? Color.white : new Color(1f, 1f, 1f, .45f);
                _caps[i].rectTransform.localScale = Vector3.one * (next ? 1.15f : 1f);
            }
        }

        protected override void Tick(float dt) {
            _angle = Mathf.MoveTowardsAngle(_angle, _targetAngle, dt * 900f);
            _spoon.localRotation = Quaternion.Euler(0f, 0f, -_angle);
            _swirl.localRotation = Quaternion.Euler(0f, 0f, -_angle * .6f);
            for (int i = 0; i < 4; i++) {
                if (!Pressed(Order[i]) && !Pressed(Arrows[i])) continue;
                if (i == _step) {
                    _step = (_step + 1) % 4;
                    _targetAngle += 90f;
                    BbangSfx.Play("hit", .55f, 1f + _step * .06f);
                    if (_step == 0) {
                        _rounds++;
                        _count.text = $"{_rounds} / {_required}바퀴";
                        if (_rounds >= _required) { Succeed(); return; }
                    }
                }
                else {
                    _step = 0;
                    _targetAngle = Mathf.Round(_targetAngle / 360f) * 360f;
                    Remaining -= .6f;
                    Shake(9f);
                }
                Highlight();
                return;
            }
        }
    }

    /// <summary>반죽: A · D를 번갈아 눌러 반죽을 치대요. 같은 쪽을 두 번 누르면 헛손질.</summary>
    public sealed class KneadMinigame : BbangMinigame {
        private RectTransform _dough;
        private Image _fill;
        private TextMeshProUGUI _count;
        private float _value, _perPress, _decay, _squish;
        private int _last = -1;
        public override string Instruction => "A · D 번갈아 누르기";
        protected override string[] Keys => new[] { "A", "D" };
        protected override float BodyHeight => 240f;

        protected override void BuildBody(RectTransform body) {
            _perPress = Mastered ? 100f : Mathf.Max(4f, 7.5f + SkillLevel * 1f - Hard * 1.8f);
            _decay = Mathf.Max(6f, 18f - SkillLevel) + Hard * 6f;
            Box(body, BbangTheme.Shape, BbangTheme.PaperDeep, new Vector2(.4f, .42f), Vector2.zero, new Vector2(300f, 150f), "Board");
            var dough = Box(body, BbangTheme.Icon("dough"), BbangTheme.Ink, new Vector2(.4f, .45f), Vector2.zero, new Vector2(160f, 160f), "Dough");
            dough.type = Image.Type.Simple;
            _dough = dough.rectTransform;
            var hands = BbangUI.Rect("Hands", body);
            BbangUI.Place(hands, new Vector2(.4f, .1f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(300f, 50f));
            BbangUI.HStack(hands, 140f, null, TextAnchor.MiddleCenter);
            BbangUI.KeyCap(hands, "A", 46f);
            BbangUI.KeyCap(hands, "D", 46f);
            // 9차: 게이지 아래쪽이 퍼센트 글자와 겹쳐(먹색 위 먹색 글자) 숫자 윗부분이 잘려 보였어요 → 게이지를 줄여 위로.
            var track = Box(body, BbangTheme.Shape, BbangTheme.Ink, new Vector2(.84f, .6f), Vector2.zero, new Vector2(54f, 170f), "Gauge");
            var inner = Box((RectTransform)track.transform, BbangTheme.ShapeSmall, BbangTheme.PaperDeep, new Vector2(.5f, .5f), Vector2.zero, new Vector2(40f, 154f), "Track");
            _fill = Box((RectTransform)inner.transform, BbangTheme.Square, BbangTheme.Paper, new Vector2(.5f, .5f), Vector2.zero, new Vector2(32f, 146f), "Fill");
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Vertical;
            _fill.fillOrigin = 0;
            _fill.fillAmount = 0f;
            _count = Label(body, "0%", BbangTheme.TextL, BbangTheme.Ink, new Vector2(.84f, 0f), new Vector2(0f, 24f), new Vector2(120f, 40f), TextStyle.Display);
        }

        protected override void Tick(float dt) {
            int side = Pressed(InputKey.A) || Pressed(InputKey.LeftArrow) ? 0 : Pressed(InputKey.D) || Pressed(InputKey.RightArrow) ? 1 : -1;
            if (side >= 0) {
                if (side != _last) {
                    _value += _perPress;
                    _squish = side == 0 ? -1f : 1f;
                    BbangSfx.Play("mash", .6f, .8f + _value / 300f);
                }
                else {
                    _value = Mathf.Max(0f, _value - _perPress * .5f);
                    Shake(6f);
                }
                _last = side;
            }
            _value = Mathf.Max(0f, _value - _decay * dt * (_value > 5f ? 1f : 0f));
            _squish = Mathf.MoveTowards(_squish, 0f, dt * 5f);
            _dough.localScale = new Vector3(1f + Mathf.Abs(_squish) * .22f, 1f - Mathf.Abs(_squish) * .16f, 1f);
            _dough.anchoredPosition = new Vector2(_squish * 16f, 0f);
            _fill.fillAmount = Mathf.Clamp01(_value / 100f);
            _count.text = Mathf.RoundToInt(Mathf.Clamp01(_value / 100f) * 100f) + "%";
            if (_value >= 100f) Succeed();
        }
    }

    /// <summary>담기: 접시 둘레를 도는 손이 표시된 자리 위에 올 때 SPACE로 고명을 올려요.</summary>
    public sealed class PlateMinigame : BbangMinigame {
        private readonly List<float> _spots = new();
        private readonly List<Image> _spotImages = new();
        private RectTransform _hand, _plate;
        private TextMeshProUGUI _count;
        private int _index, _misses, _missesAllowed;
        private float _angle, _speed, _tolerance;
        private const float Radius = 78f;
        public override string Instruction => "손이 빈 자리 위에 올 때 누르세요";
        protected override string[] Keys => new[] { "SPACE" };
        protected override float BodyHeight => 270f;

        protected override void BuildBody(RectTransform body) {
            int count = Mastered ? 2 : Mathf.Clamp(3 + Mathf.RoundToInt(Hard * 1.2f) - SkillLevel / 5, 2, 5);
            _speed = 120f + Hard * 40f;
            _tolerance = Mathf.Clamp(20f + SkillLevel * 1.4f - Hard * 5f, 10f, 34f);
            _missesAllowed = Hard >= 1f ? 1 : 2;
            var rim = Box(body, BbangTheme.Circle, BbangTheme.Ink, new Vector2(.38f, .5f), Vector2.zero, new Vector2(236f, 236f), "Plate Rim");
            _plate = Box((RectTransform)rim.transform, BbangTheme.Circle, BbangTheme.Paper, new Vector2(.5f, .5f), Vector2.zero, new Vector2(222f, 222f), "Plate").rectTransform;
            Box(_plate, BbangTheme.RingThin, BbangTheme.Ink.WithAlpha(.25f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(170f, 170f), "Well");
            if (Setup.Icon != null) {
                var dish = Box(_plate, Setup.Icon, Color.white, new Vector2(.5f, .5f), Vector2.zero, new Vector2(84f, 84f), "Dish");
                dish.type = Image.Type.Simple;
                dish.preserveAspect = true;
            }
            float start = Random.Range(0f, 360f);
            for (int i = 0; i < count; i++) {
                float a = start + i * (360f / count) + Random.Range(-18f, 18f);
                _spots.Add(Mathf.Repeat(a, 360f));
                var spot = Box(_plate, BbangTheme.Ring, BbangTheme.Stamp, new Vector2(.5f, .5f), Pos(a), new Vector2(34f, 34f), "Spot");
                _spotImages.Add(spot);
            }
            _hand = Box(_plate, BbangTheme.Icon("hand"), BbangTheme.Ink, new Vector2(.5f, .5f), Pos(start - 90f), new Vector2(40f, 40f), "Hand").rectTransform;
            _angle = start - 90f;
            _count = Label(body, $"0 / {count}", BbangTheme.TextL, BbangTheme.Ink, new Vector2(.82f, .56f), Vector2.zero, new Vector2(200f, 44f), TextStyle.Display);
            Label(body, "고명 올리기", BbangTheme.TextS, BbangTheme.Graphite, new Vector2(.82f, .38f), Vector2.zero, new Vector2(200f, 30f), TextStyle.Body);
            Highlight();
        }

        private static Vector2 Pos(float degrees) {
            float r = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * Radius;
        }

        private void Highlight() {
            for (int i = 0; i < _spotImages.Count; i++) {
                bool done = i < _index;
                _spotImages[i].sprite = done ? BbangTheme.Circle : BbangTheme.Ring;
                _spotImages[i].color = done ? BbangTheme.Graphite : i == _index ? BbangTheme.Stamp : BbangTheme.Stamp.WithAlpha(.35f);
            }
        }

        protected override void Tick(float dt) {
            _angle = Mathf.Repeat(_angle + _speed * dt, 360f);
            _hand.anchoredPosition = Pos(_angle) + new Vector2(0f, 6f);
            if (!Pressed(InputKey.Space)) return;
            float target = _spots[_index];
            float diff = Mathf.Abs(Mathf.DeltaAngle(_angle, target)) * Mathf.Deg2Rad * Radius;
            if (diff <= _tolerance) {
                _index++;
                BbangSfx.Play("pop", .8f, 1f + _index * .1f);
                _speed *= 1.1f;
                _count.text = $"{_index} / {_spots.Count}";
                Highlight();
                if (_index >= _spots.Count) Succeed();
            }
            else {
                _misses++;
                Shake(9f);
                if (_misses > _missesAllowed) Fail("엉망이 됐어요");
            }
        }
    }

    /// <summary>잘린 조각이 아래로 떨어지며 사라지는 작은 연출.</summary>
    public sealed class BbangFallAway : MonoBehaviour {
        private RectTransform _rt;
        private Graphic _g;
        private float _t, _vx;
        private void Awake() { _rt = (RectTransform)transform; _g = GetComponent<Graphic>(); _vx = Random.Range(-40f, -10f); }
        private void Update() {
            _t += Time.unscaledDeltaTime;
            _rt.anchoredPosition += new Vector2(_vx, -_t * 260f) * Time.unscaledDeltaTime;
            _rt.localRotation = Quaternion.Euler(0f, 0f, _t * 200f);
            if (_g != null) _g.color = new Color(_g.color.r, _g.color.g, _g.color.b, Mathf.Clamp01(1f - _t * 1.6f));
            if (_t > .7f) Destroy(gameObject);
        }
    }
}
