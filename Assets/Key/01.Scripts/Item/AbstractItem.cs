using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.Item {
    public abstract class AbstractInteractable : MonoBehaviour, IInteractable {
        [SerializeField] protected ItemSO itemData;
        public ItemSO ItemData => itemData;
        
        private SpriteRenderer _spriteRenderer;

        private void Awake() {
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            _spriteRenderer.sprite = itemData.sprite;
        }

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
