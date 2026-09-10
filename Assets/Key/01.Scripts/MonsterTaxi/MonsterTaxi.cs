using System.Collections;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.MonsterTaxi {
    public class MonsterTaxi : MonoBehaviour, IInteractable {
        [SerializeField] private Transform targetPosition;
        [SerializeField] private MonsterTaxiData data;

        private Player.Player _player;
        private bool _canInteract = false;
        private WaitForSeconds _cooltime = new(1);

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

            if (!PayCost(inventory)) return;

            _player.transform.position = targetPosition.position;
            StartCoroutine(InteractCoolTime());
        }

        private bool PayCost(PlayerInventory inventory) {
            if (data.paymentType == MonsterTaxiPaymentType.Item) {
                return inventory.UseItem(data.requiredItem, data.requiredItemCnt);
            }

            if (inventory.CurrentMoney < data.price) {
                Debug.Log("NO money T_T");
                return false;
            }

            inventory.CurrentMoney -= data.price;
            return true;
        }

        private IEnumerator InteractCoolTime() {
            _canInteract = false;
            yield return _cooltime;
            _canInteract = _player != null;
        }
    }
  }
