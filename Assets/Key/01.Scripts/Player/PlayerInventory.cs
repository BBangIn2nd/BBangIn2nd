using System.Collections.Generic;
using System.Collections.ObjectModel;
using Key._01.Scripts.Item;
using UnityEngine;

namespace Key._01.Scripts.Player {
    public class PlayerInventory : MonoBehaviour {
        [field: SerializeField, Min(1)] public int MaxInventorySize { get; private set; } = 5;
        [field: SerializeField, Min(1)] public int MaxStackSize { get; private set; } = 16;
        public int CurrentInventorySize { get; private set; } = 0;

        [SerializeField] private AboutSampleInventorydsgh inventorydsgh;

        public int CurrentMoney {
            get { return _currentMoney; }
            set {
                if (value < 0)
                    value = 0;
                _currentMoney = value;
            }
        }

        public IReadOnlyDictionary<ItemSO, int> InventoryDict { get; private set; }

        private readonly Dictionary<ItemSO, int> _inventoryDict = new Dictionary<ItemSO, int>();
        private int _currentMoney = 1000;

        private void Awake() {
            // CurrentMoney = 0;
            InventoryDict = new ReadOnlyDictionary<ItemSO, int>(_inventoryDict);
        }
       

        public bool AddItem(ItemSO itemData, int count = 1) {
            if (count <= 0) return false;

            Debug.Log("먹음");

            inventorydsgh.InsertItem(itemData);
            _inventoryDict.TryGetValue(itemData, out int currentCount);
            int currentSlotCount = GetRequiredSlotCount(currentCount);
            int nextSlotCount = GetRequiredSlotCount(currentCount + count);
            int requiredSlotCount = nextSlotCount - currentSlotCount;
            if (requiredSlotCount > MaxInventorySize - CurrentInventorySize) return false;

            _inventoryDict[itemData] = currentCount + count;
            CurrentInventorySize += requiredSlotCount;
            
            ItemDiscovery.Instance.Discover(itemData.itemID); //아이템 획득시 도감에 추가될수있게 연결시키 코드
            
            return true;
        }

        public bool UseItem(ItemSO itemData, int count = 1) {
            if (count <= 0 || !_inventoryDict.TryGetValue(itemData, out int currentCount)
                || currentCount < count) return false;

            int nextCount = currentCount - count;
            int releasedSlotCount = GetRequiredSlotCount(currentCount) - GetRequiredSlotCount(nextCount);

            if (nextCount == 0)
                _inventoryDict.Remove(itemData);
            else
                _inventoryDict[itemData] = nextCount;

            CurrentInventorySize -= releasedSlotCount;
            return true;
        }

        private int GetRequiredSlotCount(int count) {
            if (count <= 0) return 0;

            return count / MaxStackSize + (count % MaxStackSize == 0 ? 0 : 1);
        }
    }
}
