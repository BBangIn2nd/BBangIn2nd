using Key._01.Scripts.Interface;
using UnityEngine;

namespace Key._01.Scripts.Item {
    public abstract class AbstractInteractable : MonoBehaviour, IInteractable {
        [SerializeField] protected ItemSO itemData;
        public virtual void Interact() {
            Debug.Log("abstract item called");
        }
    }
}