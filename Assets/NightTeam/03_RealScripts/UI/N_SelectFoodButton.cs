using System;
using Key._01.Scripts.Item;
using NightTeam._03_RealScripts.ModuleSystem;
using NightTeam._03_RealScripts.Player.Module;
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

        private void Awake()
        {
            _button = GetComponent<Button>(); 
            _button.onClick.AddListener(OnClick);
        }

        private void OnDestroy()
        {
            _button.onClick.RemoveListener(OnClick);
        }

        public void GetInfo(ItemSO item, N_ModuleOwner owner)
        {
            _item = item;
            _owner = owner;
        }
        
        public void OnClick()
        {
            _owner.GetModule<N_MovementModule>().StopMove(false);
            _owner.GetModule<N_InteractModule>().StopInteract(false);
            
            _owner.GetModule<N_HoldModule>().HoldItem(_item.prefab);
            
            EndWork?.Invoke();
        }
    }
}
