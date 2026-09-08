using Key._01.Scripts.Animal;
using UnityEngine;

namespace Key._01.Scripts.Player {
    public class PlayerAttack : MonoBehaviour {
        [SerializeField] private Vector2 attackRange;
        [SerializeField] private Transform attackPoint;

        public void OnAttack() {
            
        }

        /*private IDamageable CheckAttackRange() {
            Collider2D[] cols = Physics2D.OverlapBoxAll(attackPoint.position, attackRange, 0);

            foreach (var col in cols) {
                col.TryGetComponent(out IDamageable _)
            }
        }*/
    }
}