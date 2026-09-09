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
            nameText.text = discovered ? item.itemName : "???";
            descriptionText.text = discovered ? item.itemDesc : "???";

            itemImage.sprite = discovered ? item.sprite : null;
            itemImage.enabled = discovered && item.sprite != null;
        }
    }
}