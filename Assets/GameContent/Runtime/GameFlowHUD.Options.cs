using System.Collections.Generic;
using System.Linq;
using Bbang.FX;
using Bbang.Kitchen;
using Bbang.UI;
using Bbang.World;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 6차 피드백으로 새로 생긴 창들: 사장님 이름 입력 · 설정 · 비둘기 부동산 · 도감 상세 팝업.
/// </summary>
public partial class GameFlowHUD {
    // ── 이름 입력(계약서 양수인 칸) ──────────────────────────────────
    private string _nameDraft;

    private void NameField(Transform parent) {
        if (_nameDraft == null) _nameDraft = BbangProfile.PlayerName;
        var box = BbangUI.Image(parent, BbangTheme.Slot, Color.white, "Name Field");
        box.raycastTarget = true;
        BbangUI.Size(box, 360, 76, 420, 76);
        var area = BbangUI.Stretch(BbangUI.Rect("Text Area", box.transform), 18, 10, 18, 12);
        area.gameObject.AddComponent<RectMask2D>();
        var placeholder = BbangUI.Text(area, BbangProfile.DefaultName, BbangTheme.TextXL, BbangTheme.Pencil, TextStyle.Display, TextAlignmentOptions.Left);
        BbangUI.Stretch(placeholder.rectTransform);
        placeholder.textWrappingMode = TextWrappingModes.NoWrap;
        var text = BbangUI.Text(area, "", BbangTheme.TextXL, BbangTheme.Ink, TextStyle.Display, TextAlignmentOptions.Left);
        BbangUI.Stretch(text.rectTransform);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        var input = box.gameObject.AddComponent<TMP_InputField>();
        input.textViewport = area;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.characterLimit = BbangProfile.MaxLength;
        input.customCaretColor = true;
        input.caretColor = BbangTheme.Ink;
        input.caretWidth = 3;
        input.selectionColor = BbangTheme.Ink.WithAlpha(.25f);
        input.transition = Selectable.Transition.None;
        input.text = _nameDraft == BbangProfile.DefaultName ? "" : _nameDraft;
        input.onValueChanged.AddListener(v => _nameDraft = BbangProfile.Clean(v));
        var pencil = BbangUI.Icon(box.transform, "pencil", 26f, BbangTheme.Graphite);
        BbangUI.GetOrAdd<LayoutElement>(pencil.gameObject).ignoreLayout = true;
        BbangUI.Place(pencil.rectTransform, new Vector2(1f, .5f), new Vector2(1f, .5f), new Vector2(-14f, 2f), new Vector2(26f, 26f));
        _firstSelectable = box.gameObject;
    }

    // ── 설정 ────────────────────────────────────────────────────────
    private string _settingsReturn = "";

    public void OpenSettings(string returnPage) {
        _settingsReturn = returnPage == "settings" ? _settingsReturn : returnPage ?? "";
        ShowPage("settings");
    }

    private void CloseSettings() {
        if (!string.IsNullOrEmpty(_settingsReturn)) ShowPage(_settingsReturn);
        else ClosePage();
    }

    private void BuildSettings() {
        var doc = Document(860, "설정", null, "gear");
        void Stepper(string icon, string label, string value, float fill, System.Action<int> step) {
            var row = Row(doc, BbangTheme.S3);
            var bg = row.gameObject.AddComponent<Image>();
            BbangMonochrome.Apply(bg); // 9차: 직접 붙인 그림도 만들자마자 흑백(설정 창 +/- 때 노랗게 비치던 것)
            bg.sprite = BbangTheme.Panel;
            bg.type = BbangTheme.TypeFor(bg.sprite);
            bg.color = Color.white;
            row.GetComponent<HorizontalLayoutGroup>().padding = BbangUI.Pad(BbangTheme.S4, BbangTheme.S3, BbangTheme.S2, BbangTheme.S2);
            BbangUI.Icon(row, icon, 32f, BbangTheme.Ink);
            var l = BbangUI.Text(row, label, BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold);
            l.textWrappingMode = TextWrappingModes.NoWrap;
            BbangUI.Size(l, 200, -1, 200);
            var spacer = BbangUI.Rect("Spacer", row);
            BbangUI.Size(spacer, -1, -1, -1, -1, 1);
            var minus = BbangUI.IconButton(row, "minus", () => { step(-1); ShowPage("settings", true); }, null, null, 48f, ButtonStyle.Normal);
            if (_firstSelectable == null) _firstSelectable = minus.gameObject;
            var mid = BbangUI.Rect("Value", row);
            BbangUI.VStack(mid, BbangTheme.S1, null, TextAnchor.MiddleCenter, false);
            BbangUI.Size(mid, 200, -1, 200);
            var v = BbangUI.Text(mid, value, BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold, TextAlignmentOptions.Center);
            v.textWrappingMode = TextWrappingModes.NoWrap;
            if (fill >= 0f) BbangUI.Bar(mid, 180f, 12f, BbangTheme.Ink, BbangTheme.PaperDeep, out _).fillAmount = fill;
            BbangUI.IconButton(row, "plus", () => { step(1); ShowPage("settings", true); }, null, null, 48f, ButtonStyle.Normal);
        }
        string Percent(float v) => Mathf.RoundToInt(v * 100f) + "%";
        Stepper("volume", "전체 소리", Percent(BbangOptions.Master), BbangOptions.Master, BbangOptions.StepMaster);
        Stepper("bolt", "효과음", Percent(BbangOptions.Sfx), BbangOptions.Sfx, BbangOptions.StepSfx);
        Stepper("wave", "배경 소리", Percent(BbangOptions.Ambience), BbangOptions.Ambience, BbangOptions.StepAmbience);
        Stepper("screen", "화면", BbangOptions.Fullscreen ? "전체 화면" : "창 모드", -1f, _ => BbangOptions.ToggleFullscreen());
        var res = BbangOptions.CurrentResolution;
        Stepper("expand", "해상도", $"{res.x} × {res.y}", -1f, BbangOptions.StepResolution);
        Stepper("spark", "화면 흔들림", BbangOptions.Shake <= 0f ? "끔" : BbangOptions.Shake < 1f ? "약하게" : "보통", BbangOptions.Shake, BbangOptions.StepShake);
        Stepper("talk", "대사 속도", BbangOptions.TextSpeedNames[BbangOptions.TextSpeed], -1f, BbangOptions.StepTextSpeed);
        var actions = Row(doc, BbangTheme.S3, TextAnchor.MiddleRight);
        var gap = BbangUI.Rect("Spacer", actions);
        BbangUI.Size(gap, -1, -1, -1, -1, 1);
        Action(actions, "닫기", CloseSettings, ButtonStyle.Primary, "check", Game != null && Game.IsGameStarted ? "Esc" : null);
    }

    // ── 비둘기 부동산 ───────────────────────────────────────────────
    private string _realtyReturn = "prepare";

    /// <summary>식당 안 부동산 비둘기에게 말을 걸었을 때(닫으면 주방으로).</summary>
    public void OpenRealtyFromWorld() {
        if (Game == null || Game.Phase != DailyPhase.Preparation) return;
        _realtyReturn = "";
        ShowPage("realty");
    }

    private void LeaveRealty() {
        if (_realtyReturn == "prepare") ShowPage("prepare");
        else ClosePage();
    }

    private void BuildRealty() {
        var size = BbangKitchenLayout.RoomSize(BbangUpgrades.Level(UpgradeKind.Room));
        var doc = Document(1180, "비둘기 부동산", null, "home", facts: new[] { ("coin", $"{Game.Inventory.CurrentMoney:N0}원", (string)null) });
        var columns = Row(doc, BbangTheme.S6, TextAnchor.UpperLeft);
        // 왼쪽: 지금 식당 평면도(다음 단계 크기를 점선으로)
        var plan = BbangUI.Image(columns, BbangTheme.Panel, Color.white, "Floor Plan");
        BbangUI.Size(plan, 460, 400, 460, 400);
        var drawing = BbangUI.Stretch(BbangUI.Rect("Drawing", plan.transform), 20, 60, 20, 20);
        int roomLevel = BbangUpgrades.Level(UpgradeKind.Room);
        var nextSize = BbangKitchenLayout.RoomSize(Mathf.Min(roomLevel + 1, BbangKitchenLayout.MaxRoomLevel));
        float scale = Mathf.Min(420f / nextSize.x, 320f / nextSize.y);
        RectTransform Block(Sprite sprite, Color color, Vector2 cellSize, string name) {
            var img = BbangUI.Image(drawing, sprite, color, name);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = cellSize * scale;
            return rt;
        }
        if (nextSize != size) Block(BbangTheme.Outline, BbangTheme.Graphite, nextSize, "Next Size");
        var floor = Block(BbangTheme.Shape, BbangTheme.PaperDeep, size, "Floor");
        foreach (var t in BbangKitchenLayout.Tables(roomLevel, BbangUpgrades.Level(UpgradeKind.Seats))) {
            var dot = BbangUI.Image(drawing, BbangTheme.Circle, BbangTheme.Ink, "Table");
            var rt = dot.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            rt.sizeDelta = Vector2.one * Mathf.Max(10f, scale * .9f);
            rt.anchoredPosition = new Vector2((t.x + .5f - size.x * .5f) * scale, (t.y + .5f - size.y * .5f) * scale);
        }
        floor.SetAsFirstSibling();
        var caption = Row(plan.transform, BbangTheme.S3, TextAnchor.MiddleCenter);
        BbangUI.GetOrAdd<LayoutElement>(caption.gameObject).ignoreLayout = true;
        BbangUI.Place(caption, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 14f), new Vector2(420f, 36f));
        BbangUI.Icon(caption, "expand", 24f, BbangTheme.Ink);
        BbangUI.Text(caption, $"{size.x} × {size.y}", BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
        BbangUI.Icon(caption, "table", 24f, BbangTheme.Ink);
        BbangUI.Text(caption, $"{BbangUpgrades.Tables}", BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
        // 오른쪽: 넓히기 · 좌석 늘리기
        var right = BbangUI.Rect("Deals", columns);
        BbangUI.VStack(right, BbangTheme.S3);
        BbangUI.Size(right, 580, -1, 580);
        foreach (var info in BbangUpgrades.ForVendor(UpgradeVendor.Realtor)) UpgradeCard(right, info, "realty");
        KitchenSlotsCard(right);
        Paragraph(right, "구구 씨: 벽은 오늘 밤 영업 전에 다 뚫어 놓을게요. 구구.", BbangTheme.TextS, BbangTheme.Graphite);
        var actions = Row(doc, BbangTheme.S3, TextAnchor.MiddleRight);
        var gap = BbangUI.Rect("Spacer", actions);
        BbangUI.Size(gap, -1, -1, -1, -1, 1);
        Action(actions, _realtyReturn == "prepare" ? "준비로 돌아가기" : "주방으로", LeaveRealty, ButtonStyle.Normal, "left", "Esc");
    }

    /// <summary>
    /// 15차: 식당을 넓힐 때마다 주방 조리대 한 자리. 자리마다 도마 · 화덕 · 오븐 · 음료대 중 하나를 골라 놓아요(값 없이 언제든 바꿈).
    /// 아직 안 넓힌 자리는 자물쇠와 필요한 단계만.
    /// </summary>
    private void KitchenSlotsCard(Transform parent) {
        var card = BbangUI.Image(parent, BbangTheme.Panel, Color.white, "Kitchen Slots");
        BbangUI.VStack(card, BbangTheme.S2, BbangUI.Pad(BbangTheme.S4, BbangTheme.S4, BbangTheme.S3, BbangTheme.S3));
        BbangUI.Fit(card, false, true);
        var head = Row(card.transform, BbangTheme.S3);
        BbangUI.Icon(head, "pot", 40f, BbangTheme.Ink);
        BbangUI.Text(head, "주방 조리대 더 놓기", BbangTheme.TextL, BbangTheme.Ink, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
        int open = BbangUpgrades.ExtraStationSlots;
        for (int i = 0; i < BbangKitchenLayout.MaxRoomLevel; i++) {
            var row = Row(card.transform, BbangTheme.S1);
            var num = BbangUI.Text(row, $"{i + 1}", BbangTheme.TextM, i < open ? BbangTheme.Ink : BbangTheme.Pencil, TextStyle.Bold, TextAlignmentOptions.Center);
            num.textWrappingMode = TextWrappingModes.NoWrap;
            BbangUI.Size(num, 26, -1, 26);
            if (i >= open) {
                BbangUI.Icon(row, "lock", 24f, BbangTheme.Pencil);
                BbangUI.Text(row, $"식당 넓히기 {i + 1}단계", BbangTheme.TextS, BbangTheme.Pencil, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
                continue;
            }
            foreach (var kind in BbangUpgrades.ExtraChoices) {
                int slot = i;
                var k = kind;
                bool on = BbangUpgrades.ExtraStation(i) == kind;
                var b = BbangUI.Button(row, StationName(kind), () => {
                    if (Game == null || Game.Phase != DailyPhase.Preparation) return;
                    BbangUpgrades.SetExtraStation(slot, k);
                    Game.SaveCampaign();
                    ShowPage("realty", true);
                }, on ? ButtonStyle.Primary : ButtonStyle.Normal, StationIcon(kind), BbangTheme.ControlHeightSmall);
                if (_firstSelectable == null) _firstSelectable = b.gameObject;
            }
        }
    }

    private static string StationName(StationKind kind) => kind switch {
        StationKind.Board => "도마", StationKind.Oven => "오븐", StationKind.Drinks => "음료대", _ => "화덕"
    };

    private static string StationIcon(StationKind kind) => kind switch {
        StationKind.Board => "knife", StationKind.Oven => "oven", StationKind.Drinks => "glass", _ => "flame"
    };

    // ── 도감 상세 팝업 ──────────────────────────────────────────────
    private ItemSO _dexItem;

    private void CloseDexPopup() {
        _dexItem = null;
        ShowPage("book", true);
    }

    private void BuildDexPopup(ItemSO item) {
        var discovery = ItemDiscovery.EnsureInstance();
        bool known = discovery.IsDiscovered(item.itemID);
        var dim = Dim(.55f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(CloseDexPopup);
        var card = BbangUI.Card(_modalLayer, "Dex Popup", false, 10f);
        var crt = card.rectTransform;
        BbangUI.Place(crt, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(900f, 0f));
        BbangUI.VStack(card, BbangTheme.S3, BbangUI.Pad(BbangTheme.S6, BbangTheme.S6, BbangTheme.S6, BbangTheme.S5));
        BbangUI.Fit(card, false, true);
        var close = BbangUI.IconButton(card.transform, "cross", CloseDexPopup, "닫기", null, 52f, ButtonStyle.Danger);
        BbangUI.GetOrAdd<LayoutElement>(close.gameObject).ignoreLayout = true;
        BbangUI.Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(.5f, .5f), new Vector2(-10f, -8f), new Vector2(52f, 52f));

        // 머리: 큰 그림 · 이름 · 별
        var head = Row(card.transform, BbangTheme.S5);
        var frame = BbangUI.Image(head, BbangTheme.Slot, Color.white, "Frame");
        BbangUI.Size(frame, 140, 140, 140, 140);
        if (item.Icon != null) {
            var big = BbangUI.Sprite(frame.transform, item.Icon, 104f);
            BbangUI.Place(big.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(104f, 104f));
            if (!known) big.color = BbangTheme.Ink;
        }
        var titles = BbangUI.Rect("Titles", head);
        BbangUI.VStack(titles, BbangTheme.S1);
        BbangUI.Size(titles, -1, -1, -1, -1, 1);
        BbangUI.Text(titles, known ? item.DisplayName : "???", BbangTheme.TextXL, BbangTheme.Ink, TextStyle.Display).textWrappingMode = TextWrappingModes.NoWrap;
        BbangUI.Text(titles, new string('★', Mathf.Clamp((int)item.rarity + 1, 1, 5)) + "  " + item.rarity, BbangTheme.TextS, BbangTheme.Graphite, TextStyle.Bold);
        if (known && !string.IsNullOrWhiteSpace(item.itemDesc)) Paragraph(titles, item.itemDesc, BbangTheme.TextS, BbangTheme.Graphite);
        else if (!known) Paragraph(titles, "아직 손에 넣어 본 적 없는 재료예요.", BbangTheme.TextS, BbangTheme.Graphite);
        BbangUI.Divider(card.transform, BbangTheme.Ink.WithAlpha(.4f));

        void Label(Transform parent, string icon, string text) {
            var r = Row(parent, BbangTheme.S2);
            BbangUI.Icon(r, icon, 24f, BbangTheme.Ink);
            BbangUI.Text(r, text, BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
        }
        // 출현 위치: 지역 · 서식지 · 동물(발견 전에도 알려 줍니다)
        Label(card.transform, "pin", "출현 위치");
        var places = BbangUI.Rect("Places", card.transform);
        var flow = BbangUI.HStack(places, BbangTheme.S2, null, TextAnchor.MiddleLeft);
        flow.childForceExpandWidth = false;
        var sources = BbangDex.Sources(item).ToList();
        if (sources.Count == 0) Paragraph(places, "알려진 곳이 없어요.", BbangTheme.TextS, BbangTheme.Graphite);
        foreach (var src in sources.Take(6)) {
            var chip = BbangUI.Image(places, BbangTheme.Shape, BbangTheme.PaperShade, "Place");
            BbangUI.HStack(chip, BbangTheme.S1, BbangUI.Pad(BbangTheme.S2, BbangTheme.S3, BbangTheme.S1, BbangTheme.S1), TextAnchor.MiddleLeft);
            BbangUI.Fit(chip, true, true);
            BbangUI.Icon(chip.transform, src.Icon, 24f, BbangTheme.Ink);
            BbangUI.Text(chip.transform, src.Label, BbangTheme.TextS, BbangTheme.Ink, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
        }
        if (sources.Count > 6) BbangUI.Text(places, $"+{sources.Count - 6}", BbangTheme.TextS, BbangTheme.Graphite, TextStyle.Bold);
        var facts = Row(card.transform, BbangTheme.S5);
        void Fact(string icon, string text, string tip) {
            var r = Row(facts, BbangTheme.S2);
            var i = BbangUI.Icon(r, icon, 22f, BbangTheme.Graphite);
            BbangUI.Text(r, text, BbangTheme.TextS, BbangTheme.Graphite, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
            BbangTip.Attach(i, tip);
        }
        // 7차: 날짜로 막던 규칙이 없어져서 "N일차부터" 대신 이 재료가 나는 큰 지역을 적습니다.
        if (item.habitat != ForageHabitat.None) {
            var region = Bbang.World.BbangRegions.RegionOf(Bbang.World.BbangRegions.AllHabitats.First(h => (item.habitat & h) != 0));
            Fact(Bbang.World.BbangRegions.Icon(region), Bbang.World.BbangRegions.Title(region), "이 재료가 특산품인 큰 지역");
        }
        Fact(BbangGather.StyleIcon(item), BbangGather.StyleName(item), "채집할 때 하는 미니게임");

        // 숙련도: 모을수록 빨라지고 10이면 미니게임 없이 바로 챙깁니다.
        // 9차: 숙련도 숫자만 보여 줘요("채집 속도 +N%" 같은 효과 설명은 뺌).
        int level = PlayerSkillLevel.LevelOf(item);
        var mastery = Row(card.transform, BbangTheme.S3);
        BbangUI.Icon(mastery, "hand", 24f, BbangTheme.Ink);
        BbangUI.Text(mastery, $"숙련도 {level}/{BbangGather.MaxLevel}", BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
        var bar = BbangUI.Bar(mastery, 260f, 16f, BbangTheme.Ink, BbangTheme.PaperDeep, out _);
        bar.fillAmount = level / (float)BbangGather.MaxLevel;

        // 쓰이는 요리
        var uses = BbangRecipes.All.Where(m => BbangRecipes.Ingredients(m).ContainsKey(item)).OrderBy(m => m.tier).ToList();
        var unlocks = BbangRecipes.All.Where(m => m.unlockOnFind == item).ToList();
        if (uses.Count > 0) {
            Label(card.transform, "pot", "이 재료로 만드는 요리");
            var dishes = Row(card.transform, BbangTheme.S2);
            foreach (var menu in uses.Take(8)) {
                bool menuKnown = BbangRecipes.IsUnlocked(menu);
                var slot = BbangUI.Image(dishes, BbangTheme.Slot, Color.white, "Dish");
                BbangUI.Size(slot, 76, 76, 76, 76);
                if (menu.sprite != null) {
                    var dish = BbangUI.Sprite(slot.transform, menu.sprite, 56f);
                    BbangUI.Place(dish.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(56f, 56f));
                    if (!menuKnown) dish.color = BbangTheme.Ink;
                }
                BbangTip.Attach(slot, menuKnown ? menu.DisplayName : "??? · 아직 모르는 요리");
            }
            if (uses.Count > 8) BbangUI.Text(dishes, $"+{uses.Count - 8}", BbangTheme.TextM, BbangTheme.Graphite, TextStyle.Bold);
        }
        if (unlocks.Count > 0)
            Paragraph(card.transform, (known ? "처음 찾았을 때 떠오른 요리: " : "처음 찾으면 새 요리가 떠올라요: ") +
                string.Join(" · ", unlocks.Select(m => known ? m.DisplayName : "???")), BbangTheme.TextS, BbangTheme.Ink, TextStyle.Bold);
    }
}
