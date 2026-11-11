using UnityEngine;

using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Key._01.Scripts.UI {
    public class DeathUI : MonoBehaviour {
        [SerializeField] private TextMeshProUGUI loseMoneyText;
        [SerializeField] private Button goNightButton;

        private void Awake() {
            if (goNightButton != null) goNightButton.onClick.AddListener(GoNight);
            gameObject.SetActive(false);
        }

        public void Show(int loseMoneyAmount) {
            if (loseMoneyText != null)
                loseMoneyText.text = "가방에 있던 재료를 잃었습니다.\n소지금과 보관한 재료는 그대로입니다.";
            gameObject.SetActive(true);
        }

        private void GoNight() {
            GameManager.Instance.ResumeGame();
            GameManager.Instance.EnterPreparation();
        }

        private void OnDestroy() {
            if (goNightButton != null) goNightButton.onClick.RemoveListener(GoNight);
        }
    }
}
