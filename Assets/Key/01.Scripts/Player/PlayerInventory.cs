using System.Collections.Generic;
using System.Collections.ObjectModel;
using Key._01.Scripts.Item;
using UnityEngine;

namespace Key._01.Scripts.Player {
    public class PlayerInventory : MonoBehaviour {
        public int MaxInventorySize { get; private set; }= 5;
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
            if (count <= 0 || count > MaxInventorySize - CurrentInventorySize) return false;

            Debug.Log("먹음");

            inventorydsgh.InsertItem(itemData);
            _inventoryDict.TryGetValue(itemData, out int currentCount);
            _inventoryDict[itemData] = currentCount + count;
            CurrentInventorySize += count;
            
            ItemDiscovery.Instance.Discover(itemData.itemID); //아이템 획득시 도감에 추가될수있게 연결시키 코드
            
            return true;
        }

        public bool UseItem(ItemSO itemData, int count = 1) {
            if (count <= 0 || !_inventoryDict.TryGetValue(itemData, out int currentCount)
                || currentCount < count) return false;

            if (currentCount == count)
                _inventoryDict.Remove(itemData);
            else
                _inventoryDict[itemData] = currentCount - count;

            CurrentInventorySize -= count;
            return true;
        }
    }
}
