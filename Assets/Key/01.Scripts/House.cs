using DG.Tweening;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Key._01.Scripts {
    public class House : MonoBehaviour, IInteractable {
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private GameObject questionUI;
        [SerializeField, Min(0f)] private float fadeOutDuration = 0.3f;

        private TextMeshProUGUI _txt;
        private CanvasGroup _questionCanvasGroup;
        private Tween _fadeTween;

        private void Awake() {
            if (questionUI == null) return;
            _txt = questionUI.GetComponentInChildren<TextMeshProUGUI>();
            _questionCanvasGroup = questionUI.GetComponent<CanvasGroup>();
            if (_questionCanvasGroup == null)
                _questionCanvasGroup = questionUI.AddComponent<CanvasGroup>();
        }

        public void Interact(PlayerInventory inventory) {
            if (GameFlowHUD.Instance != null) {
                GameFlowHUD.Instance.ConfirmReturnHome();
                return;
            }
            _fadeTween?.Kill();
            _txt.text = "식당으로 돌아가 준비할까요? 영업은 준비를 마친 뒤 직접 시작합니다.";
            questionUI.SetActive(true);
            _questionCanvasGroup.alpha = 1f;
            _questionCanvasGroup.interactable = true;
            _questionCanvasGroup.blocksRaycasts = true;
            Debug.Log("Interact");
        }

        public void SetBool(bool value) {
            _fadeTween?.Kill();
            _questionCanvasGroup.interactable = false;
            _questionCanvasGroup.blocksRaycasts = false;
            _fadeTween = _questionCanvasGroup.DOFade(0f, fadeOutDuration)
                .SetUpdate(true)
                .OnComplete(() => {
                    _fadeTween = null;
                    questionUI.SetActive(false);
                    if (value) GoNight();
                });
        }

        private void GoNight() {
            GameManager.Instance.EnterPreparation();
        }

        private void OnDestroy() {
            _fadeTween?.Kill();
        }
    }
}
