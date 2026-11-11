using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Bbang.UI {
    public enum TextStyle { Body, Bold, Display }
    public enum ButtonStyle { Normal, Primary, Chip, Danger, Quiet, Tile }

    /// <summary>코드로 UI를 조립하는 도우미. 크기는 레이아웃이 글자에 맞춰 계산하도록 구성합니다.</summary>
    public static class BbangUI {
        /// <summary>유니티 가짜 null 때문에 ?? 대신 이 함수를 씁니다.</summary>
        public static T GetOrAdd<T>(GameObject go) where T : Component {
            var existing = go.GetComponent<T>();
            return existing != null ? existing : go.AddComponent<T>();
        }

        public static RectTransform Rect(string name, Transform parent) {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            BbangMonochrome.MarkDirty(); // 9차: 새 UI가 생긴 프레임엔 흑백 검사를 꼭 한 번
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0) {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(.5f, .5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size) {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Image(Transform parent, Sprite sprite, Color color, string name = "Image", float pixelScale = 1f) {
            var rt = Rect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            BbangMonochrome.Apply(image);
            if (sprite != null && sprite.border != Vector4.zero) {
                // 7차: 나무결 · 종이결 그림은 늘이지 않고 반복합니다(BbangTheme.TypeFor).
                image.type = BbangTheme.TypeFor(sprite);
                image.pixelsPerUnitMultiplier = 1f / Mathf.Max(.01f, pixelScale);
            }
            return image;
        }

        public static TextMeshProUGUI Text(Transform parent, string value, float size, Color color,
            TextStyle style = TextStyle.Body, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, string name = "Text") {
            var rt = Rect(name, parent);
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = style == TextStyle.Bold ? BbangTheme.Bold : style == TextStyle.Display ? BbangTheme.Display : BbangTheme.Body;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.lineSpacing = 12f;
            text.richText = true;
            return text;
        }

        /// <summary>종이 문서 카드. 딱딱한 잉크 그림자를 함께 그립니다.</summary>
        public static Image Card(Transform parent, string name = "Card", bool ink = false, float shadow = BbangTheme.ShadowOffset) {
            var image = Image(parent, ink ? BbangTheme.Chip : BbangTheme.Card, Color.white, name);
            image.raycastTarget = true;
            if (shadow > 0f) AddShadow(image, shadow);
            return image;
        }

        public static Shadow AddShadow(Graphic graphic, float distance, float alpha = 1f) {
            var fx = graphic.gameObject.AddComponent<Shadow>();
            // 스타듀밸리 창처럼 반투명 짙은 갈색 그림자(딱딱한 잉크 그림자 X)
            fx.effectColor = BbangTheme.ShadowTint.WithAlpha(BbangTheme.ShadowTint.a * alpha);
            fx.effectDistance = new Vector2(distance, -distance);
            fx.useGraphicAlpha = true;
            return fx;
        }

        public static VerticalLayoutGroup VStack(Component target, float spacing, RectOffset padding = null,
            TextAnchor align = TextAnchor.UpperLeft, bool expandWidth = true) {
            var layout = GetOrAdd<VerticalLayoutGroup>(target.gameObject);
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childAlignment = align;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = expandWidth;
            layout.childForceExpandHeight = false;
            return layout;
        }

        public static HorizontalLayoutGroup HStack(Component target, float spacing, RectOffset padding = null,
            TextAnchor align = TextAnchor.MiddleLeft, bool expandHeight = false) {
            var layout = GetOrAdd<HorizontalLayoutGroup>(target.gameObject);
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childAlignment = align;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = expandHeight;
            return layout;
        }

        public static ContentSizeFitter Fit(Component target, bool width, bool height) {
            var fitter = GetOrAdd<ContentSizeFitter>(target.gameObject);
            fitter.horizontalFit = width ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = height ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            return fitter;
        }

        public static LayoutElement Size(Component target, float minWidth = -1, float minHeight = -1,
            float preferredWidth = -1, float preferredHeight = -1, float flexibleWidth = -1, float flexibleHeight = -1) {
            var element = GetOrAdd<LayoutElement>(target.gameObject);
            element.minWidth = minWidth;
            element.minHeight = minHeight;
            element.preferredWidth = preferredWidth;
            element.preferredHeight = preferredHeight;
            element.flexibleWidth = flexibleWidth;
            element.flexibleHeight = flexibleHeight;
            return element;
        }

        public static RectOffset Pad(float all) => Pad(all, all);
        public static RectOffset Pad(float horizontal, float vertical) =>
            new RectOffset(Mathf.RoundToInt(horizontal), Mathf.RoundToInt(horizontal), Mathf.RoundToInt(vertical), Mathf.RoundToInt(vertical));
        public static RectOffset Pad(float left, float right, float top, float bottom) =>
            new RectOffset(Mathf.RoundToInt(left), Mathf.RoundToInt(right), Mathf.RoundToInt(top), Mathf.RoundToInt(bottom));

        public static Image Icon(Transform parent, string icon, float size, Color color, string name = "Icon") {
            var image = Image(parent, BbangTheme.Icon(icon), color, name);
            image.type = UnityEngine.UI.Image.Type.Simple;
            image.preserveAspect = true;
            Size(image, size, size, size, size);
            image.rectTransform.sizeDelta = new Vector2(size, size);
            return image;
        }

        public static Image Sprite(Transform parent, Sprite sprite, float size, string name = "Sprite") {
            var image = Image(parent, sprite, Color.white, name);
            image.type = UnityEngine.UI.Image.Type.Simple;
            image.preserveAspect = true;
            Size(image, size, size, size, size);
            image.rectTransform.sizeDelta = new Vector2(size, size);
            return image;
        }

        /// <summary>키보드 키 모양. 조작 안내에 사용합니다.</summary>
        public static RectTransform KeyCap(Transform parent, string key, float height = 40f) {
            var image = Image(parent, BbangTheme.KeyCap, Color.white, "Key " + key);
            var rt = image.rectTransform;
            // 9차: 손글씨 글꼴은 영문 · 숫자가 줄 가운데보다 위로 떠 보여서 윗여백을 조금 더 줍니다(키 딱지 앞면 가운데에 오게).
            HStack(image, 0, Pad(height * .28f, height * .28f, height * .22f, height * .14f), TextAnchor.MiddleCenter);
            Size(image, height, height, -1, height);
            var label = Text(rt, key, Mathf.Round(height * .5f), BbangTheme.Ink, TextStyle.Bold, TextAlignmentOptions.Center);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return rt;
        }

        public static Image Divider(Transform parent, Color color, float thickness = 8f) {
            // 양피지에 새긴 두 줄 선. 색은 그대로 두고(흰색) 투명도만 따릅니다.
            // 7차: 양 끝에 작은 마름모가 달린 새긴 선(한 칸 = 3픽셀, 높이 15).
            var image = Image(parent, BbangTheme.DividerLine, new Color(1f, 1f, 1f, Mathf.Clamp01(color.a * 1.6f)), "Divider");
            Size(image, -1, 15f, -1, 15f, 1);
            return image;
        }

        /// <summary>게이지. fill은 Image.fillAmount로 0~1을 표시합니다.</summary>
        public static Image Bar(Transform parent, float width, float height, Color fill, Color track, out Image trackImage, string name = "Bar") {
            // 7차: 나무 테 게이지. 높이가 작으면 픽셀 배율을 낮춰(3 → 2 → 1) 테가 게이지를 덮지 않게 합니다.
            float scale = height >= 21f ? 3f : height >= 14f ? 2f : 1f;
            trackImage = Image(parent, BbangTheme.BarFrame, Color.white, name, scale / 3f);
            Size(trackImage, width, height, width, height);
            trackImage.rectTransform.sizeDelta = new Vector2(width, height);
            // 채움 그림은 위 한 줄이 밝고 아래 한 줄이 어두워서, 늘여 그리면 빛 받은 막대처럼 보입니다.
            var fillImage = Image(trackImage.transform, BbangTheme.BarFill, fill, "Fill");
            fillImage.type = UnityEngine.UI.Image.Type.Filled;
            fillImage.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fillImage.fillOrigin = 0;
            fillImage.fillAmount = 1f;
            float inset = 3f * scale;
            Stretch(fillImage.rectTransform, inset, inset, inset, inset);
            return fillImage;
        }

        public static BbangButton Button(Transform parent, string label, UnityAction onClick,
            ButtonStyle style = ButtonStyle.Normal, string icon = null, float height = BbangTheme.ControlHeight, string hotkey = null) {
            var image = Image(parent, BbangTheme.ButtonNormal, Color.white, "Button " + label);
            image.raycastTarget = true;
            var shadow = style == ButtonStyle.Quiet ? null : AddShadow(image, 4f, .8f);
            float textSize = height >= BbangTheme.ControlHeight ? BbangTheme.TextM : BbangTheme.TextS;
            // 아래쪽 나무판 옆면만큼 글자를 살짝 올려 면 가운데에 오게 합니다.
            HStack(image, BbangTheme.S3, Pad(BbangTheme.S5, BbangTheme.S5, 0, style == ButtonStyle.Quiet ? 0 : 7), TextAnchor.MiddleCenter);
            Size(image, height * 2f, height, -1, height);
            Image iconImage = null;
            if (!string.IsNullOrEmpty(icon)) iconImage = Icon(image.transform, icon, Mathf.Round(height * .5f), BbangTheme.Ink);
            var text = Text(image.transform, label, textSize, BbangTheme.Ink, TextStyle.Bold, TextAlignmentOptions.Center, "Label");
            text.textWrappingMode = TextWrappingModes.NoWrap;
            // 9차: 좁은 줄에서 눌려도 글자보다 좁아지지 않게(손글씨 글꼴은 숫자가 넓어 "2,500"이 삐져나왔음).
            if (!string.IsNullOrEmpty(label)) {
                float need = BbangTheme.S5 * 2f + Mathf.Ceil(text.GetPreferredValues(label).x);
                if (iconImage != null) need += Mathf.Round(height * .5f) + BbangTheme.S3;
                GetOrAdd<LayoutElement>(image.gameObject).minWidth = Mathf.Max(height * 2f, need);
            }
            RectTransform keyCap = null;
            if (!string.IsNullOrEmpty(hotkey)) keyCap = KeyCap(image.transform, hotkey, Mathf.Round(height * .62f));
            var button = image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            if (onClick != null) button.onClick.AddListener(onClick);
            var fx = image.gameObject.AddComponent<BbangButton>();
            fx.Init(button, image, text, iconImage, shadow, style);
            return fx;
        }

        /// <summary>
        /// 글자 없이 그림만 있는 네모 버튼. 단축키는 오른쪽 아래 작은 키 딱지로, 이름은 마우스를 올릴 때만 보입니다.
        /// </summary>
        public static BbangButton IconButton(Transform parent, string icon, UnityAction onClick, string tip = null,
            string hotkey = null, float size = BbangTheme.ControlHeight, ButtonStyle style = ButtonStyle.Chip) {
            var image = Image(parent, BbangTheme.ButtonNormal, Color.white, "Icon Button " + icon);
            image.raycastTarget = true;
            var shadow = AddShadow(image, 4f, .8f);
            Size(image, size, size, size, size);
            image.rectTransform.sizeDelta = new Vector2(size, size);
            var iconImage = Icon(image.transform, icon, Mathf.Round(size * .5f), BbangTheme.Ink);
            Place(iconImage.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, 3f), Vector2.one * Mathf.Round(size * .5f));
            if (!string.IsNullOrEmpty(hotkey)) {
                // 9차: 키 딱지를 조금 크게(단추의 .4 → .5배). 옆 단추로 덜 삐져나가게 가운데 쪽으로 조금 당깁니다.
                var cap = KeyCap(image.transform, hotkey, Mathf.Round(size * .5f));
                cap.anchorMin = cap.anchorMax = new Vector2(1f, 0f);
                cap.pivot = new Vector2(.6f, .35f);
                cap.anchoredPosition = Vector2.zero;
                Fit(cap, true, true);
            }
            var button = image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            if (onClick != null) button.onClick.AddListener(onClick);
            var fx = image.gameObject.AddComponent<BbangButton>();
            fx.Init(button, image, null, iconImage, shadow, style);
            if (!string.IsNullOrEmpty(tip)) BbangTip.Attach(image, tip);
            return fx;
        }

        /// <summary>조작 안내 한 칸: 키 딱지 + 그림(글자 없이).</summary>
        public static RectTransform KeyHint(Transform parent, string key, string icon, float height = 34f, Color? iconColor = null) {
            var row = Rect("Hint " + key, parent);
            HStack(row, BbangTheme.S1, null, TextAnchor.MiddleLeft);
            if (key == "LMB") MouseCap(row, height);
            else KeyCap(row, key, height);
            if (!string.IsNullOrEmpty(icon)) {
                var i = Icon(row, icon, Mathf.Round(height * .8f), iconColor ?? BbangTheme.Paper);
                AddShadow(i, 2f);
            }
            return row;
        }

        /// <summary>마우스 왼쪽 단추 딱지(키 딱지와 같은 모양, 안에 마우스 그림).</summary>
        public static RectTransform MouseCap(Transform parent, float height = 40f) {
            var image = Image(parent, BbangTheme.KeyCap, Color.white, "Key LMB");
            Size(image, height, height, height, height);
            var icon = Icon(image.transform, "mouse", Mathf.Round(height * .62f), BbangTheme.Ink);
            Place(icon.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, height * .05f), Vector2.one * Mathf.Round(height * .62f));
            return image.rectTransform;
        }

        /// <summary>말풍선(흰 종이 + 아래 꼬리). 내용은 가로로 쌓입니다.</summary>
        public static Image Bubble(Transform parent, string name = "Bubble") {
            var image = Image(parent, BbangTheme.Note, Color.white, name);
            HStack(image, BbangTheme.S2, Pad(BbangTheme.S3, BbangTheme.S3, BbangTheme.S2, BbangTheme.S2 + 2), TextAnchor.MiddleCenter);
            Fit(image, true, true);
            var tail = Image(image.transform, BbangTheme.BubbleTail, Color.white, "Tail");
            tail.type = UnityEngine.UI.Image.Type.Simple;
            GetOrAdd<LayoutElement>(tail.gameObject).ignoreLayout = true;
            var trt = tail.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(.5f, 0f);
            trt.pivot = new Vector2(.5f, 1f);
            trt.sizeDelta = new Vector2(30f, 15f);
            trt.anchoredPosition = new Vector2(0f, 3f);
            return image;
        }

        public static void Clear(Transform parent) {
            for (int i = parent.childCount - 1; i >= 0; i--) {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }

        public static string Money(int amount) => amount.ToString("N0");

        /// <summary>스크롤 영역. content에 요소를 넣으면 세로로 스크롤됩니다.</summary>
        public static RectTransform Scroll(Transform parent, float height, out RectTransform content) {
            var viewport = Rect("Scroll", parent);
            Size(viewport, -1, height, -1, height, 1);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            BbangMonochrome.Apply(hit);
            hit.color = BbangTheme.Clear;
            content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            // 내용이 넘칠 때만 오른쪽에 얇은 막대가 보여 "아래에 더 있다"는 걸 알려 줍니다.
            var barRect = Rect("Scrollbar", viewport);
            barRect.anchorMin = new Vector2(1f, 0f);
            barRect.anchorMax = new Vector2(1f, 1f);
            barRect.pivot = new Vector2(1f, .5f);
            barRect.sizeDelta = new Vector2(16f, -8f);
            barRect.anchoredPosition = Vector2.zero;
            var track = barRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            BbangMonochrome.Apply(track);
            track.sprite = BbangTheme.Slot;
            track.type = UnityEngine.UI.Image.Type.Sliced;
            track.pixelsPerUnitMultiplier = 2f;
            track.color = Color.white;
            var area = Rect("Sliding Area", barRect);
            Stretch(area);
            var handle = Rect("Handle", area);
            Stretch(handle);
            var handleImage = handle.gameObject.AddComponent<UnityEngine.UI.Image>();
            BbangMonochrome.Apply(handleImage);
            handleImage.sprite = BbangTheme.Chip;
            handleImage.type = UnityEngine.UI.Image.Type.Sliced;
            handleImage.pixelsPerUnitMultiplier = 2f;
            handleImage.color = Color.white;
            var bar = barRect.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle;
            bar.targetGraphic = handleImage;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.transition = Selectable.Transition.None;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return viewport;
        }
    }
}
