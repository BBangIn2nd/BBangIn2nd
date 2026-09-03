using Key._01.Scripts.Item;
using UnityEngine;

namespace Key._01.Scripts.MonsterTaxi {
    [CreateAssetMenu(fileName = "Monster Taxi data", menuName = "Key/SO/Monster taxi", order = 0)]
    public class MonsterTaxiData : ScriptableObject {
        public ItemSO needThisItem;
        public int itemNum;
        public int price;

        public string comment;
    }
}