using System.Collections.Generic;
using Key._01.Scripts.Item;
using UnityEngine;

namespace Key._01.Scripts.Player {
    public class PlayerSkillLevel : MonoBehaviour {
        public Dictionary<ItemSO, int> skillLevelDict;

        [SerializeField] private ItemListSO itemList;
        [SerializeField, Min(1)] private int maxLevel = 10;
        
        private void Awake() {
            skillLevelDict = new Dictionary<ItemSO, int>();

            foreach (var data in itemList.list) {
                skillLevelDict[data] = 0;
            }
        }

        public int GetSkillLevel(ItemSO itemData) {
            return skillLevelDict.TryGetValue(itemData, out int skillLevel) ? skillLevel : 0;
        }

        public void LevelUp(ItemSO itemData) {
            int skillLevel = GetSkillLevel(itemData);
            skillLevelDict[itemData] = Mathf.Min(skillLevel + 1, maxLevel);
        }
    }
}
