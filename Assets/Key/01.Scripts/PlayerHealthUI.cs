using Key._01.Scripts.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Key._01.Scripts {
    public class PlayerHealthUI : MonoBehaviour {
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private Image healthFill;
        [SerializeField] private TextMeshProUGUI healthText;

        private void Start() {
            playerHealth.OnHealthChanged += UpdateHealthUI;
            UpdateHealthUI(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        }

        private void OnDestroy() {
            if (playerHealth != null)
                playerHealth.OnHealthChanged -= UpdateHealthUI;
        }

        private void UpdateHealthUI(int currentHealth, int maxHealth) {
            healthFill.fillAmount = (float)currentHealth / maxHealth;
            healthText.SetText("{0} / {1}", currentHealth, maxHealth);
        }
    }
}
