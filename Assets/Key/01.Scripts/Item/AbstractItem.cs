using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.Item {
    public abstract class AbstractInteractable : MonoBehaviour, IInteractable {
        [SerializeField] protected ItemSO itemData;
        public virtual void Interact(PlayerInventory inventory) {
            Collect(inventory, itemData);
        }

        public bool Collect(PlayerInventory inventory, ItemSO rewardItem) {
            if (!GameManager.Instance.CanFarm || !gameObject.activeInHierarchy
                || !inventory.AddItem(rewardItem)) return false;

            PoolManager.Instance.Return(gameObject);
            return true;
        }
    }
}
