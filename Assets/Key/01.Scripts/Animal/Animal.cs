using System;
using UnityEngine;

namespace Key._01.Scripts.Animal {
    public class Animal : MonoBehaviour, IDamageable {
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private float moveDistance = 5f;
        [SerializeField] private int maxHealth;

        private int _currentHealth;
        
        private WaitForSeconds waitTime = new WaitForSeconds(1f);

        private void Awake() {
            _currentHealth = maxHealth;
        }

        private void Start() {
           // StartCoroutine(MoveCoroutine());
        }

        //private IEnumerator MoveCoroutine()

        public void TakeDamage(int damage) {
            
        }
    }
}