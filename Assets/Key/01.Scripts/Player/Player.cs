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

        private const int MaxLoseMoneyAmount = 1000;
        private const int MinLoseMoneyAmount = 10;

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

        private int CalcLoseMoneyAmount() {
            return Mathf.Min(MinLoseMoneyAmount, MaxLoseMoneyAmount);
        }

        private void Dead() {
            int loseMoneyAmount = CalcLoseMoneyAmount();
            InventoryCompo.CurrentMoney -= loseMoneyAmount;
            GameManager.Instance.PauseGame();
            deathUI.Show(loseMoneyAmount);
        }
    }
}
