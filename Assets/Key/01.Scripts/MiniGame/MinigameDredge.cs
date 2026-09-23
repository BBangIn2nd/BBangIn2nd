using Hyunwoo.Scripts.CoreLib;
using UnityEngine;

namespace Key._01.Scripts.MiniGame {
    public class MinigameDredge : AbstractMinigame {
        [SerializeField] private AbstractMiniGameOwner dredge;
        [SerializeField, Min(1)] private int requiredSuccessCount = 1;

        private int _successCount;

        protected override void Awake() {
            base.Awake();

            if (dredge == null) dredge = GetComponent<AbstractMiniGameOwner>();
            if (dredge == null)
                throw new MissingReferenceException($"{name}: NO Dredge");
        }

        protected override void OnEnable() {
            base.OnEnable();
            _successCount = 0;
            dredge.OnPlaySuccess += OnPlaySuccess;
        }

        private void OnPlaySuccess() {
            if (!isPlaying) return;

            _successCount++;
            if (_successCount < requiredSuccessCount) return;

            CompleteGame();
            StopGame();
        }

        protected override void OnDisable() {
            dredge.OnPlaySuccess -= OnPlaySuccess;
            _successCount = 0;
            base.OnDisable();
        }

        protected override void OnFadeOutComplete() {
            Destroy(gameObject);
        }
    }
}
