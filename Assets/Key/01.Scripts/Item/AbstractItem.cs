using Key._01.Scripts.Interface;
using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.Item {
    public abstract class AbstractInteractable : MonoBehaviour, IInteractable {
        [SerializeField] protected ItemSO itemData;
        public virtual void Interact(PlayerInventory inventory) {
            inventory.InventoryDict[itemData] += 1;
            Debug.Log(inventory.InventoryDict[itemData]);
        }
    }
}