using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.Item {
    public abstract class AbstractInteractable : MonoBehaviour, IInteractable {
        [SerializeField] protected ItemSO itemData;
        public virtual void Interact(PlayerInventory inventory) {
            if (!gameObject.activeInHierarchy) return;
            if (inventory.AddItem(itemData)) {
                //PoolManager.Instance.Return(gameObject);
                itemData.prefab.GetComponent<IInteractable>().Interact(inventory);
            }
        }
    }
}
