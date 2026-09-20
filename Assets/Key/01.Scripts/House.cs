using Key._01.Scripts.Item;
using DG.Tweening;
using Key._01.Scripts.Player;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Key._01.Scripts {
    public class House : MonoBehaviour, IInteractable { 
        //임시로 일단 대충 만들어만 둘게여 
        [SerializeField]private Transform spawnPoint;
        [SerializeField] private GameObject questionUI;
        [SerializeField, Min(0f)] private float fadeOutDuration = 0.3f;

        private TextMeshProUGUI _txt;
        private CanvasGroup _questionCanvasGroup;
        private Tween _fadeTween;

        private void Awake() {
            _txt = questionUI.GetComponentInChildren<TextMeshProUGUI>();
            _questionCanvasGroup = questionUI.GetComponent<CanvasGroup>();
            if (_questionCanvasGroup == null)
                _questionCanvasGroup = questionUI.AddComponent<CanvasGroup>();
        }

        public void Interact(PlayerInventory inventory) {
            _fadeTween?.Kill();
            _txt.text = "채집을 그만하시겠습니까? 밤이 됩니다.";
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
            SceneManager.LoadScene(1);
        }

        private void OnDestroy() {
            _fadeTween?.Kill();
        }
    }
}
