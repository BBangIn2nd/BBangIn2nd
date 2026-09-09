using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.Item {
    public class TestInteractable : AbstractInteractable {
        [SerializeField] private GameObject gamePanel;
        public override void Interact(PlayerInventory inventory) {
            gamePanel.SetActive(true);
            base.Interact(inventory);
            Debug.Log($"{itemData.itemName} has been interacted with!");
        }
    }
}