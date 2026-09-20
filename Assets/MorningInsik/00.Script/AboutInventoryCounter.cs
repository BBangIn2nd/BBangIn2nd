using Key._01.Scripts.Item;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class AboutInventoryCounter : MonoBehaviour
{
    
    private AboutSampleInventorydsgh samInven;


    [SerializeField] private ItemSO[] so;
    private void Awake()
    {
        samInven = GetComponent<AboutSampleInventorydsgh>();
    }

    private void Update()
    {

        // 대충 아이템 인벤에 재대로 가는지 ㅌ스트 요ㅕㅇ
        if(Keyboard.current.pKey.wasPressedThisFrame)
        {
            Checker(so[0]);
        }
        else if (Keyboard.current.oKey.wasPressedThisFrame)
        {
            Checker(so[1]);
        }
    }

    public void Checker(ItemSO item)
    {
      
        samInven.InsertItem(item);
            
         
    }
}
