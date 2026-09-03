using System;
using System.Collections.Generic;
using Key._01.Scripts.Item;
using Key._01.Scripts.MiniGame;
using UnityEngine;

namespace Key._01.Scripts.Player {
    public class PlayerSkillLevel : MonoBehaviour {
        public Dictionary<ItemSO, int> skillLevelDict;

        [SerializeField] private ItemListSO itemList;
        
        private void Awake() {
            skillLevelDict = new Dictionary<ItemSO, int>();

            foreach (var data in itemList.list) {
                skillLevelDict[data] = 0;
            }
        }
    }
}