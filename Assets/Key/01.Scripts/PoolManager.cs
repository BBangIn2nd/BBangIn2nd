using UnityEngine;

namespace Key._01.Scripts {
    public class PoolManager : MonoBehaviour {
        public static PoolManager Instance { get; private set; }

        private void Awake() {
            if (Instance != null && Instance != this) {
                Destroy(this.gameObject);
            } else {
                Instance = this;
            }
        }
        
        
    }
}