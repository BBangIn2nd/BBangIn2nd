using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.MiniGame {
    public class MinigameJack : AbstractMinigame {
        [SerializeField] private float max = 100f;
        public float current {
            get { return _current; }
            private set {
                if (value < 0) value = 0;
                _current = value;
            }
        }
        [SerializeField] private float perClick = 5f;
        [SerializeField] private float minusPerFrame = 3f;

        private PlayerSkillLevel _skillLevel;

        private float _current; 
        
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
            else {
                Debug.Log(_current);
            }
        }

        private void OnDisable() {
            current = 0;
        }
    }
}