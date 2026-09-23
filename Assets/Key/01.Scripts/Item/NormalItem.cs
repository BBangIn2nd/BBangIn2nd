using Key._01.Scripts.Player;
using Key._01.Scripts.MiniGame;
using UnityEngine;

namespace Key._01.Scripts.Item {
    public class NormalItem : AbstractInteractable {
        public override void Interact(PlayerInventory inventory) {
            if (!gameObject.activeInHierarchy) return;

            MinigameManager.Instance.OpenMinigame(itemData.minigameData, inventory, this);
            Debug.Log("Item interacted");
        }
    }
}
