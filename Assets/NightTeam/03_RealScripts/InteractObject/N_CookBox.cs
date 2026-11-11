using System.Collections;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using NightTeam._03_RealScripts;
using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

public class N_CookBox : MonoBehaviour, N_IInteractable
{
    [SerializeField] private MakeFood makeFood;
    
    private MenuSO _menu;
    private bool _isCooking;
    private ItemSO[] _committedIngredients;
    public bool HasPendingFood => _menu != null;
    public MenuSO PendingMenu => _menu;
    public bool IsCooking => _isCooking;
    public MenuSO ReadyMenu => _isCooking ? null : _menu;
    public float RemainingSeconds { get; private set; }
    public bool CanInteract => !_isCooking;

    public ItemSO[] GetRecoverableIngredients() => _committedIngredients != null
        ? (ItemSO[])_committedIngredients.Clone() : System.Array.Empty<ItemSO>();

    public void Interact(N_ModuleOwner owner)
    {
        if (owner == null || _isCooking) return;
        N_HoldModule hold = owner.GetModule<N_HoldModule>();
        if (hold == null) return;

        if (_menu != null)
        {
            if (hold.TryHoldFood(_menu, _committedIngredients)) ClearRecipe();
            else GameManager.Instance?.Notify("손을 비운 뒤 완성된 음식을 가져가세요.");
            return;
        }

        if (!hold.CanPickUp) return;
        if (makeFood == null) makeFood = FindFirstObjectByType<MakeFood>();
        ItemSO[] ingredients = hold.GetHeldIngredients();
        MenuSO recipe = makeFood != null ? makeFood.FindMatchingMenu(ingredients) : null;
        if (recipe == null)
        {
            GameManager.Instance?.Notify(ingredients.Length == 0
                ? "선반에서 재료를 가져오세요. 조리법은 메뉴 도감에서 확인할 수 있어요."
                : "맞는 조리법이 없어요. 재료를 선반에 돌려놓고 다시 골라 주세요.");
            return;
        }
        if (recipe.prefab == null && recipe.sprite == null)
        {
            GameManager.Instance?.Notify(recipe.DisplayName + "의 Sprite 또는 Prefab을 설정해 주세요.");
            return;
        }

        _committedIngredients = hold.DropItem();
        _menu = recipe;
        if (recipe.cookingSeconds <= 0f)
        {
            if (hold.TryHoldFood(recipe, _committedIngredients)) ClearRecipe();
        }
        else StartCoroutine(CookCoroutine(recipe.cookingSeconds));
    }

    private IEnumerator CookCoroutine(float seconds)
    {
        _isCooking = true;
        RemainingSeconds = seconds;
        GameManager.Instance?.Notify(_menu.DisplayName + " 조리 중이에요.");
        while (RemainingSeconds > 0f)
        {
            yield return null;
            RemainingSeconds = Mathf.Max(0f, RemainingSeconds - Time.deltaTime);
        }
        _isCooking = false;
        GameManager.Instance?.Notify(_menu.DisplayName + " 완성! 조리대에서 가져가세요.");
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        _isCooking = false;
    }

    private void OnEnable()
    {
        if (_menu != null && RemainingSeconds > 0f) StartCoroutine(CookCoroutine(RemainingSeconds));
    }

    // Save/phase management can explicitly cancel work without guessing its consumed recipe.
    public void CancelAndReturnIngredients()
    {
        PlayerInventory inventory = PlayerInventory.Shared;
        if (inventory == null || _committedIngredients == null) return;
        ItemSO[] ingredients = _committedIngredients;
        ClearRecipe();
        foreach (ItemSO item in ingredients) inventory.GiveBackIngredient(item, 1);
    }

    private void ClearRecipe()
    {
        StopAllCoroutines();
        _menu = null;
        _committedIngredients = null;
        _isCooking = false;
        RemainingSeconds = 0f;
    }
}
