using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AboutSampleInventorydsgh : MonoBehaviour
{
    [SerializeField] private Image[] InventorySlot;
    public List<ItemSO> items = new List<ItemSO>(); // 대충 그 아이템 처먹으면 인벤에 이거 참
   // [SerializeField] AboutInventoryCounter invenCounter;
    [SerializeField] PlayerInventory inven;

    private void Awake()
    {
//invenCounter = GetComponent<AboutInventoryCounter>();
    }

    public void InsertItem(ItemSO itemSO) // 대충 그 뭐 얻을 때 SO를 여기에 넣어주면 됨
    {
      //  invenCounter.Checker(itemSO);

        if(items.Count > inven.MaxInventorySize)
        {
            Debug.Log("인벤토리가 가득한");
        }
        else
        {
            InventorySlot[items.Count].sprite = itemSO.sprite;
            items.Add(itemSO);
        }

    }
}
