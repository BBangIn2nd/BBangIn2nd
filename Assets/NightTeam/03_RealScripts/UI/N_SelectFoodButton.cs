using System;
using Bbang.UI;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using NightTeam._03_RealScripts.ModuleSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightTeam._03_RealScripts.UI
{
    public class N_SelectFoodButton : MonoBehaviour
    {
        public event Action EndWork;
        
        private N_ModuleOwner _owner;
        private ItemSO _item;
        private Button _button;
        private TMP_Text _label;
        private Image _icon;

        private void Awake()
        {
            EnsureView();
            _button.onClick.AddListener(OnClick);
        }

        private void OnDestroy()
        {
            if (_button != null) _button.onClick.RemoveListener(OnClick);
        }

        public void GetInfo(ItemSO item, N_ModuleOwner owner)
        {
            _item = item;
            _owner = owner;
            RefreshView();
        }

        private void EnsureView()
        {
            if (_button == null) _button = GetComponent<Button>();
            if (_label == null)
            {
                _label = GetComponentInChildren<TMP_Text>(true);
                if (_label == null)
                {
                    var labelObject = new GameObject("IngredientName", typeof(RectTransform));
                    labelObject.transform.SetParent(transform, false);
                    _label = labelObject.AddComponent<TextMeshProUGUI>();
                    var settings = Resources.Load<GameFlowSettingsSO>("Bbang/GameFlowSettings");
                    if (settings != null && settings.font != null) _label.font = settings.font;
                    _label.fontSize = 20f;
                    _label.alignment = TextAlignmentOptions.Center;
                    _label.raycastTarget = false;
                    _label.color = Color.white;
                    RectTransform rect = _label.rectTransform;
                    rect.anchorMin = new Vector2(0f, 0f);
                    rect.anchorMax = new Vector2(1f, 0f);
                    rect.pivot = new Vector2(0.5f, 1f);
                    rect.anchoredPosition = new Vector2(0f, -8f);
                    rect.sizeDelta = new Vector2(20f, 62f);
                }
            }
            if (_icon == null)
                foreach (Image candidate in GetComponentsInChildren<Image>(true))
                    if (candidate.gameObject != gameObject) { _icon = candidate; break; }
            if (!_styled) ApplyStyle();
        }

        private bool _styled;

        // 종이 카드 + 잉크 글씨로 통일합니다. 비활성(재고 없음)은 연하게 바랩니다.
        private void ApplyStyle()
        {
            _styled = true;
            var background = GetComponent<Image>();
            if (background != null)
            {
                background.sprite = BbangTheme.Card;
                background.type = Image.Type.Sliced;
                background.pixelsPerUnitMultiplier = 1f;
                background.color = Color.white;
                if (GetComponent<Shadow>() == null) BbangUI.AddShadow(background, 4f);
            }
            if (_button != null)
            {
                _button.transition = Selectable.Transition.ColorTint;
                var colors = _button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = BbangTheme.PaperShade;
                colors.selectedColor = Color.white;
                colors.pressedColor = BbangTheme.PaperDeep;
                colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
                colors.fadeDuration = 0.06f;
                _button.colors = colors;
                _button.onClick.AddListener(() => Bbang.FX.BbangSfx.Play("click"));
            }
            if (_label != null)
            {
                _label.font = BbangTheme.Body;
                _label.color = BbangTheme.Ink;
                _label.fontSize = BbangTheme.TextS;
                _label.lineSpacing = -8f;
            }
        }

        public void RefreshView()
        {
            EnsureView();
            int count = _item != null && PlayerInventory.Shared != null
                ? PlayerInventory.Shared.GetIngredientCount(_item) : 0;
            _button.interactable = _item != null && count > 0 &&
                _owner != null && (_owner.GetModule<N_HoldModule>()?.CanPickUp ?? false);
            _label.text = _item == null ? string.Empty : $"{_item.DisplayName}\n{count}개";
            if (_icon != null)
            {
                _icon.sprite = _item != null ? _item.Icon : null;
                _icon.enabled = _icon.sprite != null;
                _icon.preserveAspect = true;
            }
        }
        
        public void OnClick()
        {
            N_HoldModule hold = _owner != null ? _owner.GetModule<N_HoldModule>() : null;
            PlayerInventory inventory = PlayerInventory.Shared;
            if (_item == null || hold == null || !hold.CanPickUp || inventory == null) return;
            if (!inventory.TryTakeIngredient(_item, 1))
            {
                GameManager.Instance?.Notify(_item.DisplayName + " 재고가 부족해요.");
                RefreshView();
                return;
            }
            if (!hold.TryHoldItem(_item))
            {
                inventory.GiveBackIngredient(_item, 1);
                RefreshView();
                return;
            }
            EndWork?.Invoke();
        }
    }
}
