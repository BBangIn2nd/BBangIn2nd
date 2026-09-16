using UnityEngine;

namespace Key._01.Scripts.MiniGame {
    public abstract class AbstractMinigame : MonoBehaviour {
        [SerializeField] protected MiniGameDataSO data;
        
        protected GameObject prefab;
        protected string gameName;
        protected string description;
        protected MinigameType minigameType;
        protected float timeLimit;
        protected float currentTime;
        protected bool isPlaying;
        protected Player.Player player;

        private Player.PlayerInventory _inventory;
        private Item.AbstractInteractable _interactable;

        protected virtual void Awake() {
            player = FindFirstObjectByType<Player.Player>();
            if (player == null)
                throw new MissingReferenceException($"{name}: Player가 씬에 없습니다.");
            if (data == null)
                throw new MissingReferenceException($"{name}: MiniGameDataSO가 연결되지 않았습니다.");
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

        public void StartGame(Player.PlayerInventory inventory, Item.AbstractInteractable interactable) {
            _inventory = inventory;
            _interactable = interactable;
            gameObject.SetActive(true);
        }

        protected bool CompleteGame() {
            isPlaying = false;
            bool isCollected = _interactable.Collect(_inventory, data.ownerItem);
            if (isCollected) player.SkillLevelCompo.LevelUp(data.ownerItem);
            return isCollected;
        }

        public virtual void StopGame() {
            isPlaying = false;
            gameObject.SetActive(false);
        }

        protected virtual void OnDisable() {
            _inventory = null;
            _interactable = null;
        }
    }
}
