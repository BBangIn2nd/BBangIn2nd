using System.Collections.Generic;
using Key._01.Scripts.Item;
using UnityEngine;

namespace Key._01.Scripts.Player {
    public class PlayerSkillLevel : MonoBehaviour {
        public Dictionary<ItemSO, int> skillLevelDict = new Dictionary<ItemSO, int>();
        private static readonly Dictionary<int, int> Progress = new Dictionary<int, int>();
        public int MaxLevel => maxLevel;

        [SerializeField] private ItemListSO itemList;
        [SerializeField, Min(1)] private int maxLevel = 10;
        
        private void Awake() {
            skillLevelDict = new Dictionary<ItemSO, int>();

            if (itemList == null || itemList.list == null) return;
            foreach (var data in itemList.list)
                if (data != null) skillLevelDict[data] = GetSkillLevel(data);
        }

        public int GetSkillLevel(ItemSO itemData) {
            return itemData != null && Progress.TryGetValue(itemData.itemID, out int skillLevel)
                ? Mathf.Clamp(skillLevel, 0, maxLevel) : 0;
        }

        public bool IsMastered(ItemSO itemData) => GetSkillLevel(itemData) >= maxLevel;

        public void LevelUp(ItemSO itemData) {
            if (itemData == null) return;
            int skillLevel = GetSkillLevel(itemData);
            Progress[itemData.itemID] = Mathf.Min(skillLevel + 1, maxLevel);
            skillLevelDict[itemData] = Progress[itemData.itemID];
        }

        /// <summary>숙련도 1 올리기(플레이어 컴포넌트가 없어도 동작합니다). 새 단계를 돌려줍니다.</summary>
        public static int Gain(ItemSO itemData) {
            if (itemData == null) return 0;
            Progress.TryGetValue(itemData.itemID, out int level);
            level = Mathf.Clamp(level + 1, 0, 10);
            Progress[itemData.itemID] = level;
            return level;
        }

        public static Dictionary<int, int> GetProgress() => new Dictionary<int, int>(Progress);

        /// <summary>재료 하나의 숙련도(0~10). 도감 · 채집 속도에서 씁니다.</summary>
        public static int LevelOf(ItemSO itemData) =>
            itemData != null && Progress.TryGetValue(itemData.itemID, out int level) ? Mathf.Clamp(level, 0, 10) : 0;

        public static void RestoreProgress(IDictionary<int, int> progress) {
            Progress.Clear();
            if (progress == null) return;
            foreach (var entry in progress) Progress[entry.Key] = Mathf.Max(0, entry.Value);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetProgress() => Progress.Clear();
    }
}
