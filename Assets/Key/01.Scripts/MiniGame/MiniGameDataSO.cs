using System;
using Key._01.Scripts.Item;
using UnityEngine;

[Serializable]
public enum MinigameType {
    Wasd, //W, A, S, D
    Catching, //드랫지식 그거
    Jack //연타
}

namespace Key._01.Scripts.MiniGame {
    [CreateAssetMenu(fileName = "Minigame Data", menuName = "Key/SO/Minigame data", order = 0)]
    public class MiniGameDataSO : ScriptableObject {
        public GameObject prefab;
        public ItemSO ownerItem;
        public string gameName;
        public string description;
        public MinigameType minigameType;
        public float timeLimit;
    }
}
