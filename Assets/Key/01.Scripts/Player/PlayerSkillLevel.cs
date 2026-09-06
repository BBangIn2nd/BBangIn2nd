using System.Collections.Generic;
using Key._01.Scripts.Item;
using UnityEngine;

namespace Key._01.Scripts.Player {
    public class PlayerSkillLevel : MonoBehaviour {
        public Dictionary<ItemSO, int> skillLevelDict;

        [SerializeField] private ItemListSO itemList;
        [SerializeField] private int[] exp;

        private int _level = 0;
        
        private void Awake() {
            skillLevelDict = new Dictionary<ItemSO, int>();

            foreach (var data in itemList.list) {
                skillLevelDict[data] = 0;
            }
        }

        public void LevelUp() {
            _level++;
        }
    }
}