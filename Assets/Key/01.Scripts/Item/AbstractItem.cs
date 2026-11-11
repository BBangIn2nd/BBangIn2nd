using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.Item {
    public abstract class AbstractInteractable : MonoBehaviour, IInteractable {
        [SerializeField] protected ItemSO itemData;
        public ItemSO ItemData => itemData;
        
        /// <summary>채집에 성공했을 때(가방에 들어간 뒤) 알립니다. 새 낮 월드가 연출 · 보너스에 사용합니다.</summary>
        public static event System.Action<AbstractInteractable, PlayerInventory> Collected;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCollected() => Collected = null;

        private SpriteRenderer _spriteRenderer;
        private bool _collected;
        private bool _collecting;

        private void Awake() {
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (_spriteRenderer != null && itemData != null && itemData.sprite != null)
                _spriteRenderer.sprite = itemData.sprite;
        }

        protected virtual void OnEnable() {
            _collected = false;
        }

        public virtual void Interact(PlayerInventory inventory) {
            Collect(inventory);
        }

        public bool Collect(PlayerInventory inventory) => Collect(inventory, Random.value, Random.value);

        public bool Collect(PlayerInventory inventory, float chanceRoll, float amountRoll) {
            if (_collected || _collecting || itemData == null || inventory == null || GameManager.Instance == null
                || !GameManager.Instance.CanFarm || !gameObject.activeInHierarchy) return false;

            _collecting = true;
            try {
                if (!inventory.AddItem(itemData)) {
                    GameManager.Instance.Notify("가방이 가득 찼어요. 식당에서 재료를 보관한 뒤 다시 채집해 주세요.");
                    return false;
                }
                _collected = true;
                Collected?.Invoke(this, inventory);
                if (PoolManager.Instance != null) PoolManager.Instance.Return(gameObject);
                else gameObject.SetActive(false);

                int foundMoney = itemData.GetGatheringMoneyReward(chanceRoll, amountRoll);
                if (foundMoney > 0) {
                    inventory.AddMoney(foundMoney);
                    GameManager.Instance.Notify($"{itemData.DisplayName} 1개를 채집하고 {foundMoney:N0}원을 발견했어요.");
                }
                else GameManager.Instance.Notify($"{itemData.DisplayName} 1개를 채집했어요.");
                return true;
            }
            finally {
                _collecting = false;
            }
        }
    }
}
