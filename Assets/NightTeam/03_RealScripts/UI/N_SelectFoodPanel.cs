using System;
using System.Collections.Generic;
using System.Linq;
using Key._01.Scripts.Item;
using NightTeam._03_RealScripts.ModuleSystem;
using NightTeam._03_RealScripts.Player.Module;
using UnityEngine;

namespace NightTeam._03_RealScripts.UI
{
    public class N_SelectFoodPanel : MonoBehaviour
    {
        [SerializeField] private N_ModuleOwner owner;
        
        private List<N_SelectFoodButton> _buttonList = new();
        private List<ItemSO> _itemList = new();
        
        private void Awake()
        {
            _buttonList = GetComponentsInChildren<N_SelectFoodButton>().ToList();
            _buttonList.ForEach(button => button.EndWork += EndWork);
            
            ResetData();
        }
        
        public void GetData(List<ItemSO> itemList)
        {
            foreach (var item in itemList)
                _itemList.Add(item);

            SetData();
        }

        public void OwnerDoingStop()
        {
            owner.GetModule<N_MovementModule>().StopMove(true);
            owner.GetModule<N_InteractModule>().StopInteract(true);
        }

        private void SetData()
        {
            for (int i = 0; i < _buttonList.Count; i++)
            {
                if (i >= _itemList.Count)
                    break;
                
                _buttonList[i].gameObject.SetActive(true);
                _buttonList[i].GetInfo(_itemList[i], owner);
            }
        }
        
        private void ResetData()
        {
            _itemList.Clear();
            _buttonList.ForEach(button => button.gameObject.SetActive(false));
        }
        
        private void EndWork()
        {
            ResetData();
            gameObject.SetActive(false);
        }
    }
}
