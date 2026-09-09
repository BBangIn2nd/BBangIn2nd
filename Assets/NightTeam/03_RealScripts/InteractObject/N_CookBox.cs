using System;
using System.Collections;
using NightTeam._03_RealScripts;
using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

public class N_CookBox : MonoBehaviour, N_IInteractable
{
    public event Action OnDropItem;
    
    public bool CanInteract { get; private set;  } = true;
    public void Interact(N_ModuleOwner owner)
    {
        owner.GetModule<N_HoldModule>().DropItem();
        
        OnDropItem?.Invoke();
        StartCoroutine(CooldownCoroutine());
    }

    private IEnumerator CooldownCoroutine()
    {
        CanInteract = false;
        yield return new WaitForSeconds(0.5f);
        CanInteract = true;
    }
}
