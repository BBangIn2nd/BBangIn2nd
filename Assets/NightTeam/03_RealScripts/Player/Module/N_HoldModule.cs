using System.Collections.Generic;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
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
    private Dictionary<ItemSO, int> _holdingFoodIngredients;
    public MenuSO HoldingMenu { get; private set; }
    
    public void Initialize(N_ModuleOwner owner)
    {
        _owner = owner;
    }

    public void HoldItem(ItemSO itemSO)
    {
        TryHoldItem(itemSO);
    }

    public bool TryHoldItem(ItemSO itemSO)
    {
        if (itemSO == null || !CanPickUp) return false;
        GameObject heldItem = CreateVisual(itemSO.prefab, itemSO.sprite, itemSO.DisplayName);
        if (heldItem == null) return false;

        if (IsHolding)
        {
            heldItem.transform.localPosition = CurrentHoldingObject.transform.localPosition +
                                               Vector3.up * stackSpacing;
        }

        _heldItemData.Add(itemSO);
        _heldItems.Push(heldItem);
        return true;
    }

    public void HoldFood(MenuSO menuSO)
    {
        TryHoldFood(menuSO);
    }

    public bool TryHoldFood(MenuSO menuSO, ItemSO[] consumedIngredients = null)
    {
        if (menuSO == null || !CanPickUp || IsHolding) return false;
        GameObject visual = CreateVisual(menuSO.prefab, menuSO.sprite, menuSO.DisplayName);
        if (visual == null) return false;
        HoldingMenu = menuSO;
        _isHoldFood = true;
        _holdingFood = visual;
        _holdingFoodIngredients = new Dictionary<ItemSO, int>();
        if (consumedIngredients != null)
        {
            foreach (ItemSO item in consumedIngredients)
            {
                if (item == null) continue;
                _holdingFoodIngredients.TryGetValue(item, out int count);
                _holdingFoodIngredients[item] = count + 1;
            }
        }
        else if (menuSO.TryGetIngredients(out var recipe)) _holdingFoodIngredients = recipe;
        return true;
    }

    private GameObject CreateVisual(GameObject prefab, Sprite sprite, string displayName)
    {
        GameObject visual;
        if (prefab != null)
        {
            visual = Instantiate(prefab, transform, false);
            if (sprite != null)
            {
                var renderer = visual.GetComponentInChildren<SpriteRenderer>(true);
                if (renderer != null) renderer.sprite = sprite;
            }
        }
        else if (sprite != null)
        {
            visual = new GameObject(displayName);
            visual.transform.SetParent(transform, false);
            visual.AddComponent<SpriteRenderer>().sprite = sprite;
        }
        else
        {
            GameManager.Instance?.Notify(displayName + "의 Sprite 또는 Prefab을 설정해 주세요.");
            return null;
        }

        foreach (Collider collider in visual.GetComponentsInChildren<Collider>()) collider.enabled = false;
        foreach (Collider2D collider in visual.GetComponentsInChildren<Collider2D>()) collider.enabled = false;
        foreach (Rigidbody body in visual.GetComponentsInChildren<Rigidbody>()) body.isKinematic = true;
        foreach (Rigidbody2D body in visual.GetComponentsInChildren<Rigidbody2D>()) body.simulated = false;
        return visual;
    }

    public ItemSO[] GetHeldIngredients() => _heldItemData.ToArray();

    public ItemSO[] GetRecoverableIngredients()
    {
        var ingredients = new List<ItemSO>(_heldItemData);
        if (_isHoldFood && _holdingFoodIngredients != null)
            foreach (var entry in _holdingFoodIngredients)
                for (int i = 0; i < entry.Value; i++) ingredients.Add(entry.Key);
        return ingredients.ToArray();
    }

    public void ReturnIngredients()
    {
        if (_isHoldFood)
        {
            ReturnUnservedFoodIngredients();
            return;
        }
        if (_heldItemData.Count == 0) return;
        PlayerInventory inventory = PlayerInventory.Shared;
        if (inventory == null) return;
        foreach (ItemSO item in DropItem()) inventory.GiveBackIngredient(item, 1);
    }

    public void ReturnUnservedFoodIngredients()
    {
        PlayerInventory inventory = PlayerInventory.Shared;
        if (!_isHoldFood || inventory == null) return;
        Dictionary<ItemSO, int> ingredients = _holdingFoodIngredients;
        DropItem();
        if (ingredients == null) return;
        foreach (var ingredient in ingredients) inventory.GiveBackIngredient(ingredient.Key, ingredient.Value);
    }
    
    public ItemSO[] DropItem()
    {
        if (_isHoldFood)
        {
            Destroy(_holdingFood);
            _holdingFood = null;
            _isHoldFood = false;
            HoldingMenu = null;
            _holdingFoodIngredients = null;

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
