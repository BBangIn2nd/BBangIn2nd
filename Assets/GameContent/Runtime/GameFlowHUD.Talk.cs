using System.Collections.Generic;
using System.Linq;
using Bbang.FX;
using Bbang.UI;
using Bbang.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 말하는 장면들: 장소 이야기(한 장씩 넘기는 쪽지)와 이웃 피퍼 타커의 대화 상자.
/// 피퍼는 첫날 새 사장님을 맞으며 기본을 알려 주고(튜토리얼), 그 뒤로는 아침마다 그날의 숲 이야기를 들려줍니다.
/// 튜토리얼은 "할 일"을 해 보면 다음 이야기로 넘어가는 방식이라 설명을 몰아서 읽지 않아도 됩니다.
/// </summary>
public partial class GameFlowHUD {
    private RectTransform _talkLayer;

    // ── 한 글자씩 찍히는 글 ─────────────────────────────────────────
    private sealed class Typewriter {
        public TextMeshProUGUI Label;
        public float Speed = 34f;
        private float _shown, _hold, _tickAt;
        private int _total;
        private string _plain = "";
        public bool Done => Label == null || _shown >= _total;
        public int Visible => Mathf.FloorToInt(_shown);

        public void Start(TextMeshProUGUI label, string text) {
            Label = label;
            label.text = text;
            label.ForceMeshUpdate();
            _total = label.textInfo.characterCount;
            _plain = label.GetParsedText() ?? "";
            _shown = 0f;
            _hold = .08f;
            label.maxVisibleCharacters = 0;
        }

        public void Finish() {
            _shown = _total;
            if (Label != null) Label.maxVisibleCharacters = 99999;
        }

        public void Update(float dt, float volume = .3f) {
            if (Done) return;
            if (_hold > 0f) { _hold -= dt; return; }
            int before = Visible;
            _shown = Mathf.Min(_total, _shown + dt * Speed * BbangOptions.TextSpeedMultiplier);
            int now = Visible;
            Label.maxVisibleCharacters = now;
            if (now <= before) return;
            // 문장 부호에서 잠깐 숨을 고릅니다.
            char last = now - 1 < _plain.Length ? _plain[now - 1] : ' ';
            if (last == '.' || last == '?' || last == '!' || last == '…') _hold = .22f;
            else if (last == ',' || last == '\n') _hold = .1f;
            if (last != ' ' && Time.unscaledTime >= _tickAt) {
                _tickAt = Time.unscaledTime + .05f;
                BbangSfx.Play("type", volume, Random.Range(.9f, 1.1f));
            }
        }
    }

    // ── 장소 이야기(쪽지) ───────────────────────────────────────────
    private string _storyTitle, _storySub, _storyIcon, _storyReturn = "";
    private string[] _storyPages;
    private int _storyIndex, _storyTotal;
    private bool _storyPending;
    private float _storyOpenedAt;
    private readonly Typewriter _storyType = new() { Speed = 30f };

    /// <summary>장소에 얽힌 이야기 한 조각을 쪽지처럼 보여 줍니다(게임은 잠시 멈춥니다).</summary>
    public void ShowStory(string title, string sub, string text, string icon) {
        OpenStory(title, new[] { text }, 0, 0, sub, icon, "");
    }

    private void OpenStory(string title, string[] pages, int index, int total, string sub, string icon, string returnPage) {
        if (pages == null || pages.Length == 0) return;
        _storyTitle = title;
        _storyPages = pages;
        _storyIndex = Mathf.Clamp(index, 0, pages.Length - 1);
        _storyTotal = total;
        _storySub = sub;
        _storyIcon = icon;
        _storyReturn = returnPage;
        if (_page != "" && _page != "book" && _page != "story") { _storyPending = true; return; }
        _storyPending = false;
        ShowStoryNow();
    }

    private void ShowStoryNow() {
        _storyOpenedAt = Time.unscaledTime;
        ShowPage("story");
        BbangSfx.Play("story", .55f);
    }

    private string StorySubtitle() =>
        !string.IsNullOrEmpty(_storySub) ? _storySub : $"옛이야기 {_storyIndex + 1} / {Mathf.Max(_storyTotal, _storyPages.Length)}";

    private void BuildStory() {
        if (_storyPages == null || _storyPages.Length == 0) { ClosePage(); return; }
        var doc = Document(860, _storyTitle, StorySubtitle(), _storyIcon, -.9f, .5f);
        var paper = BbangUI.Image(doc, BbangTheme.Panel, Color.white, "Story Paper");
        BbangUI.VStack(paper, BbangTheme.S2, BbangUI.Pad(BbangTheme.S6, BbangTheme.S6, BbangTheme.S5, BbangTheme.S6));
        var label = BbangUI.Text(paper.transform, "", BbangTheme.TextM, BbangTheme.Ink);
        label.lineSpacing = 22f;
        BbangUI.Size(label, -1, 150f);
        _storyType.Start(label, _storyPages[_storyIndex]);

        var actions = Row(doc, BbangTheme.S3, TextAnchor.MiddleRight);
        if (_storyPages.Length > 1) {
            var dots = Row(actions, BbangTheme.S1);
            for (int i = 0; i < _storyPages.Length; i++)
                BbangUI.Icon(dots, "dot", 18f, i == _storyIndex ? BbangTheme.Ink : BbangTheme.Pencil);
        }
        var spacer = BbangUI.Rect("Spacer", actions);
        BbangUI.Size(spacer, -1, -1, -1, -1, 1);
        bool more = _storyIndex < _storyPages.Length - 1;
        Action(actions, more ? "다음 장" : _storyReturn == "book" ? "수첩으로" : "덮기", StoryAdvance, ButtonStyle.Primary, more ? "right" : "check", "E");
        // E/Space/Enter는 HandleStoryKeys가 직접 처리합니다. 단추를 미리 선택해 두면 Space/Enter가 두 번 눌린 셈이 됩니다.
        _firstSelectable = null;
    }

    private void StoryAdvance() {
        if (!_storyType.Done) { _storyType.Finish(); return; }
        if (_storyPages != null && _storyIndex < _storyPages.Length - 1) {
            _storyIndex++;
            ShowPage("story");
            BbangSfx.Play("page", .6f);
            return;
        }
        CloseStory();
    }

    /// <summary>대화 · 쪽지를 막 닫은 참이라 플레이어의 E 상호작용을 잠깐 막는 중인지.</summary>
    public bool InteractLocked => Time.unscaledTime < _interactLockUntil;
    private float _interactLockUntil;
    private void LockInteract(float seconds = .6f) => _interactLockUntil = Mathf.Max(_interactLockUntil, Time.unscaledTime + seconds);

    private void CloseStory() {
        string back = _storyReturn;
        _storyPages = null;
        _storyReturn = "";
        LockInteract();
        if (back == "book") ShowPage("book");
        else ClosePage();
    }

    private void HandleStoryKeys(Keyboard keyboard) {
        if (_storyOpenedAt + .25f > Time.unscaledTime) return;
        if (keyboard.escapeKey.wasPressedThisFrame) { CloseStory(); return; }
        if (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame) StoryAdvance();
    }

    /// <summary>수첩 › 탐험: 지금까지 읽은 장소 이야기를 다시 읽는 목록.</summary>
    private void BookStories(RectTransform parent) {
        var box = Section(parent, $"숲의 옛이야기 · {BbangRunState.StoriesReadTotal()}조각", "scroll");
        foreach (var kind in BbangStories.StoryKinds) {
            var pages = BbangStories.For(kind);
            int read = Mathf.Min(pages.Length, BbangRunState.StoryRead(BbangStories.Key(kind)));
            var row = Row(box, BbangTheme.S2);
            BbangUI.Icon(row, BbangStories.Icon(kind), 22f, read > 0 ? BbangTheme.Ink : BbangTheme.Pencil);
            var name = BbangUI.Text(row, read > 0 ? $"{BbangStories.KindName(kind)} · {BbangStories.MythTitle(kind)}" : BbangStories.KindName(kind), BbangTheme.TextS,
                read > 0 ? BbangTheme.Ink : BbangTheme.Pencil, read > 0 ? TextStyle.Bold : TextStyle.Body);
            BbangUI.Size(name, -1, -1, -1, -1, 1);
            BbangUI.Text(row, read == 0 ? "아직 몰라요" : $"{read} / {pages.Length}", BbangTheme.TextS, BbangTheme.Graphite, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
            if (read > 0) {
                var k = kind;
                BbangUI.Button(row, "듣기", () => OpenStory(BbangStories.MythTitle(k), pages.Take(read).ToArray(), 0, pages.Length, null,
                    BbangStories.Icon(k), "book"), ButtonStyle.Quiet, null, BbangTheme.ControlHeightSmall);
            }
        }
    }

    // ── 피퍼 타커의 대화 상자 ────────────────────────────────────────
    private sealed class TalkScript {
        public string Id;
        public string[] Lines;
        /// <summary>true면 게임을 멈추고 E로 넘깁니다. false면 짧게 말하고 저절로 사라집니다(게임 진행 중).</summary>
        public bool Blocking;
        /// <summary>이 대화를 띄울 수 있는 페이지("" = 페이지가 없을 때).</summary>
        public string Page = "";
        public int Flag;
        public bool Tutorial;
        /// <summary>이 대화가 나온 하루 단계. 단계가 바뀌면(귀가 · 영업 시작 · 다음 날) 남은 대화는 조용히 접습니다.</summary>
        public DailyPhase Phase;
        public System.Action Done;
    }

    private static class Tut {
        public const int Intro = 1, Harvest = 2, Far = 4, Animal = 8, Landmark = 16, BagFull = 32, Dusk = 64,
            Prep = 128, Service = 256, Cooked = 512, Trait = 1024, Stuck = 2048, Lost = 4096, Results = 8192, Served = 16384, Attack = 32768, Brawl = 65536;
    }

    private readonly List<TalkScript> _talkQueue = new();
    private TalkScript _talk;
    private int _talkLine;
    private float _talkLineDoneAt = -1f, _talkOpenedAt, _talkShow, _tutCheckAt, _worldReadyAt = -1f;
    private bool _talkPausedGame;
    private int _pepperChatDate = -1;
    private float _skipArmedUntil = -1f;
    private bool _starterGiven;
    private int _tutRunSeed = int.MinValue;
    private bool _navWasEnabled = true;
    private readonly Typewriter _talkType = new();
    private RectTransform _talkBox, _talkPortraitImage, _objective, _arrow;
    private Image _talkBlocker, _talkBar;
    private TextMeshProUGUI _talkText, _talkHintText, _objectiveText;
    private RectTransform _talkHint;
    private CanvasGroup _talkGroup, _objectiveGroup, _arrowGroup;
    private Sprite _pepperFace;
    private string _objectiveLine = "";
    private Transform _objectiveTarget;

    private bool TalkBlocking => _talk != null && _talk.Blocking;
    private bool TalkShowing => _talk != null && _talkGroup != null && _talkGroup.alpha > .05f;
    private static bool Done(int flag) => BbangRunState.TutorialDone(flag);

    private void BuildTalk() {
        // 대화 중에는 뒤를 살짝 어둡게 하고, 아무 데나 눌러도 다음 줄로 넘어갑니다.
        _talkBlocker = BbangUI.Image(_talkLayer, BbangTheme.Square, BbangTheme.Ink.WithAlpha(.18f), "Talk Blocker");
        BbangUI.Stretch(_talkBlocker.rectTransform);
        _talkBlocker.raycastTarget = true;
        var blockerButton = _talkBlocker.gameObject.AddComponent<Button>();
        blockerButton.transition = Selectable.Transition.None;
        blockerButton.onClick.AddListener(() => { if (TalkBlocking && _talkOpenedAt + .2f < Time.unscaledTime) AdvanceTalk(); });
        _talkBlocker.gameObject.SetActive(false);

        // 스타듀밸리 대화창처럼: 왼쪽에 글, 오른쪽에 액자 속 초상화와 이름 명판.
        var card = BbangUI.Card(_talkLayer, "Talk Box", false, 8f);
        _talkBox = card.rectTransform;
        BbangUI.Place(_talkBox, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 176f), new Vector2(1120f, 0f));
        BbangUI.HStack(card, BbangTheme.S6, BbangUI.Pad(BbangTheme.S7, BbangTheme.S5, BbangTheme.S5, BbangTheme.S5), TextAnchor.UpperLeft);
        BbangUI.Fit(card, false, true);
        _talkGroup = card.gameObject.AddComponent<CanvasGroup>();
        _talkGroup.alpha = 0f;
        _talkGroup.blocksRaycasts = false;

        var texts = BbangUI.Rect("Texts", card.transform);
        BbangUI.VStack(texts, BbangTheme.S2);
        BbangUI.Size(texts, -1, 176f, -1, -1, 1);
        _talkText = BbangUI.Text(texts, "", BbangTheme.TextL - 4, BbangTheme.Ink);
        _talkText.lineSpacing = 18f;
        BbangUI.Size(_talkText, -1, 120f, -1, -1, 1, 1);

        var hint = Row(texts, BbangTheme.S2, TextAnchor.MiddleRight);
        _talkHint = hint;
        _talkHintText = BbangUI.Text(hint, "", BbangTheme.TextXS, BbangTheme.Graphite, TextStyle.Bold, TextAlignmentOptions.Right);
        _talkHintText.textWrappingMode = TextWrappingModes.NoWrap;
        BbangUI.Size(_talkHintText, -1, -1, -1, -1, 1);
        BbangUI.KeyCap(hint, "E", 32f);

        var side = BbangUI.Rect("Portrait Column", card.transform);
        BbangUI.VStack(side, 0f, null, TextAnchor.UpperCenter, false);
        BbangUI.Size(side, 188, -1, 188);
        var frame = BbangUI.Image(side, BbangTheme.Panel, Color.white, "Portrait");
        BbangUI.Size(frame, 188, 160, 188, 160);
        frame.gameObject.AddComponent<RectMask2D>().padding = new Vector4(8, 8, 8, 8);
        var face = BbangUI.Image(frame.transform, PepperFace(), Color.white, "Face");
        face.type = Image.Type.Simple;
        face.preserveAspect = true;
        BbangUI.Stretch(face.rectTransform, 2, -18, 2, 6);
        _talkPortraitImage = face.rectTransform;
        var plate = BbangUI.Card(side, "Name", true, 4f);
        BbangUI.HStack(plate, 0, BbangUI.Pad(BbangTheme.S3, BbangTheme.S3, 4, 6), TextAnchor.MiddleCenter);
        BbangUI.Size(plate, 188, 44, 188, 44);
        var nameText = BbangUI.Text(plate.transform, "피퍼 타커", BbangTheme.TextS, BbangTheme.Paper, TextStyle.Bold, TextAlignmentOptions.Center);
        nameText.textWrappingMode = TextWrappingModes.NoWrap;

        _talkBar = BbangUI.Image(card.transform, BbangTheme.Square, BbangTheme.Ink.WithAlpha(.35f), "Timer");
        BbangUI.GetOrAdd<LayoutElement>(_talkBar.gameObject).ignoreLayout = true;
        _talkBar.rectTransform.anchorMin = new Vector2(0f, 0f);
        _talkBar.rectTransform.anchorMax = new Vector2(1f, 0f);
        _talkBar.rectTransform.pivot = new Vector2(0f, 0f);
        _talkBar.rectTransform.offsetMin = new Vector2(24f, 22f);
        _talkBar.rectTransform.offsetMax = new Vector2(-24f, 26f);
        _talkBar.type = Image.Type.Filled;
        _talkBar.fillMethod = Image.FillMethod.Horizontal;

        // 할 일(튜토리얼 목표) 표시와 화살표
        var obj = BbangUI.Card(_talkLayer, "Objective", true, 4f);
        _objective = obj.rectTransform;
        BbangUI.Place(_objective, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -212f), Vector2.zero);
        BbangUI.HStack(obj, BbangTheme.S3, BbangUI.Pad(BbangTheme.S4, BbangTheme.S5, BbangTheme.S2, BbangTheme.S2), TextAnchor.MiddleLeft);
        BbangUI.Fit(obj, true, true);
        BbangUI.Icon(obj.transform, "pin", 26f, BbangTheme.Paper);
        _objectiveText = BbangUI.Text(obj.transform, "", BbangTheme.TextS, BbangTheme.Paper, TextStyle.Bold);
        _objectiveText.textWrappingMode = TextWrappingModes.NoWrap;
        _objectiveGroup = obj.gameObject.AddComponent<CanvasGroup>();
        _objectiveGroup.alpha = 0f;
        _objectiveGroup.blocksRaycasts = false;

        // 9차: 8차에 넣은 화면 아래 큰 "좌클릭" 카드는 뺐어요(좌클릭은 첫 대화 마지막 줄로만 알려 줌).

        var arrow = BbangUI.Icon(_worldLayer, "down", 54f, BbangTheme.Stamp, "Objective Arrow");
        _arrow = arrow.rectTransform;
        _arrow.anchorMin = _arrow.anchorMax = new Vector2(.5f, .5f);
        BbangUI.AddShadow(arrow, 3f);
        _arrowGroup = arrow.gameObject.AddComponent<CanvasGroup>();
        _arrowGroup.alpha = 0f;
        _arrowGroup.blocksRaycasts = false;
    }

    /// <summary>피퍼 그림에서 얼굴 부분만 잘라 초상화로 씁니다.</summary>
    private Sprite PepperFace() {
        if (_pepperFace != null) return _pepperFace;
        var palette = BbangWorldPalette.Load();
        var full = palette != null ? palette.pepper : null;
        if (full == null || full.texture == null) return null;
        var r = full.textureRect;
        // 모자 챙부터 목도리까지(눈과 부리가 가운데 오도록)
        var rect = new Rect(r.x + r.width * (40f / 440f), r.y + r.height * (270f / 718f), r.width * (400f / 440f), r.height * (380f / 718f));
        _pepperFace = Sprite.Create(full.texture, rect, new Vector2(.5f, .5f), 100f);
        _pepperFace.name = "Pepper Face";
        return _pepperFace;
    }

    private void Say(string id, bool blocking, int flag, string page, params string[] lines) {
        if (_talk != null && _talk.Id == id) return;
        if (_talkQueue.Any(t => t.Id == id)) return;
        if (lines == null || lines.Length == 0 || Game == null) return;
        _talkQueue.Add(new TalkScript { Id = id, Lines = lines.Select(BbangProfile.Fill).ToArray(), Blocking = blocking, Flag = flag, Page = page ?? "", Tutorial = flag != 0, Phase = Game.Phase });
    }

    private bool CanBegin(TalkScript t) {
        if (_transitionBusy || MinigamePlaying || Game == null || !Game.IsGameStarted) return false;
        if (t.Tutorial && t.Flag != 0 && Done(t.Flag)) return true; // 이미 끝난 건 바로 치웁니다.
        if (t.Phase != Game.Phase) return false;
        return _page == t.Page;
    }

    private void BeginTalk(TalkScript t) {
        _talk = t;
        _talkLine = -1;
        _talkOpenedAt = Time.unscaledTime;
        if (t.Blocking && !Game.IsGamePaused) { Game.PauseGame(); _talkPausedGame = true; }
        if (t.Blocking) LockUiNavigation(true);
        // 저절로 넘어가는 짧은 말은 띄우는 순간 본 것으로 칩니다(장면이 바뀌어 끊겨도 다음 날 같은 말을 되풀이하지 않게).
        if (!t.Blocking && t.Flag != 0) BbangRunState.MarkTutorial(t.Flag);
        _skipArmedUntil = -1f;
        _talkShow = 0f;
        NextTalkLine();
    }

    private void NextTalkLine() {
        _talkLine++;
        if (_talk == null || _talkLine >= _talk.Lines.Length) { EndTalk(); return; }
        _talkType.Start(_talkText, _talk.Lines[_talkLine]);
        _talkLineDoneAt = -1f;
        bool last = _talkLine == _talk.Lines.Length - 1;
        _talkHintText.text = _talk.Blocking
            ? (_talk.Tutorial ? "Esc 튜토리얼 건너뛰기   ·   " : "") + (last ? "닫기" : "다음")
            : "";
        _talkHint.gameObject.SetActive(_talk.Blocking);
        if (BbangPepper.Instance != null) BbangPepper.Instance.Hop();
    }

    private void AdvanceTalk() {
        if (_talk == null) return;
        if (!_talkType.Done) { _talkType.Finish(); return; }
        BbangSfx.Play("click", .35f, 1.2f);
        NextTalkLine();
    }

    private void EndTalk() {
        var t = _talk;
        _talk = null;
        if (t != null && t.Blocking) { LockInteract(1f); LockUiNavigation(false); }
        if (_talkPausedGame) {
            _talkPausedGame = false;
            if (_page == "" && Game != null) Game.ResumeGame();
        }
        if (t == null) return;
        if (t.Flag != 0) {
            BbangRunState.MarkTutorial(t.Flag);
            // 튜토리얼 진행은 곧바로 저장합니다(중간에 꺼도 같은 설명을 처음부터 다시 보지 않게).
            if (Game != null && Game.IsGameStarted && !_transitionBusy && Game.Phase != DailyPhase.Service && !Game.IsTransitioning) Game.SaveCampaign();
        }
        t.Done?.Invoke();
    }

    /// <summary>
    /// 대화 중에는 Enter/Space가 뒤에 깔린 페이지 단추(영업 시작 · 다음 날 등)를 누르지 않도록
    /// UI 선택과 방향키 이동을 잠급니다. 대화가 끝나면 원래대로 돌려놓습니다.
    /// </summary>
    private void LockUiNavigation(bool locked) {
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es == null) return;
        if (locked) {
            _navWasEnabled = es.sendNavigationEvents;
            es.sendNavigationEvents = false;
            es.SetSelectedGameObject(null);
        }
        else {
            es.sendNavigationEvents = _navWasEnabled || true;
            if (_page != "" && _firstSelectable != null && _firstSelectable.activeInHierarchy) es.SetSelectedGameObject(_firstSelectable);
        }
    }

    /// <summary>튜토리얼 대화 상태를 모두 비웁니다(타이틀로 돌아갔을 때 · 다른 계약을 불러왔을 때).</summary>
    private void ResetTalkState() {
        if (_talk != null) {
            var t = _talk;
            _talk = null;
            if (t.Blocking) LockUiNavigation(false);
            if (_talkPausedGame) { _talkPausedGame = false; if (_page == "" && Game != null && Game.IsGameStarted) Game.ResumeGame(); }
        }
        _talkQueue.Clear();
        _objectiveLine = "";
        _objectiveTarget = null;
        _pepperChatDate = -1;
        _worldReadyAt = -1f;
        _skipArmedUntil = -1f;
        _starterGiven = false;
    }

    /// <summary>대화를 끝내되 튜토리얼 단계는 완료로 치지 않습니다(단계가 바뀌어 끊긴 경우).</summary>
    private void AbortTalk() {
        var t = _talk;
        if (t == null) return;
        _talk = null;
        if (t.Blocking) { LockInteract(.6f); LockUiNavigation(false); }
        if (_talkPausedGame) {
            _talkPausedGame = false;
            if (_page == "" && Game != null) Game.ResumeGame();
        }
    }

    private void SkipTutorial() {
        _talkQueue.RemoveAll(q => q.Tutorial);
        BbangRunState.TutorialFlags = -1;
        _objectiveLine = "";
        _objectiveTarget = null;
        EndTalk();
        if (Game != null && Game.Phase != DailyPhase.Service && !Game.IsTransitioning) Game.SaveCampaign();
        Toast("튜토리얼을 건너뛰었어요. 조작은 수첩(Tab) › 조작에서 다시 볼 수 있어요.", "book");
    }

    private void HandleTalkKeys(Keyboard keyboard) {
        if (keyboard == null || !TalkBlocking || _talkOpenedAt + .2f > Time.unscaledTime) return;
        if (keyboard.escapeKey.wasPressedThisFrame) {
            if (!_talk.Tutorial) { EndTalk(); return; }
            // 실수로 한 번 눌러 튜토리얼 전체가 날아가지 않게, 2.5초 안에 한 번 더 눌러야 건너뜁니다.
            if (Time.unscaledTime < _skipArmedUntil) { _skipArmedUntil = -1f; SkipTutorial(); }
            else {
                _skipArmedUntil = Time.unscaledTime + 2.5f;
                BbangSfx.Play("warn", .35f, 1.2f);
            }
            return;
        }
        if (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame) AdvanceTalk();
    }

    private void UpdateTalk() {
        if (_talkLayer == null) return;
        float dt = Time.unscaledDeltaTime;
        if (_page == "story") _storyType.Update(dt, .22f);
        if (_storyPending && _page == "" && !_transitionBusy && !MinigamePlaying) { _storyPending = false; ShowStoryNow(); }

        if (Game == null || !Game.IsGameStarted) {
            if (_talk != null || _talkQueue.Count > 0 || _objectiveLine.Length > 0) ResetTalkState();
        }
        else {
            // 다른 계약(새 계약 · 이어하기)으로 바뀌면 이전 판의 대화를 버립니다.
            if (_tutRunSeed != BbangRunState.WorldSeed) { _tutRunSeed = BbangRunState.WorldSeed; ResetTalkState(); }
            // 하루 단계가 바뀌었거나, 대화를 띄운 페이지가 사라졌으면 대화를 접습니다.
            if (_talk != null && (_talk.Phase != Game.Phase || _talk.Blocking && _talk.Page != "" && _page != _talk.Page)) AbortTalk();
            _talkQueue.RemoveAll(q => q.Phase != Game.Phase);
            UpdateTutorial();
        }

        if (_talk == null) {
            for (int i = 0; i < _talkQueue.Count; i++) {
                var next = _talkQueue[i];
                if (next.Tutorial && next.Flag != 0 && Done(next.Flag)) { _talkQueue.RemoveAt(i); i--; continue; }
                if (!CanBegin(next)) continue;
                _talkQueue.RemoveAt(i);
                BeginTalk(next);
                break;
            }
        }

        bool hidden = _talk == null || (!_talk.Blocking && (_page != "" || MinigamePlaying || _transitionBusy));
        _talkShow = Mathf.MoveTowards(_talkShow, hidden ? 0f : 1f, dt * 6f);
        float ease = 1f - (1f - _talkShow) * (1f - _talkShow);
        _talkGroup.alpha = ease;
        bool exploring = Game != null && Game.Phase == DailyPhase.Exploration && _page == "";
        _talkBox.anchoredPosition = new Vector2(0f, (exploring ? 176f : 40f) - (1f - ease) * 40f);
        bool block = TalkBlocking && !_transitionBusy;
        if (_talkBlocker.gameObject.activeSelf != block) _talkBlocker.gameObject.SetActive(block);
        _talkGroup.blocksRaycasts = false;

        if (_talk != null && !hidden) {
            _talkType.Update(dt, .28f);
            if (!_talkType.Done && BbangPepper.Instance != null) BbangPepper.Instance.Talking(.15f);
            if (_talkType.Done && _talkLineDoneAt < 0f) _talkLineDoneAt = Time.unscaledTime;
            // 초상화도 말할 때 들썩입니다.
            float chatter = !_talkType.Done ? Mathf.Abs(Mathf.Sin(Time.unscaledTime * 18f)) * 5f : 0f;
            _talkPortraitImage.anchoredPosition = new Vector2(0f, chatter - 6f);
            if (_talk.Blocking) {
                _talkBar.fillAmount = 0f;
                if (_talk.Tutorial) {
                    bool armed = Time.unscaledTime < _skipArmedUntil;
                    string hintText = armed ? "Esc를 한 번 더 누르면 튜토리얼을 건너뛰어요" :
                        "Esc 튜토리얼 건너뛰기   ·   " + (_talkLine >= _talk.Lines.Length - 1 ? "닫기" : "다음");
                    if (_talkHintText.text != hintText) _talkHintText.text = hintText;
                    _talkHintText.color = armed ? BbangTheme.Stamp : BbangTheme.Graphite;
                }
                _talkHint.localScale = Vector3.one * (_talkType.Done ? 1f + Mathf.Sin(Time.unscaledTime * 5f) * .03f : 1f);
            }
            else {
                // 저절로 넘어가는 말: 읽을 시간을 넉넉히 줍니다.
                float hold = Mathf.Clamp(_talk.Lines[_talkLine].Length * .055f + 1.1f, 2.4f, 5.5f);
                float left = _talkLineDoneAt < 0f ? 1f : 1f - (Time.unscaledTime - _talkLineDoneAt) / hold;
                _talkBar.fillAmount = Mathf.Clamp01(left);
                if (_talkLineDoneAt >= 0f && left <= 0f) NextTalkLine();
            }
        }
        else if (_talk != null && !_talk.Blocking && _talkLineDoneAt >= 0f) _talkLineDoneAt += dt; // 가려진 동안에는 시계를 멈춥니다.

        UpdateObjective(dt);
    }

    // ── 할 일 표시 ──────────────────────────────────────────────────
    private void Objective(string line, Transform target = null) {
        _objectiveLine = line ?? "";
        _objectiveTarget = target;
    }

    private void UpdateObjective(float dt) {
        bool show = _objectiveLine.Length > 0 && _page == "" && !_transitionBusy && !MinigamePlaying && !TalkBlocking && Game != null && Game.IsGameStarted;
        if (show && _objectiveText.text != _objectiveLine) { _objectiveText.text = _objectiveLine; _objective.localScale = Vector3.one * 1.12f; }
        _objectiveGroup.alpha = Mathf.MoveTowards(_objectiveGroup.alpha, show ? 1f : 0f, dt * 5f);
        _objective.localScale = Vector3.one * Mathf.MoveTowards(_objective.localScale.x, 1f, dt * 1.5f);
        // 가운데 위 시계 원판(아래 끝 약 -196) 바로 밑. 밤에 손님 주문 카드가 떠 있으면 그 아래로 비킵니다.
        float objY = -212f;
        if (_orderCard != null && _orderCard.gameObject.activeInHierarchy) objY = _orderCard.anchoredPosition.y - _orderCard.rect.height - BbangTheme.S3;
        _objective.anchoredPosition = new Vector2(0f, objY);

        // 목표 바로 앞이라 상호작용 안내가 떠 있으면 화살표는 비킵니다.
        bool arrow = show && _objectiveTarget != null && Camera.main != null && !(_promptGroup != null && _promptGroup.alpha > .5f && _promptTarget == _objectiveTarget.GetComponent<BbangBush>());
        _arrowGroup.alpha = Mathf.MoveTowards(_arrowGroup.alpha, arrow ? 1f : 0f, dt * 6f);
        if (!arrow) return;
        var cam = Camera.main;
        Vector3 screen = cam.WorldToScreenPoint(_objectiveTarget.position + Vector3.up * 1.3f);
        if (screen.z < 0f) screen = -screen;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_worldLayer, screen, null, out var local)) return;
        float hw = _worldLayer.rect.width * .5f - 60f, hh = _worldLayer.rect.height * .5f - 120f;
        bool offscreen = Mathf.Abs(local.x) > hw || Mathf.Abs(local.y) > hh;
        Vector2 clamped = new Vector2(Mathf.Clamp(local.x, -hw, hw), Mathf.Clamp(local.y, -hh, hh));
        float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 14f;
        if (offscreen) {
            // 화면 밖이면 가장자리에서 그쪽을 가리킵니다.
            Vector2 dir = (local - clamped).normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f;
            _arrow.localRotation = Quaternion.Euler(0f, 0f, angle);
            _arrow.anchoredPosition = clamped - dir * bob;
        }
        else {
            _arrow.localRotation = Quaternion.identity;
            _arrow.anchoredPosition = local + new Vector2(0f, bob);
        }
    }

    // ── 피퍼에게 말 걸기(아무 날이나) ────────────────────────────────
    // 9차: 피퍼 말투는 "조금 순수한 미소녀"(존댓말 · 밝고 조심스러운 말끝 · 가끔 "앗 / 헤헤 / 와아"). 과한 애교 · 하트 · 반말은 쓰지 않아요.
    public void TalkToPepper() {
        if (Game == null || !Game.IsGameStarted || _talk != null) return;
        if (!Done(Tut.Intro)) { SayIntro(); return; }
        if (!Done(Tut.Harvest) && Game.Date == 1) {
            Say("pepper-nag", true, 0, "", "재료가 없으면 장사를 못 해요… 덤불부터 뒤져 봐요! 가까이 가서 <b>E</b>예요.");
            return;
        }
        if (!Game.CanFarm) {
            Say("pepper-night", true, 0, "", OneOf("벌써 밤이에요! 얼른 들어가세요. 저도 이제 문 잠그러 가야 해요.", "이 시간엔 숲에 나가면 안 돼요… 짐승들 눈빛이 달라지거든요.", "후아암… 오늘도 장사 힘내세요!"));
            return;
        }
        if (_pepperChatDate == Game.Date) {
            Say("pepper-again", true, 0, "", OneOf("오늘 할 얘기는 다 한 것 같아요. 조심히 다녀오세요!", "아직 안 가셨어요? 해 금방 져요!", "저 지금 수첩 정리 중이에요. 이따 또 봐요!"));
            return;
        }
        _pepperChatDate = Game.Date;
        var mod = BbangRunState.ModifierFor(Game.Date);
        string weather = mod.Id switch {
            "harvest" => "오늘은 과일이랑 채소가 잔뜩 열렸대요! 과수원이나 밭 쪽에 가 보세요.",
            "fog" => "안개가 엄청 짙어요… 이런 날엔 보급 상자가 여기저기 숨어 있더라고요.",
            "boar" => "오늘은 짐승들이 정말 많아요. 뛰어다니지 말고 살금살금 다니세요!",
            "golden" => "햇살 따뜻하다… 이런 날엔 반짝이는 덤불이 많아요. 그걸 뒤지면 두 개씩 나온답니다!",
            "wind" => "바람이 엄청 불어요! 보급 상자가 막 날아다닌대요. 진짜예요!",
            "rain" => "비 온 뒤라 밭이 촉촉해요. 채소 캐기 딱 좋은 날이에요!",
            _ => "날씨 좋다~ 오늘은 안 가 본 쪽으로 가 보는 건 어때요?"
        };
        string[] tips = {
            "멀리 갈수록 좋은 게 나와요. 뒤지기는 조금 까다롭지만요.",
            "익숙해지기 전까지는 식당 근처에서만 다녀 보세요. 먼 곳은 나중에 천천히요!",
            "급할 땐 <b>Shift</b>를 누른 채로 달려 보세요! 짐승 옆에선 살금살금이요.",
            "택시 정류장을 보면 꼭 기억해 두세요. 거기서 식당까지 한 번에 갈 수 있어요!",
            "등불은 한 번 켜면 한동안 다시 못 켜요. 아껴 쓰세요!",
            "레시피를 연구할 땐 '지금 재료로 만들 수 있는 것'부터 보세요. 돈을 괜히 쓰면 아깝잖아요.",
            "비싼 특선 요리는 쪽지로는 안 나와요. 연구로만 배울 수 있어요. 그 대신 비싸게 팔린답니다!",
            "짐승이 몸을 웅크리면 곧 달려들어요. 옆으로 폴짝 피하세요!",
            "떠돌이 상인 아저씨는 도구를 골고루 사야 다음 걸 꺼내 주세요. 조금 고집쟁이시거든요.",
            "식당이 비좁으면 비둘기 부동산 구구 씨를 불러 보세요. 벽을 뚫어서 넓혀 주신대요!",
            "화산 쪽은 뜨겁고, 정글은 길을 잃기 쉬워요. 그래도 거기서만 나는 재료가 있어요!",
            "먹튀 손님은 문을 나가기 전에 <b>E</b>로 붙잡으세요! 저, 그 얼굴 다 기억하고 있어요.",
            "우물이나 고목 같은 곳에 가면 옛날이야기가 하나씩 있어요. 할머니가 들려주시던 얘기랑 똑같아요.",
        };
        string tip = tips[(Game.Date + BbangRunState.WorldSeed) % tips.Length];
        Say("pepper-day-" + Game.Date, true, 0, "", weather, tip);
    }

    private static string OneOf(params string[] lines) => lines[Random.Range(0, lines.Length)];

    private void SayIntro() {
        _pepperChatDate = Game.Date;
        Say("intro", true, Tut.Intro, "",
            "어? 새로 오신 사장님…? 앗, 맞다! 춘팔 씨죠? 반가워요!",
            "저는 옆집에 사는 피퍼예요. 동네 일은 전부 이 수첩에 꼼꼼히 적어 두고 있어요. 모르는 게 있으면 언제든 물어봐 주세요!",
            "저기… 창고 보셨어요? 텅 비어 있던데… 오늘 밤 장사하려면 뭐라도 구해 와야 할 것 같아요.",
            "저기 덤불 보이세요? 가까이 가서 <b>E</b>를 누르면 뒤져 볼 수 있어요. 뭐가 나올지는… 저도 두근두근해요!",
            "아, 짐승은 <b>좌클릭</b>으로 때려서 잡는 거예요. 고기도 떨어지고요!",
            "급할 땐 <b>Shift</b>를 누른 채로 달려 보세요! 그래도 짐승 옆에선 살금살금이요. 놀라서 도망가거든요.",
            "처음엔 식당 가까이에서만 다녀 보세요. 먼 곳은 덤불도 까다롭고 길 잃기 쉽거든요. 해 지기 전엔 꼭 돌아오셔야 해요. 약속!");
    }

    /// <summary>만들 수 있는 요리가 하나도 없으면, 아는 요리 중 재료가 가장 간단한 두 가지를 세 접시씩 만들 만큼 창고에 넣어 줍니다.</summary>
    private bool GiveStarterBasket() {
        if (_starterGiven || Game == null || Game.Inventory == null) return false;
        _starterGiven = true;
        if (Bbang.Kitchen.BbangKitchen.CountPortions() > 0) return false;
        var menus = Bbang.Kitchen.BbangRecipes.Known
            .Where(m => Bbang.Kitchen.BbangRecipes.Ingredients(m).Count > 0)
            .OrderBy(m => Bbang.Kitchen.BbangRecipes.Ingredients(m).Values.Sum()).ThenBy(m => m.price).Take(2).ToList();
        if (menus.Count == 0) return false;
        foreach (var menu in menus)
            foreach (var pair in Bbang.Kitchen.BbangRecipes.Ingredients(menu))
                Game.Inventory.GiveBackIngredient(pair.Key, pair.Value * 3);
        Game.SaveCampaign();
        if (_page == "prepare") ShowPage("prepare", keepScroll: true);
        return true;
    }

    // 9차: 낮에 피퍼가 따라다니며 하던 말(가방 꽉 참 포함)은 없앴습니다.
    private void TutorialBagFull() { }

    // ── 튜토리얼 진행 ───────────────────────────────────────────────
    private void UpdateTutorial() {
        var pepper = BbangPepper.Instance;
        if (pepper != null) {
            bool talkingToHer = _talk != null && (_talk.Id == "intro" || _talk.Id.StartsWith("pepper"));
            pepper.Mark = talkingToHer ? "…" : _pepperChatDate != Game.Date ? "!" : "";
        }
        if (BbangRunState.TutorialFlags == -1) { _objectiveLine = ""; _objectiveTarget = null; return; }
        if (Time.unscaledTime < _tutCheckAt) return;
        _tutCheckAt = Time.unscaledTime + .25f;

        switch (Game.Phase) {
            case DailyPhase.Exploration: TutorialExplore(); break;
            case DailyPhase.Preparation:
                _objectiveLine = "";
                _objectiveTarget = null;
                if (!Done(Tut.Prep) && (_page == "prepare" || _page == "")) {
                    // 첫날 빈손(또는 만들 수 있는 요리가 0개)으로 돌아왔으면 피퍼가 재료를 조금 챙겨 줍니다.
                    // 튜토리얼 첫 영업이 "만들 게 없는" 상태로 막히지 않게 하는 안전장치.
                    bool gave = GiveStarterBasket();
                    string page = _page;
                    if (gave)
                        Say("prep-basket", true, 0, page,
                            "앗, 빈손으로 오셨네요? 괜찮아요! 제가 조금 챙겨 왔어요.",
                            "창고에 넣어 뒀으니까 오늘은 이걸로 해 봐요. 내일부터는 직접 구해 오셔야 해요!");
                    Say("prep", true, Tut.Prep, page,
                        "오셨어요? 가져오신 건 창고에 넣어 뒀어요. 정리는… 헤헤, 제 마음대로 해 버렸어요.",
                        "장사 전에는 여기서 준비하면 돼요. 새 요리는 '레시피 연구'에서 배우거나, 숲에서 처음 보는 재료를 구해 오면 저절로 떠오를 거예요.",
                        "준비가 다 되면 '영업 시작'! 첫날이니까 오늘은 저도 부엌에 같이 있을게요.");
                }
                break;
            case DailyPhase.Service: TutorialService(); break;
            case DailyPhase.Results:
                _objectiveLine = "";
                _objectiveTarget = null;
                if (!Done(Tut.Results) && _page == "results")
                    Say("results", true, Tut.Results, "results",
                        Game.TodayServed > 0 ? "첫 장사 끝! 정말 수고 많으셨어요, 춘팔 씨!" : "으음… 첫날은 원래 정신없는 거예요. 내일은 한 그릇씩 천천히 해 봐요!",
                        "번 돈으로 빚을 조금씩 갚아요. 아, 내일 재료값은 꼭 남겨 두시고요!",
                        "저는 이만 가 볼게요. 내일 아침에 또 만나요! 모르는 건 수첩(<b>Tab</b>)에 다 적어 뒀어요.");
                break;
            default:
                _objectiveLine = "";
                _objectiveTarget = null;
                break;
        }
    }

    private void TutorialExplore() {
        var world = BbangDayWorld.Instance;
        if (world == null || !world.Ready || world.Player == null) { _worldReadyAt = -1f; return; }
        if (_worldReadyAt < 0f) _worldReadyAt = Time.unscaledTime;
        if (!Done(Tut.Intro)) {
            _objectiveLine = "";
            // 화면이 열리고 잠깐 뒤에 피퍼가 먼저 말을 겁니다.
            float waited = Time.unscaledTime - _worldReadyAt;
            // 피퍼가 없더라도(그림을 못 불러온 경우 등) 조금 뒤엔 튜토리얼이 시작되게 합니다.
            if (!_transitionBusy && (waited > 1.1f && BbangPepper.Instance != null || waited > 2.5f)) SayIntro();
            return;
        }
        // 9차: 낮 튜토리얼은 첫 대화 하나만. 그 뒤로는 피퍼가 따라다니며 말하지 않고(수확 · 해질녘 · 멀리 · 짐승 · 장소),
        // 할 일 표시 · 덤불 화살표 · 화면 아래 "좌클릭" 카드도 없습니다.
        Objective("");
    }

    private void TutorialService() {
        var kitchen = Bbang.Kitchen.BbangKitchen.Instance;
        if (kitchen == null || !kitchen.Serving) { _objectiveLine = ""; return; }
        if (!Done(Tut.Service)) {
            _objectiveLine = "";
            Say("service", true, Tut.Service, "",
                "손님이 앉으면 머리 위에 먹고 싶은 게 떠요. 화면 위에 주문표도 생기고요.",
                "주문표에 적힌 조리대로 가서 <b>E</b>! 다 되면 들고 손님한테 가서 또 <b>E</b>예요.",
                "너무 오래 기다리시게 하면 그냥 가 버리세요. 잘못 만든 건 <b>Q</b>로 버리면 되고요. 자, 해 봐요!");
            return;
        }
        if (!Done(Tut.Cooked)) {
            if (kitchen.Held != null) {
                Say("cooked", false, Tut.Cooked, "", "와아, 냄새 좋다! 식기 전에 얼른 갖다드려요!");
                Objective("손님에게 갖다주기");
            }
            else Objective(kitchen.Orders.Any(o => o.Visible) ? "주문표의 조리대로" : "손님 기다리는 중…");
        }
        else if (!Done(Tut.Served)) {
            if (kitchen.Served > 0) { BbangRunState.MarkTutorial(Tut.Served); Objective(""); }
            else Objective(kitchen.Held != null ? "손님에게 갖다주기" : "주문표의 조리대로");
        }
        else Objective("");

        if (!Done(Tut.Trait))
            foreach (var guest in kitchen.Guests) {
                if (guest == null || guest.Trait == Bbang.Kitchen.GuestTrait.None || guest.Order == null || !guest.Order.Visible) continue;
                string line = guest.Trait switch {
                    Bbang.Kitchen.GuestTrait.Impatient => "저 손님은 성격이 급하세요. 늦으면 큰일 나지만, 빨리 드리면 팁을 두둑이 주신대요!",
                    Bbang.Kitchen.GuestTrait.Picky => "까다로운 손님이 오셨어요… 별 세 개짜리가 아니면 제값을 안 내세요.",
                    Bbang.Kitchen.GuestTrait.Fickle => "저 손님은 기다리다가 메뉴를 바꾸실지도 몰라요. 주문표를 잘 봐 주세요!",
                    Bbang.Kitchen.GuestTrait.Brawler => "저 손님 표정이 험악해요… 곧 난동을 부리실 것 같아요!",
                    _ => "저 손님 조금 수상해요… 먹고 도망가실지도 몰라요. 도망가면 문 나가기 전에 <b>E</b>로 붙잡아요!"
                };
                Say("trait", false, Tut.Trait, "", line, "머리 위 주문 옆에 딱지가 붙은 손님이 진상 손님이에요.");
                break;
            }
        // 14차: 처음 난동이 나면 배트 쓰는 법을 한 번만.
        if (!Done(Tut.Brawl) && kitchen.AnyRampage)
            Say("brawl", false, Tut.Brawl, "", "앗, 난동이에요! <b>좌클릭</b>으로 배트를 휘둘러서 쫓아내요!", "주먹을 치켜들 때 맞히면 한 방에 날아가요!");
        if (!Done(Tut.Stuck) && kitchen.Orders.Any(kitchen.IsStuck))
            Say("stuck", false, Tut.Stuck, "", "재료가 다 떨어졌어요… 그 손님께는 사과하고 보내 드려요. 평판이 조금 깎이는 건 어쩔 수 없어요.");
        if (!Done(Tut.Lost) && kitchen.Lost > 0)
            Say("lost", false, Tut.Lost, "", "앗, 한 분이 그냥 가셨어요… 괜찮아요, 다음엔 더 빨리 해 봐요!");
    }
}
