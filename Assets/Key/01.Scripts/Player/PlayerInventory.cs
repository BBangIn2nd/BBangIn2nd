using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Key._01.Scripts.Item;
using UnityEngine;

namespace Key._01.Scripts.Player {
    // Scene players delegate to the persistent GameManager inventory.
    public class PlayerInventory : MonoBehaviour {
        [field: SerializeField, Min(1)] public int MaxInventorySize { get; private set; } = 5;
        [field: SerializeField, Min(1)] public int MaxStackSize { get; private set; } = 16;
        public static PlayerInventory Shared => GameManager.Instance != null ? GameManager.Instance.Inventory : null;
        private PlayerInventory Owner => Shared != null && Shared != this ? Shared : this;
        private readonly Dictionary<ItemSO, int> _inventoryDict = new();
        private readonly Dictionary<ItemSO, int> _storage = new();
        private IReadOnlyDictionary<ItemSO, int> _bagView, _storageView;
        private int _currentMoney = 1000;
        public event Action Changed;
        /// <summary>가방 칸이 모자라 재료를 담지 못했을 때(가득 참 연출 · 알림용).</summary>
        public static event Action<ItemSO, int> BagFull;
        /// <summary>처음 손에 넣은 재료(도감 등록 알림용).</summary>
        public static event Action<ItemSO> FirstFound;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents() { BagFull = null; FirstFound = null; }

        /// <summary>이 재료를 count개 더 담을 칸이 있는지.</summary>
        public bool CanAdd(ItemSO itemData, int count = 1) {
            if (Owner != this) return Owner.CanAdd(itemData, count);
            if (itemData == null || count <= 0) return false;
            int currentCount = GetCount(itemData);
            int extra = GetRequiredSlotCount(currentCount + count) - GetRequiredSlotCount(currentCount);
            return extra <= MaxInventorySize - CurrentInventorySize;
        }
        public int CurrentInventorySize {
            get { if (Owner != this) return Owner.CurrentInventorySize;
                int slots = 0; foreach (int count in _inventoryDict.Values) slots += GetRequiredSlotCount(count); return slots; }
        }
        public int CurrentMoney {
            get => Owner != this ? Owner.CurrentMoney : _currentMoney;
            set { if (Owner != this) { Owner.CurrentMoney = value; return; }
                _currentMoney = Mathf.Max(0, value); Changed?.Invoke(); }
        }
        public IReadOnlyDictionary<ItemSO, int> InventoryDict => Owner != this ? Owner.InventoryDict :
            _bagView ??= new ReadOnlyDictionary<ItemSO, int>(_inventoryDict);
        public IReadOnlyDictionary<ItemSO, int> StorageDict => Owner != this ? Owner.StorageDict :
            _storageView ??= new ReadOnlyDictionary<ItemSO, int>(_storage);
        public int GetCount(ItemSO item) => item != null && InventoryDict.TryGetValue(item, out int count) ? count : 0;
        public int GetIngredientCount(ItemSO item) => (int)Math.Min(int.MaxValue, (long)GetCount(item) +
            (item != null && StorageDict.TryGetValue(item, out int count) ? count : 0));
        public bool AddItem(ItemSO itemData, int count = 1) {
            if (Owner != this) return Owner.AddItem(itemData, count);
            if (itemData == null || count <= 0) return false;
            int currentCount = GetCount(itemData);
            if (count > int.MaxValue - currentCount) return false;
            int extra = GetRequiredSlotCount(currentCount + count) - GetRequiredSlotCount(currentCount);
            if (extra > MaxInventorySize - CurrentInventorySize) { BagFull?.Invoke(itemData, count); return false; }
            _inventoryDict[itemData] = currentCount + count;
            var discovery = ItemDiscovery.EnsureInstance();
            bool fresh = !discovery.IsDiscovered(itemData.itemID);
            discovery.Discover(itemData.itemID);
            Changed?.Invoke();
            if (fresh) FirstFound?.Invoke(itemData);
            // 후반 채집물을 처음 얻으면 그 재료로 만드는 요리가 떠오릅니다.
            Bbang.Kitchen.BbangRecipes.UnlockForFound(itemData);
            return true;
        }
        public bool UseItem(ItemSO itemData, int count = 1) {
            if (Owner != this) return Owner.UseItem(itemData, count);
            if (itemData == null || count <= 0 || GetCount(itemData) < count) return false;
            int next = _inventoryDict[itemData] - count;
            if (next == 0) _inventoryDict.Remove(itemData); else _inventoryDict[itemData] = next;
            Changed?.Invoke(); return true;
        }
        public bool TrySpendMoney(int amount) {
            if (amount < 0 || CurrentMoney < amount) return false;
            CurrentMoney -= amount; return true;
        }
        public void AddMoney(int amount) {
            if (amount <= 0) return;
            CurrentMoney = (int)Math.Min(int.MaxValue, (long)CurrentMoney + amount);
        }
        public void StoreBag() {
            if (Owner != this) { Owner.StoreBag(); return; }
            foreach (var pair in _inventoryDict) AddStorage(pair.Key, pair.Value);
            _inventoryDict.Clear(); Changed?.Invoke();
        }
        public void ClearBag() {
            if (Owner != this) { Owner.ClearBag(); return; }
            _inventoryDict.Clear(); Changed?.Invoke();
        }
        public void GiveBackIngredient(ItemSO item, int count = 1) {
            if (Owner != this) { Owner.GiveBackIngredient(item, count); return; }
            if (item == null || count <= 0) return;
            AddStorage(item, count); Changed?.Invoke();
        }
        public bool TryTakeIngredient(ItemSO item, int count = 1) {
            if (Owner != this) return Owner.TryTakeIngredient(item, count);
            if (item == null || count <= 0 || GetIngredientCount(item) < count) return false;
            _storage.TryGetValue(item, out int stored);
            int fromStorage = Math.Min(stored, count);
            if (stored == fromStorage) _storage.Remove(item); else _storage[item] = stored - fromStorage;
            if (count > fromStorage) UseItem(item, count - fromStorage);
            Changed?.Invoke(); return true;
        }
        /// <summary>가방 칸 수를 바꿉니다(상인의 가방 확장).</summary>
        public void SetCapacity(int slots) {
            if (Owner != this) { Owner.SetCapacity(slots); return; }
            MaxInventorySize = Mathf.Max(1, slots);
            Changed?.Invoke();
        }
        public void ResetInventory(int money) {
            if (Owner != this) { Owner.ResetInventory(money); return; }
            _inventoryDict.Clear(); _storage.Clear(); CurrentMoney = money;
        }
        public void Restore(IEnumerable<KeyValuePair<ItemSO, int>> bag, IEnumerable<KeyValuePair<ItemSO, int>> storage, int money) {
            if (Owner != this) { Owner.Restore(bag, storage, money); return; }
            ResetInventory(money);
            if (bag != null) foreach (var entry in bag) if (entry.Key != null && entry.Value > 0) _inventoryDict[entry.Key] = entry.Value;
            if (storage != null) foreach (var entry in storage) AddStorage(entry.Key, entry.Value);
            Changed?.Invoke();
        }
        private void AddStorage(ItemSO item, int count) {
            if (item == null || count <= 0) return;
            _storage.TryGetValue(item, out int current);
            _storage[item] = (int)Math.Min(int.MaxValue, (long)current + count);
        }
        private int GetRequiredSlotCount(int count) => count <= 0 ? 0 : (count - 1) / Mathf.Max(1, MaxStackSize) + 1;
    }
}
