using Key._01.Scripts.Item;
using UnityEngine;

namespace Key._01.Scripts.Player {
    public class HuntingWeaponPickup : MonoBehaviour, IInteractable {
        [SerializeField] private HuntingWeaponSO weapon;
        public HuntingWeaponSO Weapon => weapon;

        private void OnEnable() {
            RefreshVisual();
        }

        public void RefreshVisual() {
            if (weapon == null) return;
            var collider = GetComponent<Collider2D>();
            WorldSpriteVisual.Apply(transform, "Weapon Visual", GetComponentInChildren<SpriteRenderer>(true),
                weapon.sprite, weapon.visualHeight, collider != null ? collider.offset : Vector2.zero);
        }

        public void Interact(PlayerInventory inventory) {
            GameManager game = GameManager.Instance;
            if (game == null || !game.IsGameStarted || game.IsGamePaused
                || game.Phase != DailyPhase.Exploration || weapon == null || inventory == null) return;
            if (!game.TryEquipHuntingWeapon(weapon)) return;
            if (PoolManager.Instance != null) PoolManager.Instance.Return(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
