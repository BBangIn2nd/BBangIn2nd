using UnityEngine;

using Key._01.Scripts.UI;

namespace Key._01.Scripts.Player {
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(PlayerInteract), typeof(PlayerMovement), typeof(PlayerInventory))]
    [RequireComponent(typeof(PlayerSkillLevel), typeof(PlayerAttack), typeof(PlayerHealth))]
    [RequireComponent(typeof(PlayerInputHandler))]
    public class Player : MonoBehaviour {
        public PlayerInteract InteractCompo { get; private set; }
        public PlayerMovement MovementCompo { get; private set; }
        public PlayerSkillLevel SkillLevelCompo { get; private set; }
        public PlayerInventory InventoryCompo { get; private set; }
        public PlayerAttack AttackCompo { get; private set; }
        public PlayerHealth HealthCompo { get; private set; }
        public PlayerInputHandler InputCompo { get; private set; }

        [SerializeField] private DeathUI deathUI;

        private void Awake() {
            InteractCompo = GetComponent<PlayerInteract>();
            MovementCompo = GetComponent<PlayerMovement>();
            SkillLevelCompo = GetComponent<PlayerSkillLevel>();
            InventoryCompo = GetComponent<PlayerInventory>();
            AttackCompo = GetComponent<PlayerAttack>();
            HealthCompo = GetComponent<PlayerHealth>();
            InputCompo = GetComponent<PlayerInputHandler>();
        }

        private void OnEnable() {
            HealthCompo.OnDead += Dead;
        }

        private void OnDisable() {
            HealthCompo.OnDead -= Dead;
        }

        private void Dead() {
            var lost = new System.Collections.Generic.List<string>();
            foreach (var pair in InventoryCompo.InventoryDict) lost.Add($"{pair.Key.DisplayName} ×{pair.Value}");
            InventoryCompo.ClearBag();
            MiniGame.MinigameManager.Instance?.StopCurrentMinigame();
            if (GameFlowHUD.Instance != null) {
                GameFlowHUD.Instance.ShowDeath(lost);
                return;
            }
            if (deathUI != null) {
                GameManager.Instance.PauseGame();
                deathUI.Show(0);
            }
            else {
                GameManager.Instance.EnterPreparation();
            }
        }
    }
}
