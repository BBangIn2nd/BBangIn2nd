using System.Collections;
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
        private WaitForSeconds _coolTime = new(1);

        private float _current;
        private bool _canInteract = true;
        
        
        private void Update() {
            current -= minusPerFrame * Time.deltaTime;
        }

        public void OnSpace() {
            if(!_canInteract) return;
            
            current += perClick;
            if (current >= max) {
                current = Mathf.Clamp(current, 0, max);
                Debug.Log("Clear!");
                gameObject.SetActive(false);
            }
            else {
                Debug.Log(_current);
            }
        }
        
        private IEnumerator InteractCoolTime() {
            _canInteract = false;
            yield return _coolTime;
            _canInteract = true;
        }

        private void OnDisable() {
            current = 0;
        }

        public override void StopGame() {
            base.StopGame();

            current = 0;
        }
    }
}