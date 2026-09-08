using System.Linq;
using Key._01.Scripts.Item;
using UnityEngine;

public class MakeFood : MonoBehaviour
{
    public MenuSO[] allMenus; // 모든 메뉴 목록

    
    public MenuSO FindMatchingMenu(ItemSO[] playerItems)//들고있는거랑 일치하는 메뉴 찾는 함수
    {
        foreach (MenuSO menu in allMenus)
        {
            if (IsExactMatch(menu.matarials, playerItems))//일치하는지 함수를 부름
            {
                return menu; 
            }
        }
        return null; // 일치하는 메뉴 없음
    }

    // 두 배열의 구성이 같은지 확인
    private bool IsExactMatch(ItemSO[] menuMaterials, ItemSO[] playerItems)
    {
        if (menuMaterials == null || playerItems == null) return false;//비어있으면 false
        if (menuMaterials.Length != playerItems.Length) MakeTrashFood();  // 정해둔 재료의 양이 다르면 당연히 실패 => 쓰레기 음식을 만드는 함수로 넘어감
        
        var sortedMenu = menuMaterials.OrderBy(item => item.itemID).ToList();//메테리얼의 아이템 아이디 기준으로 정렬 => 리스트로 만듬
        var sortedPlayer = playerItems.OrderBy(item => item.itemID).ToList();//아이템 아이디로 똑같은일

        for (int i = 0; i < sortedMenu.Count; i++)//정렬한 개수만큼 돌기
        {
            if (sortedMenu[i] != sortedPlayer[i])//쭉 돌면서 다른게 있으면
                return false;// false
        }

        return true;//다 돌았는데 없으면 트루
    }

    private void MakeTrashFood()//쓰레기 음식 만드는 함수(like 젤다)
    {
        
    }
}