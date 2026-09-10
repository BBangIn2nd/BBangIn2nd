using Key._01.Scripts.Item;
using UnityEngine;

namespace Key._01.Scripts.MiniGame {
    public abstract class AbstractMinigame : MonoBehaviour {
        [SerializeField] protected MiniGameDataSO data;
        
        protected GameObject Prefab;
        protected ItemSO OwnerItem;
        protected string GameName;
        protected string Description;
        protected MinigameType MinigameType;
        protected float TimeLimit;

        protected virtual void OnEnable() {
            Init();
            Debug.Log("Start!");
        }

        protected virtual void Init() {
            Prefab = data.prefab;
            GameName = data.gameName;
            Description = data.description;
            MinigameType = data.minigameType;
            TimeLimit = data.timeLimit;
        }

        public virtual void StopGame() {
            gameObject.SetActive(false);
        }
    }
}