using System.Collections.Generic;
using System.Linq;
using Bbang.FX;
using Bbang.UI;
using Bbang.World;
using Key._01.Scripts.Item;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class GameFlowHUD {
    private RectTransform _pageCard;
    private CanvasGroup _pageGroup;
    private float _pageT;
    private bool _contractSigned, _departing;
    private float _confirmOpenedAt;
    private string _bookTab = "recipes";
    private List<string> _deathLost = new();
    private GameObject _firstSelectable;
    private RectTransform _stampTarget;
    private bool _pageFitsScreen;
    private bool _confirmEmptyDay;

    // ── 페이지 전환 ─────────────────────────────────────────────────
    private void ToggleNotebook() {
        if (Game == null || !Game.IsGameStarted) return;
        if (_page == "book") ClosePage(); else ShowPage("book");
    }

    private void ClosePage() {
        if (Game == null) return;
        if (Game.IsGameStarted && Game.Phase == DailyPhase.Results) { ShowPage("results"); return; }
        if (Game.IsGameStarted && Game.Phase == DailyPhase.Ending) { ShowPage("ending"); return; }
        if (!Game.IsGameStarted) { ShowPage("title"); return; }
        _page = "";
        _dexItem = null;
        BbangUI.Clear(_modalLayer);
        _pageCard = null;
        EventSystem.current?.SetSelectedGameObject(null);
        Game.ResumeGame();
        _refreshAt = 0f;
    }

    private void ShowPage(string page, bool keepScroll = false) {
        if (Game == null || Game.Settings == null) return;
        bool reopened = _page == page;
        float scroll = 1f;
        if (keepScroll && reopened) {
            var existing = _modalLayer.GetComponentInChildren<ScrollRect>();
            if (existing != null) scroll = existing.verticalNormalizedPosition;
        }
        _page = page;
        if (page != "book") _dexItem = null;
        BbangUI.Clear(_modalLayer);
        _pageCard = null;
        _pageFitsScreen = false;
        _firstSelectable = null;
        Game.PauseGame();
        switch (page) {
            case "title": BuildTitle(); break;
            case "contract": BuildContract(); break;
            case "prepare": BuildPrepare(); break;
            case "shop": BuildShop(); break;
            case "research": BuildResearch(); break;
            case "book": BuildBook(); break;
            case "results": BuildResults(); break;
            case "ending": BuildEnding(); break;
            case "pause": BuildPause(); break;
            case "confirm": BuildConfirm(); break;
            case "death": BuildDeath(); break;
            case "map": BuildMap(); break;
            case "bagswap": BuildBagSwap(); break;
            case "story": BuildStory(); break;
            case "settings": BuildSettings(); break;
            case "realty": BuildRealty(); break;
            case "staff": BuildStaff(); break;
            case "gamble": BuildGamble(); break;
        }
        if (keepScroll && reopened) {
            var fresh = _modalLayer.GetComponentInChildren<ScrollRect>();
            if (fresh != null) { Canvas.ForceUpdateCanvases(); fresh.verticalNormalizedPosition = scroll; }
        }
        if (!reopened) {
            _pageT = 0f;
            if (page != "title") BbangSfx.Play("page");
        }
        else _pageT = 1f;
        if (_firstSelectable != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_firstSelectable);
        _refreshAt = 0f;
    }

    private void UpdatePageAnimation() {
        if (_pageCard == null || _pageGroup == null) return;
        _pageT = Mathf.Min(1f, _pageT + Time.unscaledDeltaTime * 6f);
        float ease = 1f - (1f - _pageT) * (1f - _pageT);
        _pageGroup.alpha = ease;
        // 내용이 많아 화면보다 커진 카드는 통째로 줄여 위아래가 잘리지 않게 합니다.
        float fit = 1f;
        float room = _modalLayer.rect.height - 48f, roomW = _modalLayer.rect.width - 48f;
        if (_pageFitsScreen) {
            if (room > 100f && _pageCard.rect.height > room) fit = room / _pageCard.rect.height;
            if (roomW > 100f && _pageCard.rect.width * fit > roomW) fit = roomW / _pageCard.rect.width;
        }
        _pageCard.localScale = Vector3.one * Mathf.Lerp(.94f, 1f, ease) * fit;
        if (_stampTarget != null) _stampTarget.localScale = Vector3.one * Mathf.MoveTowards(_stampTarget.localScale.x, 1f, Time.unscaledDeltaTime * 6f);
    }

    // ── 페이지 도우미 ───────────────────────────────────────────────
    private RectTransform Dim(float alpha) {
        var dim = BbangUI.Image(_modalLayer, BbangTheme.Square, BbangTheme.Ink.WithAlpha(alpha), "Dim");
        dim.raycastTarget = true;
        BbangUI.Stretch(dim.rectTransform);
        return dim.rectTransform;
    }

    private RectTransform Document(float width, string title, string subtitle = null, string icon = null, float tilt = 0f, float dim = .62f,
        (string icon, string text, string tip)[] facts = null) {
        Dim(dim);
        var card = BbangUI.Card(_modalLayer, "Document", false, 10f);
        _pageCard = card.rectTransform;
        _pageFitsScreen = true;
        BbangUI.Place(_pageCard, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(width, 0));
        // 나무 창은 반듯하게 둡니다(기울인 종이 느낌은 쓰지 않음).
        _pageCard.localRotation = Quaternion.identity;
        bool titled = !string.IsNullOrEmpty(title);
        BbangUI.VStack(card, BbangTheme.S4, BbangUI.Pad(BbangTheme.S7, BbangTheme.S7, titled ? 62 : BbangTheme.S6 + 4, BbangTheme.S6 + 4));
        BbangUI.Fit(card, false, true);
        _pageGroup = card.gameObject.AddComponent<CanvasGroup>();
        if (titled) {
            // 제목은 창 윗변에 걸친 나무 명판에 새깁니다.
            var plate = BbangUI.Image(card.transform, BbangTheme.Chip, Color.white, "Title Plate");
            BbangUI.GetOrAdd<LayoutElement>(plate.gameObject).ignoreLayout = true;
            BbangUI.AddShadow(plate, 5f);
            var prt = plate.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(.5f, 1f);
            prt.pivot = new Vector2(.5f, .5f);
            prt.anchoredPosition = new Vector2(0f, 4f);
            BbangUI.HStack(plate, BbangTheme.S3, BbangUI.Pad(BbangTheme.S6, BbangTheme.S6, BbangTheme.S3, BbangTheme.S3 + 2), TextAnchor.MiddleCenter);
            BbangUI.Fit(plate, true, true);
            if (!string.IsNullOrEmpty(icon)) BbangUI.Icon(plate.transform, icon, 34f, BbangTheme.PaperShade);
            var t = BbangUI.Text(plate.transform, title, BbangTheme.TextL + 4, BbangTheme.Paper, TextStyle.Display, TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            if (!string.IsNullOrEmpty(subtitle)) {
                var sub = BbangUI.Text(card.transform, subtitle, BbangTheme.TextS, BbangTheme.Graphite, TextStyle.Body, TextAlignmentOptions.Center);
                sub.name = "Subtitle";
            }
            // 7차: "A · B · C" 식으로 잇던 부제 대신, 그림 + 짧은 말 꼬리표를 나란히 둡니다.
            if (facts != null && facts.Length > 0) {
                var row = BbangUI.Rect("Facts", card.transform);
                BbangUI.HStack(row, BbangTheme.S3, null, TextAnchor.MiddleCenter);
                foreach (var (factIcon, factText, factTip) in facts) {
                    if (string.IsNullOrEmpty(factText)) continue;
                    var chip = BbangUI.Image(row, BbangTheme.Shape, BbangTheme.PaperShade, "Fact");
                    BbangUI.HStack(chip, BbangTheme.S2, BbangUI.Pad(BbangTheme.S3, BbangTheme.S4, BbangTheme.S1 + 1, BbangTheme.S1 + 2), TextAnchor.MiddleLeft);
                    BbangUI.Fit(chip, true, true);
                    if (!string.IsNullOrEmpty(factIcon)) BbangUI.Icon(chip.transform, factIcon, 22f, BbangTheme.InkSoft);
                    BbangUI.Text(chip.transform, factText, BbangTheme.TextS, BbangTheme.Ink, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
                    if (!string.IsNullOrEmpty(factTip)) { chip.raycastTarget = true; BbangTip.Attach(chip, factTip); }
                }
            }
            BbangUI.Divider(card.transform, BbangTheme.Ink.WithAlpha(.5f));
        }
        // 닫을 수 있는 창은 오른쪽 위에 빨간 X 단추를 둡니다(Esc와 같은 동작).
        var close = CloseActionFor(_page);
        if (close != null) {
            var x = BbangUI.Button(card.transform, "", close, ButtonStyle.Danger, "cross", 52f);
            var le = BbangUI.GetOrAdd<LayoutElement>(x.gameObject);
            le.ignoreLayout = true;
            var xrt = (RectTransform)x.transform;
            xrt.anchorMin = xrt.anchorMax = new Vector2(1f, 1f);
            xrt.pivot = new Vector2(.5f, .5f);
            xrt.sizeDelta = new Vector2(56f, 56f);
            xrt.anchoredPosition = new Vector2(-10f, -8f);
            var h = x.GetComponent<HorizontalLayoutGroup>();
            if (h != null) h.padding = BbangUI.Pad(0, 0, 0, 7);
            if (x.Label != null) x.Label.gameObject.SetActive(false);
        }
        return card.rectTransform;
    }

    /// <summary>지금 페이지를 Esc처럼 닫는 동작(닫을 수 없는 페이지면 null).</summary>
    private UnityEngine.Events.UnityAction CloseActionFor(string page) => page switch {
        "book" or "map" or "pause" or "confirm" => ClosePage,
        "prepare" => ClosePage,
        "shop" => LeaveShop,
        "research" => () => ShowPage("prepare"),
        "staff" => () => ShowPage("prepare"),
        "story" => CloseStory,
        "bagswap" => DeclineSwap,
        "settings" => CloseSettings,
        "realty" => LeaveRealty,
        "gamble" => LeaveGamble,
        _ => null
    };

    private TextMeshProUGUI Paragraph(Transform parent, string text, float size = BbangTheme.TextM, Color? color = null, TextStyle style = TextStyle.Body) {
        var t = BbangUI.Text(parent, text, size, color ?? BbangTheme.Ink, style);
        return t;
    }

    private RectTransform Row(Transform parent, float spacing = BbangTheme.S3, TextAnchor align = TextAnchor.MiddleLeft) {
        var row = BbangUI.Rect("Row", parent);
        BbangUI.HStack(row, spacing, null, align);
        return row;
    }

    private BbangButton Action(Transform parent, string label, UnityEngine.Events.UnityAction action, ButtonStyle style = ButtonStyle.Normal,
        string icon = null, string hotkey = null, float height = BbangTheme.ControlHeight) {
        var button = BbangUI.Button(parent, label, action, style, icon, height, hotkey);
        if (_firstSelectable == null) _firstSelectable = button.gameObject;
        return button;
    }

    private void Leader(Transform parent, string label, string value, Color valueColor, float size = BbangTheme.TextM) {
        var row = Row(parent, BbangTheme.S3, TextAnchor.LowerLeft);
        var l = BbangUI.Text(row, label, size, BbangTheme.Ink);
        l.textWrappingMode = TextWrappingModes.NoWrap;
        var dots = BbangUI.Divider(row, BbangTheme.Ink.WithAlpha(.35f));
        dots.GetComponent<LayoutElement>().flexibleWidth = 1;
        var v = BbangUI.Text(row, value, size, valueColor, TextStyle.Bold, TextAlignmentOptions.Right);
        v.textWrappingMode = TextWrappingModes.NoWrap;
    }

    private RectTransform Section(Transform parent, string title, string icon) {
        var box = BbangUI.Rect(title, parent);
        BbangUI.VStack(box, BbangTheme.S3);
        var head = Row(box, BbangTheme.S2);
        BbangUI.Icon(head, icon, 26f, BbangTheme.Ink);
        BbangUI.Text(head, title, BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold);
        return box;
    }

    private RectTransform ItemTile(Transform parent, ItemSO item, string caption, bool dim = false, float width = 150f) {
        var tile = BbangUI.Image(parent, BbangTheme.Slot, Color.white, "Item " + (item != null ? item.DisplayName : ""));
        BbangUI.VStack(tile, BbangTheme.S1, BbangUI.Pad(BbangTheme.S2, BbangTheme.S3), TextAnchor.UpperCenter);
        BbangUI.Size(tile, width, -1, width);
        if (item != null && item.Icon != null) {
            var icon = BbangUI.Sprite(tile.transform, item.Icon, 60f);
            if (dim) icon.color = BbangTheme.Ink.WithAlpha(.85f);
        }
        var name = BbangUI.Text(tile.transform, dim ? "???" : item != null ? item.DisplayName : "", BbangTheme.TextS, BbangTheme.Ink, TextStyle.Bold, TextAlignmentOptions.Center);
        name.textWrappingMode = TextWrappingModes.NoWrap;
        if (!string.IsNullOrEmpty(caption)) BbangUI.Text(tile.transform, caption, BbangTheme.TextXS, BbangTheme.Graphite, TextStyle.Body, TextAlignmentOptions.Center);
        return tile.rectTransform;
    }

    /// <summary>재료 한 칸: 그림 + 오른쪽 아래 개수. 이름은 마우스를 올리면.</summary>
    private Image StockSlot(Transform parent, ItemSO item, int count, float size) {
        var cell = CountSlot(parent, item, count, size, false);
        cell.raycastTarget = true;
        BbangTip.Attach(cell, item.DisplayName);
        return cell;
    }

    private static GridLayoutGroup Grid(RectTransform parent, Vector2 cell, int columns, float spacing = BbangTheme.S3) {
        var grid = parent.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = cell;
        grid.spacing = new Vector2(spacing, spacing);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        grid.childAlignment = TextAnchor.UpperLeft;
        return grid;
    }

    // ── 타이틀 ──────────────────────────────────────────────────────
    private void BuildTitle() {
        Dim(.35f);
        var panel = BbangUI.Image(_modalLayer, BbangTheme.Square, BbangTheme.Ink.WithAlpha(.93f), "Title Panel");
        panel.raycastTarget = true;
        var prt = panel.rectTransform;
        prt.anchorMin = new Vector2(0, 0);
        prt.anchorMax = new Vector2(0, 1);
        prt.pivot = new Vector2(0, .5f);
        prt.sizeDelta = new Vector2(840, 0);
        prt.anchoredPosition = Vector2.zero;
        var edge = BbangUI.Image(prt, BbangTheme.Square, BbangTheme.Paper.WithAlpha(.8f), "Edge");
        edge.rectTransform.anchorMin = new Vector2(1, 0);
        edge.rectTransform.anchorMax = new Vector2(1, 1);
        edge.rectTransform.pivot = new Vector2(1, .5f);
        edge.rectTransform.sizeDelta = new Vector2(6, 0);
        edge.rectTransform.anchoredPosition = new Vector2(-14, 0);
        _pageCard = prt;
        _pageGroup = panel.gameObject.AddComponent<CanvasGroup>();

        var content = BbangUI.Rect("Content", prt);
        content.anchorMin = new Vector2(0, .5f);
        content.anchorMax = new Vector2(1, .5f);
        content.pivot = new Vector2(0, .5f);
        content.offsetMin = new Vector2(128, 0);
        content.offsetMax = new Vector2(-96, 0);
        BbangUI.VStack(content, BbangTheme.S5);
        BbangUI.Fit(content, false, true);

        BbangUI.Text(content, "숲속 식당 경영 · 채집 모험", BbangTheme.TextM, BbangTheme.Pencil, TextStyle.Bold);
        var logoRow = BbangUI.Rect("Logo", content);
        BbangUI.Size(logoRow, -1, 124, -1, 124);
        // 15차: 게임 이름 "빵소매트릭" → "이상한 손님들"(글자가 늘어 칸이 모자라면 조금 작게).
        var logo = BbangUI.Text(logoRow, "이상한 손님들", 104f, BbangTheme.Paper, TextStyle.Display, TextAlignmentOptions.BottomLeft);
        logo.textWrappingMode = TextWrappingModes.NoWrap;
        logo.enableAutoSizing = true;
        logo.fontSizeMin = 72f;
        logo.fontSizeMax = 104f;
        BbangUI.Stretch(logo.rectTransform);
        // 도장은 로고 오른쪽 위에 비스듬히 찍힌 것처럼 겹쳐 둡니다(레이아웃 밖).
        var stamp = BbangUI.Image(logoRow, BbangTheme.Ring, BbangTheme.Stamp, "Stamp");
        BbangUI.Place(stamp.rectTransform, new Vector2(1, 1), new Vector2(.5f, .5f), new Vector2(-40, 34), new Vector2(100, 100));
        stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, -14f);
        var stampText = BbangUI.Text(stamp.transform, "개업", BbangTheme.TextL, BbangTheme.Stamp, TextStyle.Bold, TextAlignmentOptions.Center);
        BbangUI.Stretch(stampText.rectTransform);
        // 13차: 로고 아래 설명글("낮에는 넓은 숲을 뒤져…")은 뺐어요.
        var space = BbangUI.Rect("Space", content);
        BbangUI.Size(space, -1, 24, -1, 24);
        var menu = BbangUI.Rect("Menu", content);
        BbangUI.VStack(menu, BbangTheme.S3, null, TextAnchor.UpperLeft, false);
        BbangUI.Size(menu, 460, -1, 460);
        var start = Action(menu, "새 계약 시작", () => { _contractSigned = false; ShowPage("contract"); }, ButtonStyle.Primary, "scroll", null, 64f);
        BbangUI.Size(start, 460, 64, 460, 64);
        if (Game.HasSave) {
            var cont = Action(menu, "이어하기", () => RunTransition(() => { if (!Game.ContinueCampaign()) ShowPage("title"); }), ButtonStyle.Normal, "book", null, 64f);
            BbangUI.Size(cont, 460, 64, 460, 64);
        }
        var settings = Action(menu, "설정", () => OpenSettings("title"), ButtonStyle.Normal, "gear", null, 64f);
        BbangUI.Size(settings, 460, 64, 460, 64);
        var quit = Action(menu, "종료", Application.Quit, ButtonStyle.Chip, "cross", null, 64f);
        BbangUI.Size(quit, 460, 64, 460, 64);

        // 9차: 오프닝 아래 버전 · 글꼴 · 에셋 출처 줄은 뺐습니다(출처는 Documentation에 남겨 둠).

        // 9차: 오른쪽에 둥실둥실 떠 있던 사장 초상 메달("사장 · 이름")도 뺐습니다. 오른쪽엔 숲 풍경만.

        BbangSfx.Ambience("wind", .25f);
    }

    // ── 계약서 ──────────────────────────────────────────────────────
    private void BuildContract() {
        var doc = Document(860, "식당 양도 계약서", "숲속 마을 · 계약번호 0001", "scroll", -1.2f);
        Paragraph(doc, BbangProfile.Fill(Game.Settings.contractText), BbangTheme.TextM);
        Leader(doc, "인수 채무", Game.Settings.debtAmount.ToString("N0") + "원", BbangTheme.Stamp, BbangTheme.TextL);
        var clause = BbangUI.Image(doc, BbangTheme.Panel, Color.white, "Clause");
        BbangUI.HStack(clause, BbangTheme.S4, BbangUI.Pad(BbangTheme.S4, BbangTheme.S5, BbangTheme.S4, BbangTheme.S4), TextAnchor.UpperLeft);
        var bar = BbangUI.Image(clause.transform, BbangTheme.Square, BbangTheme.Stamp, "Bar");
        BbangUI.Size(bar, 6, -1, 6, -1, -1, 1);
        var clauseText = BbangUI.Text(clause.transform, Game.Settings.warningClause, BbangTheme.TextS, BbangTheme.Ink);
        BbangUI.Size(clauseText, -1, -1, -1, -1, 1);

        var sign = Row(doc, BbangTheme.S5, TextAnchor.MiddleLeft);
        var signTexts = BbangUI.Rect("Sign", sign);
        BbangUI.VStack(signTexts, BbangTheme.S1);
        BbangUI.Size(signTexts, -1, -1, -1, -1, 1);
        var signHead = Row(signTexts, BbangTheme.S2);
        BbangUI.Icon(signHead, "pencil", 22f, BbangTheme.Graphite);
        BbangUI.Text(signHead, "양수인 · 사장님 이름", BbangTheme.TextS, BbangTheme.Graphite);
        if (_contractSigned) {
            BbangUI.Text(signTexts, BbangProfile.PlayerName, BbangTheme.TextXL, BbangTheme.Ink, TextStyle.Display);
            BbangUI.Divider(signTexts, BbangTheme.Ink);
        }
        else NameField(signTexts);
        var slot = BbangUI.Image(sign, BbangTheme.RingThin, BbangTheme.Ink.WithAlpha(.3f), "Stamp Slot");
        BbangUI.Size(slot, 150, 150, 150, 150);
        if (_contractSigned) {
            var stamp = BbangUI.Image(slot.transform, BbangTheme.Ring, BbangTheme.Stamp, "Stamp");
            BbangUI.Stretch(stamp.rectTransform, -6, -6, -6, -6);
            stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, 12f);
            var t = BbangUI.Text(stamp.transform, "계약\n체결", BbangTheme.TextL, BbangTheme.Stamp, TextStyle.Display, TextAlignmentOptions.Center);
            t.lineSpacing = -10f;
            BbangUI.Stretch(t.rectTransform);
            _stampTarget = stamp.rectTransform;
        }
        var actions = Row(doc, BbangTheme.S3, TextAnchor.MiddleRight);
        var spacer = BbangUI.Rect("Spacer", actions);
        BbangUI.Size(spacer, -1, -1, -1, -1, 1);
        Action(actions, "돌아가기", () => ShowPage("title"), ButtonStyle.Quiet);
        if (!_contractSigned)
            Action(actions, "도장 찍기", () => {
                BbangProfile.PlayerName = string.IsNullOrWhiteSpace(_nameDraft) ? BbangProfile.DefaultName : _nameDraft;
                _contractSigned = true;
                BbangSfx.Play("stamp");
                ShowPage("contract");
                if (_stampTarget != null) _stampTarget.localScale = Vector3.one * 1.8f;
            }, ButtonStyle.Primary, "check");
        else {
            BbangUI.IconButton(actions, "pencil", () => { _contractSigned = false; _nameDraft = BbangProfile.PlayerName; ShowPage("contract"); }, "이름 고치기", null,
                BbangTheme.ControlHeight, ButtonStyle.Normal);
            Action(actions, "식당으로 떠나기", () => {
                if (_departing) return;
                _departing = true;
                RunTransition(() => { _departing = false; _page = ""; BbangUI.Clear(_modalLayer); Game.NewCampaign(); });
            }, ButtonStyle.Primary, "house");
        }
    }

    // ── 오후 준비 ───────────────────────────────────────────────────
    private void BuildPrepare() {
        int rep = Bbang.Kitchen.BbangRecipes.Reputation;
        var doc = Document(1340, "오늘의 영업 준비", null, "pot", facts: new[] {
            ("sun", $"{Game.Date}일차 오후", (string)null),
            ("star", $"{Bbang.Kitchen.BbangRecipes.ReputationTitle} · 평판 {rep}", "평판이 오르면 손님이 늘고 팁이 커져요"),
            ("coin", $"남은 빚 {Game.DebtRemaining:N0}원", (string)null) });
        var columns = Row(doc, BbangTheme.S6, TextAnchor.UpperLeft);
        var left = BbangUI.Rect("Left", columns);
        BbangUI.VStack(left, BbangTheme.S4);
        BbangUI.Size(left, 800, -1, 800);
        var right = BbangUI.Rect("Right", columns);
        BbangUI.VStack(right, BbangTheme.S3);
        BbangUI.Size(right, 420, -1, 420);

        // 오늘 새로 배운 레시피
        var learned = Bbang.Kitchen.BbangRecipes.LearnedToday.Where(m => m != null).ToList();
        if (learned.Count > 0) {
            // 7차: 긴 요리 이름 나열 대신 요리 그림을 나란히(이름은 마우스를 올리면).
            var note = BbangUI.Image(left, BbangTheme.Note, Color.white, "Learned");
            BbangUI.HStack(note, BbangTheme.S2, BbangUI.Pad(BbangTheme.S5, BbangTheme.S5, BbangTheme.S3, BbangTheme.S3), TextAnchor.MiddleLeft);
            BbangUI.Icon(note.transform, "scroll", 28f, BbangTheme.Stamp);
            BbangUI.Text(note.transform, "오늘 떠오른 요리", BbangTheme.TextM, BbangTheme.Stamp, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
            var gap = BbangUI.Rect("Gap", note.transform);
            BbangUI.Size(gap, 8, -1, 8);
            foreach (var m in learned.Take(8)) {
                if (m.sprite == null) continue;
                var dish = BbangUI.Sprite(note.transform, m.sprite, 44f);
                dish.raycastTarget = true;
                BbangTip.Attach(dish, m.DisplayName);
            }
            if (learned.Count > 8) BbangUI.Text(note.transform, $"+{learned.Count - 8}", BbangTheme.TextS, BbangTheme.Graphite, TextStyle.Bold);
        }
        if (BbangRunState.LastBountyReward > 0) {
            var bonus = BbangUI.Image(left, BbangTheme.Shape, BbangTheme.Stamp.WithAlpha(.12f), "Bounty Bonus");
            BbangUI.HStack(bonus, BbangTheme.S3, BbangUI.Pad(BbangTheme.S4, BbangTheme.S3), TextAnchor.MiddleLeft);
            BbangUI.Icon(bonus.transform, "scroll", 28f, BbangTheme.Stamp);
            var t = BbangUI.Text(bonus.transform, $"주문서 보상 +{BbangRunState.LastBountyReward:N0}원  <size=20><color=#5F5A53>{BbangRunState.LastBountySummary}</color></size>",
                BbangTheme.TextM, BbangTheme.Stamp, TextStyle.Bold);
            BbangUI.Size(t, -1, -1, -1, -1, 1);
        }

        // 오늘 만들 수 있는 요리
        int portions = Bbang.Kitchen.BbangKitchen.CountPortions();
        var menus = Section(left, portions > 0 ? $"오늘의 메뉴 (약 {portions}접시)" : "오늘의 메뉴", "book");
        var known = Bbang.Kitchen.BbangRecipes.Known.Select(m => (menu: m, count: Bbang.Kitchen.BbangRecipes.CookableFromStorage(m)))
            .OrderByDescending(p => p.count > 0).ThenBy(p => p.menu.tier).ThenBy(p => p.menu.price).ToList();
        var menuScroll = BbangUI.Scroll(menus, Mathf.Min(300f, Mathf.CeilToInt(known.Count / 2f) * 84f + 4f), out var menuContent);
        Grid(menuContent, new Vector2(390, 76), 2, BbangTheme.S2);
        BbangUI.Fit(menuContent, false, true);
        foreach (var (menu, count) in known) {
            var cell = BbangUI.Image(menuContent, BbangTheme.Shape, count > 0 ? BbangTheme.PaperShade : BbangTheme.PaperDeep.WithAlpha(.5f), "Menu " + menu.DisplayName);
            BbangUI.HStack(cell, BbangTheme.S2, BbangUI.Pad(BbangTheme.S2, BbangTheme.S3, BbangTheme.S1, BbangTheme.S1), TextAnchor.MiddleLeft);
            if (menu.sprite != null) {
                var icon = BbangUI.Sprite(cell.transform, menu.sprite, 52f);
                if (count == 0) icon.color = new Color(1f, 1f, 1f, .35f);
            }
            var texts = BbangUI.Rect("Texts", cell.transform);
            BbangUI.VStack(texts, 0f);
            BbangUI.Size(texts, -1, -1, -1, -1, 1);
            var name = BbangUI.Text(texts, menu.DisplayName, BbangTheme.TextS, count > 0 ? BbangTheme.Ink : BbangTheme.Graphite, TextStyle.Bold);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            var meta = Row(texts, BbangTheme.S1);
            BbangUI.Icon(meta, "coin", 16f, BbangTheme.Graphite);
            BbangUI.Text(meta, $"{menu.price:N0}", BbangTheme.TextXS, BbangTheme.Graphite).textWrappingMode = TextWrappingModes.NoWrap;
            var methodIcon = BbangUI.Icon(meta, Bbang.Kitchen.BbangCooking.Icon(menu), 16f, BbangTheme.Graphite);
            BbangTip.Attach(methodIcon, StationName(menu));
            var n = BbangUI.Text(cell.transform, "×" + count, BbangTheme.TextM, count > 0 ? BbangTheme.Ink : BbangTheme.Pencil, TextStyle.Bold, TextAlignmentOptions.Right);
            n.textWrappingMode = TextWrappingModes.NoWrap;
            BbangUI.Size(n, 64, -1, 64);
        }

        var menuRect = menuScroll.GetComponent<ScrollRect>();
        if (menuRect != null) { menuRect.movementType = ScrollRect.MovementType.Clamped; menuRect.verticalNormalizedPosition = 1f; }
        var storage = Section(left, "식당 창고", "house");
        var stock = Game.Inventory.StorageDict.Where(p => p.Key != null && p.Value > 0).ToList();
        if (stock.Count > 0) {
            // 창고가 커져도 준비 화면이 화면 밖으로 넘치지 않게 두 줄 높이의 스크롤 칸에 담습니다.
            // 7차: 칸마다 그림 + 개수(x5)만. 이름은 마우스를 올리면 나와요.
            int rows = Mathf.CeilToInt(stock.Count / 8f);
            BbangUI.Scroll(storage, Mathf.Min(rows * 100f, 196f), out var grid);
            Grid(grid, new Vector2(92, 92), 8, BbangTheme.S2);
            BbangUI.Fit(grid, false, true);
            foreach (var pair in stock.OrderBy(p => p.Key.habitat).ThenBy(p => p.Key.itemID)) StockSlot(grid, pair.Key, pair.Value, 92f);
        }

        if (Game.RestaurantCondition < Game.MaxRestaurantCondition) {
            var cond = Section(left, "식당 상태", "wrench");
            var condRow = Row(cond, BbangTheme.S4);
            var bar = BbangUI.Bar(condRow, 380f, 18f, BbangTheme.Ink, BbangTheme.PaperDeep, out _);
            bar.fillAmount = Game.RestaurantCondition / (float)Mathf.Max(1, Game.MaxRestaurantCondition);
            BbangUI.Text(condRow, $"{Game.RestaurantCondition}/{Game.MaxRestaurantCondition}", BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold);
            Action(cond, $"수리하기 · 전부 {Game.FullRepairCost:N0}원", () => { Game.RepairRestaurant(); ShowPage("prepare"); }, ButtonStyle.Normal, "wrench", null, BbangTheme.ControlHeightSmall);
        }

        if (Game.RestaurantCondition > 0)
            Action(right, "영업 시작", () => { _page = ""; BbangUI.Clear(_modalLayer); Game.ResumeGame(); Game.StartService(); }, ButtonStyle.Primary, "moon", null, 72f);
        else
            Action(right, "정비 휴업하고 다음 날로", () => RunTransition(() => Game.SkipServiceForRepairs()), ButtonStyle.Danger, "wrench", null, 72f);
        Action(right, "떠돌이 상인", () => { _shopReturn = "prepare"; ShowPage("shop"); }, ButtonStyle.Normal, "bag");
        Action(right, "비둘기 부동산", () => { _realtyReturn = "prepare"; ShowPage("realty"); }, ButtonStyle.Normal, "home");
        int locked = Bbang.Kitchen.BbangRecipes.Researchable.Count();
        Action(right, locked > 0 ? $"레시피 연구 ({locked})" : "레시피 연구 끝", () => ShowPage("research"), ButtonStyle.Normal, "scroll");
        var pay = Action(right, $"빚 {Mathf.Min(Game.Inventory.CurrentMoney, Game.DebtRemaining):N0}원 갚기", () => {
            Game.RepayDebt(Game.Inventory.CurrentMoney);
            // 9차: 빚을 다 갚으면 RepayDebt가 엔딩 창을 띄우는데, 바로 뒤에 준비 창을 다시 그려 엔딩이 가려지던 것을 막음.
            if (Game.Phase != DailyPhase.Ending) ShowPage("prepare");
        },
            ButtonStyle.Normal, "coin");
        pay.SetInteractable(Game.Inventory.CurrentMoney > 0);
        // 8차: 알바(식당이 커지면 혼자 감당하기 어려워서)
        Action(right, Bbang.Kitchen.BbangStaff.HiredCount > 0 ? $"알바 ({Bbang.Kitchen.BbangStaff.HiredCount}명)" : "알바 구하기", () => ShowPage("staff"), ButtonStyle.Normal, "person");
        // 16차: 도깨비 노름판(판돈을 걸고 홀짝)
        Action(right, "도깨비 노름판", OpenGamble, ButtonStyle.Normal, "dice");
        Action(right, "주방 둘러보기", ClosePage, ButtonStyle.Quiet, "house");
        // 8차: 영업 준비에서 바로 저장하고 끝내기(저장이 끝난 뒤에 닫힘)
        Action(right, "저장하고 끝내기", SaveAndQuit, ButtonStyle.Quiet, "cross");
        // 긴 안내문 대신 그림 + 숫자 한 줄씩
        float minutes = Bbang.Kitchen.BbangKitchen.ExpectedServiceSeconds(Game.Date) / 60f;
        void Fact(string icon, string text, string tip) {
            var r = Row(right, BbangTheme.S2);
            var i = BbangUI.Icon(r, icon, 24f, BbangTheme.Graphite);
            BbangUI.Text(r, text, BbangTheme.TextS, BbangTheme.Graphite, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
            var hit = r.gameObject.AddComponent<Image>();
            BbangMonochrome.Apply(hit);
            hit.color = BbangTheme.Clear;
            BbangTip.Attach(hit, tip);
        }
        int serviceSeconds = Mathf.RoundToInt(minutes * 60f / 10f) * 10;
        Fact("clock", serviceSeconds % 60 == 0 ? $"영업 {serviceSeconds / 60}분" : $"영업 {serviceSeconds / 60}분 {serviceSeconds % 60}초", "마감까지 손님이 끊임없이 와요. 평판이 높을수록 붐벼요.");
        Fact("chair", $"테이블 {Bbang.Kitchen.BbangUpgrades.Tables}개", "부동산에서 식당을 넓히면 테이블을 더 놓을 수 있어요.");
    }

    private static string StationName(MenuSO menu) => Bbang.Kitchen.BbangCooking.Name(menu);

    /// <summary>8차: 저장이 끝난 걸 확인한 뒤에 게임을 닫습니다(편집기에서는 플레이를 멈춤). 저장에 실패하면 닫지 않아요.</summary>
    private void SaveAndQuit() {
        if (Game == null || !Game.SaveCampaign()) { BbangSfx.Play("fail"); return; }
        BbangSfx.Play("stamp", .7f);
        RunTransition(() => {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });
    }

    // ── 레시피 연구 ─────────────────────────────────────────────────
    private bool _researchReadyOnly;

    private void BuildResearch() {
        int total = Bbang.Kitchen.BbangRecipes.All.Count();
        int knownCount = Bbang.Kitchen.BbangRecipes.Known.Count();
        var doc = Document(1180, "레시피 연구", null, "scroll", facts: new[] {
            ("book", $"익힌 레시피 {knownCount}/{total}", "먼 지역 재료로 만드는 요리는 그 재료를 처음 찾을 때 저절로 떠올라요"),
            ("coin", $"{Game.Inventory.CurrentMoney:N0}원", (string)null) });
        // 지금 창고 재료로 바로 만들 수 있는 레시피를 먼저, 따로 골라 볼 수도 있게 합니다.
        var all = Bbang.Kitchen.BbangRecipes.Researchable.ToList();
        var ready = all.Where(m => Bbang.Kitchen.BbangRecipes.CookableFromStorage(m) > 0).ToList();
        if (_researchReadyOnly && ready.Count == 0) _researchReadyOnly = false;
        var tabs = Row(doc, BbangTheme.S2);
        void Tab(bool readyOnly, string label, string icon) {
            var b = BbangUI.Button(tabs, label, () => { _researchReadyOnly = readyOnly; ShowPage("research"); },
                _researchReadyOnly == readyOnly ? ButtonStyle.Primary : ButtonStyle.Normal, icon, BbangTheme.ControlHeightSmall);
            if (_researchReadyOnly == readyOnly) _firstSelectable = b.gameObject;
        }
        Tab(false, $"전체 {all.Count}", "book");
        Tab(true, $"지금 재료로 만들 수 있는 것 {ready.Count}", "pot");
        var locked = (_researchReadyOnly ? ready : all)
            .OrderByDescending(m => Bbang.Kitchen.BbangRecipes.CookableFromStorage(m) > 0)
            .ThenBy(m => m.tier).ThenBy(m => m.unlockPrice).ToList();
        if (all.Count == 0) Paragraph(doc, "모든 레시피를 익혔어요!", BbangTheme.TextL, BbangTheme.Ink, TextStyle.Bold);
        var scroll = BbangUI.Scroll(doc, Mathf.Min(560f, Mathf.CeilToInt(locked.Count / 2f) * 184f + 8f), out var content);
        // 9차: 오른쪽 칸이 스크롤 막대 밑으로 들어가 값 단추가 가려지던 것 → 칸을 조금 좁힘.
        Grid(content, new Vector2(520, 172), 2);
        BbangUI.Fit(content, false, true);
        var discovery = ItemDiscovery.EnsureInstance();
        foreach (var menu in locked) {
            var selected = menu;
            bool affordable = Game.Inventory.CurrentMoney >= menu.unlockPrice;
            int cookable = Bbang.Kitchen.BbangRecipes.CookableFromStorage(menu);
            bool signature = menu.tier >= 5;
            var cell = BbangUI.Image(content, BbangTheme.Panel, cookable > 0 ? new Color(1f, .93f, .82f) : Color.white, "Recipe " + menu.DisplayName);
            BbangUI.AddShadow(cell, 4f);
            BbangUI.HStack(cell, BbangTheme.S3, BbangUI.Pad(BbangTheme.S4, BbangTheme.S4, BbangTheme.S3, BbangTheme.S3), TextAnchor.MiddleLeft);
            if (menu.sprite != null) BbangUI.Sprite(cell.transform, menu.sprite, 72f);
            var texts = BbangUI.Rect("Texts", cell.transform);
            BbangUI.VStack(texts, BbangTheme.S1);
            BbangUI.Size(texts, 250, -1, 270, -1, 1);
            var head = Row(texts, BbangTheme.S2);
            var nameText = BbangUI.Text(head, menu.DisplayName, BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold);
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            // 이름이 길면 칸 너비에 맞춰 글자를 조금 줄입니다(잘리거나 삐져나오지 않게).
            nameText.enableAutoSizing = true;
            nameText.fontSizeMin = BbangTheme.TextXS;
            nameText.fontSizeMax = BbangTheme.TextM;
            BbangUI.Size(nameText, 60, -1, -1, -1, 1);
            // 특선 요리는 이름이 길어서 "특선" 표시는 값 줄 앞에 붙입니다.
            if (!signature)
                BbangUI.Text(head, new string('★', Mathf.Clamp(menu.tier, 1, 4)), BbangTheme.TextS, BbangTheme.Stamp, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
            var priceLine = BbangUI.Text(texts, (signature ? "특선 · " : "") + $"{menu.price:N0}원 · {StationName(menu)}", BbangTheme.TextXS, signature ? BbangTheme.Stamp : BbangTheme.Graphite, signature ? TextStyle.Bold : TextStyle.Body);
            priceLine.textWrappingMode = TextWrappingModes.NoWrap;
            priceLine.overflowMode = TextOverflowModes.Ellipsis;
            // 9차: 특선 요리 줄("특선 · 3,900원 · 따르기 · 칵테일잔")이 끝에서 잘리지 않게 조금 줄여서라도 다 보이게.
            priceLine.enableAutoSizing = true;
            priceLine.fontSizeMin = 15f;
            priceLine.fontSizeMax = BbangTheme.TextXS;
            // 재료가 셋 이상이면 칸이 모자라 그림 칩만 두고, 이름은 아래 한 줄로 적습니다(모자란 재료는 빨간색).
            var ingredients = Bbang.Kitchen.BbangRecipes.Ingredients(menu).ToList();
            bool compact = ingredients.Count >= 3;
            var chips = Row(texts, BbangTheme.S1);
            var names = new List<string>();
            foreach (var pair in ingredients) {
                bool seen = discovery.IsDiscovered(pair.Key.itemID) || pair.Key.purchasePrice > 0;
                int have = Game.Inventory.GetIngredientCount(pair.Key);
                bool enough = have >= pair.Value;
                var chip = BbangUI.Image(chips, BbangTheme.Shape, enough ? BbangTheme.PaperShade : BbangTheme.Stamp.WithAlpha(.12f), "Ingredient");
                BbangUI.HStack(chip, 2, BbangUI.Pad(6, compact ? 6 : 8, 2, 2), TextAnchor.MiddleLeft);
                BbangUI.Fit(chip, true, true);
                if (pair.Key.Icon != null) {
                    var ic = BbangUI.Sprite(chip.transform, pair.Key.Icon, 24f);
                    if (!seen) ic.color = BbangTheme.Ink;
                }
                string name = seen ? pair.Key.DisplayName : "???";
                string label = compact ? (pair.Value > 1 ? "×" + pair.Value : "") : name + (pair.Value > 1 ? "×" + pair.Value : "");
                if (label.Length > 0)
                    BbangUI.Text(chip.transform, label, BbangTheme.TextXS, enough ? BbangTheme.Ink : BbangTheme.Stamp, TextStyle.Bold)
                        .textWrappingMode = TextWrappingModes.NoWrap;
                string entry = name + (pair.Value > 1 ? "×" + pair.Value : "");
                names.Add(enough ? entry : $"<color=#{ColorUtility.ToHtmlStringRGB(BbangTheme.Stamp)}>{entry}</color>");
            }
            if (compact) {
                // 재료 이름 줄은 두 줄까지만(넘치면 …). 칸 밖으로 삐져나오지 않게 합니다.
                var list = BbangUI.Text(texts, string.Join(" · ", names), BbangTheme.TextXS, BbangTheme.Graphite, TextStyle.Bold);
                list.textWrappingMode = TextWrappingModes.Normal;
                list.overflowMode = TextOverflowModes.Ellipsis;
                list.maxVisibleLines = cookable > 0 ? 1 : 2;
                list.lineSpacing = 4f;
            }
            if (cookable > 0) {
                var state = BbangUI.Text(texts, $"×{cookable}", BbangTheme.TextS, BbangTheme.Stamp, TextStyle.Bold);
                state.textWrappingMode = TextWrappingModes.NoWrap;
            }
            var buy = BbangUI.Button(cell.transform, $"{menu.unlockPrice:N0}원", () => {
                if (Bbang.Kitchen.BbangRecipes.TryResearch(selected)) Game.SaveCampaign();
                else BbangSfx.Play("fail");
                ShowPage("research", true);
            }, affordable ? ButtonStyle.Primary : ButtonStyle.Normal, null, BbangTheme.ControlHeightSmall);
            buy.SetInteractable(affordable);
        }
        var actions = Row(doc, BbangTheme.S3, TextAnchor.MiddleRight);
        var spacer = BbangUI.Rect("Spacer", actions);
        BbangUI.Size(spacer, -1, -1, -1, -1, 1);
        Action(actions, "준비로 돌아가기", () => ShowPage("prepare"), ButtonStyle.Normal, "left", "Esc");
    }

    // ── 알바(8차 · 10차 뽑기) ───────────────────────────────────────
    // 10차: 돈을 내고 구인 공고를 붙이면 능력치가 다른 세 명이 찾아와요. 한 명을 골라 서빙이나 주방에 둡니다.
    // 왼쪽 = 우리 가게 알바(자리 바꾸기 · 내보내기), 오른쪽 = 공고를 보고 찾아온 사람들.
    private static readonly (string icon, string name, string tip)[] StaffStats = {
        ("run", "걸음", "걸음 · 걷는 빠르기"),
        ("pan", "손맛", "손맛 · 주방에서 만든 요리의 별과 조리 시간"),
        ("heart", "싹싹함", "싹싹함 · 서빙할 때 받는 팁")
    };

    private static int StatOf(Bbang.Kitchen.StaffMember m, int i) => i == 0 ? m.pace : i == 1 ? m.taste : m.charm;

    private Sprite StaffFace(Bbang.Kitchen.StaffMember m) {
        var palette = Bbang.Kitchen.BbangKitchenPalette.Load();
        if (palette == null || palette.applicants == null || palette.applicants.Length == 0) return null;
        return palette.applicants[Mathf.Abs(m.look) % palette.applicants.Length];
    }

    private void BuildStaff() {
        var doc = Document(1480, "알바", null, "people", facts: new[] {
            ("coin", $"{Game.Inventory.CurrentMoney:N0}원", (string)null),
            ("person", $"{Bbang.Kitchen.BbangStaff.HiredCount} / {Bbang.Kitchen.BbangStaff.MaxStaff}명", "식당을 넓히면 더 둘 수 있어요"),
            ("clock", $"일당 {Bbang.Kitchen.BbangStaff.DailyWages:N0}원", "영업을 마칠 때 나가요") });
        var body = Row(doc, BbangTheme.S5, TextAnchor.UpperLeft);
        body.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;

        // 왼쪽: 우리 가게
        var crew = BbangUI.Rect("Crew", body);
        BbangUI.VStack(crew, BbangTheme.S3);
        BbangUI.Size(crew, 600, -1, 600);
        StaffHeading(crew, "home", "우리 가게");
        foreach (var m in Bbang.Kitchen.BbangStaff.Crew.ToList()) CrewRow(crew, m);
        for (int i = Bbang.Kitchen.BbangStaff.HiredCount; i < Bbang.Kitchen.BbangStaff.MaxStaff; i++) {
            var empty = BbangUI.Image(crew, BbangTheme.Inset, Color.white, "Empty Seat");
            BbangUI.Size(empty, -1, 96, -1, 96);
            BbangUI.HStack(empty, BbangTheme.S3, BbangUI.Pad(BbangTheme.S5, BbangTheme.S4, 0, 0), TextAnchor.MiddleLeft);
            BbangUI.Icon(empty.transform, "person", 40f, BbangTheme.Ink.WithAlpha(.28f));
            BbangUI.Text(empty.transform, "빈 자리", BbangTheme.TextM, BbangTheme.Ink.WithAlpha(.4f), TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
        }

        // 오른쪽: 구인 공고
        var board = BbangUI.Rect("Board", body);
        BbangUI.VStack(board, BbangTheme.S3);
        BbangUI.Size(board, -1, -1, -1, -1, 1);
        var head = StaffHeading(board, "scroll", "구인 공고");
        var gap = BbangUI.Rect("Spacer", head);
        BbangUI.Size(gap, -1, -1, -1, -1, 1);
        bool room = Bbang.Kitchen.BbangStaff.HasRoom;
        bool canPost = room && Game.Inventory.CurrentMoney >= Bbang.Kitchen.BbangStaff.PostCost;
        bool any = Bbang.Kitchen.BbangStaff.Applicants.Count > 0;
        var post = BbangUI.Button(head, $"{(any ? "다시 붙이기" : "공고 붙이기")}  {Bbang.Kitchen.BbangStaff.PostCost:N0}", () => {
            if (Bbang.Kitchen.BbangStaff.HasRoom && Game.Inventory.TrySpendMoney(Bbang.Kitchen.BbangStaff.PostCost)) {
                Bbang.Kitchen.BbangStaff.Post();
                BbangSfx.Play("page", .8f);
                BbangSfx.Play("coin", .5f);
                Game.SaveCampaign();
            }
            else BbangSfx.Play("fail");
            ShowPage("staff", true);
        }, canPost && !any ? ButtonStyle.Primary : ButtonStyle.Normal, "coin", BbangTheme.ControlHeightSmall);
        post.SetInteractable(canPost);
        if (!room) BbangTip.Attach(post.GetComponent<Image>(), "자리가 꽉 찼어요");
        // 12차: 같은 날 다시 붙일수록 두 배. 다음 날이면 처음 값으로 돌아와요.
        else if (Bbang.Kitchen.BbangStaff.PostsToday > 0)
            BbangTip.Attach(post.GetComponent<Image>(), $"내일이면 다시 {Bbang.Kitchen.BbangStaff.BasePostCost:N0}원");
        var cards = Row(board, BbangTheme.S3, TextAnchor.UpperLeft);
        var cardsLayout = cards.GetComponent<HorizontalLayoutGroup>();
        cardsLayout.childForceExpandWidth = true;
        cardsLayout.childControlWidth = true;
        if (any) foreach (var m in Bbang.Kitchen.BbangStaff.Applicants.ToList()) ApplicantCard(cards, m);
        else
            for (int i = 0; i < Bbang.Kitchen.BbangStaff.ApplicantCount; i++) {
                var blank = BbangUI.Image(cards, BbangTheme.Inset, Color.white, "Blank Notice");
                BbangUI.Size(blank, 200, 470, -1, 470, 1);
                var q = BbangUI.Icon(blank.transform, "question", 56f, BbangTheme.Ink.WithAlpha(.22f));
                BbangUI.GetOrAdd<LayoutElement>(q.gameObject).ignoreLayout = true;
                BbangUI.Place(q.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(56, 56));
            }
        if (_firstSelectable == null && canPost) _firstSelectable = post.gameObject;

        var actions = Row(doc, BbangTheme.S3, TextAnchor.MiddleRight);
        var spacer = BbangUI.Rect("Spacer", actions);
        BbangUI.Size(spacer, -1, -1, -1, -1, 1);
        Action(actions, "준비로 돌아가기", () => ShowPage("prepare"), ButtonStyle.Normal, "left", "Esc");
    }

    private RectTransform StaffHeading(Transform parent, string icon, string label) {
        var row = Row(parent, BbangTheme.S2);
        BbangUI.Size(row, -1, BbangTheme.ControlHeightSmall, -1, BbangTheme.ControlHeightSmall);
        BbangUI.Icon(row, icon, 26f, BbangTheme.Graphite);
        BbangUI.Text(row, label, BbangTheme.TextM, BbangTheme.Graphite, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
        return row;
    }

    /// <summary>능력치 한 줄: 그림 · 이름 · 눈금 5칸(마우스를 올리면 무엇에 쓰이는지).</summary>
    private void StatLine(Transform parent, int stat, int value, float pip, bool label) {
        var row = Row(parent, BbangTheme.S2);
        var icon = BbangUI.Icon(row, StaffStats[stat].icon, pip + 6f, BbangTheme.InkSoft);
        BbangTip.Attach(icon, StaffStats[stat].tip);
        if (label) {
            var t = BbangUI.Text(row, StaffStats[stat].name, BbangTheme.TextS, BbangTheme.Ink, TextStyle.Bold);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            BbangUI.Size(t, 76, -1, 76);
        }
        var pips = Row(row, 4f);
        for (int i = 0; i < 5; i++) {
            var p = BbangUI.Image(pips, BbangTheme.ShapeSmall, i < value ? BbangTheme.Ink : BbangTheme.Ink.WithAlpha(.16f), "Pip");
            BbangUI.Size(p, pip, pip, pip, pip);
        }
    }

    private void CrewRow(Transform parent, Bbang.Kitchen.StaffMember m) {
        var card = BbangUI.Image(parent, BbangTheme.Panel, Color.white, "Crew " + m.name);
        BbangUI.HStack(card, BbangTheme.S3, BbangUI.Pad(BbangTheme.S3, BbangTheme.S3, BbangTheme.S2, BbangTheme.S2), TextAnchor.MiddleLeft);
        BbangUI.Size(card, -1, 96, -1, 96);
        var face = StaffFace(m);
        if (face != null) BbangUI.Sprite(card.transform, face, 76f);
        var texts = BbangUI.Rect("Texts", card.transform);
        BbangUI.VStack(texts, 2f);
        BbangUI.Size(texts, -1, -1, -1, -1, 1);
        var head = Row(texts, BbangTheme.S2);
        BbangUI.Text(head, m.name, BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
        var wage = BbangUI.Text(head, $"{m.Wage:N0}원", BbangTheme.TextXS, BbangTheme.Graphite, TextStyle.Bold);
        wage.textWrappingMode = TextWrappingModes.NoWrap;
        BbangTip.Attach(wage, "하루 일당");
        var stats = Row(texts, BbangTheme.S3);
        for (int i = 0; i < 3; i++) StatLine(stats, i, StatOf(m, i), 9f, false);
        // 자리(서빙 · 주방): 누르면 바꿔요.
        bool canSwitch = Bbang.Kitchen.BbangStaff.CanSwitch(m);
        var role = BbangUI.Button(card.transform, Bbang.Kitchen.BbangStaff.RoleName(m.Role), () => {
            if (Bbang.Kitchen.BbangStaff.Switch(m)) { BbangSfx.Play("click", .7f); Game.SaveCampaign(); }
            else BbangSfx.Play("fail");
            ShowPage("staff", true);
        }, ButtonStyle.Normal, Bbang.Kitchen.BbangStaff.Icon(m.Role), BbangTheme.ControlHeightSmall);
        role.SetInteractable(canSwitch);
        BbangTip.Attach(role.GetComponent<Image>(), canSwitch ? (m.Role == Bbang.Kitchen.StaffRole.Cook ? "서빙으로 보내기" : "주방으로 보내기") : "그쪽 자리가 꽉 찼어요");
        BbangUI.IconButton(card.transform, "cross", () => {
            if (Bbang.Kitchen.BbangStaff.Fire(m)) { BbangSfx.Play("page", .6f); Game.SaveCampaign(); }
            ShowPage("staff", true);
        }, "내보내기", null, BbangTheme.ControlHeightSmall, ButtonStyle.Normal);
    }

    private void ApplicantCard(Transform parent, Bbang.Kitchen.StaffMember m) {
        var card = BbangUI.Image(parent, BbangTheme.Panel, Color.white, "Applicant " + m.name);
        BbangUI.VStack(card, BbangTheme.S2, BbangUI.Pad(BbangTheme.S3, BbangTheme.S3, BbangTheme.S4, BbangTheme.S3), TextAnchor.UpperCenter);
        BbangUI.Size(card, 200, 470, -1, 470, 1);
        var pin = BbangUI.Icon(card.transform, "pin", 26f, BbangTheme.Stamp);
        BbangUI.GetOrAdd<LayoutElement>(pin.gameObject).ignoreLayout = true;
        BbangUI.Place(pin.rectTransform, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0f, -6f), new Vector2(26, 26));
        var face = StaffFace(m);
        if (face != null) BbangUI.Sprite(card.transform, face, 118f);
        var name = BbangUI.Text(card.transform, m.name, BbangTheme.TextL, BbangTheme.Ink, TextStyle.Bold, TextAlignmentOptions.Center);
        name.textWrappingMode = TextWrappingModes.NoWrap;
        var stats = BbangUI.Rect("Stats", card.transform);
        BbangUI.VStack(stats, 2f, null, TextAnchor.MiddleLeft);
        for (int i = 0; i < 3; i++) StatLine(stats, i, StatOf(m, i), 13f, true);
        var wage = Row(card.transform, BbangTheme.S2, TextAnchor.MiddleCenter);
        BbangUI.Icon(wage, "coin", 20f, BbangTheme.Graphite);
        BbangUI.Text(wage, $"하루 {m.Wage:N0}원", BbangTheme.TextS, BbangTheme.Graphite, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
        var gap = BbangUI.Rect("Gap", card.transform);
        BbangUI.Size(gap, -1, -1, -1, -1, -1, 1);
        // 채용 단추는 위아래로(카드 폭에 두 개를 나란히 두면 삐져나감).
        var buttons = BbangUI.Rect("Hire", card.transform);
        BbangUI.VStack(buttons, BbangTheme.S2);
        foreach (var role in new[] { Bbang.Kitchen.StaffRole.Server, Bbang.Kitchen.StaffRole.Cook }) {
            bool ok = Bbang.Kitchen.BbangStaff.CanHire(role);
            var r = role;
            var hire = BbangUI.Button(buttons, Bbang.Kitchen.BbangStaff.RoleName(role) + "으로", () => {
                if (Bbang.Kitchen.BbangStaff.Hire(m, r)) { BbangSfx.Play("stamp", .7f); Game.SaveCampaign(); }
                else BbangSfx.Play("fail");
                ShowPage("staff", true);
            }, ok ? ButtonStyle.Primary : ButtonStyle.Normal, Bbang.Kitchen.BbangStaff.Icon(role), BbangTheme.ControlHeightSmall);
            hire.SetInteractable(ok);
            if (!ok) BbangTip.Attach(hire.GetComponent<Image>(), Bbang.Kitchen.BbangStaff.HasRoom ? "그쪽 자리가 꽉 찼어요" : "자리가 꽉 찼어요");
            if (_firstSelectable == null && ok) _firstSelectable = hire.gameObject;
        }
    }

    // ── 떠돌이 상인 ─────────────────────────────────────────────────
    private string _shopReturn = "prepare";

    /// <summary>식당 안의 상인 NPC에게 말을 걸었을 때. 닫으면 주방으로 돌아갑니다.</summary>
    public void OpenShopFromWorld() {
        if (Game == null || Game.Phase != DailyPhase.Preparation) return;
        _shopReturn = "";
        ShowPage("shop");
    }

    private void LeaveShop() {
        if (_shopReturn == "prepare") ShowPage("prepare");
        else ClosePage();
    }

    private void BuildShop() {
        // 떠돌이 상인은 도구(업그레이드)만 팝니다. 재료는 모두 낮의 숲에서 구해요.
        var doc = Document(1120, "떠돌이 상인", null, "bag", facts: new[] { ("coin", $"{Game.Inventory.CurrentMoney:N0}원", (string)null) });
        ShopTools(doc);
        var actions = Row(doc, BbangTheme.S3, TextAnchor.MiddleRight);
        var spacer = BbangUI.Rect("Spacer", actions);
        BbangUI.Size(spacer, -1, -1, -1, -1, 1);
        Action(actions, _shopReturn == "prepare" ? "준비로 돌아가기" : "주방으로", LeaveShop, ButtonStyle.Normal, "left", "Esc");
    }

    private void ShopTools(RectTransform doc) {
        var facts = Row(doc, BbangTheme.S5);
        void Fact(string icon, string text) {
            var r = Row(facts, BbangTheme.S2);
            BbangUI.Icon(r, icon, 24f, BbangTheme.Graphite);
            BbangUI.Text(r, text, BbangTheme.TextS, BbangTheme.Graphite, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
        }
        Fact("bag", $"{Bbang.Kitchen.BbangUpgrades.BagSlots}칸 · 칸당 {Game.Inventory.MaxStackSize}개");
        // 16차: 느림보 시계 — 지금 낮 길이(실제 시간)
        int daySeconds = Mathf.RoundToInt((Game.Settings != null ? Game.Settings.dayRealSeconds : 240f) * Bbang.Kitchen.BbangUpgrades.DayLengthScale / 10f) * 10;
        Fact("clock", daySeconds % 60 == 0 ? $"낮 {daySeconds / 60}분" : $"낮 {daySeconds / 60}분 {daySeconds % 60}초");
        Fact("sword", $"공격력 {Bbang.Kitchen.BbangUpgrades.BladeDamage}");
        foreach (var info in Bbang.Kitchen.BbangUpgrades.ForVendor(Bbang.Kitchen.UpgradeVendor.Merchant)) UpgradeCard(doc, info, "shop");
    }

    /// <summary>상인 · 부동산 공용 구매 카드: 그림 · 이름 · 단계 눈금 · 다음 효과 · 값 단추.</summary>
    private void UpgradeCard(Transform parent, Bbang.Kitchen.UpgradeInfo info, string page) {
        var kind = info.Kind;
        int level = Bbang.Kitchen.BbangUpgrades.Level(kind);
        bool maxed = Bbang.Kitchen.BbangUpgrades.IsMaxed(kind);
        int price = Bbang.Kitchen.BbangUpgrades.NextPrice(kind);
        string locked = Bbang.Kitchen.BbangUpgrades.LockReason(kind);
        bool affordable = !maxed && locked == null && Game.Inventory.CurrentMoney >= price;
        var card = BbangUI.Image(parent, BbangTheme.Panel, Color.white, "Upgrade " + info.Name);
        BbangUI.HStack(card, BbangTheme.S4, BbangUI.Pad(BbangTheme.S4, BbangTheme.S4, BbangTheme.S3, BbangTheme.S3), TextAnchor.MiddleLeft);
        BbangUI.Icon(card.transform, info.Icon, 52f, BbangTheme.Ink);
        var texts = BbangUI.Rect("Texts", card.transform);
        BbangUI.VStack(texts, BbangTheme.S1);
        BbangUI.Size(texts, -1, -1, -1, -1, 1);
        var head = Row(texts, BbangTheme.S3);
        BbangUI.Text(head, info.Name, BbangTheme.TextL, BbangTheme.Ink, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
        // 단계가 많으면(테이블 7단계) 이름과 겹치지 않게 작은 점으로 다음 줄에.
        bool many = info.MaxLevel > 4;
        var pips = Row(many ? texts : head, many ? 4f : 6f);
        float pipSize = many ? 12f : 18f;
        for (int i = 0; i < info.MaxLevel; i++) {
            var pip = BbangUI.Image(pips, BbangTheme.ShapeSmall, i < level ? BbangTheme.Ink : BbangTheme.Ink.WithAlpha(.18f), "Pip");
            BbangUI.Size(pip, pipSize, pipSize, pipSize, pipSize);
        }
        var next = Row(texts, BbangTheme.S2);
        BbangUI.Icon(next, maxed ? "check" : "up", 20f, maxed ? BbangTheme.Graphite : BbangTheme.Ink);
        Paragraph(next, maxed ? "최고 단계" : info.Effects[level], BbangTheme.TextS, maxed ? BbangTheme.Graphite : BbangTheme.Ink);
        var buy = BbangUI.Button(card.transform, maxed ? "완료" : locked != null ? "잠김" : $"{price:N0}", () => {
            if (Bbang.Kitchen.BbangUpgrades.TryBuy(kind)) Game.SaveCampaign();
            else if (!maxed && locked == null) BbangSfx.Play("fail");
            ShowPage(page, true);
        }, affordable ? ButtonStyle.Primary : ButtonStyle.Normal, maxed ? "check" : locked != null ? "lock" : "coin", BbangTheme.ControlHeightSmall);
        buy.SetInteractable(affordable);
        if (locked != null) BbangTip.Attach(buy.GetComponent<Image>(), locked);
        if (_firstSelectable == null && affordable) _firstSelectable = buy.gameObject;
    }

    // ── 수첩 ────────────────────────────────────────────────────────
    private void BuildBook() {
        var doc = Document(1180, "피퍼 타커의 수첩", null, "book");
        var tabs = Row(doc, BbangTheme.S2);
        void Tab(string id, string label, string icon) {
            var b = BbangUI.Button(tabs, label, () => { _bookTab = id; ShowPage("book"); }, _bookTab == id ? ButtonStyle.Primary : ButtonStyle.Normal, icon, BbangTheme.ControlHeightSmall);
            if (_firstSelectable == null) _firstSelectable = b.gameObject;
        }
        Tab("recipes", "조리법", "pot");
        Tab("dex", "도감", "leaf");
        Tab("explore", "탐험", "map");
        Tab("controls", "조작", "book");
        BbangUI.Scroll(doc, 560f, out var content);
        BbangUI.VStack(content, BbangTheme.S3, BbangUI.Pad(0, BbangTheme.S3, 0, 0));
        BbangUI.Fit(content, false, true);
        switch (_bookTab) {
            case "dex": BookDex(content); if (_dexItem != null) BuildDexPopup(_dexItem); break;
            case "explore": BookExplore(content); break;
            case "controls": BookControls(content); break;
            default: BookRecipes(content); break;
        }
        var actions = Row(doc, BbangTheme.S3, TextAnchor.MiddleRight);
        var spacer = BbangUI.Rect("Spacer", actions);
        BbangUI.Size(spacer, -1, -1, -1, -1, 1);
        Action(actions, "닫기", ClosePage, ButtonStyle.Normal, "cross", "Tab");
    }

    private void BookRecipes(RectTransform content) {
        var all = Game.Settings.menus.Where(m => m != null).ToList();
        int knownCount = all.Count(Bbang.Kitchen.BbangRecipes.IsUnlocked);
        Paragraph(content, $"익힌 레시피 {knownCount} / {all.Count} · 평판 {Bbang.Kitchen.BbangRecipes.Reputation} ({Bbang.Kitchen.BbangRecipes.ReputationTitle})", BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold);
        foreach (var menu in all.OrderByDescending(Bbang.Kitchen.BbangRecipes.IsUnlocked).ThenBy(m => m.tier).ThenBy(m => m.price)) {
            bool known = Bbang.Kitchen.BbangRecipes.IsUnlocked(menu);
            var card = BbangUI.Image(content, BbangTheme.Panel, known ? Color.white : new Color(.86f, .78f, .68f), "Recipe " + menu.DisplayName);
            BbangUI.HStack(card, BbangTheme.S4, BbangUI.Pad(BbangTheme.S4, BbangTheme.S4, BbangTheme.S3, BbangTheme.S3), TextAnchor.MiddleLeft);
            if (menu.sprite != null) {
                var icon = BbangUI.Sprite(card.transform, menu.sprite, 64f);
                if (!known) icon.color = BbangTheme.Ink.WithAlpha(.8f);
            }
            else BbangUI.Icon(card.transform, "pot", 48f, BbangTheme.Ink);
            var texts = BbangUI.Rect("Texts", card.transform);
            BbangUI.VStack(texts, BbangTheme.S2);
            BbangUI.Size(texts, -1, -1, -1, -1, 1);
            var head = Row(texts, BbangTheme.S3);
            BbangUI.Text(head, known ? menu.DisplayName : "??? · " + new string('★', Mathf.Clamp(menu.tier, 1, 4)), BbangTheme.TextL, BbangTheme.Ink, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
            BbangUI.Text(head, $"{menu.price:N0}원 · {StationName(menu)}", BbangTheme.TextM, BbangTheme.Graphite, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
            if (!known) {
                Paragraph(texts, $"연구 {menu.unlockPrice:N0}원", BbangTheme.TextS, BbangTheme.Graphite);
                continue;
            }
            var ingredientsRow = Row(texts, BbangTheme.S2);
            bool canMake = menu.TryGetIngredients(out var ingredients);
            if (canMake)
                foreach (var pair in ingredients) {
                    int have = Game.Inventory.GetIngredientCount(pair.Key);
                    if (have < pair.Value) canMake = false;
                    var chip = BbangUI.Image(ingredientsRow, BbangTheme.Shape, BbangTheme.Paper, "Ingredient");
                    BbangUI.HStack(chip, BbangTheme.S1, BbangUI.Pad(BbangTheme.S2, BbangTheme.S3, 2, 2), TextAnchor.MiddleLeft);
                    BbangUI.Fit(chip, true, true);
                    if (pair.Key.Icon != null) BbangUI.Sprite(chip.transform, pair.Key.Icon, 30f);
                    BbangUI.Text(chip.transform, $"{pair.Key.DisplayName} ×{pair.Value}", BbangTheme.TextS, have >= pair.Value ? BbangTheme.Ink : BbangTheme.Stamp, TextStyle.Bold)
                        .textWrappingMode = TextWrappingModes.NoWrap;
                }
            else Paragraph(texts, "레시피 미설정", BbangTheme.TextS, BbangTheme.Stamp);
            int mastery = Bbang.Kitchen.BbangRecipes.Mastery(menu);
            var side = BbangUI.Rect("Side", card.transform);
            BbangUI.VStack(side, BbangTheme.S1, null, TextAnchor.MiddleRight, false);
            var status = BbangUI.Text(side, canMake ? "만들 수 있음" : "재료 부족", BbangTheme.TextS, canMake ? BbangTheme.Ink : BbangTheme.Graphite, TextStyle.Bold, TextAlignmentOptions.Right);
            status.textWrappingMode = TextWrappingModes.NoWrap;
            var m = BbangUI.Text(side, mastery > 0 ? $"숙련 {mastery}/{Bbang.Kitchen.BbangRecipes.MaxMastery}" : "처음 만드는 요리", BbangTheme.TextXS, BbangTheme.Stamp, TextStyle.Bold, TextAlignmentOptions.Right);
            m.textWrappingMode = TextWrappingModes.NoWrap;
        }
        if (all.Count == 0) Paragraph(content, "등록된 메뉴가 없어요.", BbangTheme.TextM, BbangTheme.Graphite);
    }

    private void BookDex(RectTransform content) {
        var discovery = ItemDiscovery.EnsureInstance();
        var items = Game.Settings.items.Where(i => i != null).ToList();
        int found = items.Count(i => discovery.IsDiscovered(i.itemID));
        Paragraph(content, $"발견한 재료 {found} / {items.Count}", BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold);
        var grid = BbangUI.Rect("Grid", content);
        // 9차: 오른쪽 끝 칸이 스크롤 막대 밑으로 들어가 오른쪽 테가 가려지던 것 → 칸을 조금 좁힘.
        Grid(grid, new Vector2(200, 196), 5);
        BbangUI.Size(grid, -1, Mathf.CeilToInt(items.Count / 5f) * 208, -1, Mathf.CeilToInt(items.Count / 5f) * 208);
        foreach (var item in items) {
            bool known = discovery.IsDiscovered(item.itemID);
            var picked = item;
            var tile = BbangUI.Image(grid, BbangTheme.Slot, known ? Color.white : new Color(.8f, .8f, .78f), "Dex");
            tile.raycastTarget = true;
            BbangUI.VStack(tile, BbangTheme.S1, BbangUI.Pad(BbangTheme.S3, BbangTheme.S3), TextAnchor.UpperCenter);
            if (item.Icon != null) {
                var icon = BbangUI.Sprite(tile.transform, item.Icon, 72f);
                if (!known) icon.color = BbangTheme.Ink;
            }
            var nameLabel = BbangUI.Text(tile.transform, known ? item.DisplayName : "???", BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold, TextAlignmentOptions.Center);
            nameLabel.textWrappingMode = TextWrappingModes.NoWrap;
            nameLabel.enableAutoSizing = true;
            nameLabel.fontSizeMin = BbangTheme.TextXS;
            nameLabel.fontSizeMax = BbangTheme.TextM;
            // 어디서 나는지(지역 그림)는 발견 전에도 보여 줘서 찾아갈 수 있게 합니다.
            var where = Row(tile.transform, BbangTheme.S1, TextAnchor.MiddleCenter);
            foreach (var icon in Bbang.World.BbangDex.Sources(item).Select(src => src.Icon).Distinct().Take(4)) BbangUI.Icon(where, icon, 22f, BbangTheme.Graphite);
            BbangUI.Text(tile.transform, new string('★', Mathf.Clamp((int)item.rarity + 1, 1, 5)), BbangTheme.TextXS, known ? BbangTheme.Ink : BbangTheme.Pencil, TextStyle.Bold, TextAlignmentOptions.Center);
            var button = tile.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { _dexItem = picked; BbangSfx.Play("page"); ShowPage("book", true); });
            var fx = tile.gameObject.AddComponent<BbangButton>();
            fx.Init(button, tile, null, null, null, ButtonStyle.Tile);
        }
    }

    private void BookExplore(RectTransform content) {
        int percent = BbangRunState.RevealedPercent();
        var mod = BbangRunState.ModifierFor(Game.Date);
        var top = Row(content, BbangTheme.S5, TextAnchor.UpperLeft);
        var left = BbangUI.Rect("Left", top);
        BbangUI.VStack(left, BbangTheme.S3);
        BbangUI.Size(left, 520, -1, 520);
        var s1 = Section(left, "탐험한 숲", "map");
        var barRow = Row(s1, BbangTheme.S3);
        var bar = BbangUI.Bar(barRow, 380f, 18f, BbangTheme.Ink, BbangTheme.PaperDeep, out _);
        bar.fillAmount = percent / 100f;
        BbangUI.Text(barRow, percent + "%", BbangTheme.TextL, BbangTheme.Ink, TextStyle.Bold);
        var s2 = Section(left, "오늘의 숲 · " + mod.Title, mod.Icon);
        Paragraph(s2, mod.Description, BbangTheme.TextS, BbangTheme.Ink);
        var s3 = Section(left, "오늘의 주문서", "scroll");
        foreach (var b in BbangRunState.TodayBounties)
            Leader(s3, (b.Item != null ? b.Item.DisplayName : "재료") + $" {b.Count}개", $"+{b.Reward:N0}원", b.Claimed ? BbangTheme.Graphite : BbangTheme.Stamp, BbangTheme.TextS);
        var right = BbangUI.Rect("Right", top);
        BbangUI.VStack(right, BbangTheme.S3);
        BbangUI.Size(right, 520, -1, 520);
        var s4 = Section(right, $"발견한 장소 {BbangRunState.DiscoveredLandmarks.Count}곳", "star");
        var world = BbangDayWorld.Instance;
        if (world != null) {
            int unknown = 0;
            foreach (var mark in world.Data.Landmarks) {
                if (!BbangRunState.DiscoveredLandmarks.Contains(mark.Id)) { unknown++; continue; }
                var row = Row(s4, BbangTheme.S2);
                BbangUI.Icon(row, mark.Kind == LandmarkKind.TaxiStop ? "taxi" : BbangStories.Icon(mark.Kind), 22f, BbangTheme.Ink);
                BbangUI.Text(row, mark.Name, BbangTheme.TextS, BbangTheme.Ink, TextStyle.Bold);
            }
            if (unknown > 0) {
                var row = Row(s4, BbangTheme.S2);
                BbangUI.Icon(row, "dot", 22f, BbangTheme.Pencil);
                BbangUI.Text(row, $"??? {unknown}곳", BbangTheme.TextS, BbangTheme.Pencil);
            }
        }
        BookStories(left);
    }

    private void BookControls(RectTransform content) {
        void Line(string label, params string[] keys) {
            var row = Row(content, BbangTheme.S3);
            foreach (var k in keys) BbangUI.KeyCap(row, k, 40f);
            var t = BbangUI.Text(row, label, BbangTheme.TextM, BbangTheme.Ink);
            BbangUI.Size(t, -1, -1, -1, -1, 1);
        }
        Line("이동", "W", "A", "S", "D");
        Line("달리기 (짐승이 놀라 달아나요)", "Shift");
        Line("덤불 뒤지기, 줍기, 말 걸기", "E");
        Line("베기 · 짐승 잡기 (마우스 쪽으로)", "좌클릭", "J");
        Line("미니게임 누르기", "SPACE");
        Line("미니게임 좌우", "A", "D");
        Line("등불 켜기 (해 질 녘부터)", "F");
        Line("장소 들러 보기 (하루 한 번)", "E");
        Line("수첩", "Tab");
        Line("전체 지도", "M");
        Line("밤: 요리하고 손님에게 내가기", "E");
        Line("밤: 들고 있는 요리 버리기", "Q");
        Line("밤: 난동꾼 배트로 치기", "좌클릭", "J");
        Line("메뉴 열기 · 닫기", "Esc");
        Line("화면 UI 켜기 · 끄기", "1");
    }

    // ── 정산 ────────────────────────────────────────────────────────
    private void BuildResults() {
        var doc = Document(780, $"{Game.Date}일차 영업 마감", null, "scroll", .8f);
        Leader(doc, "판매 수입", $"+{Game.TodayRevenue:N0}원", BbangTheme.Ink);
        Leader(doc, "대접한 손님", $"{Game.TodayServed}명", BbangTheme.Ink);
        Leader(doc, "놓친 손님", $"{Game.TodayLost}명", Game.TodayLost > 0 ? BbangTheme.Stamp : BbangTheme.Ink);
        var night = Bbang.Kitchen.BbangKitchen.LastNight;
        if (night != null) {
            if (night.Tips > 0) Leader(doc, "그중 팁", $"{night.Tips:N0}원", BbangTheme.Ink);
            if (night.Served > 0) Leader(doc, "평균 별점", $"{night.AvgStars:0.0} / 3", BbangTheme.Ink);
            string delta = night.RepDelta > 0 ? $"+{night.RepDelta}" : night.RepDelta.ToString();
            Leader(doc, "평판", $"{Bbang.Kitchen.BbangRecipes.Reputation} ({delta}) · {Bbang.Kitchen.BbangRecipes.ReputationTitle}", night.RepDelta < 0 ? BbangTheme.Stamp : BbangTheme.Ink);
            if (!string.IsNullOrEmpty(night.BestDish)) Leader(doc, "오늘의 인기 메뉴", night.BestDish, BbangTheme.Ink);
            if (night.Leftovers > 0) Leader(doc, "남은 음식", $"{night.Leftovers}접시 (직원 식사)", BbangTheme.Graphite);
            // 15차: 진상 손님(먹튀 · 난동꾼) 줄은 정산 창에서 뺐어요(줄이 길어 창이 잘렸음).
            if (night.SoldOut) Leader(doc, "재료 소진", "일찍 마감", BbangTheme.Stamp);
        }
        if (night != null && night.Wages > 0) Leader(doc, "알바 일당", $"-{night.Wages:N0}원", BbangTheme.Stamp);
        if (Game.TodayRepairCost > 0) Leader(doc, "수리비", $"-{Game.TodayRepairCost:N0}원", BbangTheme.Stamp);
        BbangUI.Divider(doc, BbangTheme.Ink);
        Leader(doc, "보유금", $"{Game.Inventory.CurrentMoney:N0}원", BbangTheme.Ink, BbangTheme.TextL);
        Leader(doc, "남은 빚", $"{Game.DebtRemaining:N0}원", BbangTheme.Stamp, BbangTheme.TextL);
        float paid = 1f - Game.DebtRemaining / (float)Mathf.Max(1, Game.Settings.debtAmount);
        var barRow = Row(doc, BbangTheme.S3);
        var bar = BbangUI.Bar(barRow, 560f, 16f, BbangTheme.Stamp, BbangTheme.PaperDeep, out _);
        bar.fillAmount = paid;
        BbangUI.Text(barRow, $"상환 {Mathf.RoundToInt(paid * 100f)}%", BbangTheme.TextS, BbangTheme.Graphite, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
        if (Game.RestaurantCondition < Game.MaxRestaurantCondition)
            Action(doc, $"식당 수리 · 전부 {Game.FullRepairCost:N0}원", () => { Game.RepairRestaurant(); ShowPage("results"); }, ButtonStyle.Normal, "wrench", null, BbangTheme.ControlHeightSmall);
        var actions = Row(doc, BbangTheme.S3, TextAnchor.MiddleRight);
        Action(actions, "저장하고 끝내기", SaveAndQuit, ButtonStyle.Quiet);
        var spacer = BbangUI.Rect("Spacer", actions);
        BbangUI.Size(spacer, -1, -1, -1, -1, 1);
        var pay = Action(actions, "빚 갚기", () => { Game.RepayDebt(Game.Inventory.CurrentMoney); if (Game.Phase != DailyPhase.Ending) ShowPage("results"); }, ButtonStyle.Normal, "scroll");
        pay.SetInteractable(Game.Inventory.CurrentMoney > 0);
        var next = Action(actions, "다음 날", () => RunTransition(() => { _page = ""; BbangUI.Clear(_modalLayer); Game.ResumeGame(); Game.StartNextDay(); }), ButtonStyle.Primary, "sun");
        _firstSelectable = next.gameObject;
    }

    // ── 엔딩 ────────────────────────────────────────────────────────
    private void BuildEnding() {
        var doc = Document(860, BbangProfile.PlayerName + "의 식당", "모든 빚을 갚았습니다", "house", 0f, .8f);
        var row = Row(doc, BbangTheme.S6, TextAnchor.MiddleLeft);
        var text = Paragraph(row, $"{Game.Date}일 동안 숲과 식당을 오가며\n마지막 한 푼까지 갚아 냈습니다.\n\n이제 이 식당은 온전히 {BbangProfile.PlayerName}의 것입니다.", BbangTheme.TextL);
        BbangUI.Size(text, -1, -1, -1, -1, 1);
        var stamp = BbangUI.Image(row, BbangTheme.Ring, BbangTheme.Stamp, "Stamp");
        BbangUI.Size(stamp, 200, 200, 200, 200);
        stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, -12f);
        var t = BbangUI.Text(stamp.transform, "완납", BbangTheme.TextXXL, BbangTheme.Stamp, TextStyle.Display, TextAlignmentOptions.Center);
        BbangUI.Stretch(t.rectTransform);
        _stampTarget = stamp.rectTransform;
        _stampTarget.localScale = Vector3.one * 1.8f;
        BbangSfx.Play("stamp");
        Leader(doc, "탐험한 숲", BbangRunState.RevealedPercent() + "%", BbangTheme.Ink);
        Leader(doc, "발견한 장소", BbangRunState.DiscoveredLandmarks.Count + "곳", BbangTheme.Ink);
        var actions = Row(doc, BbangTheme.S3, TextAnchor.MiddleRight);
        var spacer = BbangUI.Rect("Spacer", actions);
        BbangUI.Size(spacer, -1, -1, -1, -1, 1);
        Action(actions, "종료", Application.Quit, ButtonStyle.Quiet);
        Action(actions, "새 계약 시작", () => { _contractSigned = false; ShowPage("contract"); }, ButtonStyle.Primary, "scroll");
    }

    // ── 일시정지 ────────────────────────────────────────────────────
    private void BuildPause() {
        var doc = Document(600, "잠시 쉬어가기", null, "hourglass");
        Action(doc, "계속하기", ClosePage, ButtonStyle.Primary, "right", "Esc");
        Action(doc, "수첩", () => ShowPage("book"), ButtonStyle.Normal, "book", "Tab");
        if (Game.Phase == DailyPhase.Exploration) Action(doc, "전체 지도", () => ShowPage("map"), ButtonStyle.Normal, "map", "M");
        if (Game.Phase == DailyPhase.Service) {
            if (Game.RestaurantCondition < Game.MaxRestaurantCondition)
                Action(doc, $"식당 수리 · {Game.FullRepairCost:N0}원", () => { Game.RepairRestaurant(); ShowPage("pause"); }, ButtonStyle.Normal, "wrench");
            Action(doc, "오늘 영업 마치기", () => { Game.ResumeGame(); Game.EndService(); }, ButtonStyle.Danger, "moon");
        }
        else Action(doc, "진행 저장", () => BbangSfx.Play(Game.SaveCampaign() ? "stamp" : "fail", .7f), ButtonStyle.Normal, "check");
        Action(doc, "설정", () => OpenSettings("pause"), ButtonStyle.Normal, "gear");
        Action(doc, "게임 종료", Application.Quit, ButtonStyle.Quiet, "cross");
    }

    // ── 귀가 확인 ───────────────────────────────────────────────────
    public void ConfirmReturnHome() {
        if (Game == null || !Game.IsGameStarted || Game.Phase != DailyPhase.Exploration || _page != "") return;
        _confirmOpenedAt = Time.unscaledTime;
        ShowPage("confirm");
    }

    private void GoHome() {
        if (_page != "confirm") return;
        _page = "";
        RunTransition(() => { BbangUI.Clear(_modalLayer); Game.EnterPreparation(); });
    }

    private void BuildConfirm() {
        var doc = Document(680, "식당으로 돌아갈까요?", null, "house");
        var bag = Game.Inventory.InventoryDict.Where(p => p.Key != null).ToList();
        if (bag.Count > 0) {
            // 재료가 많아도 카드 밖으로 넘치지 않게 줄을 바꿔 가며(6칸씩) 놓습니다. 칸은 그림 + 개수만.
            const int columns = 6;
            int rows = Mathf.CeilToInt(bag.Count / (float)columns);
            var grid = BbangUI.Rect("Bag Grid", doc);
            Grid(grid, new Vector2(88, 88), columns, BbangTheme.S2);
            BbangUI.Size(grid, -1, rows * 96f, -1, rows * 96f);
            foreach (var pair in bag) StockSlot(grid, pair.Key, pair.Value, 88f);
        }
        if (BbangRunState.TodayBounties.Count > 0) {
            var box = Section(doc, "주문서", "scroll");
            foreach (var b in BbangRunState.TodayBounties) {
                int have = BbangRunState.BountyProgress(b, Game.Inventory);
                Leader(box, (b.Item != null ? b.Item.DisplayName : "재료") + $" {have}/{b.Count}", have >= b.Count ? $"+{b.Reward:N0}원 · 완료" : "미완료",
                    have >= b.Count ? BbangTheme.Stamp : BbangTheme.Graphite, BbangTheme.TextS);
            }
        }
        var actions = Row(doc, BbangTheme.S3, TextAnchor.MiddleRight);
        var spacer = BbangUI.Rect("Spacer", actions);
        BbangUI.Size(spacer, -1, -1, -1, -1, 1);
        // 낮인데 가방이 비었으면(막 나온 참에 문 앞에서 E를 눌렀을 때 등) E는 "더 둘러보기"가 됩니다.
        _confirmEmptyDay = bag.Count == 0 && Game.CanFarm;
        var stay = Action(actions, "더 둘러보기", ClosePage, _confirmEmptyDay ? ButtonStyle.Primary : ButtonStyle.Normal, null, _confirmEmptyDay ? "E" : "Esc");
        var go = Action(actions, "돌아가기", GoHome, _confirmEmptyDay ? ButtonStyle.Normal : ButtonStyle.Primary, "house", _confirmEmptyDay ? null : "E");
        _firstSelectable = (_confirmEmptyDay ? stay : go).gameObject;
    }

    // ── 쓰러짐 ──────────────────────────────────────────────────────
    public void ShowDeath(List<string> lost) {
        _deathLost = lost ?? new List<string>();
        ShowPage("death");
    }

    private void BuildDeath() {
        var doc = Document(680, "쓰러졌다…", null, "warning");
        Paragraph(doc, _deathLost.Count > 0 ? "가방에 있던 재료를 잃었습니다." : "다행히 잃은 재료는 없어요.", BbangTheme.TextM, BbangTheme.Stamp, TextStyle.Bold);
        if (_deathLost.Count > 0) Paragraph(doc, string.Join("  ·  ", _deathLost), BbangTheme.TextS, BbangTheme.Graphite);
        var actions = Row(doc, BbangTheme.S3, TextAnchor.MiddleRight);
        var spacer = BbangUI.Rect("Spacer", actions);
        BbangUI.Size(spacer, -1, -1, -1, -1, 1);
        Action(actions, "식당으로 돌아가기", () => RunTransition(() => { _page = ""; BbangUI.Clear(_modalLayer); Game.ResumeGame(); Game.EnterPreparation(); }), ButtonStyle.Primary, "house");
    }

    // ── 전체 지도 ───────────────────────────────────────────────────
    private Texture2D _fullMap;

    private bool _mapShowAll;

    private void BuildMap() {
        var world = BbangDayWorld.Instance;
        var doc = Document(1640, "숲 지도", null, "map", 0f, .85f, world != null ? new[] {
            ("map", $"둘러본 곳 {BbangRunState.RevealedPercent()}%", (string)null),
            ("star", $"찾은 장소 {BbangRunState.DiscoveredLandmarks.Count}곳", (string)null) } : null);
        if (world == null || !world.Ready) { Paragraph(doc, "지도를 불러오는 중이에요.", BbangTheme.TextM); return; }
        _world = world;
        const int W = 1056, H = 528;
        if (_fullMap == null) _fullMap = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[W * H];
        var data = world.Data;
        Vector3 c0 = world.CellSurface(data.Center);
        // 지도 전체(마름모)가 가로로 긴 틀 안에 다 들어오게(1:1 마름모는 세로도 넓습니다)
        float fullSpan = data.Size * Mathf.Max(world.Grid.cellSize.x, world.Grid.cellSize.y * W / (float)H) * 1.02f;
        float span = fullSpan;
        if (!_mapShowAll) {
            // 탐험한 곳 + 식당 + 현재 위치가 모두 들어오게 맞춰 확대합니다.
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            void Include(Vector3 p) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            Include(world.HomePosition);
            if (world.Player != null) Include(world.Player.position);
            int half = data.Half;
            for (int ly = 0; ly < data.Size; ly += 2)
            for (int lx = 0; lx < data.Size; lx += 2) {
                int cx = lx - half + data.Center.x, cy = ly - half + data.Center.y;
                if (world.Fog.IsRevealed(cx, cy)) Include(world.CellSurface(new Vector2Int(cx, cy)));
            }
            Vector2 size = max - min;
            span = Mathf.Clamp(Mathf.Max(size.x, size.y * W / (float)H) * 1.35f, 36f, fullSpan);
            c0 = new Vector3((min.x + max.x) * .5f, (min.y + max.y) * .5f, 0f);
        }
        float k = span / W;
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            pixels[y * W + x] = SampleMap(c0 + new Vector3((x - W * .5f) * k, (y - H * .5f) * k, 0f), x, y);
        _fullMap.SetPixels32(pixels);
        _fullMap.Apply(false, false);
        var frame = BbangUI.Image(doc, BbangTheme.Shape, BbangTheme.Ink, "Map Frame");
        BbangUI.Size(frame, 1536, 768, 1536, 768);
        var raw = BbangUI.Stretch(BbangUI.Rect("Map", frame.transform), 4, 4, 4, 4).gameObject.AddComponent<RawImage>();
        BbangMonochrome.Apply(raw);
        raw.texture = _fullMap;
        var markers = BbangUI.Stretch(BbangUI.Rect("Markers", frame.transform), 4, 4, 4, 4);
        Canvas.ForceUpdateCanvases();
        PlaceMarkers(markers, c0, span, true);
        var legend = Row(doc, BbangTheme.S5, TextAnchor.MiddleLeft);
        void Legend(string icon, string label, Color color) {
            var r = Row(legend, BbangTheme.S2);
            BbangUI.Icon(r, icon, 24f, color);
            BbangUI.Text(r, label, BbangTheme.TextS, BbangTheme.Ink).textWrappingMode = TextWrappingModes.NoWrap;
        }
        Legend("dot", "나", BbangTheme.Stamp);
        Legend("house", "식당", BbangTheme.Ink);
        Legend("taxi", "택시 정류장", BbangTheme.Ink);
        Legend("star", "발견한 장소", BbangTheme.Ink);
        Legend("chest", "보급 상자", BbangTheme.Ink);
        var spacer = BbangUI.Rect("Spacer", legend);
        BbangUI.Size(spacer, -1, -1, -1, -1, 1);
        Action(legend, _mapShowAll ? "탐험한 곳 확대" : "숲 전체 보기", () => { _mapShowAll = !_mapShowAll; ShowPage("map"); },
            ButtonStyle.Chip, _mapShowAll ? "pin" : "map", null, BbangTheme.ControlHeightSmall);
        Action(legend, "닫기", ClosePage, ButtonStyle.Normal, null, "M", BbangTheme.ControlHeightSmall);
    }
}

/// <summary>UI 요소가 천천히 떠오르내리는 연출.</summary>
public sealed class BbangFloatUI : MonoBehaviour {
    private RectTransform _rt;
    private Vector2 _base;
    private void Start() { _rt = (RectTransform)transform; _base = _rt.anchoredPosition; }
    private void Update() {
        if (_rt == null) return;
        _rt.anchoredPosition = _base + new Vector2(0f, Mathf.Sin(Time.unscaledTime * 1.3f) * 8f);
        _rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * .9f) * 1.5f);
    }
}
