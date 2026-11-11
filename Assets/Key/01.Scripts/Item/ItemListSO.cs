using System.Collections.Generic;
using UnityEngine;

namespace Key._01.Scripts.Item {
    [CreateAssetMenu(fileName = "Item list", menuName = "Key/SO/ItemList SO", order = 0)]
    public class ItemListSO : ScriptableObject {
        [Tooltip("공유 재료 목록입니다. 재료 ID와 이름은 각 ItemSO에서 설정합니다.")]
        public List<ItemSO> list = new List<ItemSO>();
    }
}
