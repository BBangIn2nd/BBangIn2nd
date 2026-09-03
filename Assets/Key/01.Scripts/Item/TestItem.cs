using UnityEngine;

namespace Key._01.Scripts.Item {
    public class TestInteractable : AbstractInteractable {
        public override void Interact() {
            base.Interact();
            Debug.Log($"{itemData.itemName} has been interacted with!");
        }
    }
}