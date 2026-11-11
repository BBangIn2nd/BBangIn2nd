using System;
using System.Collections.Generic;
using System.Text;
using Key._01.Scripts.Item;
using UnityEngine;

public enum Rank
{
    S,
    A,
    B,
    C,
    D,
    F
}

[CreateAssetMenu(fileName = "Menu", menuName = "SO/Menu")]
public class MenuSO : ScriptableObject
{
    [Serializable]
    public struct Ingredient
    {
        public ItemSO item;
        [Min(1)] public int count;
    }

    [Header("음식 정보")]
    public string menuName;  //메뉴명
    [TextArea] public string description;
    public Sprite sprite;
    [Min(0)] public int price; //가격
    public Rank rank; //랭크(사용 안할수도)
    [Header("레시피")]
    [Tooltip("수량을 지정하는 레시피입니다. 비워 두면 아래 기존 재료 배열을 사용합니다.")]
    public Ingredient[] recipe = Array.Empty<Ingredient>();
    [Tooltip("기존 레시피와 호환됩니다. 같은 재료를 두 번 넣으면 두 개가 필요합니다.")]
    public ItemSO[] itemSOList; //사용되는 재료
    [Min(0), Tooltip("0이면 기존처럼 즉시 완성됩니다. 조리 중에도 이동할 수 있습니다.")]
    public float cookingSeconds;

    [Header("표현 및 기본 주문 대사")]
    [Tooltip("완성된 음식 모형. 비워 두면 Sprite를 사용합니다.")]
    public GameObject prefab;
    [TextArea] public string[] enemyChat;

    public string DisplayName => string.IsNullOrWhiteSpace(menuName) ? name : menuName;

    public bool TryGetIngredients(out Dictionary<ItemSO, int> ingredients)
    {
        ingredients = new Dictionary<ItemSO, int>();
        if (recipe != null && recipe.Length > 0)
        {
            foreach (Ingredient entry in recipe)
            {
                if (entry.item == null || entry.count < 1) return false;
                ingredients.TryGetValue(entry.item, out int count);
                if (count > int.MaxValue - entry.count) return false;
                ingredients[entry.item] = count + entry.count;
            }
        }
        else if (itemSOList != null)
        {
            foreach (ItemSO item in itemSOList)
            {
                if (item == null) return false;
                ingredients.TryGetValue(item, out int count);
                ingredients[item] = count + 1;
            }
        }
        return ingredients.Count > 0;
    }

    public bool MatchesIngredients(ItemSO[] items)
    {
        if (items == null || items.Length == 0 || !TryGetIngredients(out var remaining)) return false;
        foreach (ItemSO item in items)
        {
            if (item == null || !remaining.TryGetValue(item, out int count) || count <= 0) return false;
            if (count == 1) remaining.Remove(item);
            else remaining[item] = count - 1;
        }
        return remaining.Count == 0;
    }

    public string RecipeDescription
    {
        get
        {
            if (!TryGetIngredients(out var ingredients)) return "레시피 미설정";
            var result = new StringBuilder();
            foreach (var entry in ingredients)
            {
                if (result.Length > 0) result.Append(" + ");
                result.Append(entry.Key.DisplayName).Append(" × ").Append(entry.Value);
            }
            return result.ToString();
        }
    }

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(menuName)) menuName = name;
        price = Mathf.Max(0, price);
        cookingSeconds = Mathf.Max(0f, cookingSeconds);
    }
}
