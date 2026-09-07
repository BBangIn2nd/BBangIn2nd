using System;
using System.Collections.Generic;
using Key._01.Scripts.Item;
using UnityEngine;

namespace Key._01.Scripts.Player {
    public class PlayerInventory : MonoBehaviour {
        public int MaxInventorySize { get; private set; }= 5;
        public int CurrentInventorySize { get; private set; } = 0;

        public int CurrentMoney {
            get { return _currentMoney; }
            set {
                if (value < 0)
                    value = 0;
                _currentMoney = value;
            }
        }

        public Dictionary<ItemSO, int> InventoryDict { get; private set; }

        private int _currentMoney;

        private void Awake() {
            CurrentMoney = 0;
            InventoryDict = new Dictionary<ItemSO, int>();
        }

        public bool AddItem() {
            if (CurrentInventorySize < MaxInventorySize) {
                CurrentInventorySize++;
                return true;
            }
            return false;
        }

        public bool UseItem() {
            if (CurrentInventorySize > 0) {
                CurrentInventorySize--;
                return true;
            }
            return false;
        }
    }
}