using System;
using System.Collections.Generic;
using System.Text;
using Key._01.Scripts.Item;
using UnityEngine;

/// <summary>밤 주방의 조리대 종류. Auto면 이름으로 추정합니다.</summary>
public enum KitchenStation
{
    Auto,
    도마,
    화덕,
    오븐,
    음료대
}

/// <summary>
/// 요리 방식(조리 미니게임 종류). Auto면 조리대 · 이름으로 추정합니다.
/// 썰기 · 손질 · 담기 = 도마 / 볶기 · 굽기 · 끓이기 · 젓기 = 화덕 / 반죽 · 으깨기 = 오븐 / 붓기 = 음료대
/// </summary>
public enum CookMethod
{
    Auto,
    썰기,
    손질,
    볶기,
    굽기,
    끓이기,
    젓기,
    반죽,
    붓기,
    담기,
    으깨기
}

/// <summary>음료를 담는 잔(따르기 미니게임과 들고 가는 모습이 달라집니다). Auto면 이름으로 추정합니다.</summary>
public enum DrinkGlass
{
    Auto,
    긴잔,
    머그,
    와인잔,
    찻잔,
    병,
    칵테일잔,
    사발
}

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

    [Header("이상한 손님들 · 주방과 해금")]
    [Tooltip("이 요리를 만드는 조리대")]
    public KitchenStation station;
    [Min(0), Tooltip("레시피 연구 비용. 0이면 처음부터 아는 레시피입니다.")]
    public int unlockPrice;
    [Tooltip("낮 보급 상자 · 랜드마크의 레시피 쪽지로도 해금되는지")]
    public bool findableNote = true;
    [Min(1), Tooltip("난이도 단계(1~4). 높을수록 늦게 등장하고 손님이 오래 기다려 줍니다.")]
    public int tier = 1;
    [Tooltip("조리 방식(미니게임). Auto면 조리대와 이름으로 정합니다.")]
    public CookMethod cookMethod;
    [Tooltip("음료 잔 모양(음료대 요리만). Auto면 이름으로 정합니다.")]
    public DrinkGlass glass;
    [Tooltip("이 재료를 처음 손에 넣으면 저절로 떠오르는 요리(연구 · 쪽지로는 배우지 않음). 비우면 기존 방식.")]
    public ItemSO unlockOnFind;

    [Header("표현 및 기본 주문 대사")]
    [Tooltip("완성된 음식 모형. 비워 두면 Sprite를 사용합니다.")]
    public GameObject prefab;
    [TextArea] public string[] enemyChat;

    public string DisplayName => string.IsNullOrWhiteSpace(menuName) ? name : menuName;

    /// <summary>실제로 사용할 조리대(Auto면 이름 · 조리 시간으로 추정).</summary>
    public KitchenStation Station
    {
        get
        {
            if (station != KitchenStation.Auto) return station;
            if (cookMethod != CookMethod.Auto) return StationOf(cookMethod);
            string n = DisplayName;
            if (n.Contains("주스") || n.Contains("에이드") || n.Contains("차") || n.Contains("우유") || n.Contains("화채")) return KitchenStation.음료대;
            if (n.Contains("빵") || n.Contains("케이크") || n.Contains("파이") || n.Contains("쿠키") || n.Contains("피자")) return KitchenStation.오븐;
            if (n.Contains("샐러드") || n.Contains("조각") || n.Contains("접시") || n.Contains("주먹밥") || n.Contains("샌드위치")) return KitchenStation.도마;
            return KitchenStation.화덕;
        }
    }

    public bool StartsUnlocked => unlockPrice <= 0 && unlockOnFind == null;

    /// <summary>요리 방식에 맞는 조리대.</summary>
    public static KitchenStation StationOf(CookMethod method) => method switch
    {
        CookMethod.썰기 or CookMethod.손질 or CookMethod.담기 => KitchenStation.도마,
        CookMethod.반죽 or CookMethod.으깨기 => KitchenStation.오븐,
        CookMethod.붓기 => KitchenStation.음료대,
        _ => KitchenStation.화덕
    };

    /// <summary>실제로 쓸 요리 방식(Auto면 조리대 · 이름으로 추정).</summary>
    public CookMethod Method
    {
        get
        {
            if (cookMethod != CookMethod.Auto) return cookMethod;
            string n = DisplayName;
            switch (Station)
            {
                case KitchenStation.음료대:
                    return CookMethod.붓기;
                case KitchenStation.오븐:
                    return n.Contains("으깬") || n.Contains("매시") ? CookMethod.으깨기 : CookMethod.반죽;
                case KitchenStation.도마:
                    if (n.Contains("샐러드") || n.Contains("파르페") || n.Contains("코스") || n.Contains("플레이트")) return CookMethod.담기;
                    if (n.Contains("초밥") || n.Contains("주먹밥") || n.Contains("회")) return CookMethod.손질;
                    return CookMethod.썰기;
                default:
                    if (n.Contains("볶음") || n.Contains("소테") || n.Contains("매운")) return CookMethod.볶기;
                    if (n.Contains("카레") || n.Contains("커리") || n.Contains("스튜") || n.Contains("수프") || n.Contains("국") || n.Contains("탕")) return CookMethod.끓이기;
                    if (n.Contains("스파게티") || n.Contains("파스타") || n.Contains("리조또") || n.Contains("죽")) return CookMethod.젓기;
                    return CookMethod.굽기;
            }
        }
    }

    /// <summary>실제로 쓸 잔(음료가 아니면 None 대신 Auto를 돌려줍니다).</summary>
    public DrinkGlass Glass
    {
        get
        {
            if (glass != DrinkGlass.Auto) return glass;
            if (Station != KitchenStation.음료대) return DrinkGlass.Auto;
            string n = DisplayName;
            if (n.Contains("차")) return DrinkGlass.찻잔;
            if (n.Contains("우유") || n.Contains("라떼") || n.Contains("코코아") || n.Contains("초코")) return DrinkGlass.머그;
            if (n.Contains("포도") || n.Contains("와인")) return DrinkGlass.와인잔;
            if (n.Contains("에이드") || n.Contains("펀치") || n.Contains("칵테일")) return DrinkGlass.칵테일잔;
            if (n.Contains("화채") || n.Contains("수정과")) return DrinkGlass.사발;
            if (n.Contains("사이다") || n.Contains("탄산") || n.Contains("레모네이드")) return DrinkGlass.병;
            return DrinkGlass.긴잔;
        }
    }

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
