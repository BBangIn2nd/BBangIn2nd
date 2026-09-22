using UnityEngine;

using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Key._01.Scripts.UI {
    public class DeathUI : MonoBehaviour {
        [SerializeField] private TextMeshProUGUI loseMoneyText;
        [SerializeField] private Button goNightButton;

        private void Awake() {
            goNightButton.onClick.AddListener(GoNight);
            gameObject.SetActive(false);
        }

        public void Show(int loseMoneyAmount) {
            loseMoneyText.text = $"{loseMoneyAmount:N0} 코인을 잃었습니다.";
            gameObject.SetActive(true);
        }

        private void GoNight() {
            GameManager.Instance.ResumeGame();
            SceneManager.LoadScene("NightScene");
        }

        private void OnDestroy() {
            goNightButton.onClick.RemoveListener(GoNight);
        }
    }
}
