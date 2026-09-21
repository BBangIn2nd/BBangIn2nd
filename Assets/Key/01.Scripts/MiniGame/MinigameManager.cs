using System.Collections.Generic;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.MiniGame {
    public class MinigameManager : MonoBehaviour {
        public static MinigameManager Instance { get; private set; }

        [SerializeField] private Transform panelRoot;

        private readonly Dictionary<MiniGameDataSO, AbstractMinigame> _minigames = new Dictionary<MiniGameDataSO, AbstractMinigame>();
        private AbstractMinigame _currentMinigame;
        private Transform _inactiveRoot;

        private void Awake() {
            if (Instance != null && Instance != this) {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            GameObject inactiveRootObject = new GameObject("Inactive Minigame Root");
            _inactiveRoot = inactiveRootObject.transform;
            _inactiveRoot.SetParent(transform, false);
            inactiveRootObject.SetActive(false);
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

        public void OpenMinigame(MiniGameDataSO data, PlayerInventory inventory,
            AbstractInteractable interactable) {
            if (!GameManager.Instance.CanFarm) return;
            if (_currentMinigame != null && _currentMinigame.gameObject.activeSelf) return;

            if (data == null)
                throw new MissingReferenceException($"{interactable.name}: MiniGameDataSO가 연결되지 않았습니다.");
            if (data.prefab == null)
                throw new MissingReferenceException($"{data.name}: Prefab이 연결되지 않았습니다.");

            if (!_minigames.TryGetValue(data, out AbstractMinigame minigame) || minigame == null) {
                GameObject instance = Instantiate(data.prefab, _inactiveRoot);
                instance.SetActive(false);
                instance.transform.SetParent(panelRoot, false);
                minigame = instance.GetComponent<AbstractMinigame>();
                if (minigame == null)
                    throw new MissingComponentException($"{data.prefab.name}: AbstractMinigame가 없습니다.");

                _minigames[data] = minigame;
            }

            _currentMinigame = minigame;
            _currentMinigame.StartGame(data, inventory, interactable);
        }

        private void StopCurrentMinigame() {
            if (_currentMinigame != null && _currentMinigame.gameObject.activeSelf)
                _currentMinigame.StopGame();
        }
    }
}
