using UnityEngine;

namespace Key._01.Scripts.Item {
    [CreateAssetMenu(fileName = "Item data", menuName = "Key/SO/Item", order = 0)]
    public class ItemSO : ScriptableObject {
        public int itemID;
        public string itemName;
        public string itemDesc;

        public GameObject prefab;
        public Sprite sprite;
    }
}