using System.Collections.Generic;
using System.Linq;
using Bbang.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bbang.Kitchen {
    /// <summary>
    /// 밤 식당 화면 UI: 위쪽 주문표 줄, 손님 머리 위 말풍선(주문 · 인내심), 오븐 진행, 상호작용 안내, 조작 키.
    /// </summary>
    public sealed class BbangKitchenHud : MonoBehaviour {
        private BbangKitchen _kitchen;
        private RectTransform _root, _markers, _rail, _prompt, _heldChip, _promptKey, _promptMouse;
        private TextMeshProUGUI _promptText, _heldText;
        private Image _heldIcon, _promptIcon;
        private CanvasGroup _promptGroup, _heldGroup;
        private BbangDish _heldShown;

        private sealed class Ticket {
            public BbangOrder Order;
            public MenuSO Menu;
            public RectTransform Rect;
            public Image Bar, Card, StatusIcon;
            public TextMeshProUGUI Status;
            public float Born;
        }

        private sealed class Bubble {
            public BbangGuest Guest;
            public RectTransform Rect, Speech, OrderBox, Tag;
            public TextMeshProUGUI SpeechText, Dots;
            public Image Ring, Food, Mood;
            public CanvasGroup Group;
            public string ShownSay;
        }

        private sealed class OvenMark {
            public BbangStation Station;
            public RectTransform Rect;
            public Image Ring, Icon;
            public TextMeshProUGUI Label;
        }

        private readonly Dictionary<int, Ticket> _tickets = new();
        private readonly Dictionary<BbangGuest, Bubble> _bubbles = new();
        private readonly List<OvenMark> _ovens = new();

        public void Init(BbangKitchen kitchen) {
            _kitchen = kitchen;
            var go = new GameObject("Kitchen HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = .5f;
            _root = (RectTransform)go.transform;
            _markers = BbangUI.Stretch(BbangUI.Rect("Markers", _root));

            // 주문표: 오른쪽 위(지갑 아래)에 세로로 쌓입니다.
            _rail = BbangUI.Rect("Ticket Rail", _root);
            BbangUI.Place(_rail, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-BbangTheme.S6, -112f), new Vector2(360f, 0f));
            BbangUI.VStack(_rail, BbangTheme.S2, null, TextAnchor.UpperRight, true);
            BbangUI.Fit(_rail, false, true);

            _merchantTag = BuildNpcTag("떠돌이 상인", "bag");
            _realtorTag = BuildNpcTag("비둘기 부동산", "home");
            BuildPrompt();
            BuildHeld();
            BuildOvenMarks();
            _kitchen.RoomRebuilt += BuildOvenMarks;
        }

        private void OnDestroy() {
            if (_kitchen != null) _kitchen.RoomRebuilt -= BuildOvenMarks;
        }

        /// <summary>오븐 표시(방을 새로 지으면 조리대도 새로 생기므로 다시 만듭니다).</summary>
        private void BuildOvenMarks() {
            foreach (var mark in _ovens) if (mark.Rect != null) Destroy(mark.Rect.gameObject);
            _ovens.Clear();
            foreach (var s in _kitchen.Stations.Where(s => s.Kind == StationKind.Oven)) _ovens.Add(BuildOvenMark(s));
        }

        // ── 상인 · 부동산 이름표 · 말풍선 ────────────────────────────────
        private sealed class NpcTag {
            public RectTransform Root, Speech;
            public TextMeshProUGUI SpeechText;
            public CanvasGroup Group;
        }

        private NpcTag _merchantTag, _realtorTag;

        private NpcTag BuildNpcTag(string title, string icon) {
            var root = BbangUI.Rect(title + " Tag", _markers);
            BbangUI.Place(root, new Vector2(.5f, .5f), new Vector2(.5f, 0f), Vector2.zero, new Vector2(10, 10));
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var chip = BbangUI.Image(root, BbangTheme.ShapeSmall, BbangTheme.Ink, "Name");
            BbangUI.HStack(chip, BbangTheme.S1, BbangUI.Pad(10, 12, 3, 3), TextAnchor.MiddleCenter);
            BbangUI.Fit(chip, true, true);
            chip.rectTransform.anchorMin = chip.rectTransform.anchorMax = new Vector2(.5f, 0f);
            chip.rectTransform.pivot = new Vector2(.5f, 0f);
            BbangUI.Icon(chip.transform, icon, 20f, BbangTheme.Paper);
            BbangUI.Text(chip.transform, title, BbangTheme.TextXS, BbangTheme.Paper, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
            var speech = BbangUI.Bubble(root, "Speech");
            var srt = speech.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(.5f, 0f);
            srt.pivot = new Vector2(.5f, 0f);
            srt.anchoredPosition = new Vector2(0f, 48f);
            var text = BbangUI.Text(srt, "", BbangTheme.TextS, BbangTheme.Ink, TextStyle.Bold, TextAlignmentOptions.Center);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            group.alpha = 0f;
            return new NpcTag { Root = root, Speech = srt, SpeechText = text, Group = group };
        }

        private void UpdateNpcTag(NpcTag tag, bool here, Vector3 position, string line, float lineUntil, string prompt, float dt) {
            tag.Group.alpha = Mathf.MoveTowards(tag.Group.alpha, here ? 1f : 0f, dt * 3f);
            if (tag.Group.alpha <= .01f) return;
            if (!ToCanvas(position + new Vector3(0f, 1.2f, 0f), out var local)) return;
            tag.Root.anchoredPosition = local;
            bool talking = Time.unscaledTime < lineUntil && !string.IsNullOrEmpty(line) && !(_kitchen.HasPrompt && _kitchen.PromptText == prompt);
            tag.Speech.gameObject.SetActive(talking);
            if (talking && tag.SpeechText.text != line) {
                tag.SpeechText.text = line;
                tag.Speech.localScale = Vector3.one * .7f;
            }
            if (talking) tag.Speech.localScale = Vector3.one * Mathf.MoveTowards(tag.Speech.localScale.x, 1f, dt * 5f);
        }

        // ── 만들기 ──────────────────────────────────────────────────
        private void BuildPrompt() {
            // 낮과 같은 말풍선: [그림] 할 일 [E]
            var chip = BbangUI.Bubble(_markers, "Prompt");
            _prompt = chip.rectTransform;
            _prompt.anchorMin = _prompt.anchorMax = new Vector2(.5f, .5f);
            _prompt.pivot = new Vector2(.5f, 0f);
            _promptIcon = BbangUI.Icon(chip.transform, "pot", 30f, BbangTheme.Ink);
            _promptText = BbangUI.Text(chip.transform, "", BbangTheme.TextS, BbangTheme.Ink, TextStyle.Bold);
            _promptText.textWrappingMode = TextWrappingModes.NoWrap;
            _promptKey = BbangUI.KeyCap(chip.transform, "E", 34f);
            // 14차: 난동꾼 앞에서는 E 대신 마우스(좌클릭) 딱지.
            _promptMouse = BbangUI.MouseCap(chip.transform, 34f);
            _promptMouse.gameObject.SetActive(false);
            _promptGroup = chip.gameObject.AddComponent<CanvasGroup>();
            _promptGroup.alpha = 0f;
            _promptGroup.blocksRaycasts = false;
        }

        private void BuildHeld() {
            // 7차: 손에 든 요리는 작은 쪽지(종이)로. 나무 틀은 테가 두꺼워 이 크기엔 답답해요.
            var card = BbangUI.Image(_root, BbangTheme.Note, Color.white, "Held Dish");
            BbangUI.AddShadow(card, 5f);
            _heldChip = card.rectTransform;
            BbangUI.Place(_heldChip, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(-160f, 36f), Vector2.zero);
            BbangUI.HStack(card, BbangTheme.S3, BbangUI.Pad(BbangTheme.S4, BbangTheme.S5, BbangTheme.S3, BbangTheme.S3), TextAnchor.MiddleLeft);
            BbangUI.Fit(card, true, true);
            BbangUI.Icon(card.transform, "hand", 28f, BbangTheme.Graphite);
            _heldIcon = BbangUI.Sprite(card.transform, null, 52f);
            _heldText = BbangUI.Text(card.transform, "", BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold);
            _heldText.textWrappingMode = TextWrappingModes.NoWrap;
            BbangUI.KeyHint(card.transform, "Q", "cross", 34f, BbangTheme.Graphite);
            _heldGroup = card.gameObject.AddComponent<CanvasGroup>();
            _heldGroup.alpha = 0f;
            _heldGroup.blocksRaycasts = false;
        }

        private OvenMark BuildOvenMark(BbangStation station) {
            var rt = BbangUI.Rect("Oven Mark", _markers);
            BbangUI.Place(rt, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(76, 76));
            var back = BbangUI.Image(rt, BbangTheme.Circle, BbangTheme.Ink.WithAlpha(.85f), "Back");
            BbangUI.Stretch(back.rectTransform);
            var ring = BbangUI.Image(rt, BbangTheme.Ring, BbangTheme.Paper, "Ring");
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            BbangUI.Stretch(ring.rectTransform, 4, 4, 4, 4);
            var icon = BbangUI.Image(rt, BbangTheme.Icon("oven"), BbangTheme.Paper, "Icon");
            icon.preserveAspect = true;
            BbangUI.Place(icon.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(34, 34));
            var label = BbangUI.Text(rt, "", BbangTheme.TextS, BbangTheme.Paper, TextStyle.Bold, TextAlignmentOptions.Center);
            BbangUI.Place(label.rectTransform, new Vector2(.5f, 0f), new Vector2(.5f, 1f), new Vector2(0f, -4f), new Vector2(180, 30));
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.outlineWidth = .25f;
            label.outlineColor = BbangTheme.Ink;
            rt.gameObject.SetActive(false);
            return new OvenMark { Station = station, Rect = rt, Ring = ring, Icon = icon, Label = label };
        }

        private static Sprite MethodIcon(MenuSO menu) => BbangTheme.Icon(BbangCooking.Icon(menu));

        private Ticket BuildTicket(BbangOrder order) {
            // 7차: 주문표는 줄에 꽂힌 종이 쪽지(찢긴 가장자리 · 테 18px).
            var card = BbangUI.Image(_rail, BbangTheme.Note, Color.white, "Ticket " + order.Id);
            card.raycastTarget = true;
            BbangUI.AddShadow(card, 4f);
            var rt = card.rectTransform;
            BbangUI.VStack(card, BbangTheme.S1, BbangUI.Pad(BbangTheme.S5, BbangTheme.S5, 16, 12), TextAnchor.UpperLeft);
            BbangUI.Size(card, 360, 94, 360, 94);
            var row = BbangUI.Rect("Row", rt);
            BbangUI.HStack(row, BbangTheme.S2, null, TextAnchor.MiddleLeft);
            var chip = BbangUI.Image(row, BbangTheme.ShapeSmall, BbangTheme.Ink, "Table");
            BbangUI.HStack(chip, 0, BbangUI.Pad(8, 8, 2, 2), TextAnchor.MiddleCenter);
            BbangUI.Fit(chip, true, true);
            var num = BbangUI.Text(chip.transform, (order.Guest != null && order.Guest.Table != null ? order.Guest.Table.Number : 0) + "번",
                BbangTheme.TextXS, BbangTheme.Paper, TextStyle.Bold);
            num.textWrappingMode = TextWrappingModes.NoWrap;
            if (order.Menu.sprite != null) BbangUI.Sprite(row, order.Menu.sprite, 44f);
            var texts = BbangUI.Rect("Texts", row);
            BbangUI.VStack(texts, 0f);
            BbangUI.Size(texts, -1, -1, -1, -1, 1);
            var trait = order.Guest != null ? order.Guest.Trait : GuestTrait.None;
            var name = BbangUI.Text(texts, order.Menu.DisplayName, BbangTheme.TextS, BbangTheme.Ink, TextStyle.Bold);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            // 상태는 그림 + 짧은 말: 어디서(요리 방식) · 조리 중 · 완성 · 재료 부족
            var statusRow = BbangUI.Rect("Status", texts);
            BbangUI.HStack(statusRow, BbangTheme.S1, null, TextAnchor.MiddleLeft);
            var statusIcon = BbangUI.Icon(statusRow, BbangCooking.Icon(order.Menu), 18f, BbangTheme.Graphite);
            var status = BbangUI.Text(statusRow, "", BbangTheme.TextXS, BbangTheme.Graphite, TextStyle.Bold);
            status.textWrappingMode = TextWrappingModes.NoWrap;
            if (trait != GuestTrait.None) {
                var warn = BbangUI.Icon(row, "warning", 22f, BbangTheme.Ink);
                BbangTip.Attach(warn, GuestTraits.Label(trait) + " · " + GuestTraits.Hint(trait));
            }
            var st = BbangUI.Image(row, MethodIcon(order.Menu), BbangTheme.Ink, "Method");
            st.preserveAspect = true;
            BbangUI.Size(st, 26, 26, 26, 26);
            var bar = BbangUI.Bar(rt, 328f, 8f, BbangTheme.Ink, BbangTheme.PaperDeep, out _);
            rt.localScale = Vector3.one * .6f;
            return new Ticket { Order = order, Menu = order.Menu, Rect = rt, Bar = bar, Card = card, Status = status, StatusIcon = statusIcon, Born = Time.unscaledTime };
        }

        private Bubble BuildBubble(BbangGuest guest) {
            var rt = BbangUI.Rect("Bubble " + guest.DisplayName, _markers);
            BbangUI.Place(rt, new Vector2(.5f, .5f), new Vector2(.5f, 0f), Vector2.zero, new Vector2(80, 80));
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            var box = BbangUI.Rect("Order", rt);
            BbangUI.Place(box, new Vector2(.5f, 0f), new Vector2(.5f, 0f), Vector2.zero, new Vector2(78, 78));
            var back = BbangUI.Image(box, BbangTheme.Circle, BbangTheme.Paper, "Back");
            BbangUI.Stretch(back.rectTransform);
            BbangUI.AddShadow(back, 3f);
            var ring = BbangUI.Image(box, BbangTheme.Ring, BbangTheme.Ink, "Ring");
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = false;
            BbangUI.Stretch(ring.rectTransform, 2, 2, 2, 2);
            var food = BbangUI.Image(box, null, Color.white, "Food");
            food.preserveAspect = true;
            BbangUI.Place(food.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(46, 46));
            var dots = BbangUI.Text(box, "…", BbangTheme.TextL, BbangTheme.Ink, TextStyle.Bold, TextAlignmentOptions.Center);
            BbangUI.Stretch(dots.rectTransform);
            var mood = BbangUI.Image(box, BbangTheme.Icon("heart"), BbangTheme.Ink, "Mood");
            mood.preserveAspect = true;
            BbangUI.Place(mood.rectTransform, new Vector2(1f, 1f), new Vector2(.5f, .5f), new Vector2(-6, -6), new Vector2(28, 28));

            var speech = BbangUI.Image(rt, BbangTheme.Note, Color.white, "Speech");
            BbangUI.AddShadow(speech, 3f);
            var srt = speech.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(.5f, 1f);
            srt.pivot = new Vector2(.5f, 0f);
            srt.anchoredPosition = new Vector2(0f, 8f);
            BbangUI.HStack(speech, 0, BbangUI.Pad(BbangTheme.S3, BbangTheme.S3, BbangTheme.S1 + 2, BbangTheme.S1 + 2), TextAnchor.MiddleCenter);
            BbangUI.Fit(speech, true, true);
            var text = BbangUI.Text(srt, "", BbangTheme.TextS, BbangTheme.Ink, TextStyle.Bold, TextAlignmentOptions.Center);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            srt.gameObject.SetActive(false);
            RectTransform tag = null;
            if (guest.Trait != GuestTrait.None) {
                // 진상 손님 표시: 주문 동그라미 왼쪽에 빨간 이름표
                var chip = BbangUI.Image(rt, BbangTheme.ShapeSmall, BbangTheme.Stamp, "Trait");
                tag = chip.rectTransform;
                tag.anchorMin = tag.anchorMax = new Vector2(.5f, 0f);
                tag.pivot = new Vector2(1f, .5f);
                tag.anchoredPosition = new Vector2(-42f, 40f);
                BbangUI.HStack(chip, 4f, BbangUI.Pad(8, 10, 3, 3), TextAnchor.MiddleCenter);
                BbangUI.Fit(chip, true, true);
                BbangUI.Icon(chip.transform, "warning", 18f, BbangTheme.Paper);
                BbangUI.Text(chip.transform, GuestTraits.Label(guest.Trait), BbangTheme.TextXS, BbangTheme.Paper, TextStyle.Bold).textWrappingMode = TextWrappingModes.NoWrap;
            }
            return new Bubble { Guest = guest, Rect = rt, OrderBox = box, Tag = tag, Ring = ring, Food = food, Dots = dots, Mood = mood, Speech = srt, SpeechText = text, Group = group };
        }

        // ── 매 프레임 ────────────────────────────────────────────────
        private void LateUpdate() {
            if (_kitchen == null || _kitchen.Camera == null) return;
            var game = GameManager.Instance;
            bool serving = game != null && game.Phase == DailyPhase.Service;
            bool active = game != null && game.IsGameStarted && (game.Phase == DailyPhase.Preparation || serving);
            _root.gameObject.SetActive(active);
            if (!active) return;
            float dt = Time.unscaledDeltaTime;
            UpdateTickets(dt);
            UpdateBubbles(dt);
            UpdateOvens();
            UpdateNpcTag(_merchantTag, _kitchen.MerchantHere, _kitchen.MerchantPosition, _kitchen.MerchantLine, _kitchen.MerchantLineUntil, "떠돌이 상인과 거래하기", dt);
            UpdateNpcTag(_realtorTag, _kitchen.RealtorHere, _kitchen.RealtorPosition, _kitchen.RealtorLine, _kitchen.RealtorLineUntil, "비둘기 부동산 · 식당 넓히기", dt);
            UpdatePrompt(dt);
            UpdateHeld(dt);
        }

        private bool ToCanvas(Vector3 world, out Vector2 local) {
            Vector3 screen = _kitchen.Camera.WorldToScreenPoint(world);
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_markers, screen, null, out local);
        }

        private void UpdateTickets(float dt) {
            var visible = _kitchen.Orders.Where(o => o.Visible).Take(7).ToList();
            foreach (var id in _tickets.Keys.ToList()) {
                if (visible.Any(o => o.Id == id)) continue;
                var gone = _tickets[id];
                if (gone.Rect != null) Destroy(gone.Rect.gameObject);
                _tickets.Remove(id);
            }
            foreach (var order in visible) {
                if (_tickets.TryGetValue(order.Id, out var old) && old.Menu != order.Menu) {
                    // 변덕쟁이가 주문을 바꿨으면 주문표를 새로 붙입니다.
                    if (old.Rect != null) Destroy(old.Rect.gameObject);
                    _tickets.Remove(order.Id);
                }
                if (!_tickets.TryGetValue(order.Id, out var ticket)) {
                    ticket = BuildTicket(order);
                    int index = visible.IndexOf(order);
                    ticket.Rect.SetSiblingIndex(Mathf.Clamp(index, 0, _rail.childCount - 1));
                    _tickets[order.Id] = ticket;
                }
                float p = order.Patience01;
                ticket.Bar.fillAmount = p;
                ticket.Bar.color = p < .25f ? BbangTheme.Stamp : p < .5f ? BbangTheme.Graphite : BbangTheme.Ink;
                int status = _kitchen.StatusOf(order);
                bool stuck = status == 0 && _kitchen.IsStuck(order);
                ticket.Status.text = status == 2 ? "완성 · 서빙!" : status == 1 ? "조리 중" : stuck ? "재료 부족 · 사과하기" : BbangCooking.Name(order.Menu);
                ticket.Status.color = status == 2 || stuck ? BbangTheme.Stamp : BbangTheme.Graphite;
                var statusSprite = BbangTheme.Icon(status == 2 ? "check" : status == 1 ? "clock" : stuck ? "warning" : BbangCooking.Icon(order.Menu));
                if (ticket.StatusIcon.sprite != statusSprite) ticket.StatusIcon.sprite = statusSprite;
                ticket.Card.color = status == 2 ? new Color(1f, .97f, .9f) : Color.white;
                float age = Time.unscaledTime - ticket.Born;
                float pop = Mathf.Clamp01(age / .22f);
                float urgent = p < .25f ? Mathf.Sin(Time.unscaledTime * 22f) * 1.2f : 0f;
                ticket.Rect.localScale = Vector3.one * Mathf.Lerp(.6f, 1f, 1f - (1f - pop) * (1f - pop));
                ticket.Rect.localRotation = Quaternion.Euler(0f, 0f, urgent);
            }
        }

        private void UpdateBubbles(float dt) {
            foreach (var guest in _bubbles.Keys.ToList()) {
                if (guest != null && _kitchen.Guests.Contains(guest)) continue;
                if (_bubbles[guest].Rect != null) Destroy(_bubbles[guest].Rect.gameObject);
                _bubbles.Remove(guest);
            }
            foreach (var guest in _kitchen.Guests) {
                if (guest == null) continue;
                if (!_bubbles.TryGetValue(guest, out var b)) { b = BuildBubble(guest); _bubbles[guest] = b; }
                if (!ToCanvas(guest.transform.position + new Vector3(0f, guest.HeadHeight, 0f), out var local)) continue;
                b.Rect.anchoredPosition = local + new Vector2(Mathf.Sin(Time.unscaledTime * 30f) * guest.ShakeAmount * 5f, 0f);
                bool seated = guest.State == GuestState.Reading || guest.State == GuestState.Waiting || guest.State == GuestState.Eating;
                bool talking = Time.time < guest.SayUntil && !string.IsNullOrEmpty(guest.Say);
                b.Group.alpha = Mathf.MoveTowards(b.Group.alpha, seated || talking || guest.Rampaging ? 1f : 0f, dt * 5f);
                b.OrderBox.gameObject.SetActive(seated);
                // 서 있는 진상(먹튀 · 난동)은 말풍선이 머리 바로 위에 떠서, 말하는 동안에는 딱지를 잠깐 숨깁니다(겹침 방지).
                if (b.Tag != null) {
                    b.Tag.gameObject.SetActive(seated || ((guest.Dashing || guest.Rampaging) && !talking));
                    // 앉아 있으면 주문 동그라미 왼쪽, 서 있으면 머리 바로 위 가운데.
                    b.Tag.anchoredPosition = seated ? new Vector2(-42f, 40f) : new Vector2(b.Tag.rect.width * .5f, 14f);
                }
                if (seated) {
                    bool waiting = guest.State == GuestState.Waiting;
                    b.Dots.gameObject.SetActive(guest.State == GuestState.Reading);
                    b.Food.gameObject.SetActive(waiting || guest.State == GuestState.Eating);
                    var menu = guest.Order != null ? guest.Order.Menu : null;
                    if (b.Food.sprite != (menu != null ? menu.sprite : null)) b.Food.sprite = menu != null ? menu.sprite : null;
                    float p = waiting ? guest.Patience01 : guest.State == GuestState.Eating ? guest.Meal01 : 1f;
                    b.Ring.fillAmount = p;
                    b.Ring.color = waiting && p < .25f ? BbangTheme.Stamp : BbangTheme.Ink;
                    b.Mood.gameObject.SetActive(guest.State == GuestState.Eating || (waiting && p < .5f));
                    if (guest.State == GuestState.Eating) {
                        b.Mood.sprite = BbangTheme.Icon(guest.Meal != null && guest.Meal.Stars >= 2 ? "heart" : "dot");
                        b.Mood.color = BbangTheme.Stamp;
                    }
                    else {
                        b.Mood.sprite = BbangTheme.Icon("warning");
                        b.Mood.color = p < .25f ? BbangTheme.Stamp : BbangTheme.Graphite;
                    }
                    float pulse = waiting && p < .25f ? 1f + Mathf.Sin(Time.unscaledTime * 12f) * .06f : 1f;
                    b.OrderBox.localScale = Vector3.one * pulse;
                }
                b.Speech.gameObject.SetActive(talking);
                if (talking && b.ShownSay != guest.Say) {
                    b.ShownSay = guest.Say;
                    b.SpeechText.text = guest.Say;
                    b.Speech.localScale = Vector3.one * .7f;
                }
                if (talking) b.Speech.localScale = Vector3.one * Mathf.MoveTowards(b.Speech.localScale.x, 1f, dt * 5f);
                b.Speech.anchoredPosition = new Vector2(0f, seated ? 8f : -70f);
            }
        }

        private void UpdateOvens() {
            foreach (var mark in _ovens) {
                var s = mark.Station;
                bool show = s != null && s.Oven != OvenPhase.Idle;
                mark.Rect.gameObject.SetActive(show);
                if (!show) continue;
                if (!ToCanvas(s.TopWorld + new Vector3(0f, .75f, 0f), out var local)) continue;
                mark.Rect.anchoredPosition = local;
                switch (s.Oven) {
                    case OvenPhase.Baking:
                        mark.Ring.fillAmount = s.Bake01;
                        mark.Ring.color = BbangTheme.Paper;
                        mark.Icon.sprite = BbangTheme.Icon("oven");
                        mark.Label.text = $"{Mathf.CeilToInt(s.BakeRemaining)}초";
                        mark.Rect.localScale = Vector3.one;
                        break;
                    case OvenPhase.Ready:
                        mark.Ring.fillAmount = 1f - s.Burn01;
                        mark.Ring.color = s.Burn01 > .6f ? BbangTheme.Stamp : BbangTheme.Paper;
                        mark.Icon.sprite = BbangTheme.Icon("check");
                        mark.Label.text = "꺼내세요!";
                        mark.Rect.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 10f) * .08f);
                        break;
                    default:
                        mark.Ring.fillAmount = 1f;
                        mark.Ring.color = BbangTheme.Stamp;
                        mark.Icon.sprite = BbangTheme.Icon("flame");
                        mark.Label.text = "탔어요…";
                        mark.Rect.localScale = Vector3.one;
                        break;
                }
            }
        }

        private void UpdatePrompt(float dt) {
            bool show = _kitchen.HasPrompt && Bbang.Minigames.BbangMinigame.Active == null;
            _promptGroup.alpha = Mathf.MoveTowards(_promptGroup.alpha, show ? (_kitchen.PromptActionable || _kitchen.PromptMouse ? 1f : .6f) : 0f, dt * 8f);
            if (!show) return;
            if (_promptText.text != _kitchen.PromptText) {
                _promptText.text = _kitchen.PromptText;
                _prompt.localScale = Vector3.one * .88f;
            }
            // 14차: 글자가 같아도(난동꾼 안내는 글자 없이 그림만) 그림은 따로 맞춥니다.
            var icon = BbangTheme.Icon(_kitchen.PromptIcon);
            if (_promptIcon.sprite != icon) _promptIcon.sprite = icon;
            _promptKey.gameObject.SetActive(_kitchen.PromptActionable);
            _promptMouse.gameObject.SetActive(_kitchen.PromptMouse);
            _promptText.gameObject.SetActive(!string.IsNullOrEmpty(_kitchen.PromptText));
            _prompt.localScale = Vector3.one * Mathf.MoveTowards(_prompt.localScale.x, 1f, dt * 3f);
            if (!ToCanvas(_kitchen.PromptPoint, out var local)) return;
            float halfW = _markers.rect.width * .5f - _prompt.rect.width * .5f - 16f;
            local.x = Mathf.Clamp(local.x, -halfW, halfW);
            local.y = Mathf.Clamp(local.y, -_markers.rect.height * .5f + 120f, _markers.rect.height * .5f - 230f);
            _prompt.anchoredPosition = local + new Vector2(0f, Mathf.Sin(Time.unscaledTime * 3f) * 3f);
        }

        private void UpdateHeld(float dt) {
            var held = _kitchen.Held;
            _heldGroup.alpha = Mathf.MoveTowards(_heldGroup.alpha, held != null ? 1f : 0f, dt * 6f);
            if (held == _heldShown) return;
            _heldShown = held;
            if (held == null) return;
            _heldIcon.sprite = held.Menu.sprite;
            _heldText.text = $"{held.Menu.DisplayName}  <b>{held.StarText}</b>";
            _heldChip.localScale = Vector3.one * 1.12f;
        }

        private void Update() {
            if (_heldChip != null) _heldChip.localScale = Vector3.one * Mathf.MoveTowards(_heldChip.localScale.x, 1f, Time.unscaledDeltaTime * 2f);
        }
    }
}
