using System;
using System.Collections;
using System.Collections.Generic;
using Key._01.Scripts.Item;
using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

namespace NightTeam._03_RealScripts.InteractObject.FoodBox
{
    public class N_FoodBox : MonoBehaviour, N_IInteractable
    {
        [SerializeField] private List<ItemSO> itemList;
        
        public event Action<List<ItemSO>> OnInteract;

        public bool CanInteract { get; private set; } = true;
        
        public void Interact(N_ModuleOwner owner)
        {
            if (!CanInteract || owner == null) return;
            N_HoldModule hold = owner.GetModule<N_HoldModule>();
            if (hold == null || (!hold.CanPickUp && hold.HoldingMenu == null)) return;
            OnInteract?.Invoke(itemList);
            StartCoroutine(CanInteractCoroutine());
        }

        private IEnumerator CanInteractCoroutine()
        {
            CanInteract = false;
            
            yield return new WaitForSeconds(0.5f);
            CanInteract = true;
        }
    }
}
