using System;
using System.Collections.Generic;
using Bbang.FX;
using Bbang.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using InputKey = UnityEngine.InputSystem.Key;

namespace Bbang.Minigames {
    public sealed class MinigameSetup {
        public string Title;
        public string Subtitle;
        /// <summary>10차: 머리글 제목 옆 명판(예: "숙련도 3/10"). 비우면 안 붙어요.</summary>
        public string Badge;
        public Sprite Icon;
        public Transform Anchor;
        public float TimeLimit = 8f;
        /// <summary>0 = 보통, 1 = 어려움, 2 = 아주 어려움. 고급 요리 · 먼 곳의 희귀 재료일수록 올라갑니다.</summary>
        public float Difficulty;
        public Action OnSuccess, OnFail, OnCancel;
    }

    /// <summary>
    /// 모든 채집 · 포획 미니게임의 공통 틀. 플레이어 옆에 종이 카드로 뜨고,
    /// 머리글(그림 · 제목) / 본문(각 게임) / 바닥글(조작 키 · 남은 시간)로 구성됩니다.
    /// </summary>
    public abstract class BbangMinigame : MonoBehaviour {
        public static Func<RectTransform> HostProvider;
        /// <summary>편집기 테스트용: 제한 시간이 흐르는 빠르기(원격 조작처럼 입력이 느릴 때 1보다 작게).</summary>
        public static float TestTimerScale = 1f;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTestScale() => TestTimerScale = 1f;
        /// <summary>지금 화면에 떠 있는 미니게임(없으면 null). 캐릭터 조작을 막을 때 씁니다.</summary>
        public static BbangMinigame Active { get; private set; }
        /// <summary>실수 횟수(틀린 입력 · 빗나감). 요리 품질(별)에 쓰입니다.</summary>
        public int Mistakes { get; protected set; }
        protected MinigameSetup Setup;
        protected float Hard => Setup != null ? Mathf.Max(0f, Setup.Difficulty) : 0f;
        protected RectTransform Body;
        protected float Remaining;
        protected int SkillLevel;
        protected bool Mastered;
        public bool IsRunning { get; private set; }
        public abstract string Instruction { get; }
        protected abstract string[] Keys { get; }
        protected virtual float BodyHeight => 260f;

        private RectTransform _card;
        private Image _timer, _timerIcon;
        private static readonly Color TimerFill = new(1f, .97f, .88f);
        private const float HeaderTopPad = 38f;
        private TextMeshProUGUI _result;
        private CanvasGroup _group;
        private float _shake, _closeAt = -1f, _openT;
        private Vector2 _basePos;
        private bool _finished;

        public static T Open<T>(MinigameSetup setup, int skillLevel, bool mastered) where T : BbangMinigame {
            var host = HostProvider?.Invoke() ?? FallbackHost();
            var rt = BbangUI.Rect(typeof(T).Name, host);
            BbangUI.Stretch(rt);
            var game = rt.gameObject.AddComponent<T>();
            game.Setup = setup;
            game.SkillLevel = skillLevel;
            game.Mastered = mastered;
            game.Build();
            Active = game;
            return game;
        }

        private static RectTransform _fallback;
        private static RectTransform FallbackHost() {
            if (_fallback != null) return _fallback;
            var go = new GameObject("Bbang Minigame Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 250;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            _fallback = (RectTransform)go.transform;
            return _fallback;
        }

        private void Build() {
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            var card = BbangUI.Card(transform, "Minigame Card");
            _card = card.rectTransform;
            _card.anchorMin = _card.anchorMax = new Vector2(.5f, .5f);
            _card.pivot = new Vector2(.5f, .5f);
            // 11차: 위 여백을 나무 테(약 21px) + 16으로 — 머리글(이름 · 숙련도)이 테 바로 밑에 붙어 위로 치우쳐 보이던 것을
            // 테와 시간 게이지 사이 한가운데에 오게 합니다.
            BbangUI.VStack(card, BbangTheme.S4, BbangUI.Pad(BbangTheme.S6, BbangTheme.S6, HeaderTopPad, BbangTheme.S5), TextAnchor.UpperCenter);
            BbangUI.Size(card, 620f, -1, 620f);
            BbangUI.Fit(card, false, true);
            _card.sizeDelta = new Vector2(620f, 0f);

            // 머리글
            var header = BbangUI.Rect("Header", _card);
            BbangUI.HStack(header, BbangTheme.S4, null, TextAnchor.MiddleLeft);
            // 최소 72(그림 칸 높이). 제목 + 숙련도 명판이 더 크면 그만큼 늘어나요(높이를 못 박으면 제목 줄이 눌려 사라졌어요).
            BbangUI.Size(header, -1, 72f);
            if (Setup.Icon != null) {
                var frame = BbangUI.Image(header, BbangTheme.Shape, BbangTheme.PaperShade, "Icon Frame");
                BbangUI.Size(frame, 72, 72, 72, 72);
                var icon = BbangUI.Sprite(frame.transform, Setup.Icon, 56f);
                BbangUI.Place(icon.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(56, 56));
                icon.GetComponent<LayoutElement>().ignoreLayout = true;
            }
            var titles = BbangUI.Rect("Titles", header);
            BbangUI.VStack(titles, BbangTheme.S1);
            BbangUI.Size(titles, -1, -1, -1, -1, 1);
            var title = BbangUI.Text(titles, Setup.Title, BbangTheme.TextL, BbangTheme.Ink, TextStyle.Bold);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            // 10차: 숙련도는 제목 아래 작은 나무 명판으로(숫자만).
            if (!string.IsNullOrEmpty(Setup.Badge)) {
                var badgeRow = BbangUI.Rect("Badge Row", titles);
                BbangUI.HStack(badgeRow, 0f, null, TextAnchor.MiddleLeft);
                var plate = BbangUI.Image(badgeRow, BbangTheme.Chip, Color.white, "Skill Badge");
                BbangUI.HStack(plate, BbangTheme.S1 + 2, BbangUI.Pad(BbangTheme.S3, BbangTheme.S3 + 2, BbangTheme.S1, BbangTheme.S1 + 3), TextAnchor.MiddleCenter);
                BbangUI.Fit(plate, true, true);
                BbangUI.Icon(plate.transform, "hand", 18f, BbangTheme.PaperShade);
                BbangUI.Text(plate.transform, Setup.Badge, BbangTheme.TextXS, BbangTheme.Paper, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
            }
            // 8차: 부제 · "그만두기" 같은 작은 설명 글은 빼고 키 딱지만 둡니다.
            BbangUI.KeyCap(header, "ESC", 30f);

            // 11차: 남은 시간 게이지를 머리글 바로 아래(카드 위쪽)로 — 구분선 자리를 게이지가 대신해요.
            // 10차: 나무 테(짙은 홈)에 먹색 채움이 묻혀 안 보였어요. 두껍게, 밝은 종이색으로 채워 대비를 줍니다.
            var timeRow = BbangUI.Rect("Time", _card);
            BbangUI.HStack(timeRow, BbangTheme.S2, null, TextAnchor.MiddleLeft);
            _timerIcon = BbangUI.Icon(timeRow, "hourglass", 24f, BbangTheme.InkSoft);
            _timer = BbangUI.Bar(timeRow, 524f, 20f, TimerFill, BbangTheme.PaperDeep, out _);
            _timer.fillAmount = 1f;

            // 본문
            Body = BbangUI.Rect("Body", _card);
            BbangUI.Size(Body, 556f, BodyHeight, 556f, BodyHeight);
            BuildBody(Body);

            // 바닥글
            var footer = BbangUI.Rect("Footer", _card);
            BbangUI.HStack(footer, BbangTheme.S3, null, TextAnchor.MiddleLeft);
            foreach (var key in Keys) BbangUI.KeyCap(footer, key, 40f);


            _result = BbangUI.Text(_card.transform, "", BbangTheme.TextXXL, BbangTheme.Stamp, TextStyle.Display, TextAlignmentOptions.Center, "Result");
            var resultLayout = BbangUI.Size(_result, -1, -1, -1, -1);
            resultLayout.ignoreLayout = true;
            BbangUI.Stretch(_result.rectTransform);
            _result.rectTransform.localRotation = Quaternion.Euler(0, 0, -8f);
            _result.gameObject.SetActive(false);

            Remaining = Mathf.Max(1f, Setup.TimeLimit);
            IsRunning = true;
            _card.localScale = Vector3.one * .6f;
            BbangSfx.Play("page");
            PlaceNearAnchor(true);
        }

        protected abstract void BuildBody(RectTransform body);
        protected abstract void Tick(float dt);

#if UNITY_EDITOR
        /// <summary>편집기 시험용(9차): 자동 플레이어가 "이번 프레임에 이 키를 눌렀다"를 대신 알려 줍니다.</summary>
        public static Func<InputKey, bool> TestPressed;
        /// <summary>15차: 누르고 있는 키(받기 · 끓이기처럼 꾹 누르는 미니게임)도 자동 플레이어가 대신 알려 줄 수 있게.</summary>
        public static Func<InputKey, bool> TestHeld;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTestPressed() { TestPressed = null; TestHeld = null; }
#endif

        protected static bool Pressed(InputKey key) {
#if UNITY_EDITOR
            if (TestPressed != null && TestPressed(key)) return true;
#endif
            return Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
        }
        protected static bool Held(InputKey key) {
#if UNITY_EDITOR
            if (TestHeld != null && TestHeld(key)) return true;
#endif
            return Keyboard.current != null && Keyboard.current[key].isPressed;
        }

        protected void Shake(float amount = 14f) { _shake = amount; Mistakes++; BbangSfx.Play("miss"); }

        protected void Succeed() {
            if (_finished) return;
            _finished = true;
            IsRunning = false;
            ShowResult("성공!", BbangTheme.Ink);
            BbangSfx.Play("success");
            try { Setup.OnSuccess?.Invoke(); }
            catch (Exception error) { Debug.LogException(error); }
            _closeAt = Time.unscaledTime + .55f;
        }

        /// <summary>9차: 끝 글자는 "성공!" / "실패!" 둘만. reason은 이유를 코드에서 읽기 쉽게 남겨 둔 것(화면엔 안 씀).</summary>
        protected void Fail(string reason = "놓쳤다!") {
            if (_finished) return;
            _finished = true;
            IsRunning = false;
            ShowResult("실패!", BbangTheme.Stamp);
            BbangSfx.Play("fail");
            _shake = 18f;
            try { Setup.OnFail?.Invoke(); }
            catch (Exception error) { Debug.LogException(error); }
            _closeAt = Time.unscaledTime + .7f;
        }

        public void Cancel() {
            if (_finished) { Close(); return; }
            _finished = true;
            IsRunning = false;
            try { Setup.OnCancel?.Invoke(); }
            catch (Exception error) { Debug.LogException(error); }
            Close();
        }

        private void ShowResult(string text, Color color) {
            // 9차: 끝나면 본문을 흐리게 해서 "성공!/실패!" 도장만 또렷하게(본문의 상태 말 · 먹색 그림과 겹쳐 안 읽히던 것).
            if (Body != null) BbangUI.GetOrAdd<CanvasGroup>(Body.gameObject).alpha = .22f;
            _result.text = text;
            _result.color = color;
            _result.gameObject.SetActive(true);
            _result.rectTransform.localScale = Vector3.one * 1.8f;
        }

        private void Close() {
            IsRunning = false;
            if (Active == this) Active = null;
            Destroy(gameObject);
        }

        private void OnDestroy() {
            if (Active == this) Active = null;
        }

        private void Update() {
            _openT = Mathf.Min(1f, _openT + Time.unscaledDeltaTime * 7f);
            float pop = 1f + Mathf.Sin(_openT * Mathf.PI) * .06f;
            _card.localScale = Vector3.one * Mathf.Lerp(.6f, 1f, EaseOut(_openT)) * pop;
            if (_result.gameObject.activeSelf)
                _result.rectTransform.localScale = Vector3.one * Mathf.MoveTowards(_result.rectTransform.localScale.x, 1f, Time.unscaledDeltaTime * 8f);
            PlaceNearAnchor(false);
            if (_shake > 0f) {
                _shake = Mathf.MoveTowards(_shake, 0f, Time.unscaledDeltaTime * 90f);
                float k = BbangOptions.Shake;
                _card.anchoredPosition = _basePos + new Vector2(UnityEngine.Random.Range(-_shake, _shake), UnityEngine.Random.Range(-_shake, _shake) * .4f) * k;
            }
            if (_closeAt > 0f) {
                _group.alpha = Mathf.Clamp01((_closeAt - Time.unscaledTime) / .25f);
                if (Time.unscaledTime >= _closeAt) Close();
                return;
            }
            if (!IsRunning) return;
            if (Pressed(InputKey.Escape)) { Cancel(); return; }
            if (Time.timeScale <= 0f) return;
            float dt = Time.deltaTime;
            Remaining -= dt * TestTimerScale;
            _timer.fillAmount = Mathf.Clamp01(Remaining / Mathf.Max(.01f, Setup.TimeLimit));
            bool hurry = Remaining < 2.5f;
            // 마지막 2.5초는 밝게 · 어둡게 깜빡여요(흑백에서도 보이게).
            _timer.color = hurry ? (Mathf.Repeat(Time.unscaledTime * 4f, 1f) < .5f ? BbangTheme.Stamp : TimerFill) : TimerFill;
            if (_timerIcon != null) _timerIcon.color = hurry ? BbangTheme.Stamp : BbangTheme.InkSoft;
            Tick(dt);
            if (IsRunning && Remaining <= 0f) Fail("시간 초과");
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);

        private void PlaceNearAnchor(bool instant) {
            var parent = (RectTransform)transform;
            var cam = Camera.main;
            Vector2 target = new Vector2(parent.rect.width * .18f, 0f);
            if (Setup.Anchor != null && cam != null) {
                Vector3 screen = cam.WorldToScreenPoint(Setup.Anchor.position + Vector3.up * .6f);
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out var local)) {
                    float half = 340f;
                    bool right = local.x + half * 2f + 90f < parent.rect.width * .5f;
                    target = new Vector2(right ? local.x + half + 90f : local.x - half - 90f, local.y);
                }
            }
            float h = Mathf.Max(200f, _card.rect.height);
            float limitX = Mathf.Max(0f, parent.rect.width * .5f - 330f);
            float limitY = Mathf.Max(0f, parent.rect.height * .5f - h * .5f - 90f);
            target = new Vector2(Mathf.Clamp(target.x, -limitX, limitX), Mathf.Clamp(target.y, -limitY, limitY));
            _basePos = instant ? target : Vector2.Lerp(_basePos, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 10f));
            if (_shake <= 0f) _card.anchoredPosition = _basePos;
        }

        // ── 본문에서 쓰는 도우미 ─────────────────────────────────────
        protected static Image Box(RectTransform parent, Sprite sprite, Color color, Vector2 anchor, Vector2 pos, Vector2 size, string name = "Box") {
            var image = BbangUI.Image(parent, sprite, color, name);
            BbangUI.Place(image.rectTransform, anchor, new Vector2(.5f, .5f), pos, size);
            return image;
        }

        protected static TextMeshProUGUI Label(RectTransform parent, string text, float size, Color color, Vector2 anchor, Vector2 pos, Vector2 box, TextStyle style = TextStyle.Bold) {
            var label = BbangUI.Text(parent, text, size, color, style, TextAlignmentOptions.Center);
            BbangUI.Place(label.rectTransform, anchor, new Vector2(.5f, .5f), pos, box);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }
    }

    /// <summary>연타: SPACE를 빠르게 눌러 게이지를 채웁니다. 무거운 채소용.</summary>
    public sealed class MashMinigame : BbangMinigame {
        private float _value, _perPress, _decay;
        private Image _fill, _icon;
        private TextMeshProUGUI _count;
        private RectTransform _key;
        private float _punch;
        public override string Instruction => "빠르게 연타해 뽑아내세요";
        protected override string[] Keys => new[] { "SPACE" };

        protected override void BuildBody(RectTransform body) {
            _perPress = Mastered ? 100f : Mathf.Max(4.5f, 8.5f + SkillLevel * 1.1f - Hard * 2f);
            _decay = Mathf.Max(8f, 26f - SkillLevel * 1.4f) + Hard * 7f;
            _icon = Box(body, Setup.Icon != null ? Setup.Icon : BbangTheme.Icon("leaf"), Color.white, new Vector2(.28f, .5f), new Vector2(0, -6), new Vector2(150, 150), "Target");
            _icon.type = Image.Type.Simple;
            _icon.preserveAspect = true;
            var track = Box(body, BbangTheme.Shape, BbangTheme.Ink, new Vector2(.64f, .5f), Vector2.zero, new Vector2(66, 220), "Gauge");
            var inner = Box((RectTransform)track.transform, BbangTheme.ShapeSmall, BbangTheme.PaperDeep, new Vector2(.5f, .5f), Vector2.zero, new Vector2(50, 204), "Track");
            _fill = Box((RectTransform)inner.transform, BbangTheme.Square, BbangTheme.Paper, new Vector2(.5f, .5f), Vector2.zero, new Vector2(42, 196), "Fill");
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Vertical;
            _fill.fillOrigin = 0;
            _fill.fillAmount = 0f;
            _count = Label(body, "0%", BbangTheme.TextXL, BbangTheme.Ink, new Vector2(.64f, .5f), new Vector2(112, 0), new Vector2(130, 56), TextStyle.Display);
            _count.alignment = TextAlignmentOptions.Left;
            _key = BbangUI.KeyCap(body, "SPACE", 52f);
            _key.anchorMin = _key.anchorMax = new Vector2(.28f, 0f);
            _key.pivot = new Vector2(.5f, 0f);
            _key.anchoredPosition = new Vector2(0, -2);
            _key.sizeDelta = new Vector2(150, 52);
        }

        protected override void Tick(float dt) {
            if (Pressed(InputKey.Space)) {
                _value += _perPress;
                _punch = 1f;
                BbangSfx.Play("mash", .8f, .9f + _value / 250f);
            }
            _value = Mathf.Max(0f, _value - _decay * dt * (_value > 5f ? 1f : 0f));
            _punch = Mathf.MoveTowards(_punch, 0f, dt * 7f);
            _fill.fillAmount = Mathf.Clamp01(_value / 100f);
            _count.text = Mathf.RoundToInt(Mathf.Clamp01(_value / 100f) * 100f) + "%";
            float wobble = Mathf.Sin(Time.time * 40f) * _punch * 6f;
            _icon.rectTransform.localScale = new Vector3(1f + _punch * .12f, 1f - _punch * .1f, 1f);
            _icon.rectTransform.localRotation = Quaternion.Euler(0, 0, wobble);
            _key.localScale = Vector3.one * (1f - _punch * .08f);
            if (_value >= 100f) Succeed();
        }
    }

    /// <summary>타이밍: 돌아가는 바늘이 표시 구간에 들어올 때 SPACE. 과일 · 자물쇠용.</summary>
    public sealed class TimingMinigame : BbangMinigame {
        public int Required = 3;
        public int MissesAllowed = 2;
        public float ArcDegrees = 64f;
        public float Speed = 190f;
        public bool Lockpick;
        private float _angle, _arcStart;
        private int _hits, _misses;
        private RectTransform _needle, _dial;
        private Image _arc;
        private readonly List<Image> _pips = new();
        public override string Instruction => Lockpick ? "바늘이 틈에 닿을 때 누르세요" : "바늘이 표시 구간에 올 때 누르세요";
        protected override string[] Keys => new[] { "SPACE" };

        protected override void BuildBody(RectTransform body) {
            if (Mastered) Required = 1;
            else if (Hard >= .9f) Required += 1;
            if (Hard >= 1.2f) MissesAllowed = Mathf.Max(1, MissesAllowed - 1);
            ArcDegrees = Mathf.Clamp(ArcDegrees + SkillLevel * 3f - Hard * 16f, 16f, 120f);
            Speed += Hard * 50f;
            var dial = Box(body, BbangTheme.Circle, BbangTheme.Ink, new Vector2(.33f, .5f), Vector2.zero, new Vector2(236, 236), "Dial");
            _dial = dial.rectTransform;
            Box(_dial, BbangTheme.Circle, BbangTheme.Paper, new Vector2(.5f, .5f), Vector2.zero, new Vector2(216, 216), "Face");
            _arc = Box(_dial, BbangTheme.Ring, BbangTheme.Stamp, new Vector2(.5f, .5f), Vector2.zero, new Vector2(216, 216), "Arc");
            _arc.type = Image.Type.Filled;
            _arc.fillMethod = Image.FillMethod.Radial360;
            _arc.fillOrigin = (int)Image.Origin360.Top;
            _arc.fillClockwise = true;
            Box(_dial, BbangTheme.RingThin, BbangTheme.Ink.WithAlpha(.25f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(150, 150), "Inner");
            var needleRoot = BbangUI.Rect("Needle Pivot", _dial);
            BbangUI.Place(needleRoot, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            _needle = needleRoot;
            var needle = Box(needleRoot, BbangTheme.Square, BbangTheme.Ink, new Vector2(.5f, .5f), new Vector2(0, 54), new Vector2(8, 112), "Needle");
            Box(_dial, BbangTheme.Circle, BbangTheme.Ink, new Vector2(.5f, .5f), Vector2.zero, new Vector2(26, 26), "Hub");
            var pips = BbangUI.Rect("Pips", body);
            BbangUI.Place(pips, new Vector2(.78f, .62f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(220, 40));
            BbangUI.HStack(pips, BbangTheme.S3, null, TextAnchor.MiddleCenter);
            for (int i = 0; i < Required; i++) {
                var pip = BbangUI.Image(pips, BbangTheme.Circle, BbangTheme.PaperDeep, "Pip");
                BbangUI.Size(pip, 30, 30, 30, 30);
                _pips.Add(pip);
            }
            Label(body, Lockpick ? "자물쇠" : "성공 " + Required + "번", BbangTheme.TextM, BbangTheme.Graphite,
                new Vector2(.78f, .38f), Vector2.zero, new Vector2(220, 36), TextStyle.Body);
            needle.raycastTarget = false;
            NewArc();
        }

        private void NewArc() {
            _arcStart = UnityEngine.Random.Range(0f, 360f);
            // 바늘 바로 앞에 생기지 않게 조금 떨어뜨립니다.
            if (Mathf.Abs(Mathf.DeltaAngle(_arcStart, _angle)) < 70f) _arcStart = (_angle + 150f) % 360f;
            _arc.fillAmount = ArcDegrees / 360f;
            _arc.rectTransform.localRotation = Quaternion.Euler(0, 0, -_arcStart);
        }

        protected override void Tick(float dt) {
            _angle = (_angle + Speed * dt) % 360f;
            _needle.localRotation = Quaternion.Euler(0, 0, -_angle);
            if (!Pressed(InputKey.Space)) return;
            float into = Mathf.Repeat(_angle - _arcStart, 360f);
            if (into <= ArcDegrees) {
                _pips[_hits].color = BbangTheme.Ink;
                _hits++;
                BbangSfx.Play("hit", 1f, 1f + _hits * .12f);
                _dial.localScale = Vector3.one * 1.06f;
                if (_hits >= Required) { Succeed(); return; }
                Speed *= 1.14f;
                ArcDegrees = Mathf.Max(18f, ArcDegrees * .9f);
                NewArc();
            }
            else {
                _misses++;
                Shake();
                if (_misses > MissesAllowed) Fail(Lockpick ? "딸깍… 걸렸다" : "놓쳤다!");
            }
        }

        private void LateUpdate() {
            if (_dial != null) _dial.localScale = Vector3.one * Mathf.MoveTowards(_dial.localScale.x, 1f, Time.unscaledDeltaTime * .8f);
        }
    }

    /// <summary>순서 입력: 표시된 방향키(WASD/화살표)를 차례대로 누릅니다.</summary>
    public sealed class SequenceMinigame : BbangMinigame {
        private readonly List<int> _sequence = new();
        private readonly List<Image> _caps = new();
        private readonly List<Image> _arrows = new();
        private int _index;
        private static readonly string[] Icons = { "up", "left", "down", "right" };
        private static readonly string[] Letters = { "W", "A", "S", "D" };
        public override string Instruction => "표시된 방향을 순서대로";
        protected override string[] Keys => new[] { "W", "A", "S", "D" };
        protected override float BodyHeight => 200f;

        protected override void BuildBody(RectTransform body) {
            int length = Mastered ? 2 : Mathf.Clamp(6 - SkillLevel / 3 + Mathf.RoundToInt(Hard * 2f), 3, 8);
            float capW = length > 6 ? 60f : 78f, capH = length > 6 ? 72f : 88f;
            var row = BbangUI.Rect("Row", body);
            BbangUI.Place(row, new Vector2(.5f, .55f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(556, 96));
            BbangUI.HStack(row, length > 6 ? BbangTheme.S2 : BbangTheme.S3, null, TextAnchor.MiddleCenter);
            for (int i = 0; i < length; i++) {
                int dir = UnityEngine.Random.Range(0, 4);
                _sequence.Add(dir);
                var cap = BbangUI.Image(row, BbangTheme.KeyCap, Color.white, "Cap", 2f);
                BbangUI.Size(cap, capW, capH, capW, capH);
                var arrow = BbangUI.Icon(cap.transform, Icons[dir], 40f, BbangTheme.Ink);
                arrow.GetComponent<LayoutElement>().ignoreLayout = true;
                BbangUI.Place(arrow.rectTransform, new Vector2(.5f, .62f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(36, 36));
                var letter = BbangUI.Text(cap.transform, Letters[dir], BbangTheme.TextXS, BbangTheme.Graphite, TextStyle.Bold, TextAlignmentOptions.Center);
                BbangUI.Place(letter.rectTransform, new Vector2(.5f, .3f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(60, 20));
                _caps.Add(cap);
                _arrows.Add(arrow);
            }
            Label(body, "틀리면 시간이 줄어요", BbangTheme.TextS, BbangTheme.Graphite, new Vector2(.5f, .12f), Vector2.zero, new Vector2(500, 32), TextStyle.Body);
            Highlight();
        }

        private void Highlight() {
            for (int i = 0; i < _caps.Count; i++) {
                bool done = i < _index;
                _caps[i].sprite = done ? BbangTheme.Shape : BbangTheme.KeyCap;
                _caps[i].color = done ? BbangTheme.Ink : Color.white;
                _arrows[i].color = done ? BbangTheme.Paper : BbangTheme.Ink;
                _caps[i].rectTransform.localScale = Vector3.one * (i == _index ? 1.12f : 1f);
            }
        }

        private static int ReadDirection() {
            if (Pressed(InputKey.W) || Pressed(InputKey.UpArrow)) return 0;
            if (Pressed(InputKey.A) || Pressed(InputKey.LeftArrow)) return 1;
            if (Pressed(InputKey.S) || Pressed(InputKey.DownArrow)) return 2;
            if (Pressed(InputKey.D) || Pressed(InputKey.RightArrow)) return 3;
            return -1;
        }

        protected override void Tick(float dt) {
            int dir = ReadDirection();
            if (dir < 0) return;
            if (dir == _sequence[_index]) {
                _index++;
                BbangSfx.Play("hit", .8f, 1f + _index * .08f);
                Highlight();
                if (_index >= _sequence.Count) Succeed();
            }
            else {
                Remaining -= .8f;
                Shake(10f);
            }
        }
    }

    /// <summary>
    /// 올가미: 도망치는 동물을 올가미 범위(A/D) 안에 붙잡아 두면 포획 게이지가 찹니다.
    /// 8차: 게이지를 읽기 쉽게 다시 그림 — 어두운 땅 위에 밝게 칠한 올가미 칸(동물이 안에 있으면 테가 굵어짐),
    /// 아래에 크고 두꺼운 포획 게이지 + 퍼센트. 전체적으로 더 쉽게(칸 넓게 · 동물 느리게 · 놓쳐도 천천히 줄어듦).
    /// </summary>
    public sealed class LassoMinigame : BbangMinigame {
        public float Difficulty = .5f;
        private RectTransform _track, _zone, _target;
        private Image _meter, _zoneFill, _zoneEdge;
        private TextMeshProUGUI _percent;
        private float _zoneX, _zoneV, _targetX, _targetV, _goal, _retargetAt, _progress = .35f;
        private float _zoneWidth;
        private const float TrackWidth = 520f;
        public override string Instruction => "";
        protected override string[] Keys => new[] { "A", "D" };
        protected override float BodyHeight => 230f;

        protected override void BuildBody(RectTransform body) {
            if (Setup != null && Setup.Difficulty > 0f) Difficulty = Setup.Difficulty;
            _zoneWidth = Mathf.Clamp(200f + SkillLevel * 8f - Difficulty * 30f, 150f, 280f);
            if (Mastered) _zoneWidth = 300f;
            var track = Box(body, BbangTheme.Shape, BbangTheme.Ink, new Vector2(.5f, .66f), Vector2.zero, new Vector2(TrackWidth + 16, 116), "Track");
            _track = track.rectTransform;
            Box(_track, BbangTheme.ShapeSmall, BbangTheme.Ink, new Vector2(.5f, .5f), Vector2.zero, new Vector2(TrackWidth, 100), "Ground");
            _zoneFill = Box(_track, BbangTheme.ShapeSmall, BbangTheme.Pencil, new Vector2(.5f, .5f), Vector2.zero, new Vector2(_zoneWidth, 100), "Lasso");
            _zone = _zoneFill.rectTransform;
            _zoneEdge = Box(_zone, BbangTheme.Outline, BbangTheme.Paper, new Vector2(.5f, .5f), Vector2.zero, new Vector2(_zoneWidth + 8, 108), "Lasso Edge");
            var target = Box(_track, Setup.Icon != null ? Setup.Icon : BbangTheme.Icon("paw"), Color.white, new Vector2(.5f, .5f), Vector2.zero, new Vector2(92, 78), "Animal");
            target.type = Image.Type.Simple;
            target.preserveAspect = true;
            _target = target.rectTransform;
            // 포획 게이지: 굵은 막대 + 오른쪽 큰 퍼센트
            var meterRoot = BbangUI.Rect("Meter", body);
            BbangUI.Place(meterRoot, new Vector2(.5f, .17f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(TrackWidth + 16, 56));
            BbangUI.HStack(meterRoot, BbangTheme.S3, null, TextAnchor.MiddleLeft);
            BbangUI.Icon(meterRoot, "lasso", 40f, BbangTheme.Ink);
            // 9차: 막대를 조금 줄이고 퍼센트 칸을 고정 폭으로("100%"까지 칸 안에).
            _meter = BbangUI.Bar(meterRoot, 340f, 42f, BbangTheme.Paper, BbangTheme.PaperDeep, out _);
            _percent = BbangUI.Text(meterRoot, "35%", BbangTheme.TextL, BbangTheme.Ink, TextStyle.Display, TextAlignmentOptions.MidlineLeft);
            _percent.textWrappingMode = TextWrappingModes.NoWrap;
            BbangUI.Size(_percent, 120f, -1, 120f, -1);
            _goal = UnityEngine.Random.Range(-1f, 1f);
        }

        protected override void Tick(float dt) {
            float half = TrackWidth * .5f;
            // 동물: 목표 지점을 가끔 바꾸며 도망칩니다.
            if (Time.time >= _retargetAt) {
                _retargetAt = Time.time + UnityEngine.Random.Range(.6f, 1.4f) * (1.2f - Difficulty * .4f);
                _goal = UnityEngine.Random.Range(-1f, 1f);
            }
            float speed = 170f + Difficulty * 170f;
            _targetV = Mathf.Lerp(_targetV, (_goal * (half - 48f) - _targetX) * 2.6f, dt * 2.6f);
            _targetV = Mathf.Clamp(_targetV, -speed, speed);
            _targetX = Mathf.Clamp(_targetX + _targetV * dt, -half + 48f, half - 48f);
            // 올가미: 가속 + 마찰.
            float input = (Held(InputKey.D) || Held(InputKey.RightArrow) ? 1f : 0f) - (Held(InputKey.A) || Held(InputKey.LeftArrow) ? 1f : 0f);
            _zoneV += input * 2800f * dt;
            _zoneV *= Mathf.Exp(-dt * 6f);
            float limit = half - _zoneWidth * .5f;
            _zoneX += _zoneV * dt;
            if (_zoneX < -limit || _zoneX > limit) { _zoneX = Mathf.Clamp(_zoneX, -limit, limit); _zoneV *= -.3f; }
            bool inside = Mathf.Abs(_targetX - _zoneX) < _zoneWidth * .5f - 6f;
            _progress += (inside ? .46f : -.16f - Difficulty * .06f) * dt;
            _progress = Mathf.Clamp01(_progress);
            _zone.anchoredPosition = new Vector2(_zoneX, 0f);
            _zoneFill.color = inside ? BbangTheme.Paper : BbangTheme.Pencil;
            _zoneEdge.rectTransform.sizeDelta = new Vector2(_zoneWidth + (inside ? 14f : 8f), inside ? 114f : 108f);
            _target.anchoredPosition = new Vector2(_targetX, Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 8f);
            _target.localScale = new Vector3(_targetV < 0 ? -1f : 1f, 1f, 1f);
            _meter.fillAmount = _progress;
            _meter.color = inside ? BbangTheme.Paper : BbangTheme.Pencil;
            _percent.text = Mathf.RoundToInt(_progress * 100f) + "%";
            if (_progress >= 1f) Succeed();
            else if (_progress <= 0f) Fail("도망쳤다!");
        }
    }
}
