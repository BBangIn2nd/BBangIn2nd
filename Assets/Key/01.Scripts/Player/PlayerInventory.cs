using System.Collections.Generic;
using Key._01.Scripts.Item;
using UnityEngine;

namespace Key._01.Scripts.Player {
    public class PlayerInventory : MonoBehaviour {
        public int MaxInventorySize { get; private set; }= 5;
        public int CurrentInventorySize { get; private set; } = 0;

        public Dictionary<ItemSO, int> inventoryDict { get; private set; }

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