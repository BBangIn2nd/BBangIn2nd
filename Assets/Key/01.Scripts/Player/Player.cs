
namespace Key._01.Scripts.Player {
    public class Player : UnityEngine.MonoBehaviour {
        public PlayerInteract InteractCompo { get; private set; }
        public PlayerMovement MovementCompo { get; private set; }
        public PlayerSkillLevel SkillLevelCompo { get; private set; }
        public PlayerInventory InventoryCompo { get; private set; }
        public PlayerAttack AttackCompo { get; private set; }

        private void Awake() {
            InteractCompo = GetComponent<PlayerInteract>();
            MovementCompo = GetComponent<PlayerMovement>();
            SkillLevelCompo = GetComponent<PlayerSkillLevel>();
            InventoryCompo = GetComponent<PlayerInventory>();
            AttackCompo = GetComponent<PlayerAttack>();
        }
    }
}