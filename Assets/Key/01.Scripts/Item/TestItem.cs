using Key._01.Scripts.Player;
using Key._01.Scripts.MiniGame;
using UnityEngine;

namespace Key._01.Scripts.Item {
    public class TestInteractable : AbstractInteractable {
        [SerializeField] private GameObject gamePanel;
        public override void Interact(PlayerInventory inventory) {
            if (!gameObject.activeInHierarchy) return;

            gamePanel.GetComponent<AbstractMinigame>().StartGame(inventory, this);
            Debug.Log($"{itemData.itemName} has been interacted with!");
        }
    }
}
