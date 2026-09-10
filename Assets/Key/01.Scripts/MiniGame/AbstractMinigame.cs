using UnityEngine;

namespace Key._01.Scripts.MiniGame {
    public abstract class AbstractMinigame : MonoBehaviour {
        [SerializeField] protected MiniGameDataSO data;
        
        protected GameObject prefab;
        protected string gameName;
        protected string description;
        protected MinigameType minigameType;
        protected float timeLimit;
        protected Player.Player player;

        protected virtual void Awake() {
            player = FindFirstObjectByType<Player.Player>().GetComponent<Player.Player>();
            Debug.Log(player);
        }

        protected virtual void OnEnable() {
            Init();
            Debug.Log("Start!");
        }

        protected virtual void Init() {
            prefab = data.prefab;
            gameName = data.gameName;
            description = data.description;
            minigameType = data.minigameType;
            timeLimit = data.timeLimit;
        }

        public virtual void StopGame() {
            gameObject.SetActive(false);
        }
    }
}