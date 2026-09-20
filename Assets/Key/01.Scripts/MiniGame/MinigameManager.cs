using System.Collections.Generic;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.MiniGame {
    public class MinigameManager : MonoBehaviour {
        public static MinigameManager Instance { get; private set; }

        [SerializeField] private Transform panelRoot;

        private readonly Dictionary<GameObject, AbstractMinigame> _minigames = new Dictionary<GameObject, AbstractMinigame>();
        private AbstractMinigame _currentMinigame;

        private void Awake() {
            if (Instance != null && Instance != this) {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start() {
            GameManager.Instance.OnNightStage1Start += StopCurrentMinigame;
        }

        private void OnDestroy() {
            if (Instance != this) return;

            if (GameManager.Instance != null)
                GameManager.Instance.OnNightStage1Start -= StopCurrentMinigame;
            Instance = null;
        }

        public void OpenMinigame(GameObject gamePanel, PlayerInventory inventory,
            AbstractInteractable interactable) {
            if (!GameManager.Instance.CanFarm) return;
            if (_currentMinigame != null && _currentMinigame.gameObject.activeSelf) return;

            if (gamePanel == null)
                throw new MissingReferenceException("Minigame Prefab이 연결되지 않았습니다.");

            if (!_minigames.TryGetValue(gamePanel, out AbstractMinigame minigame) || minigame == null) {
                GameObject instance = Instantiate(gamePanel, panelRoot);
                minigame = instance.GetComponent<AbstractMinigame>();
                if (minigame == null)
                    throw new MissingComponentException($"{gamePanel.name}: AbstractMinigame이 없습니다.");

                _minigames[gamePanel] = minigame;
            }

            _currentMinigame = minigame;
            _currentMinigame.StartGame(inventory, interactable);
        }

        private void StopCurrentMinigame() {
            if (_currentMinigame != null && _currentMinigame.gameObject.activeSelf)
                _currentMinigame.StopGame();
        }
    }
}
