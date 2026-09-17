using System;
using System.Collections;
using Key._01.Scripts.Item;
using NightTeam._03_RealScripts;
using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

public class N_CookBox : MonoBehaviour, N_IInteractable
{
    [SerializeField] private MakeFood makeFood;
    
    private MenuSO _menu;
    private ItemSO[] _items;
    
    public bool CanInteract { get; private set;  } = true;
    public void Interact(N_ModuleOwner owner)
    {
        if (!owner.GetModule<N_HoldModule>().CanPickUp) return;
        _items = owner.GetModule<N_HoldModule>().DropItem();

        _menu = makeFood.FindMatchingMenu(_items);
        owner.GetModule<N_HoldModule>().HoldFood(_menu);
        
        StartCoroutine(CooldownCoroutine());
    }

    private IEnumerator CooldownCoroutine()
    {
        CanInteract = false;
        yield return new WaitForSeconds(0.5f);
        CanInteract = true;
    }
}
