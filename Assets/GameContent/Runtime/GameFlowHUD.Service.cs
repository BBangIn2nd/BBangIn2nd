using System.Collections.Generic;
using Bbang.UI;
using NightTeam._03_RealScripts.Enemy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class GameFlowHUD {
    // ── 오후 준비 · 밤 영업 HUD ─────────────────────────────────────
    private RectTransform _service, _orderCard, _orderIngredients, _customerPips;
    private TextMeshProUGUI _customerCount, _orderTitle, _orderLine, _conditionLabel;
    private Image _condition;
    private RectTransform _conditionRow;
    private readonly List<Image> _pipImages = new();
    private N_CustomerManager _customers;
    private MenuSO _shownMenu;
    private N_CustomerInteract _shownCustomer;

    private void BuildServiceHud() {
        _service = BbangUI.Stretch(BbangUI.Rect("Service HUD", _hudLayer));

        // 왼쪽 위: 낮과 같은 나무 틀 상자에 돈 · 영업 진행(남은 시간 · 손님 · 수입)을 담습니다.
        var left = BbangUI.Rect("Left Column", _service);
        BbangUI.Place(left, new Vector2(0, 1), new Vector2(0, 1), new Vector2(Edge, -Edge), Vector2.zero);
        BbangUI.VStack(left, BbangTheme.S3, BbangUI.Pad(0, 0, 0, 8), TextAnchor.UpperLeft, false);
        BbangUI.Fit(left, true, true);
        var status = BbangUI.Card(left, "Service Status", false, 6f);
        BbangUI.VStack(status, BbangTheme.S2, BbangUI.Pad(FrameInset + 6, FrameInset + 6, FrameInset + 2, FrameInset), TextAnchor.UpperLeft, false);
        // 14차: 밤 체력(난동꾼에게 맞으면 줄고, 0이 되면 곧장 다음 날). 낮 상자와 같은 모양으로 영업 중에만 보입니다.
        _nightHpRow = BbangUI.Rect("Health", status.transform);
        BbangUI.HStack(_nightHpRow, BbangTheme.S3, null, TextAnchor.MiddleLeft);
        var nightHeart = BbangUI.Icon(_nightHpRow, "heart", 36f, BbangTheme.Hex(0xD8432C));
        BbangTip.Attach(nightHeart, "체력");
        _nightHp = BbangUI.Bar(_nightHpRow, 348f, 30f, BbangTheme.Hex(0xE8563A), BbangTheme.Ink, out _);
        _nightHpRow.gameObject.SetActive(false);
        MoneyCounter(status.transform);

        var customers = BbangUI.Rect("Customers", status.transform);
        BbangUI.VStack(customers, BbangTheme.S2, BbangUI.Pad(0, 0, BbangTheme.S2, 0), TextAnchor.UpperLeft, false);
        var countRow = BbangUI.Rect("Row", customers);
        BbangUI.HStack(countRow, BbangTheme.S3, null, TextAnchor.MiddleLeft);
        _customerIcon = BbangUI.Icon(countRow, "clock", 36f, BbangTheme.InkSoft);
        _customerCount = BbangUI.Text(countRow, "", BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold);
        _customerCount.textWrappingMode = TextWrappingModes.NoWrap;
        _customerPips = BbangUI.Rect("Pips", customers);
        BbangUI.HStack(_customerPips, 6f, null, TextAnchor.MiddleLeft);
        _closingBar = BbangUI.Bar(customers, 396f, 18f, BbangTheme.Hex(0xF2C45A), BbangTheme.Ink, out _);
        _closingBar.transform.parent.gameObject.SetActive(false);
        _serviceLine = BbangUI.Text(customers, "", BbangTheme.TextS, BbangTheme.Graphite, TextStyle.Bold);
        _serviceLine.textWrappingMode = TextWrappingModes.NoWrap;
        // 영업 중 숫자는 글 대신 그림 + 숫자: 대접 · 놓침 · 수입 · 평판
        _statRow = BbangUI.Rect("Stats", customers);
        BbangUI.HStack(_statRow, BbangTheme.S5, null, TextAnchor.MiddleLeft);
        TextMeshProUGUI Stat(string icon, string tip) {
            var cell = BbangUI.Rect("Stat " + icon, _statRow);
            BbangUI.HStack(cell, BbangTheme.S1, null, TextAnchor.MiddleLeft);
            BbangUI.Icon(cell, icon, 24f, BbangTheme.InkSoft);
            var t = BbangUI.Text(cell, "0", BbangTheme.TextS, BbangTheme.Ink, TextStyle.Bold);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            var hit = cell.gameObject.AddComponent<Image>();
            BbangMonochrome.Apply(hit);
            hit.color = BbangTheme.Clear;
            BbangTip.Attach(hit, tip);
            return t;
        }
        _statServed = Stat("check", "대접한 손님");
        _statLost = Stat("cross", "놓친 손님");
        _statRevenue = Stat("coin", "오늘 수입");
        _statRep = Stat("star", "평판");

        // 주문 카드: 시계 원판 아래
        var order = BbangUI.Card(_service, "Order", false, 5f);
        _orderCard = order.rectTransform;
        BbangUI.Place(_orderCard, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -226), new Vector2(600, 0));
        BbangUI.VStack(order, BbangTheme.S3, BbangUI.Pad(FrameInset + 6, FrameInset + 6, FrameInset, FrameInset), TextAnchor.UpperLeft);
        BbangUI.Fit(order, false, true);
        var orderHead = BbangUI.Rect("Head", order.transform);
        BbangUI.HStack(orderHead, BbangTheme.S3, null, TextAnchor.MiddleLeft);
        BbangUI.Icon(orderHead, "pot", 30f, BbangTheme.Ink);
        _orderTitle = BbangUI.Text(orderHead, "", BbangTheme.TextL, BbangTheme.Ink, TextStyle.Bold);
        _orderLine = BbangUI.Text(order.transform, "", BbangTheme.TextS, BbangTheme.Graphite);
        _orderIngredients = BbangUI.Rect("Ingredients", order.transform);
        BbangUI.HStack(_orderIngredients, BbangTheme.S3, null, TextAnchor.MiddleLeft);

        // 식당 상태: 오른쪽 위 그림 단추 아래 이름판
        var condition = BbangUI.Image(_service, BbangTheme.Chip, Color.white, "Condition");
        BbangUI.AddShadow(condition, 4f, .8f);
        _conditionRow = condition.rectTransform;
        BbangUI.Place(_conditionRow, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Edge, -(Edge + BbangTheme.ControlHeight + BbangTheme.S3)), Vector2.zero);
        BbangUI.HStack(condition, BbangTheme.S3, BbangUI.Pad(BbangTheme.S4, BbangTheme.S4, BbangTheme.S3, BbangTheme.S3 + 2), TextAnchor.MiddleLeft);
        BbangUI.Fit(condition, true, true);
        BbangUI.Icon(condition.transform, "wrench", 24f, BbangTheme.PaperShade);
        _conditionLabel = BbangUI.Text(condition.transform, "식당", BbangTheme.TextS, BbangTheme.Paper, TextStyle.Bold);
        _conditionLabel.textWrappingMode = TextWrappingModes.NoWrap;
        _condition = BbangUI.Bar(condition.transform, 200f, 18f, BbangTheme.Hex(0xF2C45A), BbangTheme.InkSoft, out _);
        BbangTip.Attach(condition, "식당 상태: 낮으면 손님이 줄어요. 준비 화면에서 고칠 수 있어요.");

        // 주방을 둘러보다가 준비 화면으로 돌아가는 버튼
        _prepareButton = BbangUI.Button(_service, "영업 준비로", () => ShowPage("prepare"), ButtonStyle.Primary, "pot", BbangTheme.ControlHeight, "Esc");
        var prt = (RectTransform)_prepareButton.transform;
        prt.anchorMin = prt.anchorMax = new Vector2(.5f, 0f);
        prt.pivot = new Vector2(.5f, 0f);
        prt.anchoredPosition = new Vector2(0f, BbangTheme.S7);
        BbangUI.Fit(_prepareButton, true, false);
        prt.sizeDelta = new Vector2(0f, BbangTheme.ControlHeight);
    }

    private BbangButton _prepareButton;
    private RectTransform _nightHpRow;
    private Image _nightHp;
    private Image _customerIcon;
    private RectTransform _statRow;
    private TextMeshProUGUI _statServed, _statLost, _statRevenue, _statRep;
    private Image _closingBar;
    private TextMeshProUGUI _serviceLine;

    /// <summary>새 2D 밤 식당의 진행 상황을 왼쪽 카드에 보여 줍니다.</summary>
    private void RefreshKitchenService(Bbang.Kitchen.BbangKitchen kitchen, bool serving) {
        var customerCard = _customerCount.transform.parent.parent.gameObject;
        customerCard.SetActive(true);
        _orderCard.gameObject.SetActive(false);
        _nightHpRow.gameObject.SetActive(serving);
        if (serving) _nightHp.fillAmount = kitchen.ChefHp01;
        int rep = Bbang.Kitchen.BbangRecipes.Reputation;
        if (!serving) {
            // 영업 전 · 정산: 평판만 한 줄로(별 + 식당 칭호 + 점수)
            if (_closingBar != null) _closingBar.transform.parent.gameObject.SetActive(false);
            _customerIcon.sprite = BbangTheme.Icon("star");
            _customerCount.text = $"{Bbang.Kitchen.BbangRecipes.ReputationTitle} · 평판 {rep}";
            _serviceLine.gameObject.SetActive(false);
            _statRow.gameObject.SetActive(false);
            foreach (var pip in _pipImages) pip.gameObject.SetActive(false);
            return;
        }
        _customerIcon.sprite = BbangTheme.Icon("person");
        // 영업은 정해진 인원이 아니라 마감 시간까지 이어집니다.
        foreach (var pip in _pipImages) pip.gameObject.SetActive(false);
        _closingBar.transform.parent.gameObject.SetActive(true);
        float remain = kitchen.ServiceRemaining;
        _customerCount.text = kitchen.Closing ? $"마감했어요 · 남은 손님 {kitchen.Guests.Count}명"
            : kitchen.SoldOut ? $"재료가 떨어졌어요 · 남은 손님 {kitchen.Guests.Count}명" : $"손님 {kitchen.Guests.Count}명";
        _closingBar.fillAmount = kitchen.ServiceTotal > 0f ? remain / kitchen.ServiceTotal : 0f;
        _closingBar.color = remain < 30f ? BbangTheme.Hex(0xE8563A) : BbangTheme.Hex(0xF2C45A);
        string delta = kitchen.RepDelta > 0 ? $"+{kitchen.RepDelta}" : kitchen.RepDelta.ToString();
        _serviceLine.gameObject.SetActive(false);
        _statRow.gameObject.SetActive(true);
        foreach (var t in new[] { _statServed, _statLost, _statRevenue }) t.transform.parent.gameObject.SetActive(true);
        _statServed.text = kitchen.Served.ToString();
        _statLost.text = kitchen.Lost.ToString();
        _statRevenue.text = kitchen.Revenue.ToString("N0");
        _statRep.text = $"{rep}({delta})";
    }

    private void RefreshService() {
        if (Game == null) return;
        bool serving = Game.Phase == DailyPhase.Service;
        var kitchenNow = Game.Kitchen;
        var mod = Bbang.World.BbangRunState.ModifierFor(Game.Date);
        string phase = Game.Phase switch {
            DailyPhase.Preparation => "오후 준비",
            DailyPhase.Service => kitchenNow != null && kitchenNow.Closing ? "밤 영업 · 마감" : "밤 영업",
            DailyPhase.Results => "정산",
            _ => ""
        };
        string time = $"{Game.CurrentHour:00}:{Game.CurrentMinute / 10 * 10:00}";
        float ring = .75f;
        if (serving && kitchenNow != null && kitchenNow.ServiceTotal > 0f) {
            float remain = Mathf.Max(0f, kitchenNow.ServiceRemaining);
            time = $"{Mathf.FloorToInt(remain / 60f)}:{Mathf.FloorToInt(remain % 60f):00}";
            ring = .75f + .25f * (1f - remain / kitchenNow.ServiceTotal);
        }
        else if (Game.Phase == DailyPhase.Results) ring = 1f;
        SetDial(phase, $"{Game.Date}일차 · {(mod != null ? mod.Title : "맑은 날")}", mod != null ? mod.Icon : "moon", time, ring, true,
            serving ? "남은 영업 시간" : "");
        _dialTime.color = BbangTheme.Ink;
        if (_prepareButton != null) _prepareButton.gameObject.SetActive(Game.Phase == DailyPhase.Preparation && _page == "");
        var kitchen = Game.Kitchen;
        if (kitchen != null) {
            float ratio = Game.RestaurantCondition / (float)Mathf.Max(1, Game.MaxRestaurantCondition);
            _conditionRow.gameObject.SetActive(ratio < 1f);
            _condition.fillAmount = ratio;
            _conditionLabel.text = $"{Game.RestaurantCondition}/{Game.MaxRestaurantCondition}";
            RefreshKitchenService(kitchen, serving);
            return;
        }
        if (_serviceLine != null) _serviceLine.text = "";
        if (_statRow != null) _statRow.gameObject.SetActive(false);
        if (_customers == null) _customers = FindFirstObjectByType<N_CustomerManager>();
        var customerCard = _customerCount.transform.parent.parent.gameObject; // Row → Customers 카드
        customerCard.SetActive(serving && _customers != null);
        _orderCard.gameObject.SetActive(false);
        float conditionRatio = Game.RestaurantCondition / (float)Mathf.Max(1, Game.MaxRestaurantCondition);
        _conditionRow.gameObject.SetActive(Game.Date >= Game.Settings.repairStartDay || conditionRatio < 1f);
        _condition.fillAmount = conditionRatio;
        _condition.color = conditionRatio < .35f ? BbangTheme.Hex(0xE8563A) : BbangTheme.Hex(0xF2C45A);
        _conditionLabel.text = $"식당 {Game.RestaurantCondition}/{Game.MaxRestaurantCondition}";
        if (!serving || _customers == null) return;
        int max = Mathf.Max(1, _customers.MaxCustomers);
        _customerCount.text = $"손님 {_customers.CompletedCustomerCount} / {max}";
        while (_pipImages.Count < max) {
            var pip = BbangUI.Image(_customerPips, BbangTheme.ShapeSmall, BbangTheme.Ink, "Pip");
            BbangUI.Size(pip, 16, 16, 16, 16);
            _pipImages.Add(pip);
        }
        for (int i = 0; i < _pipImages.Count; i++) {
            _pipImages[i].gameObject.SetActive(i < max);
            _pipImages[i].color = i < _customers.CompletedCustomerCount ? BbangTheme.Ink : BbangTheme.Ink.WithAlpha(.18f);
        }
        var customer = _customers.CurrentCustomer;
        var menu = customer != null ? customer.RequestedMenu : null;
        _orderCard.gameObject.SetActive(customer != null && menu != null && !customer.IsHostile);
        if (customer != null && customer.IsHostile) {
            _orderCard.gameObject.SetActive(true);
            _orderTitle.text = "진상 손님!";
            _orderTitle.color = BbangTheme.Stamp;
            _orderLine.text = string.IsNullOrEmpty(customer.WeaponHint) ? "마우스로 조준해 좌클릭으로 대응하세요." : customer.WeaponHint;
            BbangUI.Clear(_orderIngredients);
            _shownMenu = null;
            _shownCustomer = null;
            return;
        }
        if (menu == null || (menu == _shownMenu && customer == _shownCustomer)) return;
        _shownMenu = menu;
        _shownCustomer = customer;
        _orderTitle.color = BbangTheme.Ink;
        _orderTitle.text = menu.DisplayName;
        _orderLine.text = $"{customer.DisplayName} · {menu.price:N0}원  <color=#9A948A>재료 선반 → 조리대</color>";
        BbangUI.Clear(_orderIngredients);
        if (menu.TryGetIngredients(out var ingredients))
            foreach (var pair in ingredients) {
                var chip = BbangUI.Image(_orderIngredients, BbangTheme.Shape, BbangTheme.PaperShade, "Ingredient");
                BbangUI.HStack(chip, BbangTheme.S2, BbangUI.Pad(BbangTheme.S2, BbangTheme.S3, BbangTheme.S1, BbangTheme.S1), TextAnchor.MiddleLeft);
                BbangUI.Fit(chip, true, true);
                if (pair.Key.Icon != null) BbangUI.Sprite(chip.transform, pair.Key.Icon, 34f);
                int have = Game.Inventory.GetIngredientCount(pair.Key);
                var t = BbangUI.Text(chip.transform, $"{pair.Key.DisplayName} ×{pair.Value}", BbangTheme.TextS,
                    have >= pair.Value ? BbangTheme.Ink : BbangTheme.Stamp, TextStyle.Bold);
                t.textWrappingMode = TextWrappingModes.NoWrap;
            }
    }
}
