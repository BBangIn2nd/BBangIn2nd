using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.Item {
    public abstract class AbstractInteractable : MonoBehaviour, IInteractable {
        [SerializeField] protected ItemSO itemData;
        public ItemSO ItemData => itemData;

        public virtual void Interact(PlayerInventory inventory) {
            Collect(inventory);
        }

        public bool Collect(PlayerInventory inventory) {
            if (!GameManager.Instance.CanFarm || !gameObject.activeInHierarchy
                || !inventory.AddItem(itemData)) return false;

            PoolManager.Instance.Return(gameObject);
            return true;
        }
    }
}
