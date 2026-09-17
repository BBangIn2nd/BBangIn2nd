using System;
using UnityEngine;
using Random = UnityEngine.Random;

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
        
        [SerializeField] private int minLoseMoneyAmount;
        [SerializeField] private int maxLoseMoneyAmount;
        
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
            int a = InventoryCompo.CurrentMoney * (1 / 10);
            a = Random.Range(a - 50 , a + 50);
            a = Mathf.Clamp(a, minLoseMoneyAmount, maxLoseMoneyAmount);
            Debug.Log(a);
            return a;
        }
        
        private void Dead() {
            InventoryCompo.CurrentMoney -= CalcLoseMoneyAmount();
            Debug.Log(InventoryCompo.CurrentMoney);
            gameObject.SetActive(false);
        }
    }
}
