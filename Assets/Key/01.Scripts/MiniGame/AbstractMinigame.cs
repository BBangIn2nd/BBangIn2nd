using UnityEngine;

namespace Key._01.Scripts.MiniGame {
    public abstract class AbstractMinigame : MonoBehaviour {
        protected MiniGameDataSO data;
        
        protected GameObject prefab;
        protected string gameName;
        protected string description;
        protected MinigameType minigameType;
        protected float timeLimit;
        protected float currentTime;
        protected bool isPlaying;
        protected Player.Player player;

        private Player.PlayerInventory _inventory;
        protected Item.AbstractInteractable _interactable;

        protected virtual void Awake() {
            player = FindFirstObjectByType<Player.Player>();
            if (player == null)
                throw new MissingReferenceException($"{name}: Player가 씬에 없습니다.");
        }

        protected virtual void OnEnable() {
            Init();
            currentTime = timeLimit;
            isPlaying = true;
        }

        protected virtual void Update() {
            if (!isPlaying) return;

            currentTime -= Time.deltaTime;
            if (currentTime > 0) return;

            currentTime = 0;
            StopGame();
        }

        protected virtual void Init() {
            prefab = data.prefab;
            gameName = data.gameName;
            description = data.description;
            minigameType = data.minigameType;
            timeLimit = data.timeLimit;
        }

        public void StartGame(MiniGameDataSO data, Player.PlayerInventory inventory,
            Item.AbstractInteractable interactable) {
            this.data = data;
            _inventory = inventory;
            _interactable = interactable;
            gameObject.SetActive(true);
        }

        protected bool CompleteGame() {
            isPlaying = false;
            bool isCollected = _interactable.Collect(_inventory);
            if (isCollected) player.SkillLevelCompo.LevelUp(_interactable.ItemData);
            return isCollected;
        }

        public virtual void StopGame() {
            isPlaying = false;
            gameObject.SetActive(false);
        }

        protected virtual void OnDisable() {
            data = null;
            _inventory = null;
            _interactable = null;
        }
    }
}
