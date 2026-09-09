using System;
using System.Collections;
using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;
using UnityEngine.UI;

namespace NightTeam._03_RealScripts.InteractObject
{
    public class N_FoodBox : MonoBehaviour, N_IInteractable
    {
        [SerializeField] private GameObject itemPrefab;
        
        [SerializeField] private GameObject panel;

        private void Start()
        {
            panel.SetActive(false);  
        }

        public bool CanInteract { get; private set; } = true;
        public void Interact(N_ModuleOwner owner)
        {
            panel.SetActive(true);  
            
            owner.GetModule<N_HoldModule>().HoldItem(itemPrefab);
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
