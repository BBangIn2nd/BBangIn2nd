using System.Collections.Generic;
using Hyunwoo.Scripts.CoreLib;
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
                throw new MissingReferenceException("MiniGameDataSO null");
            if (data.prefab == null)
                throw new MissingReferenceException("Prefab null");

            if (!_minigames.TryGetValue(data, out AbstractMinigame minigame) || minigame == null) {
                GameObject instance = Instantiate(data.prefab, _inactiveRoot);
                instance.SetActive(false);
                instance.transform.SetParent(panelRoot, false);
                minigame = instance.GetComponent<AbstractMinigame>();
                if (minigame == null) {
                    AbstractMiniGameOwner minigameOwner = instance.GetComponent<AbstractMiniGameOwner>();
                    if (minigameOwner == null)
                        throw new MissingComponentException($"{data.prefab.name}: AbstractMinigame null");

                    minigame = instance.AddComponent<MinigameDredge>();
                }
                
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
