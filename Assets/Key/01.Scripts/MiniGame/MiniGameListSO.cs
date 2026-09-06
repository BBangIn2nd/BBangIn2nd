using System.Collections.Generic;
using UnityEngine;

namespace Key._01.Scripts.MiniGame {
    [CreateAssetMenu(fileName = "MinigameList", menuName = "Key/SO/Minigame List", order = 0)]
    public class MiniGameListSO : ScriptableObject {
        public List<MiniGameDataSO> list;
    }
}