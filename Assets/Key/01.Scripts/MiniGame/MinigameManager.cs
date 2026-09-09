using System;
using System.Collections.Generic;
using UnityEngine;

namespace Key._01.Scripts.MiniGame {
    public class MinigameManager : MonoBehaviour {
        public static MinigameManager Instance { get; private set; }
        
        public Dictionary<MinigameType, Transform> minigameDict;


        public Func<MinigameType> OnMinigameStart;

        private void Awake() {
            if (Instance != null && Instance != this) {
                Destroy(this.gameObject);
            }
            else {
                Instance = this;
            }
        }

        private void OnDestroy() {
            if (Instance == this) {
                Instance = null;
            }
        }

        public void OpenMinigame() {
            OnMinigameStart?.Invoke();
        }
    }
}
