using Key._01.Scripts.Player;
using TMPro;
using UnityEngine;

public class AboutMoneyUI : MonoBehaviour
{
    [SerializeField] PlayerInventory inventory;
    [SerializeField] TextMeshProUGUI moneyText;

    private void Update()
    {
        if (inventory == null) return;

        moneyText.SetText($"µ·:{ inventory.CurrentMoney:D8}");
    }
}
