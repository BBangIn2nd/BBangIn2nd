using Key._01.Scripts.Item;
using UnityEngine;

namespace Key._01.Scripts.Animal {
    [CreateAssetMenu(fileName = "AnimalData", menuName = "Key/SO/Animal Data SO", order = 0)]
    public class AnimalDataSO : ScriptableObject {
        [Min(0)] public float moveSpeed = 2f;
        [Min(0f)] public float moveDistance = 5f;
        [Min(1)] public int maxHealth = 10;
        [Min(0f)] public float fleeSpeed = 6f;
        [Min(0.1f)] public float fleeDuration = 3f;
        [Min(0.1f)] public float wanderInterval = 2f;
        [Min(0f)] public float detectionRange = 4f;
        [Min(0f)] public float chaseSpeed = 3f;
        [Min(1)] public int attackDamage = 10;
        [Min(0.1f)] public float attackCastTime = 0.3f;
        [Min(0.1f)] public float attackCooldown = 0.5f;
        [Min(1)] public int dropCount = 1;

        public ItemSO dropItem;
        public Sprite sprite;
    }
}
