using System.Collections.Generic;
using Key._01.Scripts.Item;
using NightTeam._03_RealScripts.ModuleSystem;
using NightTeam._03_RealScripts.Player.Module;
using UnityEngine;

public class N_HoldModule : MonoBehaviour, N_IModule
{
    [SerializeField, Min(0.01f)] private float stackSpacing = 0.5f;

    private readonly Stack<GameObject> _heldItems = new();
    
    private readonly List<ItemSO> _heldItemData = new();

    public bool IsHolding => _heldItems.Count > 0;
    public bool HasCargo => IsHolding || _isHoldFood;
    public bool CanPickUp => !_isHoldFood && _owner != null &&
        !(_owner.GetModule<N_AttackHoldModule>()?.IsHolding ?? false) &&
        (_owner.GetComponent<N_PlayerCombat>()?.CanAct ?? true);
    private N_ModuleOwner _owner;
    public GameObject CurrentHoldingObject => IsHolding ? _heldItems.Peek() : null;

    private bool _isHoldFood;
    private GameObject _holdingFood; 
    public MenuSO HoldingMenu { get; private set; }
    
    public void Initialize(N_ModuleOwner owner)
    {
        _owner = owner;
    }

    public void HoldItem(ItemSO itemSO)
    {
        if (itemSO == null || !CanPickUp) return;
        
        
        GameObject heldItem = Instantiate(itemSO.prefab, transform, false);

        if (IsHolding)
        {
            heldItem.transform.localPosition = CurrentHoldingObject.transform.localPosition +
                                               Vector3.up * stackSpacing;
        }

        _heldItemData.Add(itemSO);
        _heldItems.Push(heldItem);
    }

    public void HoldFood(MenuSO menuSO)
    {
        if (menuSO == null || !CanPickUp) return;
        
        HoldingMenu = menuSO;
        _isHoldFood = true;
        _holdingFood = Instantiate(menuSO.prefab, transform, false);

        if (IsHolding)
        {
            _holdingFood.transform.localPosition = transform.localPosition + Vector3.up * stackSpacing;
        }
    }
    
    public ItemSO[] DropItem()
    {
        if (_isHoldFood)
        {
            Destroy(_holdingFood);
            _holdingFood = null;
            _isHoldFood = false;
            HoldingMenu = null;

            return null;
        } 
        else
        {
            while (_heldItems.Count > 0)
                Destroy(_heldItems.Pop());

            ItemSO[] droppedItems = _heldItemData.ToArray();
            _heldItemData.Clear();
            
            return droppedItems;
        }
    }
}
