using Key._01.Scripts.Item;
using UnityEngine;

public class MakeFood : MonoBehaviour
{
    [Tooltip("식당에서 만들 수 있는 음식 SO 목록입니다.")]
    public MenuSO[] allMenus;

    public MenuSO FindMatchingMenu(ItemSO[] playerItems)
    {
        if (playerItems == null || playerItems.Length == 0 || allMenus == null) return null;
        foreach (MenuSO menu in allMenus)
            if (menu != null && menu.MatchesIngredients(playerItems)) return menu;
        return null;
    }
}
