using UnityEngine;

namespace Key._01.Scripts.Plant {
    [CreateAssetMenu(fileName = "SafePlantDataSO", menuName = "Key/SO/data/Safe plant data", order = 0)]
    public class SafePlantDataSO : ScriptableObject {
        public Sprite sprite;
        public Collider2D spawnRange;
    }
}