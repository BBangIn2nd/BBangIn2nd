using Key._01.Scripts.Item;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chehy._00.Scripts
{
    public class ItemCollectionUI : MonoBehaviour
    {
        
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private Image itemImage;

        public void Refresh(ItemSO item, bool discovered)
        {
            if (item == null) return;
            if (nameText != null) nameText.text = discovered ? item.DisplayName : "???";
            if (descriptionText != null) descriptionText.text = discovered ? item.itemDesc : "???";
            if (itemImage != null) {
                itemImage.sprite = discovered ? item.Icon : null;
                itemImage.enabled = discovered && itemImage.sprite != null;
            }
        }
    }
}
