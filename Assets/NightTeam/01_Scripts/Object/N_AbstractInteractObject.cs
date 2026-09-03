using System.Collections;
using NightTeam._01_Scripts.CoreLib;
using UnityEngine;

namespace NightTeam._01_Scripts.Object
{
    public abstract class N_AbstractInteractObject : MonoBehaviour, N_IInteractable
    {
        [SerializeField] protected float interactCooldown = 1f;
        protected bool CanInteract = true;

        protected abstract void Interacting();

        public void Interact()
        {
            if (!CanInteract) return;
            
            Interacting();
            StartCoroutine(CanInteractCalculate());
        }

        private IEnumerator CanInteractCalculate()
        {
            CanInteract = false;
            yield return new WaitForSeconds(interactCooldown);
            CanInteract = true;
        }
    }
}