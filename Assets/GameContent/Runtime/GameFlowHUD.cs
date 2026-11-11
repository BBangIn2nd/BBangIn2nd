using System.Collections.Generic;
using Bbang.FX;
using Bbang.UI;
using Bbang.World;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// 게임 전체 UI. 낮/밤 장면 위에 하나의 캔버스로 그립니다.
/// 레이어: 월드 표시 → HUD → 알림 → 미니게임 → 페이지(모달) → 화면 전환 → 필름 그레인.
/// 크기 · 글자 · 색은 모두 BbangTheme의 값만 사용합니다.
/// </summary>
public partial class GameFlowHUD : MonoBehaviour {
    public static GameFlowHUD Instance { get; private set; }
    private GameManager Game => GameManager.Instance;

    private Canvas _canvas;
    private RectTransform _root, _worldLayer, _hudLayer, _toastLayer, _minigameLayer, _modalLayer, _transitionLayer;
    private RawImage _grain;
    private float _grainAt;
    private string _page = "";
    /// <summary>창(페이지)이 떠 있는지. 떠 있으면 낮 공격 등을 막습니다.</summary>
    public bool PageOpen => _page != "";
    private DailyPhase _observedPhase = (DailyPhase)(-1);
    private bool _observedStarted;
    private float _refreshAt;

    private void Awake() {
        Instance = this;
        BuildCanvas();
        BuildHurtVignette();
        BuildTransition();
        BuildGrain();
        BuildTopBar();
        BuildExplorationHud();
        BuildServiceHud();
        BuildPrompt();
        BuildRewards();
        BuildTalk();
        Bbang.Minigames.BbangMinigame.HostProvider = () => _minigameLayer;
        if (Game != null) Game.OnCampaignChanged += Refresh;
        BbangRunState.Changed += OnRunStateChanged;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        ShowPage("title");
    }

    private void OnDestroy() {
        if (Game != null) Game.OnCampaignChanged -= Refresh;
        BbangRunState.Changed -= OnRunStateChanged;
        DisposeRewards();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode) {
        _world = null;
        _worldHooked = false;
        _dayBannerShown = false;
        _miniAt = 0f;
        _regionKnown = false;
    }

    private void OnRunStateChanged() => _refreshAt = 0f;

    // ── 캔버스 ──────────────────────────────────────────────────────
    private void BuildCanvas() {
        var go = new GameObject("Bbang UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);
        _canvas = go.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 200;
        _canvas.pixelPerfect = false;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .5f;
        scaler.referencePixelsPerUnit = 100f;
        _root = (RectTransform)go.transform;
        _worldLayer = Layer("World Markers");
        _hudLayer = Layer("HUD");
        _toastLayer = Layer("Toasts");
        _minigameLayer = Layer("Minigames");
        _modalLayer = Layer("Pages");
        _talkLayer = Layer("Talk");
        _spotLayer = Layer("Spotlight");
        _transitionLayer = Layer("Transition");
    }

    private RectTransform Layer(string name) {
        var layer = BbangUI.Stretch(BbangUI.Rect(name, _root));
        return layer;
    }

    // ── 9차: 맞았을 때 화면 가장자리가 잠깐 어두워짐 ─────────────────────
    // HUD 아래(월드 표시 바로 위)에 깔아 UI 끄기(1)와 상관없이 보여요. 0.45초 동안 옅어집니다.
    private RawImage _hurtVignette;
    private float _hurtAt = -99f;

    public void HurtFlash() => _hurtAt = Time.unscaledTime;

    private void BuildHurtVignette() {
        var rt = BbangUI.Stretch(BbangUI.Rect("Hurt Vignette", _root));
        rt.SetSiblingIndex(_worldLayer.GetSiblingIndex() + 1);
        _hurtVignette = rt.gameObject.AddComponent<RawImage>();
        BbangMonochrome.Apply(_hurtVignette);
        _hurtVignette.raycastTarget = false;
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++) {
            float u = x / (n - 1f) * 2f - 1f, v = y / (n - 1f) * 2f - 1f;
            float d = Mathf.Sqrt(u * u + v * v);
            float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 1.3f, d));
            px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        _hurtVignette.texture = tex;
        _hurtVignette.color = BbangTheme.Ink.WithAlpha(0f);
        _hurtVignette.enabled = false;
    }

    private void UpdateHurtFlash() {
        if (_hurtVignette == null) return;
        float t = (Time.unscaledTime - _hurtAt) / .45f;
        bool on = t < 1f;
        if (_hurtVignette.enabled != on) _hurtVignette.enabled = on;
        if (on) _hurtVignette.color = BbangTheme.Ink.WithAlpha(.6f * (1f - t) * (1f - t));
    }

    private void BuildGrain() {
        var rt = BbangUI.Stretch(BbangUI.Rect("Film Grain", _root));
        _grain = rt.gameObject.AddComponent<RawImage>();
        _grain.texture = BbangTheme.Grain;
        _grain.raycastTarget = false;
        // 인쇄물 같은 필름 알갱이는 나무 · 양피지 UI와 어울리지 않아 끕니다.
        _grain.color = new Color(1f, 1f, 1f, 0f);
        _grain.enabled = false;
    }

    private void EnsureEvents() {
        if (EventSystem.current != null) return;
        var go = new GameObject("Campaign EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        go.transform.SetParent(transform, false);
    }

    // ── 매 프레임 ───────────────────────────────────────────────────
    private void Update() {
        EnsureEvents();
        if (Game == null) return;
        HandleShortcuts();
#if UNITY_EDITOR
        HandleTestMoney();
#endif
        UpdateUiToggle();
        UpdateHurtFlash();
        UpdateGrain();
        UpdateTransition();
        UpdatePrompt();
        UpdateExplorationLive();
        UpdateRewards();
        UpdateTalk();
        if (Time.unscaledTime >= _refreshAt) {
            _refreshAt = Time.unscaledTime + .2f;
            RefreshStatus();
        }
        UpdatePageAnimation();
    }

#if UNITY_EDITOR
    // 편집기 전용 테스트(9차): 4 또는 F8 = 돈 +500,000원. 준비 창(또는 정산 창)에서 "빚 갚기"를 한 번 누르면 빚을 다 갚아 엔딩까지 볼 수 있어요.
    private void HandleTestMoney() {
        var keyboard = Keyboard.current;
        if (keyboard == null || !Game.IsGameStarted || Game.Inventory == null) return;
        if (!keyboard.f8Key.wasPressedThisFrame && !keyboard.digit4Key.wasPressedThisFrame) return;
        TestGiveMoney();
    }

    public void TestGiveMoney() {
        if (Game == null || !Game.IsGameStarted || Game.Inventory == null) return;
        Game.Inventory.AddMoney(500000);
        Game.SaveCampaign(); // 영업 중에는 저장하지 않아요(돈은 그대로 늘어남)
        BbangSfx.Play("coin");
        // 떠 있는 창(준비 · 정산 등)의 "빚 N원 갚기" 같은 숫자도 바로 새로 그립니다.
        if (_page is "prepare" or "results" or "shop" or "realty" or "research" or "staff" or "gamble") ShowPage(_page, true);
        _refreshAt = 0f;
        Debug.Log($"[테스트] 돈 +500,000원 → {Game.Inventory.CurrentMoney:N0}원");
    }
#endif

    // ── 9차: UI 켜기/끄기(1 키) ───────────────────────────────────────
    // 늘 떠 있는 화면 UI(상태 상자 · 시계 · 미니맵 · 주문서 · 가방 · 영업 HUD · 이름표/E 표시)만 숨깁니다.
    // 창(준비 · 수첩 · 정산), 대화, 미니게임, 보상 카드, 장면 전환은 숨겨도 그대로 떠서 게임이 막히지 않아요.
    private bool _uiHidden;
    private CanvasGroup[] _uiToggleGroups;
    public bool UiHidden => _uiHidden;

    private void ToggleUi() {
        if (Game == null || !Game.IsGameStarted) return;
        _uiHidden = !_uiHidden;
        BbangSfx.Play("click", .5f);
    }

    private void UpdateUiToggle() {
        var keyboard = Keyboard.current;
        if (!Game.IsGameStarted) _uiHidden = false;
        else if (keyboard != null && (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
                 && _page == "" && !TalkBlocking && !_transitionBusy) {
            ToggleUi();
        }
        if (_uiToggleGroups == null) {
            _uiToggleGroups = new[] {
                BbangUI.GetOrAdd<CanvasGroup>(_worldLayer.gameObject),
                BbangUI.GetOrAdd<CanvasGroup>(_hudLayer.gameObject),
                BbangUI.GetOrAdd<CanvasGroup>(_toastLayer.gameObject),
            };
        }
        foreach (var group in _uiToggleGroups) {
            if (group == null) continue;
            group.alpha = Mathf.MoveTowards(group.alpha, _uiHidden ? 0f : 1f, Time.unscaledDeltaTime * 8f);
            group.blocksRaycasts = !_uiHidden;
            group.interactable = !_uiHidden;
        }
    }

    private void UpdateGrain() {
        if (_grain == null || Time.unscaledTime < _grainAt) return;
        _grainAt = Time.unscaledTime + .06f;
        float scale = Mathf.Max(1f, Screen.height / 540f);
        _grain.uvRect = new Rect(Random.value, Random.value, Screen.width / (128f * scale), Screen.height / (128f * scale));
    }

    private bool MinigamePlaying => Bbang.Minigames.BbangMinigame.Active != null ||
        (Key._01.Scripts.MiniGame.MinigameManager.Instance != null && Key._01.Scripts.MiniGame.MinigameManager.Instance.IsPlaying);

    private void HandleShortcuts() {
        var keyboard = Keyboard.current;
        if (keyboard == null || !Game.IsGameStarted || _transitionBusy) return;
        if (TalkBlocking) { HandleTalkKeys(keyboard); return; }
        if (_page == "story") { HandleStoryKeys(keyboard); return; }
        if (keyboard.tabKey.wasPressedThisFrame && !MinigamePlaying && _page != "death" && _page != "confirm" && _page != "bagswap" && _page != "settings" && _page != "gamble") ToggleNotebook();
        if (keyboard.mKey.wasPressedThisFrame && !MinigamePlaying && Game.Phase == DailyPhase.Exploration && (_page == "" || _page == "map")) {
            if (_page == "map") ClosePage(); else ShowPage("map");
        }
        if (keyboard.escapeKey.wasPressedThisFrame && !MinigamePlaying &&
            FindFirstObjectByType<NightTeam._03_RealScripts.UI.N_SelectFoodPanel>() == null) {
            if (_page == "confirm") ClosePage();
            else if (_page == "book" && _dexItem != null) CloseDexPopup();
            else if (_page == "settings") CloseSettings();
            else if (_page == "realty") LeaveRealty();
            else if (_page == "gamble") LeaveGamble();
            else if (_page == "bagswap") DeclineSwap();
            else if (_page == "research" || _page == "staff") ShowPage("prepare");
            else if (_page == "shop" && Game.Phase == DailyPhase.Preparation) LeaveShop();
            else if (_page == "pause" || _page == "book" || _page == "map" || _page == "shop") ClosePage();
            else if (_page == "") ShowPage(Game.Phase == DailyPhase.Preparation ? "prepare" : Game.Phase == DailyPhase.Results ? "results" : "pause");
            else if (_page == "prepare") ClosePage();
        }
        if (_page == "confirm" && keyboard.eKey.wasPressedThisFrame && _confirmOpenedAt + .45f < Time.unscaledTime) {
            if (_confirmEmptyDay) ClosePage(); else GoHome();
        }
    }

    private void RefreshStatus() {
        if (Game == null || Game.Inventory == null) return;
        if (_observedStarted != Game.IsGameStarted) { _observedStarted = Game.IsGameStarted; Refresh(); }
        RefreshTopBar();
        bool exploring = Game.IsGameStarted && Game.Phase == DailyPhase.Exploration;
        _explore.gameObject.SetActive(exploring && _page != "title" && _page != "contract");
        _service.gameObject.SetActive(Game.IsGameStarted && !exploring && Game.Phase != DailyPhase.Ending);
        bool hudTop = Game.IsGameStarted && _page != "title" && _page != "contract" && _page != "ending";
        _topBar.gameObject.SetActive(hudTop);
        // 시계 원판은 창(준비 · 수첩 …)이 열리면 제목판과 겹치므로 잠깐 숨깁니다.
        if (_dial != null) _dial.gameObject.SetActive(hudTop && _page == "");
        // 그림 단추: 낮에는 미니맵 · 이름판 아래, 밤에는 화면 오른쪽 위.
        _topBar.anchoredPosition = new Vector2(-Edge, exploring ? -(Edge + MapSize + BbangTheme.S4 + 54f + BbangTheme.S3) : -Edge);
        if (exploring) RefreshExploration();
        else RefreshService();
    }

    private void Refresh() {
        _refreshAt = 0f;
        if (Game == null || !Game.IsGameStarted) return;
        bool phaseChanged = _observedPhase != Game.Phase;
        _observedPhase = Game.Phase;
        if (phaseChanged) {
            if (Game.Phase == DailyPhase.Ending) ShowPage("ending");
            else if (Game.Phase == DailyPhase.Results) { if (!_skipResults) ShowPage("results"); }
            else if (Game.Phase == DailyPhase.Preparation) ShowPage("prepare");
            else if (_page != "death") ClosePage();
        }
        else if (_page == "title" || _page == "contract") { if (!_departing) ClosePage(); }
        else if (_page == "prepare" || _page == "results" || _page == "shop" || _page == "research") ShowPage(_page, keepScroll: true);
    }

    // ── 알림(토스트) ────────────────────────────────────────────────
    // 8차: 왼쪽 아래 상태 알림 창은 "너무 친절하다"는 피드백으로 없앴습니다. 알림은 화면의 변화(돈 · 가방 · 시계 · 손님)와
    // 소리로만 전합니다. 부르는 곳이 많아 함수는 남겨 두고, 실패 알림(accent + warning)만 짧은 소리를 냅니다.
    public void Toast(string text, string icon = "leaf", bool accent = false) {
        if (accent && icon == "warning") BbangSfx.Play("warn", .5f);
    }

    // ── 상호작용 안내(월드 위) ───────────────────────────────────────
    private RectTransform _prompt;
    private TextMeshProUGUI _promptText;
    private CanvasGroup _promptGroup;
    private Key._01.Scripts.Player.Player _dayPlayer;
    private Component _promptTarget;

    private Image _promptIcon;
    private RectTransform _promptKey, _promptMouse;

    // 상호작용 안내는 글 대신 말풍선 속 그림으로 보여 줍니다: [그림] 이름 [E]
    private void BuildPrompt() {
        var bubble = BbangUI.Bubble(_worldLayer, "Interaction Prompt");
        _prompt = bubble.rectTransform;
        _prompt.pivot = new Vector2(.5f, 0f);
        _prompt.anchorMin = _prompt.anchorMax = new Vector2(.5f, .5f);
        _promptIcon = BbangUI.Icon(bubble.transform, "hand", 34f, BbangTheme.Ink);
        _promptText = BbangUI.Text(bubble.transform, "", BbangTheme.TextS, BbangTheme.Ink, TextStyle.Bold);
        _promptText.textWrappingMode = TextWrappingModes.NoWrap;
        _promptKey = BbangUI.KeyCap(bubble.transform, "E", 34f);
        // 9차: 짐승은 E가 아니라 좌클릭으로 때려 잡으므로, 짐승 앞에서는 마우스 딱지가 뜹니다.
        _promptMouse = BbangUI.MouseCap(bubble.transform, 34f);
        _promptMouse.gameObject.SetActive(false);
        _promptGroup = bubble.gameObject.AddComponent<CanvasGroup>();
        _promptGroup.alpha = 0f;
        _promptGroup.blocksRaycasts = false;
    }

    /// <summary>안내 대상에 맞는 그림과 짧은 이름(동사는 그림이 대신합니다).</summary>
    private static void HintParts(Component target, string hint, out string icon, out string name, out bool usable) {
        icon = "hand";
        name = "";
        usable = true;
        if (target is IBbangHint custom) {
            name = custom.HintName;
            string verb = custom.HintVerb ?? "";
            icon = verb.Contains("경계") ? "warning"
                : verb.Contains("때리") ? "sword"
                : verb.Contains("열기") ? "chest"
                : verb.Contains("말") ? "talk"
                : verb.Contains("들렀") ? "check"
                : verb.Contains("이야기") ? "book"
                : verb.Contains("캐") ? "shovel"
                : verb.Contains("줍") || verb.Contains("챙기") || verb.Contains("뒤지") ? "hand"
                : "eye";
            usable = !verb.Contains("경계") && !verb.Contains("들렀");
        }
        if (target is IBbangHintIcon withIcon && !string.IsNullOrEmpty(withIcon.HintIcon)) icon = withIcon.HintIcon;
        else if (target is Key._01.Scripts.Item.AbstractInteractable ingredient) {
            bool canFarm = GameManager.Instance == null || GameManager.Instance.CanFarm;
            icon = canFarm ? "hand" : "moon";
            usable = canFarm;
            name = ingredient.ItemData != null ? ingredient.ItemData.DisplayName : "";
        }
        else if (target is Key._01.Scripts.House) { icon = "house"; name = "식당"; }
        else if (target is Key._01.Scripts.MonsterTaxi.MonsterTaxi) { icon = "taxi"; name = hint; }
        else if (target is Key._01.Scripts.Animal.HuntingDrop) { icon = "meat"; name = "고기"; }
        else if (target is Key._01.Scripts.Player.HuntingWeaponPickup weapon) { icon = "sword"; name = weapon.Weapon != null ? weapon.Weapon.DisplayName : ""; }
        else if (!(target is IBbangHint)) name = "";
    }

    /// <summary>플레이어 가까이(때릴 수 있을 만큼) 있는 짐승. 없으면 null.</summary>
    private Component NearestPrey(Vector3 player, out float sqrDistance) {
        Component best = null;
        sqrDistance = 1.8f * 1.8f;
        foreach (var c in BbangCreature.Live) {
            if (c == null || !c.CanBeHit) continue;
            float d = ((Vector2)(c.HitPoint - player)).sqrMagnitude;
            if (d < sqrDistance) { sqrDistance = d; best = c; }
        }
        foreach (var c in BbangCatchable.Live) {
            if (c == null || !c.CanBeHit) continue;
            float d = ((Vector2)(c.HitPoint - player)).sqrMagnitude;
            if (d < sqrDistance) { sqrDistance = d; best = c; }
        }
        return best;
    }

    private void UpdatePrompt() {
        string hint = "";
        Component target = null;
        Component prey = null;
        if (Game.IsGameStarted && Game.Phase == DailyPhase.Exploration && _page == "" && !MinigamePlaying && !_transitionBusy && !TalkBlocking) {
            if (_dayPlayer == null) _dayPlayer = FindFirstObjectByType<Key._01.Scripts.Player.Player>();
            if (_dayPlayer != null && _dayPlayer.InteractCompo != null) {
                target = _dayPlayer.InteractCompo.GetNearbyTarget() as Component;
                if (target != null) hint = _dayPlayer.InteractCompo.InteractionHint;
                // E로 쓸 물건보다 짐승이 더 가까우면 짐승(좌클릭) 안내를 띄웁니다.
                Vector3 me = _dayPlayer.transform.position;
                prey = NearestPrey(me, out float preyDist);
                if (prey != null && target != null && ((Vector2)(target.transform.position - me)).sqrMagnitude < preyDist) prey = null;
            }
        }
        if (prey != null) { target = prey; hint = ((IBbangHint)prey).HintName; }
        if (hint.StartsWith("E · ")) hint = hint.Substring(4);
        bool show = target != null && hint.Length > 0;
        _promptGroup.alpha = Mathf.MoveTowards(_promptGroup.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 8f);
        if (!show) return;
        HintParts(target, hint, out string iconName, out string shortName, out bool usable);
        if (prey != null) usable = false;
        _promptMouse.gameObject.SetActive(prey != null);
        var iconSprite = BbangTheme.Icon(iconName);
        if (_promptIcon.sprite != iconSprite) _promptIcon.sprite = iconSprite;
        if (_promptText.text != shortName) _promptText.text = shortName;
        _promptText.gameObject.SetActive(shortName.Length > 0);
        _promptKey.gameObject.SetActive(usable);
        if (target != _promptTarget) { _promptTarget = target; _prompt.localScale = Vector3.one * .85f; }
        _prompt.localScale = Vector3.one * Mathf.MoveTowards(_prompt.localScale.x, 1f, Time.unscaledDeltaTime * 3f);
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 screen = cam.WorldToScreenPoint(target.transform.position + Vector3.up * 1.05f);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_worldLayer, screen, null, out var local)) {
            float halfW = _worldLayer.rect.width * .5f - _prompt.rect.width * .5f - 16f;
            local.x = Mathf.Clamp(local.x, -halfW, halfW);
            local.y = Mathf.Clamp(local.y, -_worldLayer.rect.height * .5f + 180f, _worldLayer.rect.height * .5f - 220f);
            _prompt.anchoredPosition = local + new Vector2(0f, Mathf.Sin(Time.unscaledTime * 3f) * 3f);
        }
    }

    // ── 화면 전환(아이리스) ─────────────────────────────────────────
    private RectTransform _iris;
    private Image[] _irisFill;
    private float _irisOpen = 1f, _irisTarget = 1f;
    private bool _transitionBusy;
    private System.Action _irisClosedAction;

    private void BuildTransition() {
        _iris = BbangUI.Rect("Iris", _transitionLayer);
        _iris.anchorMin = _iris.anchorMax = new Vector2(.5f, .5f);
        var hole = BbangUI.Image(_iris, BbangTheme.Iris, BbangTheme.Ink, "Hole");
        BbangUI.Stretch(hole.rectTransform);
        _irisFill = new Image[4];
        for (int i = 0; i < 4; i++) {
            _irisFill[i] = BbangUI.Image(_transitionLayer, BbangTheme.Square, BbangTheme.Ink, "Fill " + i);
            _irisFill[i].raycastTarget = true;
        }
        hole.raycastTarget = false;
        SetIris(1f);
    }

    private void SetIris(float open) {
        float w = _transitionLayer.rect.width, h = _transitionLayer.rect.height;
        if (w <= 0f) { w = 1920f; h = 1080f; }
        float diameter = Mathf.Lerp(0f, Mathf.Sqrt(w * w + h * h) * 1.05f, open * open);
        _iris.sizeDelta = new Vector2(diameter, diameter);
        _iris.anchoredPosition = Vector2.zero;
        bool visible = open < .999f;
        _iris.gameObject.SetActive(visible);
        float hw = diameter * .5f;
        // 원 바깥 사각형 4개로 화면 나머지를 덮습니다.
        Place(_irisFill[0], new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0), new Vector2(Mathf.Max(0, w * .5f - hw), 0));
        Place(_irisFill[1], new Vector2(1, 0), new Vector2(1, 1), new Vector2(-Mathf.Max(0, w * .5f - hw), 0), Vector2.zero);
        Place(_irisFill[2], new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, Mathf.Max(0, h * .5f - hw)));
        Place(_irisFill[3], new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -Mathf.Max(0, h * .5f - hw)), Vector2.zero);
        foreach (var fill in _irisFill) fill.gameObject.SetActive(visible);
    }

    private static void Place(Image image, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax) {
        var rt = image.rectTransform;
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }

    private bool _skipResults;

    /// <summary>
    /// 14차: 밤 식당에서 난동꾼에게 맞아 체력이 0이 되면 정산 화면 없이 곧장 다음 날 아침으로 갑니다.
    /// </summary>
    public void NightKnockout() {
        RunTransition(() => {
            _page = "";
            BbangUI.Clear(_modalLayer);
            _skipResults = true;
            try {
                Game.ResumeGame();
                Game.KnockedOutAtNight();
            }
            finally { _skipResults = false; }
        });
    }

    /// <summary>화면을 원형으로 닫고 action을 실행한 뒤, 장면 전환이 끝나면 다시 엽니다.</summary>
    public void RunTransition(System.Action action) {
        if (_transitionBusy) return;
        _transitionBusy = true;
        _irisTarget = 0f;
        _irisClosedAction = action;
        BbangSfx.Play("whoosh");
    }

    private void UpdateTransition() {
        if (Game != null && Game.IsTransitioning && _irisTarget > 0f && !_transitionBusy) {
            _transitionBusy = true;
            _irisTarget = 0f;
        }
        float speed = _irisTarget < _irisOpen ? 2.6f : 1.6f;
        _irisOpen = Mathf.MoveTowards(_irisOpen, _irisTarget, Time.unscaledDeltaTime * speed);
        SetIris(_irisOpen);
        if (_irisOpen <= 0f && _irisTarget <= 0f) {
            if (_irisClosedAction != null) {
                var action = _irisClosedAction;
                _irisClosedAction = null;
                action();
                _openAfter = Time.unscaledTime + .35f;
            }
            else if ((Game == null || !Game.IsTransitioning) && Time.unscaledTime >= _openAfter) {
                _irisTarget = 1f;
            }
        }
        if (_irisOpen >= 1f && _irisTarget >= 1f) _transitionBusy = false;
    }

    private float _openAfter;
}
