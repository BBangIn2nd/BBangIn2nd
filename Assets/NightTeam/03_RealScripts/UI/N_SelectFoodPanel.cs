using System;
using System.Collections.Generic;
using System.Linq;
using Bbang.UI;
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
                    rect.anchoredPosition = new Vector2((i % 5 - 2) * 196f, 150f - i / 5 * 196f);
                }
                _buttonList[i].GetInfo(_itemList[i], owner);
            }
            if (_returnButton != null)
            {
                N_HoldModule hold = owner != null ? owner.GetModule<N_HoldModule>() : null;
                bool canReturn = hold != null && hold.HasCargo;
                var fx = _returnButton.GetComponent<BbangButton>();
                if (fx != null) fx.SetInteractable(canReturn); else _returnButton.interactable = canReturn;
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
            // 재료 선반: 잉크 테두리의 종이 카드 위에 재료 버튼들이 놓입니다.
            var shelf = BbangUI.Card(transform, "Shelf Card", false, BbangTheme.ShadowOffset);
            shelf.raycastTarget = true;
            BbangUI.Place(shelf.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1060f, 640f));
            shelf.transform.SetAsFirstSibling();

            var head = BbangUI.Rect("Head", shelf.transform);
            BbangUI.Place(head, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(980f, 52f));
            BbangUI.HStack(head, BbangTheme.S3, null, TextAnchor.MiddleLeft);
            BbangUI.Icon(head, "pot", 36f, BbangTheme.Ink);
            var title = BbangUI.Text(head, "재료 선반", BbangTheme.TextXL, BbangTheme.Ink, TextStyle.Display);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            var hint = BbangUI.Text(head, "들고 갈 재료를 하나 고르세요", BbangTheme.TextS, BbangTheme.Graphite);
            hint.textWrappingMode = TextWrappingModes.NoWrap;
            var line = BbangUI.Divider(shelf.transform, BbangTheme.Ink.WithAlpha(0.35f));
            BbangUI.Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -94f), new Vector2(980f, 4f));

            var footer = BbangUI.Rect("Footer", shelf.transform);
            BbangUI.Place(footer, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(980f, BbangTheme.ControlHeight));
            BbangUI.HStack(footer, BbangTheme.S4, null, TextAnchor.MiddleRight);
            var giveBack = BbangUI.Button(footer, "재료 돌려놓기", () =>
            {
                N_HoldModule hold = owner != null ? owner.GetModule<N_HoldModule>() : null;
                hold?.ReturnIngredients();
                EndWork();
            }, ButtonStyle.Normal, "left");
            BbangUI.Button(footer, "닫기", EndWork, ButtonStyle.Primary, null, BbangTheme.ControlHeight, "Esc");
            _returnButton = giveBack.GetComponent<Button>();
            _returnLabel = giveBack.GetComponentInChildren<TMP_Text>();

            // 뒤쪽 월드를 살짝 눌러 주는 잉크 막
            var own = GetComponent<Image>();
            if (own != null)
            {
                own.sprite = null;
                own.color = BbangTheme.Ink.WithAlpha(0.55f);
            }
        }
    }
}
