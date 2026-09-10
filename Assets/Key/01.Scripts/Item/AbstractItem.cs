using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.Item {
    public abstract class AbstractInteractable : MonoBehaviour, IInteractable {
        [SerializeField] protected ItemSO itemData;
        public virtual void Interact(PlayerInventory inventory) {
            if (!gameObject.activeInHierarchy) return;
            if (inventory.AddItem(itemData)) {
                //뭔가를써야함
            }
        }

        public bool Collect(PlayerInventory inventory, ItemSO rewardItem) {
            if (!gameObject.activeInHierarchy || !inventory.AddItem(rewardItem)) return false;

            PoolManager.Instance.Return(gameObject);
            return true;
        }
    }
}
