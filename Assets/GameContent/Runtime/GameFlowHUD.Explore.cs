using System.Collections.Generic;
using System.Linq;
using Bbang.FX;
using Bbang.UI;
using Bbang.World;
using Key._01.Scripts.Item;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class GameFlowHUD {
    // ── 7차 HUD 배치(사용자 스케치): 왼쪽 위 체력 · 돈 상자 / 가운데 위 반쯤 걸친 시계 원판 / 오른쪽 위 미니맵 ──
    // 그림은 스타듀밸리풍 나무 틀 · 양피지(BbangTheme 7차 스킨), 화면에는 흑백으로 나갑니다.
    private const float Edge = 24f;          // 화면 가장자리 여백
    private const float FrameInset = 30f;    // 나무 틀 두께(10칸 × 3픽셀)

    // 상단 그림 단추(수첩 · 설정 · 메뉴): 낮에는 미니맵 아래, 밤에는 오른쪽 위.
    private RectTransform _topBar;
    private int _shownMoney = -1;
    private float _moneyPunch;
    private readonly List<(RectTransform root, TextMeshProUGUI label)> _moneyCounters = new();

    private void BuildTopBar() {
        _topBar = BbangUI.Rect("Top Buttons", _hudLayer);
        BbangUI.Place(_topBar, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Edge, -Edge), new Vector2(0, BbangTheme.ControlHeight));
        // 9차: 키 딱지가 커져서 단추 사이를 조금 벌립니다(8 → 16).
        BbangUI.HStack(_topBar, BbangTheme.S4, null, TextAnchor.MiddleRight);
        BbangUI.Fit(_topBar, true, false);
        // 글자 단추 대신 그림 단추(이름은 마우스를 올리면 보입니다).
        // 9차: 화면 UI 켜기/끄기(1). 눈 그림 + 1 키 딱지라 보기만 해도 알 수 있게(누르면 이 단추도 같이 숨어요. 다시 1).
        BbangUI.IconButton(_topBar, "eye", ToggleUi, "화면 UI 켜기 · 끄기", "1");
        BbangUI.IconButton(_topBar, "book", ToggleNotebook, "수첩", "Tab");
        BbangUI.IconButton(_topBar, "gear", () => OpenSettings(_page), "설정");
        BbangUI.IconButton(_topBar, "menu", () => ShowPage(Game.Phase == DailyPhase.Preparation ? "prepare" : Game.Phase == DailyPhase.Results ? "results" : "pause"),
            "메뉴", "Esc");
        BuildDial();
    }

    /// <summary>돈: 동전 + 숫자. 8차: 숫자마다 검은 칸을 두던 계수기는 빼고 그냥 숫자로 씁니다.</summary>
    private RectTransform MoneyCounter(Transform parent) {
        var row = BbangUI.Rect("Money", parent);
        BbangUI.HStack(row, BbangTheme.S3, null, TextAnchor.MiddleLeft);
        BbangUI.Icon(row, "coin", 36f, Bbang.UI.BbangTheme.Hex(0xE8A93A));
        var label = BbangUI.Text(row, "0", BbangTheme.TextL, BbangTheme.Ink, TextStyle.Display);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        var hit = row.gameObject.AddComponent<Image>();
        BbangMonochrome.Apply(hit);
        hit.color = BbangTheme.Clear;
        BbangTip.Attach(hit, "가진 돈");
        _moneyCounters.Add((row, label));
        if (_shownMoney >= 0) label.text = _shownMoney.ToString("N0");
        return row;
    }

    private void RefreshTopBar() {
        if (Game == null || Game.Inventory == null) return;
        int money = Game.Inventory.CurrentMoney;
        if (money == _shownMoney) return;
        if (_shownMoney >= 0 && money > _shownMoney) { _moneyPunch = 1f; BbangSfx.Play("coin", .7f); }
        _shownMoney = money;
        string text = Mathf.Max(0, money).ToString("N0");
        foreach (var (_, label) in _moneyCounters) label.text = text;
    }

    // ── 가운데 위 시계 원판: 지금 단계 · 일차 날씨 · 시간, 테두리 고리가 하루 진행을 보여 줍니다 ──
    private RectTransform _dial, _dialMarker;
    private Image _dialRing, _dialMarkerIcon, _dialWeather;
    private TextMeshProUGUI _dialPhase, _dialDay, _dialTime;
    private BbangTip _dialTip;
    private const float DialRingRadius = 172f;   // (66 - 8.7)칸 × 3

    private void BuildDial() {
        var dial = BbangUI.Image(_hudLayer, BbangTheme.Dial, Color.white, "Clock Dial");
        dial.type = Image.Type.Simple;
        _dial = dial.rectTransform;
        // 원 중심을 화면 위 가장자리보다 조금 위에 두어 반쯤만 보이게 합니다.
        BbangUI.Place(_dial, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0f, 8f), new Vector2(408f, 408f));
        BbangUI.AddShadow(dial, 6f, .8f);
        dial.raycastTarget = true;
        _dialTip = BbangTip.Attach(dial, "");
        _dialRing = BbangUI.Image(_dial, BbangTheme.DialRing, Color.white, "Progress Ring");
        _dialRing.type = Image.Type.Filled;
        _dialRing.fillMethod = Image.FillMethod.Radial360;
        _dialRing.fillOrigin = (int)Image.Origin360.Left;
        _dialRing.fillClockwise = false;
        _dialRing.fillAmount = 0f;
        BbangUI.Stretch(_dialRing.rectTransform);
        // 고리 위를 도는 해 · 달
        _dialMarker = BbangUI.Rect("Marker", _dial);
        BbangUI.Place(_dialMarker, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(40f, 40f));
        var disc = BbangUI.Image(_dialMarker, BbangTheme.Circle, BbangTheme.Hex(0x2B1408), "Disc");
        BbangUI.Stretch(disc.rectTransform);
        var face = BbangUI.Image(_dialMarker, BbangTheme.Circle, BbangTheme.Hex(0xFFE08A), "Face");
        BbangUI.Stretch(face.rectTransform, 4, 4, 4, 4);
        _dialMarkerIcon = BbangUI.Icon(_dialMarker, "sun", 24f, BbangTheme.Hex(0x8E4A1C));
        BbangUI.Place(_dialMarkerIcon.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(24f, 24f));
        // 글자 세 줄: 작게 단계 → 일차 · 날씨 → 크게 시간
        TextMeshProUGUI Line(string name, float y, float size, Color color, TextStyle style) {
            var t = BbangUI.Text(_dial, "", size, color, style, TextAlignmentOptions.Center, name);
            BbangUI.Place(t.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, y), new Vector2(300f, size + 8f));
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }
        _dialPhase = Line("Phase", -28f, BbangTheme.TextS, BbangTheme.Graphite, TextStyle.Bold);
        var dayRow = BbangUI.Rect("Day Row", _dial);
        BbangUI.Place(dayRow, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, -62f), new Vector2(0f, 34f));
        BbangUI.HStack(dayRow, BbangTheme.S2, null, TextAnchor.MiddleCenter);
        BbangUI.Fit(dayRow, true, false);
        _dialDay = BbangUI.Text(dayRow, "", BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold);
        _dialDay.textWrappingMode = TextWrappingModes.NoWrap;
        _dialWeather = BbangUI.Icon(dayRow, "sun", 26f, BbangTheme.InkSoft);
        _dialTime = Line("Time", -106f, BbangTheme.TextXL + 4f, BbangTheme.Ink, TextStyle.Display);
    }

    /// <summary>시계 원판 채우기. ring = 0(아침) ~ 1(한밤), night = 달 표시.</summary>
    private void SetDial(string phase, string day, string weatherIcon, string time, float ring, bool night, string tip) {
        if (_dial == null) return;
        _dialPhase.text = phase;
        _dialDay.text = day;
        _dialWeather.gameObject.SetActive(!string.IsNullOrEmpty(weatherIcon));
        if (!string.IsNullOrEmpty(weatherIcon)) _dialWeather.sprite = BbangTheme.Icon(weatherIcon);
        _dialTime.text = time;
        ring = Mathf.Clamp01(ring);
        _dialRing.fillAmount = ring * .5f;
        float a = Mathf.PI + ring * Mathf.PI;
        _dialMarker.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * DialRingRadius;
        _dialMarkerIcon.sprite = BbangTheme.Icon(night ? "moon" : "sun");
        if (_dialTip != null) _dialTip.Text = tip;
    }

    // ── 낮 탐험 HUD ─────────────────────────────────────────────────
    private RectTransform _explore;
    private TextMeshProUGUI _areaLabel, _bagLabel, _banner, _bannerSub;
    private Image _health, _stamina, _staminaIcon, _lantern;
    private RectTransform _lanternRow;
    private Image _lanternIcon;
    private RectTransform _bountyCard, _bountyRows, _bagSlots, _bagRoot, _bannerRoot, _statusMoney;
    private readonly Image[] _zoneIcons = new Image[2];
    private CanvasGroup _bannerGroup;
    private float _bannerUntil;
    private readonly List<(Image frame, Image icon, TextMeshProUGUI count)> _slots = new();
    private RawImage _minimap;
    private RectTransform _minimapMarkers;
    private BbangDayWorld _world;
    private bool _worldHooked, _dayBannerShown;
    private float _miniAt;
    private Texture2D _miniTexture;
    private Color32[] _miniPixels;
    private const int MiniSize = 192;
    private const float MiniUnitsPerPixel = .3f;
    private const float MapSize = 300f;
    private int _bountySignature = -1;
    private GameState _observedTimeState = GameState.Day;
    private BbangZones.Zone _shownZone;

    private void BuildExplorationHud() {
        _explore = BbangUI.Stretch(BbangUI.Rect("Exploration HUD", _hudLayer));

        // ── 왼쪽 위: 체력 · 기력 · 돈 (나무 틀 상자) ──
        var left = BbangUI.Rect("Left Column", _explore);
        BbangUI.Place(left, new Vector2(0, 1), new Vector2(0, 1), new Vector2(Edge, -Edge), new Vector2(480, 0));
        BbangUI.VStack(left, BbangTheme.S4, BbangUI.Pad(0, 0, 0, 8), TextAnchor.UpperLeft, false);
        BbangUI.Fit(left, false, true);
        var status = BbangUI.Card(left, "Status", false, 6f);
        BbangUI.VStack(status, BbangTheme.S2, BbangUI.Pad(FrameInset + 6, FrameInset + 6, FrameInset + 2, FrameInset), TextAnchor.UpperLeft);
        var hpRow = BbangUI.Rect("Health", status.transform);
        BbangUI.HStack(hpRow, BbangTheme.S3, null, TextAnchor.MiddleLeft);
        var heart = BbangUI.Icon(hpRow, "heart", 36f, BbangTheme.Hex(0xD8432C));
        BbangTip.Attach(heart, "체력");
        _health = BbangUI.Bar(hpRow, 348f, 30f, BbangTheme.Hex(0xE8563A), BbangTheme.Ink, out _);
        var stRow = BbangUI.Rect("Stamina", status.transform);
        BbangUI.HStack(stRow, BbangTheme.S3, null, TextAnchor.MiddleLeft);
        _staminaIcon = BbangUI.Icon(stRow, "run", 36f, BbangTheme.InkSoft);
        BbangTip.Attach(_staminaIcon, "기력(달리기)");
        _stamina = BbangUI.Bar(stRow, 348f, 18f, BbangTheme.Hex(0xF2C45A), BbangTheme.Ink, out _);
        _statusMoney = MoneyCounter(status.transform);
        // 해질녘부터 보이는 등불
        _lanternRow = BbangUI.Rect("Lantern", status.transform);
        BbangUI.HStack(_lanternRow, BbangTheme.S3, null, TextAnchor.MiddleLeft);
        _lanternIcon = BbangUI.Icon(_lanternRow, "lantern", 36f, BbangTheme.InkSoft);
        _lantern = BbangUI.Bar(_lanternRow, 300f, 18f, BbangTheme.Hex(0xFFD27A), BbangTheme.Ink, out _);
        BbangTip.Attach(_lanternRow.gameObject.AddComponent<Image>(), "등불(F)");
        BbangMonochrome.Apply(_lanternRow.GetComponent<Image>());
        _lanternRow.GetComponent<Image>().color = BbangTheme.Clear;

        // ── 주문서: 압정으로 꽂은 쪽지 ──
        var bounty = BbangUI.Image(left, BbangTheme.Note, Color.white, "Bounties");
        bounty.raycastTarget = true;
        BbangUI.AddShadow(bounty, 5f, .8f);
        _bountyCard = bounty.rectTransform;
        BbangUI.VStack(bounty, BbangTheme.S2, BbangUI.Pad(BbangTheme.S6, BbangTheme.S6, BbangTheme.S6, BbangTheme.S5));
        BbangUI.Size(bounty, 330, -1, 330);
        var pin = BbangUI.Image(bounty.transform, BbangTheme.Pin, Color.white, "Pin");
        pin.type = Image.Type.Simple;
        BbangUI.GetOrAdd<LayoutElement>(pin.gameObject).ignoreLayout = true;
        BbangUI.Place(pin.rectTransform, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0f, -4f), new Vector2(21f, 27f));
        var headRow = BbangUI.Rect("Head", bounty.transform);
        BbangUI.HStack(headRow, BbangTheme.S2, null, TextAnchor.MiddleLeft);
        BbangUI.Icon(headRow, "scroll", 24f, BbangTheme.Graphite);
        var head = BbangUI.Text(headRow, "오늘의 주문서", BbangTheme.TextS, BbangTheme.Graphite, TextStyle.Bold);
        head.textWrappingMode = TextWrappingModes.NoWrap;
        BbangUI.Divider(bounty.transform, BbangTheme.Ink.WithAlpha(.5f));
        BbangTip.Attach(bounty, "주문서");
        _bountyRows = BbangUI.Rect("Rows", bounty.transform);
        BbangUI.VStack(_bountyRows, BbangTheme.S2);

        // ── 오른쪽 위: 미니맵(나무 액자) → 지금 있는 곳 이름판 → 그림 단추 ──
        var map = BbangUI.Rect("Minimap", _explore);
        BbangUI.Place(map, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Edge, -Edge), new Vector2(MapSize, MapSize));
        var mapShadow = BbangUI.Image(map, BbangTheme.FramePlain, Color.white, "Map Shadow");
        BbangUI.Stretch(mapShadow.rectTransform);
        BbangUI.AddShadow(mapShadow, 6f);
        var clip = BbangUI.Stretch(BbangUI.Rect("Map Clip", map), FrameInset - 6, FrameInset - 6, FrameInset - 6, FrameInset - 6);
        clip.gameObject.AddComponent<RectMask2D>();
        var mapRt = BbangUI.Stretch(BbangUI.Rect("Map", clip));
        _minimap = mapRt.gameObject.AddComponent<RawImage>();
        BbangMonochrome.Apply(_minimap);
        _minimap.raycastTarget = false;
        _minimapMarkers = BbangUI.Stretch(BbangUI.Rect("Markers", clip), 4, 4, 4, 4);
        var mapFrame = BbangUI.Image(map, BbangTheme.FramePlain, Color.white, "Map Frame");
        mapFrame.fillCenter = false;
        BbangUI.Stretch(mapFrame.rectTransform);
        mapShadow.raycastTarget = true;
        BbangTip.Attach(mapShadow, "큰 지도(M)");
        // 9차: 수첩(Tab) · 메뉴(Esc) 단추처럼 미니맵 오른쪽 아래에도 M 키 딱지.
        var mapKey = BbangUI.KeyCap(map, "M", Mathf.Round(BbangTheme.ControlHeight * .5f));
        mapKey.anchorMin = mapKey.anchorMax = new Vector2(1f, 0f);
        mapKey.pivot = new Vector2(.75f, .35f);
        mapKey.anchoredPosition = new Vector2(-6f, 6f);
        BbangUI.Fit(mapKey, true, true);

        var place = BbangUI.Image(_explore, BbangTheme.Chip, Color.white, "Place Plate");
        BbangUI.AddShadow(place, 4f, .8f);
        BbangUI.Place(place.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Edge, -Edge - MapSize - BbangTheme.S4), new Vector2(MapSize, 54f));
        BbangUI.HStack(place, BbangTheme.S2, BbangUI.Pad(BbangTheme.S4, BbangTheme.S4, 0, 3), TextAnchor.MiddleLeft);
        BbangUI.Icon(place.transform, "pin", 24f, BbangTheme.PaperShade);
        _areaLabel = BbangUI.Text(place.transform, "", BbangTheme.TextS, BbangTheme.Paper, TextStyle.Bold);
        _areaLabel.textWrappingMode = TextWrappingModes.NoWrap;
        _areaLabel.overflowMode = TextOverflowModes.Ellipsis;
        BbangUI.Size(_areaLabel, -1, -1, -1, -1, 1);
        // 이 구역 특산품 두 가지(그림만, 이름은 마우스를 올리면)
        for (int i = 0; i < 2; i++) {
            var slot = BbangUI.Image(place.transform, BbangTheme.Slot, Color.white, "Specialty");
            BbangUI.Size(slot, 36, 36, 36, 36);
            var icon = BbangUI.Image(slot.transform, null, Color.white, "Item");
            icon.preserveAspect = true;
            BbangUI.Stretch(icon.rectTransform, 5, 5, 5, 5);
            _zoneIcons[i] = icon;
            slot.raycastTarget = true;
            BbangTip.Attach(slot, "");
        }

        // ── 아래: 가방(나무 틀 도구 막대) + 틀 윗변에 걸친 이름표(칸 수) ──
        var bagFrame = BbangUI.Card(_explore, "Bag", false, 6f);
        _bagRoot = bagFrame.rectTransform;
        BbangUI.Place(bagFrame.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, Edge), Vector2.zero);
        BbangUI.HStack(bagFrame, 0, BbangUI.Pad(FrameInset - 3, FrameInset - 3, FrameInset - 3, FrameInset - 3), TextAnchor.MiddleCenter);
        BbangUI.Fit(bagFrame, true, true);
        _bagSlots = BbangUI.Rect("Slots", bagFrame.transform);
        BbangUI.HStack(_bagSlots, 6f, null, TextAnchor.MiddleCenter);
        var bagHead = BbangUI.Image(bagFrame.transform, BbangTheme.Chip, Color.white, "Bag Label");
        BbangUI.GetOrAdd<LayoutElement>(bagHead.gameObject).ignoreLayout = true;
        BbangUI.HStack(bagHead, BbangTheme.S2, BbangUI.Pad(BbangTheme.S3, BbangTheme.S4, BbangTheme.S1, BbangTheme.S1 + 2), TextAnchor.MiddleCenter);
        BbangUI.Fit(bagHead, true, true);
        var brt = bagHead.rectTransform;
        brt.anchorMin = brt.anchorMax = new Vector2(0f, 1f);
        brt.pivot = new Vector2(0f, .5f);
        brt.anchoredPosition = new Vector2(BbangTheme.S5, 2f);
        BbangUI.Icon(bagHead.transform, "bag", 22f, BbangTheme.PaperShade);
        _bagLabel = BbangUI.Text(bagHead.transform, "0/0", BbangTheme.TextS, BbangTheme.Paper, TextStyle.Bold);
        _bagLabel.textWrappingMode = TextWrappingModes.NoWrap;

        // 8차: 오른쪽 아래 조작 안내 줄(WASD · Shift · E · LMB · F)은 뺐습니다. 조작은 튜토리얼과 수첩 › 조작에서 익힙니다.

        // ── 알림 띠(날 시작 · 새 장소 · 밤): 짙은 나무 명판 ──
        _bannerRoot = BbangUI.Rect("Banner", _explore);
        BbangUI.Place(_bannerRoot, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -236), new Vector2(0, 0));
        var plate = _bannerRoot.gameObject.AddComponent<Image>();
        BbangMonochrome.Apply(plate);
        plate.sprite = BbangTheme.Chip;
        plate.type = BbangTheme.TypeFor(plate.sprite);
        plate.raycastTarget = false;
        BbangUI.AddShadow(plate, 6f);
        BbangUI.VStack(_bannerRoot, 0f, BbangUI.Pad(BbangTheme.S7, BbangTheme.S7, BbangTheme.S4, BbangTheme.S5), TextAnchor.UpperCenter);
        BbangUI.Fit(_bannerRoot, true, true);
        _banner = BbangUI.Text(_bannerRoot, "", BbangTheme.TextXL, BbangTheme.Paper, TextStyle.Display, TextAlignmentOptions.Center);
        _banner.textWrappingMode = TextWrappingModes.NoWrap;
        _bannerSub = BbangUI.Text(_bannerRoot, "", BbangTheme.TextS, BbangTheme.PaperShade, TextStyle.Bold, TextAlignmentOptions.Center);
        BbangUI.Size(_bannerSub, -1, -1, -1, -1);
        _bannerGroup = _bannerRoot.gameObject.AddComponent<CanvasGroup>();
        _bannerGroup.alpha = 0f;
        BuildRegionTitle();
    }

    // ── 큰 지역 진입 타이틀: 양피지 두루마리가 좌우로 펼쳐지며 이름이 나타납니다 ──
    // (7차) 예전 흰 글씨 + 먹 띠는 설원 · 화산 바닥에 묻혀 안 보였어요. 이제 밝은 종이 위 짙은 글씨라 어디서나 읽힙니다.
    private RectTransform _regionRoot, _regionScroll, _regionTexts;
    private CanvasGroup _regionGroup, _regionTextGroup;
    private TextMeshProUGUI _regionTitle, _regionSub;
    private Image _regionIcon;
    private float _regionAt = -99f, _regionWidth = 760f;
    private WorldRegion _shownRegion, _pendingRegion;
    private bool _regionKnown;
    private float _pendingSince;
    private readonly Dictionary<WorldRegion, float> _regionShownAt = new();
    private const float RegionHold = 3.6f;

    private void BuildRegionTitle() {
        _regionRoot = BbangUI.Rect("Region Title", _explore);
        BbangUI.Place(_regionRoot, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -226f), new Vector2(1200f, 138f));
        _regionGroup = _regionRoot.gameObject.AddComponent<CanvasGroup>();
        _regionGroup.alpha = 0f;
        _regionGroup.blocksRaycasts = false;
        var scroll = BbangUI.Image(_regionRoot, BbangTheme.Scroll, Color.white, "Scroll");
        _regionScroll = scroll.rectTransform;
        BbangUI.Place(_regionScroll, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(_regionWidth, 138f));
        BbangUI.AddShadow(scroll, 6f);
        _regionTexts = BbangUI.Rect("Texts", _regionRoot);
        BbangUI.Place(_regionTexts, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1000f, 120f));
        _regionTextGroup = _regionTexts.gameObject.AddComponent<CanvasGroup>();
        // 9차: 지역 이름은 두루마리 종이 띠의 한가운데(가로 · 세로)에. 글자 모양 기준으로 세로 가운데를 맞추고(GeoAligned),
        // 지역 그림은 가운데 맞춤에 끼지 않게 이름 왼쪽에 따로 붙입니다.
        _regionTitle = BbangUI.Text(_regionTexts, "", 64f, BbangTheme.Ink, TextStyle.Display, TextAlignmentOptions.CenterGeoAligned);
        _regionTitle.textWrappingMode = TextWrappingModes.NoWrap;
        BbangUI.Stretch(_regionTitle.rectTransform);
        _regionIcon = BbangUI.Icon(_regionTexts, "volcano", 48f, BbangTheme.InkSoft);
        BbangUI.Place(_regionIcon.rectTransform, new Vector2(.5f, .5f), new Vector2(1f, .5f), Vector2.zero, new Vector2(48f, 48f));
        _regionSub = BbangUI.Text(_regionTexts, "", BbangTheme.TextS, BbangTheme.Graphite, TextStyle.Bold, TextAlignmentOptions.Center);
        _regionSub.textWrappingMode = TextWrappingModes.NoWrap;
        BbangUI.Place(_regionSub.rectTransform, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -84f), new Vector2(1000f, 30f));
    }

    /// <summary>화산 · 정글 같은 큰 지역에 들어서면 지역 이름을 두루마리에 크게 띄웁니다.</summary>
    public void ShowRegionTitle(WorldRegion region) {
        if (_regionRoot == null) return;
        _regionTitle.text = BbangRegions.Title(region);
        // 8차: 지역 이름 아래 설명 한 줄은 뺐습니다(이름만).
        _regionSub.text = "";
        _regionIcon.sprite = BbangTheme.Icon(BbangRegions.Icon(region));
        // 제목 · 부제 중 긴 쪽에 맞춰 두루마리 폭을 정합니다(말린 끝 두 개 + 여백).
        float nameWidth = _regionTitle.GetPreferredValues(_regionTitle.text).x;
        _regionIcon.rectTransform.anchoredPosition = new Vector2(-nameWidth * .5f - BbangTheme.S4, 0f);
        // 이름이 가운데라 그림이 붙은 왼쪽만큼 오른쪽에도 여백을 줍니다(말린 끝 두 개 + 여백).
        _regionWidth = Mathf.Clamp(nameWidth + (48f + BbangTheme.S4) * 2f + 160f, 520f, 1100f);
        _regionAt = Time.unscaledTime;
        BbangSfx.Play("page", .9f);
    }

    private void UpdateRegionTitle() {
        if (_regionRoot == null) return;
        float age = Time.unscaledTime - _regionAt;
        float open = Mathf.Clamp01(age / .5f), vanish = Mathf.Clamp01((RegionHold - age) / .6f);
        _regionGroup.alpha = age < 0f ? 0f : Mathf.Min(Mathf.Clamp01(age / .12f), vanish);
        if (_regionGroup.alpha > 0f) {
            // 말린 두루마리가 좌우로 펼쳐지고(0.5초), 다 펴지면 글자가 떠오릅니다.
            float ease = 1f - Mathf.Pow(1f - open, 3f);
            _regionScroll.sizeDelta = new Vector2(Mathf.Lerp(80f, _regionWidth, ease), 138f);
            _regionTextGroup.alpha = Mathf.Clamp01((age - .35f) / .3f);
            _regionTexts.anchoredPosition = new Vector2(0f, (1f - _regionTextGroup.alpha) * -6f);
        }
        if (_world == null || !_world.Ready || !Game.IsGameStarted || Game.Phase != DailyPhase.Exploration) return;
        var region = _world.RegionAt(_world.PlayerCell);
        if (!_regionKnown || region != _pendingRegion) {
            _pendingRegion = region;
            _pendingSince = Time.unscaledTime;
            if (!_regionKnown) { _regionKnown = true; _shownRegion = region; }
            return;
        }
        // 경계에서 들락날락해도 번쩍이지 않게 잠깐 머문 뒤에만, 같은 지역은 한동안 다시 띄우지 않습니다.
        if (region == _shownRegion || Time.unscaledTime - _pendingSince < .6f || _page != "" || _transitionBusy) return;
        _shownRegion = region;
        if (_regionShownAt.TryGetValue(region, out float at) && Time.unscaledTime - at < 30f) return;
        _regionShownAt[region] = Time.unscaledTime;
        ShowRegionTitle(region);
    }

    public void Banner(string title, string subtitle, float seconds = 3.2f) {
        _banner.text = title;
        _bannerSub.text = subtitle ?? "";
        _bannerSub.gameObject.SetActive(!string.IsNullOrEmpty(subtitle));
        _bannerUntil = Time.unscaledTime + seconds;
        _bannerRoot.localScale = Vector3.one * 1.25f;
    }

    private void HookWorld() {
        if (_worldHooked) return;
        _world = BbangDayWorld.Instance;
        if (_world == null || !_world.Ready) return;
        _worldHooked = true;
        _world.LandmarkDiscovered += mark => {
            Banner(mark.Name, mark.Reward > 0 ? $"+{mark.Reward:N0}원" : null, 2.2f);
        };
        _miniTexture = new Texture2D(MiniSize, MiniSize, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        _miniPixels = new Color32[MiniSize * MiniSize];
        _minimap.texture = _miniTexture;
        if (!_dayBannerShown && Game.IsGameStarted && Game.Phase == DailyPhase.Exploration) {
            _dayBannerShown = true;
            var mod = _world.Modifier;
            Banner($"{Game.Date}일차 아침", mod != null ? mod.Title : null, 2.6f);
        }
    }

    private void RefreshExploration() {
        HookWorld();
        int hour = Game.CurrentHour;
        int minute = Game.CurrentMinute / 10 * 10;
        string phase = Game.CurrentGameState switch {
            GameState.NightStage1 => "밤 1단계",
            GameState.NightStage2 => "밤 2단계",
            GameState.NightStage3 => "밤 3단계 · 자정",
            _ => Game.GameTime >= Game.DuskMinutes ? "해질녘" : hour < 12 ? "낮 · 오전" : "낮 · 오후"
        };
        var mod = _world != null ? _world.Modifier : BbangRunState.ModifierFor(Game.Date);
        // 고리: 낮은 0 ~ .75, 밤 세 단계가 나머지 .25를 채웁니다.
        float ring = Game.CurrentGameState switch {
            GameState.NightStage1 => .8f,
            GameState.NightStage2 => .9f,
            GameState.NightStage3 => 1f,
            _ => Game.DayProgress01 * .75f
        };
        SetDial(phase, $"{Game.Date}일차 · {(mod != null ? mod.Title : "맑은 날")}", mod != null ? mod.Icon : "sun",
            $"{hour:00}:{minute:00}", ring, Game.IsNight, mod != null ? mod.Description : "");
        // 해질녘 · 밤에는 시각이 천천히 깜빡여 서두르라고 알립니다.
        bool late = Game.IsNight || Game.Dusk01 > 0f;
        _dialTime.color = late ? Color.Lerp(BbangTheme.Ink, BbangTheme.Stamp, .5f + .5f * Mathf.Sin(Time.unscaledTime * 3f)) : BbangTheme.Ink;

        var player = _dayPlayer != null ? _dayPlayer : (_dayPlayer = FindFirstObjectByType<Key._01.Scripts.Player.Player>());
        if (player != null && player.HealthCompo != null)
            _health.fillAmount = player.HealthCompo.CurrentHealth / (float)Mathf.Max(1, player.HealthCompo.MaxHealth);
        if (player != null && player.MovementCompo != null) {
            var move = player.MovementCompo;
            _stamina.fillAmount = move.Stamina01;
            _stamina.color = move.Exhausted ? BbangTheme.Pencil : BbangTheme.Hex(0xF2C45A);
            _staminaIcon.color = move.Exhausted ? BbangTheme.Pencil : BbangTheme.InkSoft;
        }
        var night = Bbang.World.BbangNightfall.Instance;
        bool showLantern = night != null && (Game.IsNight || Game.Dusk01 > 0f);
        _lanternRow.gameObject.SetActive(showLantern);
        if (showLantern) {
            _lantern.fillAmount = 1f - night.FlashCooldown01;
            _lanternIcon.color = night.FlashReady ? BbangTheme.InkSoft : BbangTheme.Pencil;
        }
        if (_observedTimeState != Game.CurrentGameState) {
            var previous = _observedTimeState;
            _observedTimeState = Game.CurrentGameState;
            if (previous == GameState.Day && Game.CurrentGameState == GameState.NightStage1) {
                Banner("밤이 됐어요", null, 2.6f);
                BbangSfx.Play("warn");
            }
            else if (Game.CurrentGameState == GameState.NightStage2) Banner("깊은 밤", null, 2.2f);
            else if (Game.CurrentGameState == GameState.NightStage3) Banner("자정", null, 2.2f);
        }
        RefreshBounties();
        RefreshBag();
    }

    /// <summary>지금 서 있는 구역 이름 · 특산품 두 가지(미니맵 아래 이름판).</summary>
    private void RefreshPlace() {
        _areaLabel.text = _world.AreaLabel(_world.PlayerCell);
        var zone = _world.ZoneHere;
        if (zone == _shownZone) return;
        _shownZone = zone;
        var items = new[] { zone?.Main, zone?.Second };
        for (int i = 0; i < 2; i++) {
            var slot = _zoneIcons[i].transform.parent.gameObject;
            slot.SetActive(items[i] != null && items[i].Icon != null);
            if (items[i] == null) continue;
            _zoneIcons[i].sprite = items[i].Icon;
            var tip = slot.GetComponent<BbangTip>();
            if (tip != null) tip.Text = $"이 근처 특산품: {items[i].DisplayName}";
        }
    }

    private void RefreshBounties() {
        var bounties = BbangRunState.TodayBounties;
        // 날짜 · 재료가 바뀌어도 다시 그리도록 서명에 함께 넣습니다(개수만 보면 다음 날 주문서가 안 바뀌어 보여요).
        int signature = unchecked(bounties.Count * 1000 + BbangRunState.TodayBountyDate * 7919);
        foreach (var b in bounties)
            signature = unchecked(signature * 31 + BbangRunState.BountyProgress(b, Game.Inventory) * 7 + (b.Claimed ? 3 : 0)
                                  + (b.Item != null ? b.Item.GetInstanceID() : 0) + b.Count * 101);
        _bountyCard.gameObject.SetActive(bounties.Count > 0);
        if (signature == _bountySignature) return;
        _bountySignature = signature;
        BbangUI.Clear(_bountyRows);
        foreach (var b in bounties) {
            int have = BbangRunState.BountyProgress(b, Game.Inventory);
            bool done = have >= b.Count;
            var row = BbangUI.Rect("Bounty", _bountyRows);
            BbangUI.HStack(row, BbangTheme.S3, null, TextAnchor.MiddleLeft);
            if (b.Item != null && b.Item.Icon != null) BbangUI.Sprite(row, b.Item.Icon, 34f);
            // 재료 이름 대신 그림 + 개수만 둡니다(이름은 마우스를 올리면).
            var name = BbangUI.Text(row, $"{have}/{b.Count}", BbangTheme.TextM, done ? BbangTheme.Stamp : BbangTheme.Ink, TextStyle.Bold);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            BbangUI.Size(name, -1, -1, -1, -1, 1);
            BbangUI.Icon(row, "coin", 20f, done ? BbangTheme.Stamp : BbangTheme.Graphite);
            var reward = BbangUI.Text(row, $"{b.Reward:N0}", BbangTheme.TextS, done ? BbangTheme.Stamp : BbangTheme.Graphite, TextStyle.Bold, TextAlignmentOptions.Right);
            reward.textWrappingMode = TextWrappingModes.NoWrap;
            var rowHit = row.gameObject.AddComponent<Image>();
            BbangMonochrome.Apply(rowHit);
            rowHit.color = BbangTheme.Clear;
            BbangTip.Attach(rowHit, (b.Item != null ? b.Item.DisplayName : "재료") + $" {b.Count}개");
            if (done) BbangUI.Icon(row, "check", 22f, BbangTheme.Stamp);
        }
    }

    private int _bagSignature = -1;

    private void RefreshBag() {
        var inventory = Game.Inventory;
        int capacity = Mathf.Max(1, inventory.MaxInventorySize);
        int signature = capacity * 7919;
        foreach (var pair in inventory.InventoryDict) signature += (pair.Key != null ? pair.Key.itemID * 31 : 0) + pair.Value * 997;
        if (signature == _bagSignature) return;
        bool grew = _bagSignature >= 0;
        _bagSignature = signature;
        while (_slots.Count < capacity) {
            var frame = BbangUI.Image(_bagSlots, BbangTheme.Slot, Color.white, "Slot");
            BbangUI.Size(frame, 84, 84, 84, 84);
            var icon = BbangUI.Image(frame.transform, null, Color.white, "Item");
            icon.preserveAspect = true;
            BbangUI.Place(icon.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 3), new Vector2(58, 58));
            // 개수: 오른쪽 아래 흰 숫자 + 짙은 테(스타듀밸리 도구 막대처럼)
            var count = BbangUI.Text(frame.transform, "", BbangTheme.TextM, BbangTheme.Paper, TextStyle.Display, TextAlignmentOptions.BottomRight);
            BbangUI.Stretch(count.rectTransform, 6, 5, 9, 4);
            count.outlineColor = BbangTheme.Ink;
            count.outlineWidth = .28f;
            _slots.Add((frame, icon, count));
        }
        var entries = inventory.InventoryDict.Where(p => p.Key != null).ToList();
        int stack = Mathf.Max(1, inventory.MaxStackSize);
        var perSlot = new List<(ItemSO item, int count)>();
        foreach (var pair in entries) {
            int left = pair.Value;
            while (left > 0) { int n = Mathf.Min(stack, left); perSlot.Add((pair.Key, n)); left -= n; }
        }
        // 가방이 커지면(상인 확장) 칸을 조금 작게 그립니다. 9차: 기본 9칸 · 최대 21칸이라 한 줄이 화면을 넘지 않게 단계를 더 둠.
        float slotSize = capacity > 18 ? 52f : capacity > 15 ? 56f : capacity > 12 ? 60f : capacity > 10 ? 66f : capacity > 8 ? 74f : 84f;
        for (int i = 0; i < _slots.Count; i++) {
            var slot = _slots[i];
            BbangUI.Size(slot.frame, slotSize, slotSize, slotSize, slotSize);
            slot.icon.rectTransform.sizeDelta = Vector2.one * (slotSize * .69f);
            slot.count.fontSize = slotSize >= 66f ? BbangTheme.TextM : BbangTheme.TextS;
            slot.frame.gameObject.SetActive(i < capacity);
            bool filled = i < perSlot.Count;
            slot.icon.enabled = filled && perSlot[i].item.Icon != null;
            slot.icon.sprite = filled ? perSlot[i].item.Icon : null;
            slot.count.text = filled && perSlot[i].count > 1 ? perSlot[i].count.ToString() : "";
            slot.frame.color = Color.white;
        }
        _bagLabel.text = $"{Mathf.Min(perSlot.Count, capacity)}/{capacity}";
        if (grew) _bagPunch = 1f;
    }

    private float _bagPunch;

    private void UpdateExplorationLive() {
        _moneyPunch = Mathf.MoveTowards(_moneyPunch, 0f, Time.unscaledDeltaTime * 4f);
        foreach (var (root, _) in _moneyCounters) root.localScale = Vector3.one * (1f + _moneyPunch * .08f);
        if (_bagSlots != null) {
            _bagPunch = Mathf.MoveTowards(_bagPunch, 0f, Time.unscaledDeltaTime * 4f);
            _bagSlots.localScale = Vector3.one * (1f + _bagPunch * .06f);
        }
        if (_bannerGroup != null) {
            // 장면 전환 막이 걷히기 전에는 배너 시간이 흐르지 않게 합니다(아침 배너를 놓치지 않도록).
            // 지역 두루마리가 떠 있는 동안에도 같은 자리라 기다렸다가 이어서 띄웁니다.
            bool regionUp = _regionGroup != null && _regionGroup.alpha > .01f;
            if ((_transitionBusy || regionUp) && _bannerUntil > Time.unscaledTime) _bannerUntil += Time.unscaledDeltaTime;
            if (regionUp) _bannerGroup.alpha = 0f;
            float target = Time.unscaledTime < _bannerUntil ? 1f : 0f;
            _bannerGroup.alpha = Mathf.MoveTowards(_bannerGroup.alpha, target, Time.unscaledDeltaTime * (target > 0 ? 5f : 1.5f));
            _bannerRoot.localScale = Vector3.one * Mathf.MoveTowards(_bannerRoot.localScale.x, 1f, Time.unscaledDeltaTime * 1.6f);
        }
        if (_explore == null || !_explore.gameObject.activeInHierarchy || _world == null || !_world.Ready) return;
        UpdateRegionTitle();
        if (Time.unscaledTime >= _miniAt) {
            _miniAt = Time.unscaledTime + .2f;
            RenderMinimap();
            RefreshPlace();
        }
    }

    // ── 지도 그리기 ─────────────────────────────────────────────────
    private static readonly Color32 MapOutside = new(24, 22, 20, 255);
    private static readonly Color32 MapFog = new(34, 32, 29, 255);
    private static readonly Color32 MapFogLine = new(48, 45, 41, 255);

    private static Color32 BiomeColor(Biome biome, int px, int py) {
        switch (biome) {
            case Biome.Plaza:
            case Biome.Road: return new Color32(244, 239, 229, 255);
            case Biome.Meadow: return new Color32(226, 219, 204, 255);
            case Biome.Flowers: return ((px * 3 + py * 5) % 7 == 0) ? new Color32(160, 152, 138, 255) : new Color32(219, 211, 195, 255);
            case Biome.Orchard: return ((px % 4 == 0) && (py % 4 == 0)) ? new Color32(96, 90, 82, 255) : new Color32(206, 197, 180, 255);
            case Biome.Farm: return (py % 3 == 0) ? new Color32(120, 112, 100, 255) : new Color32(184, 174, 157, 255);
            case Biome.FarmPath: return new Color32(214, 206, 191, 255);
            case Biome.Forest: return ((px + py * 3) % 5 == 0) ? new Color32(76, 71, 64, 255) : new Color32(136, 128, 116, 255);
            case Biome.Water: return ((px + (py / 2) * 2) % 6 == 0) ? new Color32(150, 144, 134, 255) : new Color32(92, 87, 80, 255);
            // 바깥 지역: 흑백 지도라 무늬로 구분합니다(재 = 점, 용암 = 굵은 물결, 정글 = 촘촘한 점, 늪 = 가로줄, 눈 = 흰 바탕, 얼음 = 빗금, 수정 = 격자).
            case Biome.Ash: return ((px * 7 + py * 3) % 9 == 0) ? new Color32(90, 85, 78, 255) : new Color32(150, 143, 132, 255);
            case Biome.Lava: return (((px + py * 2) / 2) % 4 == 0) ? new Color32(210, 204, 192, 255) : new Color32(40, 37, 34, 255);
            case Biome.Basalt: return ((px + py) % 4 == 0) ? new Color32(96, 90, 82, 255) : new Color32(70, 66, 60, 255);
            case Biome.Jungle: return ((px % 2 == 0) && (py % 2 == 0)) ? new Color32(62, 58, 52, 255) : new Color32(112, 105, 95, 255);
            case Biome.Swamp: return (py % 3 == 0) ? new Color32(88, 83, 76, 255) : new Color32(142, 135, 124, 255);
            case Biome.Bog: return (py % 3 == 0 && px % 4 < 2) ? new Color32(130, 124, 114, 255) : new Color32(72, 68, 62, 255);
            case Biome.Snow: return ((px * 5 + py * 3) % 11 == 0) ? new Color32(214, 209, 199, 255) : new Color32(250, 247, 240, 255);
            case Biome.Ice: return ((px + py) % 5 == 0) ? new Color32(176, 170, 160, 255) : new Color32(232, 227, 217, 255);
            case Biome.Crystal: return (px % 4 == 0 || py % 4 == 0) ? new Color32(130, 124, 114, 255) : new Color32(204, 197, 184, 255);
            default: return new Color32(58, 54, 50, 255);
        }
    }

    private Color32 SampleMap(Vector3 world, int px, int py) {
        var cell = _world.WorldToCell(world);
        var data = _world.Data;
        if (!data.Contains(cell.x, cell.y)) return MapOutside;
        if (!_world.Fog.IsRevealed(cell.x, cell.y)) return ((px + py) % 6 == 0) ? MapFogLine : MapFog;
        return BiomeColor(data.At(cell), px, py);
    }

    private void RenderMinimap() {
        if (_miniTexture == null || _world.Player == null) return;
        Vector3 center = _world.Player.position;
        float half = MiniSize * .5f;
        for (int y = 0; y < MiniSize; y++)
        for (int x = 0; x < MiniSize; x++) {
            var world = center + new Vector3((x - half) * MiniUnitsPerPixel, (y - half) * MiniUnitsPerPixel, 0f);
            _miniPixels[y * MiniSize + x] = SampleMap(world, x, y);
        }
        _miniTexture.SetPixels32(_miniPixels);
        _miniTexture.Apply(false, false);
        PlaceMarkers(_minimapMarkers, center, MiniUnitsPerPixel * MiniSize, false);
    }

    private readonly Dictionary<RectTransform, List<Image>> _markerPools = new();

    private void PlaceMarkers(RectTransform layer, Vector3 center, float spanWorld, bool full) {
        if (!_markerPools.TryGetValue(layer, out var pool)) _markerPools[layer] = pool = new List<Image>();
        int used = 0;
        float w = layer.rect.width, h = layer.rect.height;
        float spanY = full ? spanWorld * h / Mathf.Max(1f, w) : spanWorld;
        void Marker(Vector3 world, string icon, Color color, float size, bool clampToEdge) {
            var local = new Vector2((world.x - center.x) / spanWorld * w, (world.y - center.y) / spanY * h);
            bool outside = Mathf.Abs(local.x) > w * .5f - 8f || Mathf.Abs(local.y) > h * .5f - 8f;
            if (outside && !clampToEdge) return;
            local.x = Mathf.Clamp(local.x, -w * .5f + 10f, w * .5f - 10f);
            local.y = Mathf.Clamp(local.y, -h * .5f + 10f, h * .5f - 10f);
            Image image;
            if (used < pool.Count) image = pool[used];
            else {
                image = BbangUI.Image(layer, BbangTheme.Icon(icon), color, "Marker");
                image.type = Image.Type.Simple;
                BbangUI.AddShadow(image, 2f);
                pool.Add(image);
            }
            used++;
            image.gameObject.SetActive(true);
            image.sprite = BbangTheme.Icon(icon);
            image.color = color;
            BbangUI.Place(image.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), local, new Vector2(size, size));
        }
        Marker(_world.HomePosition, "house", BbangTheme.Paper, full ? 30f : 24f, true);
        foreach (var landmark in _world.LandmarkObjects) {
            if (!landmark.Discovered) continue;
            Marker(landmark.transform.position, landmark.Mark.Kind == LandmarkKind.TaxiStop ? "taxi" : "star", BbangTheme.Paper, full ? 26f : 20f, false);
        }
        if (_world.Forage != null)
            foreach (var cell in _world.Forage.OpenCacheCells)
                if (_world.Fog.IsRevealed(cell.x, cell.y)) Marker(_world.CellSurface(cell), "chest", BbangTheme.Paper, full ? 22f : 18f, false);
        // 드러난 땅 위의 동물은 발자국으로 알려 줍니다(미니맵에서 사냥감을 찾는 재미).
        if (_world.Forage != null)
            foreach (var animal in _world.Forage.Animals) {
                if (animal == null || !animal.activeInHierarchy) continue;
                var cell = _world.WorldToCell(animal.transform.position);
                if (_world.Fog.IsRevealed(cell.x, cell.y)) Marker(animal.transform.position, "paw", BbangTheme.Pencil, full ? 18f : 16f, false);
            }
        if (_world.Nightfall != null)
            foreach (var shade in _world.Nightfall.Shades)
                if (shade != null) Marker(shade.transform.position, "shade", BbangTheme.Ink, full ? 20f : 16f, false);
        if (_world.Player != null) Marker(_world.Player.position, "dot", BbangTheme.Stamp, full ? 30f : 22f, true);
        for (int i = used; i < pool.Count; i++) pool[i].gameObject.SetActive(false);
    }
}
