using UnityEngine;

namespace Key._01.Scripts.Player {
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(PlayerInteract), typeof(PlayerMovement), typeof(PlayerInventory))]
    [RequireComponent(typeof(PlayerSkillLevel), typeof(PlayerAttack), typeof(PlayerHealth))]
    [RequireComponent(typeof(PlayerInputHandler))]
    public class Player : UnityEngine.MonoBehaviour {
        public PlayerInteract InteractCompo { get; private set; }
        public PlayerMovement MovementCompo { get; private set; }
        public PlayerSkillLevel SkillLevelCompo { get; private set; }
        public PlayerInventory InventoryCompo { get; private set; }
        public PlayerAttack AttackCompo { get; private set; }
        public PlayerHealth HealthCompo { get; private set; }
        public PlayerInputHandler InputCompo { get; private set; }

        private void Awake() {
            InteractCompo = GetComponent<PlayerInteract>();
            MovementCompo = GetComponent<PlayerMovement>();
            SkillLevelCompo = GetComponent<PlayerSkillLevel>();
            InventoryCompo = GetComponent<PlayerInventory>();
            AttackCompo = GetComponent<PlayerAttack>();
            HealthCompo = GetComponent<PlayerHealth>();
            InputCompo = GetComponent<PlayerInputHandler>();
        }
    }
}
