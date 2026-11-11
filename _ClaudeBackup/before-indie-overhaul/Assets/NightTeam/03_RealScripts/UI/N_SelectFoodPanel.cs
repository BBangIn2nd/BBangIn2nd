using System;
using System.Collections.Generic;
using System.Linq;
using Key._01.Scripts.Item;
using NightTeam._03_RealScripts.ModuleSystem;
using NightTeam._03_RealScripts.Player.Module;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NightTeam._03_RealScripts.UI
{
    public class N_SelectFoodPanel : MonoBehaviour
    {
        [SerializeField] private N_ModuleOwner owner;
        
        private List<N_SelectFoodButton> _buttonList = new();
        private List<ItemSO> _itemList = new();
        private bool _stoppedOwner;
        private Button _returnButton;
        private TMP_Text _returnLabel;
        
        private void Awake()
        {
            _buttonList = GetComponentsInChildren<N_SelectFoodButton>(true).ToList();
            _buttonList.ForEach(button => button.EndWork += EndWork);
            BuildControls();
            ResetData();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) EndWork();
        }
        
        public void GetData(List<ItemSO> itemList)
        {
            ResetData();
            if (itemList != null)
                _itemList.AddRange(itemList.Where(item => item != null).Distinct());
            SetData();
        }

        public void OwnerDoingStop()
        {
            if (owner == null) return;
            owner.GetModule<N_MovementModule>()?.StopMove(true);
            owner.GetModule<N_InteractModule>()?.StopInteract(true);
            _stoppedOwner = true;
        }

        private void SetData()
        {
            while (_itemList.Count > _buttonList.Count && _buttonList.Count > 0)
            {
                N_SelectFoodButton button = Instantiate(_buttonList[0], transform);
                button.EndWork += EndWork;
                _buttonList.Add(button);
            }
            for (int i = 0; i < Mathf.Min(_buttonList.Count, _itemList.Count); i++)
            {
                _buttonList[i].gameObject.SetActive(true);
                var rect = _buttonList[i].GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                    rect.anchoredPosition = new Vector2((i % 5 - 2) * 190f, 130f - i / 5 * 200f);
                }
                _buttonList[i].GetInfo(_itemList[i], owner);
            }
            if (_returnButton != null)
            {
                N_HoldModule hold = owner != null ? owner.GetModule<N_HoldModule>() : null;
                _returnButton.interactable = hold != null && hold.HasCargo;
                if (_returnLabel != null)
                    _returnLabel.text = hold != null && hold.HoldingMenu != null ? "음식 정리 (재료 반환)" : "재료 돌려놓기";
            }
        }
        
        private void ResetData()
        {
            _itemList.Clear();
            _buttonList.ForEach(button => button.gameObject.SetActive(false));
        }
        
        public void EndWork()
        {
            ResetData();
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (!_stoppedOwner || owner == null) return;
            owner.GetModule<N_MovementModule>()?.StopMove(false);
            owner.GetModule<N_InteractModule>()?.StopInteract(false);
            _stoppedOwner = false;
        }

        private void OnDestroy()
        {
            foreach (N_SelectFoodButton button in _buttonList)
                if (button != null) button.EndWork -= EndWork;
        }

        private void BuildControls()
        {
            CreateText("재료 선반 · 사용할 재료를 골라 주세요", new Vector2(0f, 265f), new Vector2(1000f, 50f));
            CreateControl("닫기 (Esc)", new Vector2(170f, -250f), EndWork);
            _returnButton = CreateControl("재료 돌려놓기", new Vector2(-170f, -250f), () =>
            {
                N_HoldModule hold = owner != null ? owner.GetModule<N_HoldModule>() : null;
                hold?.ReturnIngredients();
                EndWork();
            });
            _returnLabel = _returnButton.GetComponentInChildren<TMP_Text>();
        }

        private TMP_Text CreateText(string text, Vector2 position, Vector2 size, Transform parent = null)
        {
            var child = new GameObject(text, typeof(RectTransform));
            child.transform.SetParent(parent != null ? parent : transform, false);
            var label = child.AddComponent<TextMeshProUGUI>();
            var settings = Resources.Load<GameFlowSettingsSO>("Bbang/GameFlowSettings");
            if (settings != null && settings.font != null) label.font = settings.font;
            label.text = text;
            label.fontSize = 24f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.raycastTarget = false;
            label.rectTransform.anchoredPosition = position;
            label.rectTransform.sizeDelta = size;
            return label;
        }

        private Button CreateControl(string text, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            var control = new GameObject(text, typeof(RectTransform), typeof(Image), typeof(Button));
            control.transform.SetParent(transform, false);
            RectTransform rect = (RectTransform)control.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(280f, 55f);
            control.GetComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 1f);
            Button button = control.GetComponent<Button>();
            button.onClick.AddListener(action);
            CreateText(text, Vector2.zero, rect.sizeDelta, control.transform);
            return button;
        }
    }
}
