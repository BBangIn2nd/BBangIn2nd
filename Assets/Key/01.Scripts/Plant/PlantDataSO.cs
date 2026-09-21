using UnityEngine;

namespace Key._01.Scripts.Plant {
    [CreateAssetMenu(fileName = "PlantData", menuName = "Key/SO/Plant Data SO", order = 0)]
    public class PlantDataSO : ScriptableObject {
        [Min(1)] public int maxHealth = 50;
        [Min(1)] public int attackDamage = 15;
        [Min(0.1f)] public float attackCastTime = 0.3f;
        [Min(0.1f)] public float attackCooldown = 0.5f;

        public Sprite sprite;
    }
}
