using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using System;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class AboutSampleInventorydsgh : MonoBehaviour
{
    [SerializeField] private Image[] inventorySlots; // 인벤토리 슬롯임(정확히는 들)
    [SerializeField] private PlayerInventory inven; // 이건 최대 슬롯 갯수



    private int[] itemAmount = new int[5];

    [SerializeField] private TextMeshProUGUI[] amountTexts;

    public List<ItemSO> items = new(); // 아이템 정보 담을 리스트 만듦

    private void Awake()
    {
        for(int i = 0; i < itemAmount.Length; i++)
        {
            itemAmount[i] += 1;
        }
    }

    public void InsertItem(ItemSO itemSO) // SO를 인벤토리에 넣는거
    {
        if (itemSO == null) return; // SO없으면 일단 리턴

        int index = 0; // 대충 포이치에서 현재 배열 순번 찾을 때 씀

        foreach (var i in items)
        {
            if (itemSO == i)
            {
                itemAmount[index] += 1;
                amountTexts[index].SetText($"{itemAmount[index]}");
                return;
            }

            index++;
            
        }

        if (items.Count >= inven.MaxInventorySize || items.Count >= inventorySlots.Length)  // 그 인벤길이 넘으면 더 못 넣음
        {
            Debug.Log("인벤토리가 가득 찼습니다.");
            return;
        }

        else
        {
            // 데이터 추가
            items.Add(itemSO);
            
            // UI 갱신
            UpdateUI();
        }
    }

    

    private void UpdateUI()
    {
        

        for (int i = 0; i < inventorySlots.Length; i++)
        {
            if (i < items.Count)
            {
                inventorySlots[i].sprite = items[i].sprite;
                inventorySlots[i].enabled = true; 
                // 있다면 이미지 활성화
            }
                
            else
            {
                inventorySlots[i].sprite = null;
                inventorySlots[i].enabled = false; 
                //없다면 비 활성화
            }
        }
    }
}
