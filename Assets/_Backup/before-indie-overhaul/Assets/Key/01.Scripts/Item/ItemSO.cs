using UnityEngine;
using Key._01.Scripts.MiniGame;

namespace Key._01.Scripts.Item {
    public enum ItemRarity { 흔함, 희귀, 초희귀, 에픽, 전설 }

    [CreateAssetMenu(fileName = "Item data", menuName = "Key/SO/Item", order = 0)]
    public class ItemSO : ScriptableObject {
        [Header("재료 정보")]
        [Tooltip("목록 순서를 바꿔도 유지되는 식별 번호입니다.")]
        public int itemID;
        public string itemName;
        [TextArea] public string itemDesc;
        public ItemRarity rarity;
        [Min(0), Tooltip("오후 상인에게서 한 개를 구매하는 가격. 0이면 판매하지 않습니다.")]
        public int purchasePrice;

        [Header("낮 채집 중 돈 발견")]
        [Range(0f, 1f), Tooltip("실제 낮 채집에 성공했을 때 돈을 발견할 확률. 0이면 사용하지 않습니다.")]
        public float gatheringMoneyChance;
        [Min(0)] public int gatheringMoneyMin;
        [Min(0)] public int gatheringMoneyMax;

        [Header("채집 및 표현")]
        public MiniGameDataSO minigameData;
        [Tooltip("머리 위에 드는 모형. 비워 두면 Sprite를 사용합니다.")]
        public GameObject prefab;
        public Sprite sprite;

        public string DisplayName => string.IsNullOrWhiteSpace(itemName) ? name : itemName;
        public Sprite Icon => sprite != null ? sprite :
            prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true)?.sprite : null;

        // Both samples are in [0, 1]. A full probability also accepts Unity's inclusive 1 sample.
        public int GetGatheringMoneyReward(float chanceRoll, float amountRoll) {
            if (float.IsNaN(chanceRoll) || float.IsNaN(amountRoll) || float.IsNaN(gatheringMoneyChance)
                || chanceRoll < 0f || chanceRoll > 1f || amountRoll < 0f || amountRoll > 1f) return 0;
            float chance = Mathf.Clamp01(gatheringMoneyChance);
            if (chance <= 0f || chance < 1f && chanceRoll >= chance) return 0;
            int minimum = Mathf.Max(0, gatheringMoneyMin);
            int maximum = Mathf.Max(minimum, gatheringMoneyMax);
            long possibilities = (long)maximum - minimum + 1;
            long offset = System.Math.Min(possibilities - 1, (long)System.Math.Floor(amountRoll * (double)possibilities));
            return (int)(minimum + offset);
        }

        private void OnValidate() {
            purchasePrice = Mathf.Max(0, purchasePrice);
            gatheringMoneyChance = Mathf.Clamp01(gatheringMoneyChance);
            gatheringMoneyMin = Mathf.Max(0, gatheringMoneyMin);
            gatheringMoneyMax = Mathf.Max(gatheringMoneyMin, gatheringMoneyMax);
            if (string.IsNullOrWhiteSpace(itemName)) itemName = name;
        }
    }
}
