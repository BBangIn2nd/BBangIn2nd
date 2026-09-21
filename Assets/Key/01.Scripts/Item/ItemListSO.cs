using System.Collections.Generic;
using UnityEngine;

namespace Key._01.Scripts.Item {
    [CreateAssetMenu(fileName = "Item list", menuName = "Key/SO/ItemList SO", order = 0)]
    public class ItemListSO : ScriptableObject {
        public List<ItemSO> list;

        private void OnValidate() {
            for (int i = 0; i < list.Count; i++) {
                list[i].itemID = i;
            }
        }
    }
}