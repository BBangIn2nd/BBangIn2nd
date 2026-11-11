using System;
using System.Linq;
using System.Text;
using Key._01.Scripts.Item;
using NightTeam._03_RealScripts.Enemy;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// One UI over the existing day and restaurant scenes. All content comes from SO assets.
public class GameFlowHUD : MonoBehaviour {
    private GameManager Game => GameManager.Instance;
    private Canvas _canvas;
    private RectTransform _panel, _body, _bar, _noticeBox;
    private TextMeshProUGUI _status, _notice;
    private string _page = "";
    private bool _contractSigned;
    private bool _departing;
    private float _refreshAt;
    private DailyPhase _observedPhase;
    private Key._01.Scripts.Player.Player _dayPlayer;
    private string _lastExplorationNotice;
    private float _explorationNoticeUntil;
    private readonly Color _paper = new Color(.94f, .93f, .89f, .98f);
    private readonly Color _ink = new Color(.10f, .11f, .12f);
    private void Awake() {
        _canvas = new GameObject("Bbang Campaign UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
        _canvas.transform.SetParent(transform, false);
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay; _canvas.sortingOrder = 200;
        var scaler = _canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1440, 900); scaler.matchWidthOrHeight = .5f;
        _bar = Box("Status", _canvas.transform, _ink, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -76), Vector2.zero);
        _status = Label(_bar, "", 23, Color.white);
        _status.rectTransform.offsetMin = new Vector2(26, 12); _status.rectTransform.offsetMax = new Vector2(-340, -12);
        var book = Button(_bar, "도감 / 수첩", ToggleNotebook);
        Anchor(book, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-306, -23), new Vector2(-156, 23));
        var menu = Button(_bar, "진행 메뉴", () => ShowPage(!Game.IsGameStarted ? "title" : Game.Phase == DailyPhase.Preparation ? "prepare" : "pause"));
        Anchor(menu, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-142, -23), new Vector2(-20, 23));
        _noticeBox = Box("Notice", _canvas.transform, new Color(.1f,.1f,.1f,.9f), new Vector2(0,0), new Vector2(1,0), Vector2.zero, new Vector2(0,78));
        _notice = Label(_noticeBox, "", 20, Color.white);
        _notice.rectTransform.offsetMin = new Vector2(28, 10); _notice.rectTransform.offsetMax = new Vector2(-28,-10);
        _panel = Box("Page", _canvas.transform, _paper, new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(-525,-345), new Vector2(525,345));
        Game.OnCampaignChanged += Refresh;
        ShowPage("title");
    }
    private void EnsureEvents() {
        if (EventSystem.current != null) return;
        var go = new GameObject("Campaign EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        go.transform.SetParent(transform, false);
    }
    private void Update() {
        EnsureEvents();
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame && Game.IsGameStarted) ToggleNotebook();
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && Game.IsGameStarted &&
            FindFirstObjectByType<NightTeam._03_RealScripts.UI.N_SelectFoodPanel>() == null &&
            !(Key._01.Scripts.MiniGame.MinigameManager.Instance != null && Key._01.Scripts.MiniGame.MinigameManager.Instance.IsPlaying)) {
            if (_page == "pause" || _page == "book") ClosePage(); else ShowPage("pause");
        }
        if (Time.unscaledTime >= _refreshAt) { _refreshAt = Time.unscaledTime + .2f; RefreshStatus(); }
    }
    private void RefreshStatus() {
        if (Game == null || Game.Inventory == null) return;
        string phase = Game.Phase switch { DailyPhase.Exploration => "탐험", DailyPhase.Preparation => "오후 준비 · 시간 제한 없음",
            DailyPhase.Service => "밤 영업", DailyPhase.Results => "영업 정산", _ => "상환 완료" };
        string time = Game.Phase == DailyPhase.Exploration ? "  " + Game.CurrentTimeText : "";
        _status.text = $"{Game.Date}일차 · {phase}{time}   지갑 {Game.Inventory.CurrentMoney:N0}원   남은 빚 {Game.DebtRemaining:N0}원";
        _notice.text = Game.Notice;
        if (Game.IsGameStarted && Game.Phase == DailyPhase.Exploration) {
            if (_lastExplorationNotice != Game.Notice) {
                _lastExplorationNotice = Game.Notice;
                _explorationNoticeUntil = Time.unscaledTime + 7f;
            }
            if (_dayPlayer == null) _dayPlayer = FindFirstObjectByType<Key._01.Scripts.Player.Player>();
            var gathering = Key._01.Scripts.MiniGame.MinigameManager.Instance;
            int ingredients = Game.Inventory.InventoryDict.Sum(p => p.Value);
            string hint = _dayPlayer != null ? _dayPlayer.InteractCompo.InteractionHint : "";
            if (gathering != null && gathering.IsPlaying) hint = gathering.InstructionText;
            else if (hint.Length == 0) hint = ingredients == 0
                ? "첫 영업 준비: 가까운 재료에 다가가 E · 서쪽 과수원 / 남쪽 채소밭 / 동쪽 사냥터"
                : $"가방 재료 {ingredients}개 · 더 탐험하거나 중앙 식당에서 E로 귀가 · Tab 조리법";
            _notice.text = hint + "\n" + (Time.unscaledTime < _explorationNoticeUntil ? Game.Notice : PreparationSummary());
        }
        if (Game.Phase == DailyPhase.Service) {
            var service = FindFirstObjectByType<N_CustomerManager>();
            if (service != null) {
                var customer = service.CurrentCustomer;
                string order = customer != null && customer.RequestedMenu != null
                    ? customer.DisplayName + " · " + customer.RequestedMenu.DisplayName : "다음 손님을 기다리는 중";
                _notice.text = $"{service.CompletedCustomerCount}/{service.MaxCustomers}명 · {order}\n{Game.Notice}";
            }
        }
    }
    private void Refresh() {
        RefreshStatus();
        if (!Game.IsGameStarted) return;
        bool phaseChanged = _observedPhase != Game.Phase;
        _observedPhase = Game.Phase;
        if (phaseChanged) {
            if (Game.Phase == DailyPhase.Ending) ShowPage("ending");
            else if (Game.Phase == DailyPhase.Results) ShowPage("results");
            else if (Game.Phase == DailyPhase.Preparation) ShowPage("prepare");
            else ClosePage();
        } else if (_page == "title" || _page == "contract") ClosePage();
        else if (_page == "prepare" || _page == "results") ShowPage(_page);
    }
    private void ToggleNotebook() { if (!Game.IsGameStarted) return; if (_page == "book") ClosePage(); else ShowPage("book"); }
    private void ClosePage() {
        if (Game.Phase == DailyPhase.Results) { ShowPage("results"); return; }
        if (Game.Phase == DailyPhase.Ending) { ShowPage("ending"); return; }
        _page = ""; _panel.gameObject.SetActive(false); Game.ResumeGame();
    }
    private void ShowPage(string page) {
        if (Game == null || Game.Settings == null) return;
        _page = page; _panel.gameObject.SetActive(true);
        foreach (Transform child in _panel) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        _body = Box("Content", _panel, Color.clear, Vector2.zero, Vector2.one, new Vector2(42,32), new Vector2(-42,-30));
        _body.anchorMin = new Vector2(0,1); _body.anchorMax = new Vector2(1,1); _body.pivot = new Vector2(.5f,1);
        _body.anchoredPosition = new Vector2(0,-30); _body.sizeDelta = new Vector2(-84,0);
        var layout = _body.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 12; layout.childControlHeight = false; layout.childForceExpandHeight = false;
        layout.childControlWidth = true; layout.childForceExpandWidth = true;
        _body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        if (_panel.GetComponent<RectMask2D>() == null) _panel.gameObject.AddComponent<RectMask2D>();
        var scroll = _panel.GetComponent<ScrollRect>() ?? _panel.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = _panel; scroll.content = _body; scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 32;
        scroll.verticalNormalizedPosition = 1;
        Game.PauseGame();
        switch (page) {
            case "title":
                Line("빵소매트릭", 48, 90);
                Line("숲에서 구한 재료로, 오늘의 식당을 엽니다.", 25, 55);
                Line("낮 탐험 → 오후 준비 → 밤 영업\n손님에게 음식을 대접하고 계약의 빚을 갚으세요.", 24, 110);
                Action("새 계약 시작", () => { _contractSigned = false; ShowPage("contract"); });
                if (Game.HasSave) Action("이어하기", () => { if (Game.ContinueCampaign()) ClosePage(); });
                Action("종료", Application.Quit); break;
            case "contract":
                Line(_contractSigned ? "계약 체결" : "식당 양도 계약서", 36, 66);
                Line(Game.Settings.contractText + $"\n\n인수 채무: {Game.Settings.debtAmount:N0}원", 27, 220);
                Line(Game.Settings.warningClause, _contractSigned ? 29 : 17, 136);
                Action(_contractSigned ? "식당으로 떠나기" : "춘팔 · 도장 찍기", () => {
                    if (!_contractSigned) { _contractSigned = true; ShowPage("contract"); }
                    else if (!_departing) StartCoroutine(ContractDeparture());
                }); break;
            case "prepare":
                Line("오늘의 영업 준비", 38, 65);
                Line("창고를 확인하고 재료를 준비하세요. 준비에는 시간 제한이 없습니다.", 22, 45);
                Line(InventoryText(), 21, 105);
                Action("행상인 · 재료 구입", () => ShowPage("shop"));
                if (Game.EquippedHuntingWeapon != null && Game.StoredHuntingWeapon == null)
                    Action("다음 날을 위해 무기 한 자루 보관", () => Game.StoreHuntingWeapon(), 43);
                else if (Game.StoredHuntingWeapon != null && Game.EquippedHuntingWeapon == null)
                    Action("보관한 무기 챙기기", () => Game.TakeStoredHuntingWeapon(), 43);
                Action("메뉴와 조리법 보기", () => ShowPage("book"));
                RepairAction();
                Action("가진 돈으로 빚 갚기", () => Game.RepayDebt(Game.Inventory.CurrentMoney));
                Action("주방에서 미리 준비하기", ClosePage);
                if (Game.RestaurantCondition > 0)
                    Action("영업 시작", () => { _page = ""; _panel.gameObject.SetActive(false); Game.ResumeGame(); Game.StartService(); });
                else Action("정비 휴업하고 다음 날 채집하기", () => Game.SkipServiceForRepairs());
                break;
            case "shop":
                Line("오후의 행상인", 36, 60);
                Line($"보유금 {Game.Inventory.CurrentMoney:N0}원 · 구매한 재료는 창고에 보관됩니다.", 23, 45);
                foreach (var item in Game.Settings.items.Where(i => i != null && i.purchasePrice > 0)) {
                    ItemSO selected = item;
                    Action($"{item.itemName}   {item.purchasePrice:N0}원   (재고 {Game.Inventory.GetIngredientCount(item)})", () => { Game.BuyIngredient(selected); ShowPage("shop"); }, 43);
                }
                Action("준비로 돌아가기", () => ShowPage("prepare")); break;
            case "book":
                Line("피퍼 타커의 수첩", 36, 58);
                Line("WASD 이동 · Shift 달리기 · E 상호작용 · 마우스 공격 · Tab 수첩", 21, 38);
                Line(InventoryText(), 20, 90);
                Line("[오늘의 탐험]\n" + Game.Settings.explorationRouteHint + "\n" + PreparationSummary(), 20, 130);
                var recipes = new StringBuilder("[메뉴 / 레시피]\n");
                foreach (var menu in Game.Settings.menus.Where(m => m != null)) recipes.AppendLine($"{menu.DisplayName} · {menu.price}원  —  {menu.RecipeDescription}");
                Line(recipes.ToString(), 20, Mathf.Max(110, 32 * (Game.Settings.menus.Length + 1)));
                var found = Game.Settings.items.Where(i => i != null && ItemDiscovery.EnsureInstance().IsDiscovered(i.itemID));
                Line("[발견한 재료]\n" + string.Join(" · ", found.Select(i => i.itemName)) + "\n픽셀: 보통 손님 / 피커: 까다로운 손님 / 이뮤노: 변덕스러운 손님", 20, 85);
                Action("닫기", ClosePage); break;
            case "results":
                Line($"{Game.Date}일차 영업 마감", 38, 66);
                Line($"판매 수입 {Game.TodayRevenue:N0}원\n대접한 손님 {Game.TodayServed}명 · 놓친 손님 {Game.TodayLost}명\n보유금 {Game.Inventory.CurrentMoney:N0}원\n남은 빚 {Game.DebtRemaining:N0}원", 29, 240);
                RepairAction();
                Action("가진 돈으로 빚 갚기", () => Game.RepayDebt(Game.Inventory.CurrentMoney));
                Action("다음 날", () => { _page = ""; _panel.gameObject.SetActive(false); Game.ResumeGame(); Game.StartNextDay(); });
                Action("저장하고 종료", () => { if (Game.SaveCampaign()) Application.Quit(); }); break;
            case "ending":
                Line("춘팔의 식당", 46, 90);
                Line($"{Game.Date}일 동안의 장사를 마치고\n모든 빚을 갚았습니다.\n\n이제 이 식당은 온전히 춘팔의 것입니다.", 32, 280);
                Action("새 계약 시작", () => ShowPage("contract"));
                Action("종료", Application.Quit); break;
            case "pause":
                Line("잠시 쉬어가기", 38, 70);
                Line("귀가 · 영업 정산 · 다음 날 시작 때 자동 저장됩니다.\n영업 도중 종료하면 영업 시작 전 준비 상태에서 이어집니다.", 23, 100);
                Action("계속하기", ClosePage);
                if (Game.Phase == DailyPhase.Service) RepairAction();
                if (Game.Phase == DailyPhase.Service) Action("오늘 영업 마치기", () => { Game.ResumeGame(); Game.EndService(); });
                if (Game.Phase != DailyPhase.Service) Action("진행 저장", () => { if (Game.SaveCampaign()) Game.Notify("진행을 저장했습니다."); });
                Action("종료", Application.Quit); break;
        }
    }
    private string InventoryText() {
        string bag = string.Join(" · ", Game.Inventory.InventoryDict.Select(p => $"{p.Key.itemName} ×{p.Value}"));
        string stock = string.Join(" · ", Game.Inventory.StorageDict.Select(p => $"{p.Key.itemName} ×{p.Value}"));
        return "가방: " + (bag.Length == 0 ? "비어 있음" : bag) + "\n식당 창고: " + (stock.Length == 0 ? "비어 있음" : stock);
    }
    private string PreparationSummary() {
        var targets = (Game.Settings.preparationTargets ?? Array.Empty<GameFlowSettingsSO.PreparationTarget>())
            .Where(t => t != null && t.ingredient != null).ToArray();
        if (targets.Length == 0) return Game.Settings.explorationRouteHint;
        bool ready = targets.All(t => Game.Inventory.GetIngredientCount(t.ingredient) >= Mathf.Max(1,t.count));
        return ready ? "추천 재료를 모았습니다! 중앙 식당에서 E로 귀가해 요리를 준비하세요."
            : "영업 준비 추천 · " + string.Join(" / ", targets.Select(t => $"{t.ingredient.DisplayName} {Game.Inventory.GetIngredientCount(t.ingredient)}/{Mathf.Max(1,t.count)}")) + " · Tab 장소와 조리법";
    }
    private void RepairAction() {
        Line($"식당 상태 {Game.RestaurantCondition}/{Game.MaxRestaurantCondition} · 오늘 수리비 {Game.TodayRepairCost:N0}원", 21, 42);
        if (Game.RestaurantCondition < Game.MaxRestaurantCondition)
            Action($"식당 수리 · 전부 수리하면 {Game.FullRepairCost:N0}원 (보유금 내 수리)", () => {
                string page = _page;
                Game.RepairRestaurant();
                ShowPage(page);
            }, 44);
    }
    private System.Collections.IEnumerator ContractDeparture() {
        _departing = true;
        var fade = Box("Contract fade", _canvas.transform, Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
        fade.raycastTarget = true;
        for(float t=0;t<.45f;t+=Time.unscaledDeltaTime) { fade.color = new Color(0,0,0,Mathf.Clamp01(t/.45f)); yield return null; }
        fade.color = Color.black;
        _page = ""; Game.NewCampaign(); ClosePage();
        while(Game.IsTransitioning) yield return null;
        for(float t=0;t<.45f;t+=Time.unscaledDeltaTime) { fade.color = new Color(0,0,0,1-Mathf.Clamp01(t/.45f)); yield return null; }
        Destroy(fade.gameObject); _departing=false;
    }
    private void Line(string value, int size, float height) {
        var text = Label(_body, value, size, _ink); text.rectTransform.sizeDelta = new Vector2(0,height);
        text.overflowMode = TextOverflowModes.Ellipsis;
    }
    private void Action(string label, UnityEngine.Events.UnityAction callback, float height = 50) {
        var button = Button(_body, label, callback); button.sizeDelta = new Vector2(0, height);
    }
    private RectTransform Button(Transform parent, string title, UnityEngine.Events.UnityAction callback) {
        var rect = Box(title, parent, _ink, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var button = rect.gameObject.AddComponent<Button>();
        button.onClick.AddListener(callback);
        var colors = button.colors; colors.highlightedColor = new Color(.5f,.5f,.5f); button.colors = colors;
        var label = Label(rect, title, 22, Color.white); label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.offsetMin = new Vector2(10,4); label.rectTransform.offsetMax = new Vector2(-10,-4);
        return rect;
    }
    private TextMeshProUGUI Label(Transform parent, string value, int size, Color color) {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(parent,false);
        var text = go.GetComponent<TextMeshProUGUI>(); text.text = value; text.fontSize = size; text.color = color;
        if (Game.Settings.font != null) text.font = Game.Settings.font;
        text.raycastTarget = false; text.textWrappingMode = TextWrappingModes.Normal;
        Anchor(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); return text;
    }
    private RectTransform Box(string name, Transform parent, Color color, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax) {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent,false);
        go.GetComponent<Image>().color = color;
        go.GetComponent<Image>().raycastTarget = color.a > 0;
        var rect = go.GetComponent<RectTransform>(); Anchor(rect,min,max,offsetMin,offsetMax); return rect;
    }
    private void Anchor(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax) {
        rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
    }
    private void OnDestroy() { if (Game != null) Game.OnCampaignChanged -= Refresh; }
}
