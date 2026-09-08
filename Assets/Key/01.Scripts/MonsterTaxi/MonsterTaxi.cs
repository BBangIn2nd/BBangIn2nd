using Key._01.Scripts.Interface;
using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.MonsterTaxi {
    public class MonsterTaxi : MonoBehaviour, IInteractable {
        [SerializeField] private Transform targetPosition;
        [SerializeField] private MonsterTaxiData data;

        private Player.Player _player;
        private bool _canInteract = false;

        private void OnTriggerEnter2D(Collider2D other) {
            _player = other.GetComponent<Player.Player>();
            _canInteract = _player != null;
         }

        private void OnTriggerExit2D(Collider2D other) {
            _player = null;
            _canInteract = false;
        }

        public void Interact(PlayerInventory inventory) {
            if (!_canInteract) return;

            if (inventory.InventoryDict[data.requiredItem] < data.requiredItemCnt) {
                _player.transform.position = targetPosition.position;
                inventory.InventoryDict[data.requiredItem] -= data.requiredItemCnt;
                Debug.Log("Teleport Success");
            }
            else {
                Debug.Log("Need More Item");
            }
        }
    }
  }