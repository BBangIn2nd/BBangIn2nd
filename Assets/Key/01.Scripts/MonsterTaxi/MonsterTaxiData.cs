using Key._01.Scripts.Item;
using UnityEngine;

namespace Key._01.Scripts.MonsterTaxi {
    public enum MonsterTaxiPaymentType {
        Money,
        Item
    }

    [CreateAssetMenu(fileName = "Monster Taxi data", menuName = "Key/SO/Monster taxi", order = 0)]
    public class MonsterTaxiData : ScriptableObject {
        public MonsterTaxiPaymentType paymentType;
        public ItemSO requiredItem;
        [Min(1)] public int requiredItemCnt = 1;
        [Min(0)] public int price;

        public string comment;
    }
}
