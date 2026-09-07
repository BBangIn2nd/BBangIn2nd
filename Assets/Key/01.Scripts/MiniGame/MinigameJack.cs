using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.MiniGame {
    public class MinigameJack : AbstractMinigame {
        [SerializeField] private float max = 100f;
        [SerializeField, Min(0)] private float current = 0f;
        [SerializeField] private float perClick = 5f;
        [SerializeField] private float minusPerFrame = 3f;

        private PlayerSkillLevel _skillLevel;

        protected override void OnEnable() {
            base.OnEnable();
        }

        protected override void Init() {
            base.Init();
        }
        
        private void Update() {
            current -= minusPerFrame * Time.deltaTime;
        }

        public void OnSpace() {
            current += perClick;

            if (current >= max) {
                Debug.Log("Clear!");
                gameObject.SetActive(false);
            }
        }

        private void OnDisable() {
            current = 0;
        }
    }
}