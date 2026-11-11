using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.Animal {
    public class HuntingDrop : MonoBehaviour, IInteractable {
        private ItemSO _item;
        private int _count;
        private bool _collecting;
        public ItemSO Item => _item;

        public static void Create(ItemSO item, int count, Vector3 position) {
            if (item == null || count <= 0) return;
            GameObject drop = new GameObject(item.itemName + " (사냥 재료)");
            drop.transform.position = position;
            int itemLayer = LayerMask.NameToLayer("Interactable");
            if (itemLayer >= 0) drop.layer = itemLayer;
            GameObject icon = new GameObject("Icon");
            icon.transform.SetParent(drop.transform, false);
            SpriteRenderer sprite = icon.AddComponent<SpriteRenderer>();
            sprite.sprite = item.Icon;
            if (sprite.sprite != null && sprite.sprite.bounds.size.y > 0.001f)
                icon.transform.localScale = Vector3.one * (0.65f / sprite.sprite.bounds.size.y);
            CircleCollider2D collider = drop.AddComponent<CircleCollider2D>();
            collider.radius = 0.3f;
            collider.isTrigger = true;
            HuntingDrop pickup = drop.AddComponent<HuntingDrop>();
            pickup._item = item;
            pickup._count = count;
        }

        private void Start() {
            if (GameManager.Instance != null) GameManager.Instance.OnDayStart += Expire;
        }

        public void Interact(PlayerInventory inventory) {
            GameManager game = GameManager.Instance;
            if (inventory == null || _item == null || _count <= 0 || _collecting
                || game == null || !game.IsGameStarted || game.IsGamePaused
                || game.Phase != DailyPhase.Exploration) return;
            _collecting = true;
            try {
                if (!inventory.AddItem(_item, _count)) {
                    game.Notify("가방이 가득 찼어요. 사냥 재료는 바닥에 남아 있어요.");
                    return;
                }
                int collected = _count;
                _count = 0;
                game.Notify($"{_item.DisplayName} {collected}개를 주웠어요.");
                Destroy(gameObject);
            }
            finally { _collecting = false; }
        }

        private void Expire() => Destroy(gameObject);

        private void OnDestroy() {
            if (GameManager.Instance != null) GameManager.Instance.OnDayStart -= Expire;
        }
    }
}
