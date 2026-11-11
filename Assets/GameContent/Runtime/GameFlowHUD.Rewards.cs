using System.Collections.Generic;
using System.Linq;
using Bbang.FX;
using Bbang.UI;
using Bbang.World;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 무언가를 "얻었을 때"의 연출: 새 레시피 · 업그레이드는 화면 가운데 큰 보상 카드로, 처음 얻은 재료는 가방 위 도감 쪽지로,
/// 가방이 가득 차면 가방이 빨갛게 흔들리며 소리로 알려 주고, 담을지 버릴지 고르는 창을 띄웁니다.
/// </summary>
public partial class GameFlowHUD {
    private RectTransform _spotLayer;

    private sealed class Spot {
        public Sprite Icon;
        public string Kicker, Title, Body, Stamp, Sound;
        /// <summary>9차: 이름 위에 작게 한 줄(예: "레시피를 획득했다!"). 없으면 이름만.</summary>
        public string Headline;
    }

    private readonly Queue<Spot> _spots = new();
    private RectTransform _spotCard, _spotStamp;
    private CanvasGroup _spotGroup;
    private float _spotBorn = -99f, _spotLife;

    private void BuildRewards() {
        Bbang.Kitchen.BbangRecipes.Learned += OnRecipeLearned;
        PlayerInventory.FirstFound += OnFirstFound;
        PlayerInventory.BagFull += OnBagFull;
        Bbang.Kitchen.BbangUpgrades.Bought += OnUpgradeBought;
    }

    private void DisposeRewards() {
        Bbang.Kitchen.BbangRecipes.Learned -= OnRecipeLearned;
        PlayerInventory.FirstFound -= OnFirstFound;
        PlayerInventory.BagFull -= OnBagFull;
        Bbang.Kitchen.BbangUpgrades.Bought -= OnUpgradeBought;
    }

    // ── 큰 보상 카드 ────────────────────────────────────────────────
    /// <summary>화면 가운데 위쪽에 잠깐 떠오르는 보상 카드. 여러 개면 차례로 보여 줍니다(게임은 멈추지 않습니다).</summary>
    public void Spotlight(Sprite icon, string kicker, string title, string body, string stamp = "NEW", string sound = "discover", string headline = null) {
        _spots.Enqueue(new Spot { Icon = icon, Kicker = kicker, Title = title, Body = body, Stamp = stamp, Sound = sound, Headline = headline });
    }

    private void OnRecipeLearned(MenuSO menu, string source) {
        if (menu == null) return;
        string kicker = source switch {
            "research" => "연구 완료 · 새 레시피",
            "guest" => "손님이 두고 간 레시피 쪽지",
            "landmark" => "장소에서 찾은 레시피 쪽지",
            "cache" => "보급 상자 속 레시피 쪽지",
            "find" => "새 재료로 떠오른 요리",
            _ => "레시피 쪽지 발견"
        };
        var ingredients = Bbang.Kitchen.BbangRecipes.Ingredients(menu);
        string parts = string.Join(" · ", ingredients.Select(p => p.Key.DisplayName + (p.Value > 1 ? "×" + p.Value : "")));
        // 9차: 이름만 뜨면 무슨 카드인지 헷갈려서, 이름 위에 "레시피를 획득했다!" 한 줄만 더합니다.
        Spotlight(menu.sprite, kicker, menu.DisplayName, $"판매가 {menu.price:N0}원 · {StationName(menu)}\n재료: {parts}", "NEW", "discover", "레시피를 획득했다!");
    }

    private void OnUpgradeBought(Bbang.Kitchen.UpgradeKind kind, int level) {
        var info = Bbang.Kitchen.BbangUpgrades.Info(kind);
        Spotlight(BbangTheme.Icon(info.Icon), info.Vendor == Bbang.Kitchen.UpgradeVendor.Realtor ? "비둘기 부동산 공사 끝" : "떠돌이 상인에게 산 도구", $"{info.Name} {level}단계", info.Effects[Mathf.Clamp(level - 1, 0, info.Effects.Length - 1)], "UP", "success");
    }

    // 8차: 보상 카드는 그림 + 이름만, 짧게(1.8초). 좌클릭하면 바로 넘깁니다(그 클릭으로 공격하지 않음).
    private int _spotSkipFrame = -1;

    /// <summary>이번 좌클릭은 보상 카드를 넘기는 데 썼는지(낮 공격이 같은 클릭에 나가지 않게).</summary>
    public bool ClickSwallowed => _spotSkipFrame == Time.frameCount || (_spotCard != null && _spotGroup != null && _spotGroup.alpha > .3f);

    private void BuildSpotCard(Spot spot) {
        if (_spotCard != null) Destroy(_spotCard.gameObject);
        var card = BbangUI.Card(_spotLayer, "Spotlight", false, 10f);
        _spotCard = card.rectTransform;
        BbangUI.Place(_spotCard, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, 60f), Vector2.zero);
        BbangUI.HStack(card, BbangTheme.S5, BbangUI.Pad(BbangTheme.S6, BbangTheme.S7, BbangTheme.S4, BbangTheme.S4), TextAnchor.MiddleLeft);
        BbangUI.Fit(card, true, true);
        if (spot.Icon != null) {
            var icon = BbangUI.Image(card.transform, spot.Icon, Color.white, "Icon");
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            BbangUI.Size(icon, 104, 104, 104, 104);
        }
        var texts = BbangUI.Rect("Texts", card.transform);
        BbangUI.VStack(texts, 0f, null, TextAnchor.MiddleLeft);
        if (!string.IsNullOrEmpty(spot.Headline)) {
            var headline = BbangUI.Text(texts, spot.Headline, BbangTheme.TextM, BbangTheme.Graphite, TextStyle.Bold);
            headline.textWrappingMode = TextWrappingModes.NoWrap;
        }
        var title = BbangUI.Text(texts, spot.Title, BbangTheme.TextXL, BbangTheme.Ink, TextStyle.Display);
        title.textWrappingMode = TextWrappingModes.NoWrap;
        _spotStamp = null;
        _spotGroup = card.gameObject.AddComponent<CanvasGroup>();
        _spotGroup.blocksRaycasts = false;
        _spotGroup.alpha = 0f;
        _spotBorn = Time.unscaledTime;
        _spotLife = string.IsNullOrEmpty(spot.Headline) ? 1.8f : 2.2f;
        BbangSfx.Play(spot.Sound ?? "discover", .9f);
    }

    private void UpdateSpotlight() {
        if (_spotLayer == null) return;
        // 장면 전환 중에는 기다렸다가 화면이 열리면 보여 줍니다.
        if (_transitionBusy) { if (_spotCard != null) _spotBorn += Time.unscaledDeltaTime; return; }
        float age = Time.unscaledTime - _spotBorn;
        if (_spotCard == null || age > _spotLife) {
            if (_spotCard != null) { Destroy(_spotCard.gameObject); _spotCard = null; }
            // 수첩 · 지도 · 가방 꽉 참 같은 창이 열려 있으면 창을 가리지 않게 닫힐 때까지 기다립니다.
            bool blocked = _page == "bagswap" || _page == "book" || _page == "map" || _page == "pause" || _page == "settings"
                           || _page == "confirm" || _page == "death" || TalkShowing;
            if (_spots.Count > 0 && !blocked) BuildSpotCard(_spots.Dequeue());
            return;
        }
        // 좌클릭: 바로 사라지게(남은 카드가 있으면 이어서).
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && age > .12f && age < _spotLife - .15f) {
            _spotSkipFrame = Time.frameCount;
            _spotLife = age + .15f;
        }
        float appear = Mathf.Clamp01(age / .18f);
        float vanish = Mathf.Clamp01((_spotLife - age) / .3f);
        float ease = 1f - (1f - appear) * (1f - appear) * (1f - appear);
        _spotGroup.alpha = Mathf.Min(appear, vanish);
        _spotCard.localScale = Vector3.one * Mathf.Lerp(1.15f, 1f, ease);
    }

    // ── 처음 얻은 재료: 도감 쪽지 ────────────────────────────────────
    private RectTransform _dexNote;
    private CanvasGroup _dexGroup;
    private float _dexBorn = -99f;
    private readonly Queue<ItemSO> _dexQueue = new();

    private void OnFirstFound(ItemSO item) {
        if (item == null || Game == null || !Game.IsGameStarted) return;
        _dexQueue.Enqueue(item);
    }

    private void UpdateDexNote() {
        if (_explore == null) return;
        float age = Time.unscaledTime - _dexBorn;
        if (_dexNote != null && age > 1.8f) { Destroy(_dexNote.gameObject); _dexNote = null; }
        if (_dexNote == null && _dexQueue.Count > 0 && !_transitionBusy && _page == "" && !TalkShowing) {
            var item = _dexQueue.Dequeue();
            var card = BbangUI.Card(_explore, "Dex Note", true, 4f);
            _dexNote = card.rectTransform;
            BbangUI.Place(_dexNote, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 176f), Vector2.zero);
            BbangUI.HStack(card, BbangTheme.S3, BbangUI.Pad(BbangTheme.S3, BbangTheme.S5, BbangTheme.S2, BbangTheme.S2), TextAnchor.MiddleLeft);
            BbangUI.Fit(card, true, true);
            if (item.Icon != null) BbangUI.Sprite(card.transform, item.Icon, 44f);
            BbangUI.Text(card.transform, item.DisplayName, BbangTheme.TextM, BbangTheme.Paper, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
            _dexGroup = card.gameObject.AddComponent<CanvasGroup>();
            _dexGroup.blocksRaycasts = false;
            _dexBorn = Time.unscaledTime;
            BbangSfx.Play("pop", .8f, 1.3f);
        }
        if (_dexNote != null) {
            age = Time.unscaledTime - _dexBorn;
            _dexGroup.alpha = Mathf.Min(Mathf.Clamp01(age / .15f), Mathf.Clamp01((1.8f - age) / .3f));
            _dexNote.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, Mathf.Clamp01(age / .2f));
            _dexNote.anchoredPosition = new Vector2(0f, 176f + Mathf.Clamp01(age / .2f) * 8f);
        }
    }

    // ── 가방이 가득 참 ──────────────────────────────────────────────
    private float _bagFull, _bagFullAt;

    private void OnBagFull(ItemSO item, int count) {
        TutorialBagFull();
        if (Game == null || !Game.IsGameStarted || Game.Phase != DailyPhase.Exploration) return;
        _bagFull = 1f;
        if (Time.unscaledTime - _bagFullAt > .6f) BbangSfx.Play("bagfull", 1f);
        _bagFullAt = Time.unscaledTime;
    }

    /// <summary>가방 칸이 빨갛게 번쩍이고 흔들립니다. RefreshBag가 그린 칸 위에 덧칠합니다.</summary>
    private void UpdateBagFullFx() {
        if (_bagSlots == null) return;
        float before = _bagFull;
        _bagFull = Mathf.MoveTowards(_bagFull, 0f, Time.unscaledDeltaTime * .9f);
        if (before <= 0f && _bagFull <= 0f) return;
        float t = Time.unscaledTime;
        float shake = _bagFull > .55f ? Mathf.Sin(t * 60f) * 10f * (_bagFull - .55f) : 0f;
        if (_bagRoot != null) _bagRoot.anchoredPosition = new Vector2(shake, Edge);
        float pulse = _bagFull * (.6f + .4f * Mathf.Sin(t * 14f));
        foreach (var slot in _slots) {
            if (slot.frame == null || !slot.frame.gameObject.activeSelf) continue;
            slot.frame.color = Color.Lerp(Color.white, BbangTheme.Hex(0xE8563A), pulse * .75f);
        }
        _bagLabel.text = _bagFull > .05f ? "가득!" : _bagLabel.text;
        _bagLabel.color = Color.Lerp(BbangTheme.Paper, BbangTheme.Pencil, Mathf.Clamp01(_bagFull * 2f) * (.5f + .5f * Mathf.Sin(t * 14f)));
        if (_bagFull <= 0f) { _bagSignature = -1; _bagLabel.color = BbangTheme.Paper; }
    }

    // ── 가득 찬 가방: 버리고 담을지, 두고 갈지 ──────────────────────────
    private ItemSO _swapItem;
    private int _swapCount;
    private System.Action _swapTaken, _swapDeclined;

    /// <summary>
    /// 가방이 가득 차 item을 담지 못했을 때 고르는 창을 엽니다. 가방에서 한 묶음을 내려놓으면(바닥에 떨어져 다시 주울 수 있음)
    /// 새 재료를 담고 onTaken을 부릅니다. "두고 가기"를 고르면 onDeclined를 부릅니다.
    /// </summary>
    public bool OfferBagSwap(ItemSO item, int count, System.Action onTaken, System.Action onDeclined = null) {
        if (item == null || Game == null || Game.Phase != DailyPhase.Exploration || _transitionBusy) return false;
        if (_page != "" && _page != "bagswap") return false;
        _swapItem = item;
        _swapCount = Mathf.Max(1, count);
        _swapTaken = onTaken;
        _swapDeclined = onDeclined;
        OnBagFull(item, count);
        ShowPage("bagswap");
        return true;
    }

    private void DeclineSwap() {
        var declined = _swapDeclined;
        _swapItem = null;
        _swapTaken = _swapDeclined = null;
        ClosePage();
        declined?.Invoke();
    }

    private void DropStack(ItemSO stack) {
        var inventory = Game.Inventory;
        int count = inventory.GetCount(stack);
        if (count <= 0) return;
        inventory.UseItem(stack, count);
        var world = BbangDayWorld.Instance;
        if (world != null && world.Player != null) {
            var p = world.Player.position;
            var offset = Random.insideUnitCircle.normalized * .9f;
            BbangDroppedItem.Drop(stack, p + new Vector3(offset.x, offset.y * .6f, 0f), count);
        }
        BbangSfx.Play("pop", .8f, .8f);
        if (_swapItem != null && inventory.AddItem(_swapItem, _swapCount)) {
            var taken = _swapTaken;
            string got = _swapItem.DisplayName;
            _swapItem = null;
            _swapTaken = _swapDeclined = null;
            ClosePage();
            Toast($"{BbangKo.EulReul(stack.DisplayName)} 내려놓고 {BbangKo.EulReul(got)} 담았어요. 내려놓은 재료는 바닥에 있어요.", "bag");
            taken?.Invoke();
            return;
        }
        ShowPage("bagswap");
    }

    private void BuildBagSwap() {
        if (_swapItem == null) { ClosePage(); return; }
        // 7차: 이름 대신 아이콘 + 개수(x5)만. 이름은 마우스를 올리면 나옵니다.
        var doc = Document(820, "가방이 가득 찼어요", null, "bag");
        var top = Row(doc, BbangTheme.S4, TextAnchor.MiddleLeft);
        var incoming = CountSlot(top, _swapItem, _swapCount, 104f, false);
        BbangTip.Attach(incoming, $"새로 얻은 {_swapItem.DisplayName}");
        BbangUI.Icon(top, "right", 30f, BbangTheme.Graphite);
        BbangUI.Icon(top, "bag", 40f, BbangTheme.Ink);
        var spacer = BbangUI.Rect("Spacer", top);
        BbangUI.Size(spacer, -1, -1, -1, -1, 1);
        var cap = BbangUI.Text(top, $"{Game.Inventory.CurrentInventorySize}/{Game.Inventory.MaxInventorySize}", BbangTheme.TextL, BbangTheme.Ink, TextStyle.Display);
        cap.textWrappingMode = TextWrappingModes.NoWrap;

        var stacks = Game.Inventory.InventoryDict.Where(p => p.Key != null).OrderBy(p => p.Value).ToList();
        var wanted = new HashSet<ItemSO>(BbangRunState.TodayBounties.Where(b => !b.Claimed).Select(b => b.Item));
        const float slot = 112f;
        int columns = Mathf.Clamp(stacks.Count, 1, 6);
        int rows = Mathf.CeilToInt(stacks.Count / (float)columns);
        var shelf = BbangUI.Image(doc, BbangTheme.Inset, Color.white, "Bag Shelf");
        BbangUI.VStack(shelf, 0f, BbangUI.Pad(BbangTheme.S3, BbangTheme.S3, BbangTheme.S3, BbangTheme.S3), TextAnchor.MiddleCenter);
        BbangUI.Size(shelf, -1, rows * (slot + BbangTheme.S2) + BbangTheme.S3 * 2, -1, -1);
        var grid = BbangUI.Rect("Grid", shelf.transform);
        Grid(grid, new Vector2(slot, slot), columns, BbangTheme.S2);
        BbangUI.Fit(grid, true, true);
        foreach (var pair in stacks) {
            var stack = pair.Key;
            var cell = CountSlot(grid, stack, pair.Value, slot, wanted.Contains(stack));
            cell.raycastTarget = true;
            BbangTip.Attach(cell, stack.DisplayName + (wanted.Contains(stack) ? " · 주문서 재료" : "") + " · 눌러서 내려놓기");
            var button = cell.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => DropStack(stack));
            var fx = cell.gameObject.AddComponent<BbangButton>();
            fx.Init(button, cell, null, null, null, ButtonStyle.Tile);
        }
        var actions = Row(doc, BbangTheme.S3, TextAnchor.MiddleRight);
        var gap = BbangUI.Rect("Spacer", actions);
        BbangUI.Size(gap, -1, -1, -1, -1, 1);
        var leave = Action(actions, "두고 가기", DeclineSwap, ButtonStyle.Primary, "cross", "Esc");
        _firstSelectable = leave.gameObject;
    }

    /// <summary>아이콘 + 오른쪽 아래 개수(x5) 한 칸. 주문서 재료면 왼쪽 위에 핀.</summary>
    private Image CountSlot(Transform parent, ItemSO item, int count, float size, bool pinned) {
        var cell = BbangUI.Image(parent, BbangTheme.Slot, Color.white, "Slot " + item.name);
        BbangUI.Size(cell, size, size, size, size);
        if (item.Icon != null) {
            var icon = BbangUI.Sprite(cell.transform, item.Icon, size * .64f);
            BbangUI.Place(icon.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, size * .04f), new Vector2(size * .64f, size * .64f));
        }
        // 개수: 흰 숫자 + 짙은 테(가방 막대와 같은 모양). 테 색은 흑백 필터를 안 거치므로 먹색으로.
        var n = BbangUI.Text(cell.transform, "x" + count, size >= 100f ? BbangTheme.TextM : BbangTheme.TextS, BbangTheme.Paper, TextStyle.Display, TextAlignmentOptions.BottomRight);
        n.textWrappingMode = TextWrappingModes.NoWrap;
        n.outlineWidth = .28f;
        n.outlineColor = BbangTheme.Ink;
        BbangUI.Stretch(n.rectTransform, 0f, size * .05f, size * .09f, 0f);
        if (pinned) {
            var pin = BbangUI.Icon(cell.transform, "pin", size * .26f, BbangTheme.Stamp);
            BbangUI.Place(pin.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(size * .17f, -size * .17f), new Vector2(size * .26f, size * .26f));
        }
        return cell;
    }

    private void UpdateRewards() {
        UpdateSpotlight();
        UpdateDexNote();
        UpdateBagFullFx();
    }
}
