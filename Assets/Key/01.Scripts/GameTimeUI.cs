using TMPro;
using UnityEngine;

namespace Key._01.Scripts {
    public class GameTimeUI : MonoBehaviour {
        [SerializeField] private TextMeshProUGUI timeText;

        private void Start() {
            GameManager.Instance.OnGameTimeChanged += UpdateTimeText;
            UpdateTimeText();
        }

        private void OnDestroy() {
            if (GameManager.Instance != null)
                GameManager.Instance.OnGameTimeChanged -= UpdateTimeText;
        }

        private void UpdateTimeText() {
            timeText.SetText(GameManager.Instance.CurrentTimeText);
        }
    }
}
