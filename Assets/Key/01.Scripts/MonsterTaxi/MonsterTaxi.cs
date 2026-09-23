using System;
using System.Collections;
using DG.Tweening;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Key._01.Scripts.MonsterTaxi {
    public class MonsterTaxi : MonoBehaviour, IInteractable {
        [SerializeField] private Transform targetPosition;
        [SerializeField] private MonsterTaxiData data;
        [SerializeField] private Image blackUI;
        [SerializeField] private Image questionUI;

        private TextMeshProUGUI _txt;
        private Player.Player _player;
        private WaitForSeconds _cooltime = new(1);
        private bool _isCoolingDown;

        private void Awake() {
            blackUI.DOFade(0f, 0.5f);
            _txt = questionUI.GetComponentInChildren<TextMeshProUGUI>();
        }

        private void OnTriggerEnter2D(Collider2D other) {
            Player.Player player = other.GetComponentInParent<Player.Player>();
            if (player != null) _player = player;
         }

        private void OnTriggerExit2D(Collider2D other) {
            Player.Player player = other.GetComponentInParent<Player.Player>();
            if (player == _player) _player = null;
        }

        public void Interact(PlayerInventory inventory) {
            if (_isCoolingDown || _player == null) return;
            if (!PayCost(inventory)) return;

            Sequence sequence = DOTween.Sequence();
            sequence.Append(blackUI.DOFade(1f, 0.5f));
            sequence.Append(inventory.gameObject.transform.DOMove(targetPosition.position, 0f));
            sequence.AppendInterval(0.2f);
            sequence.OnComplete(() => { blackUI.DOFade(0f, 0.5f); });
            
            _isCoolingDown = true;
            _player.transform.position = targetPosition.position;
            StartCoroutine(InteractCoolTime());
        }

        private bool PayCost(PlayerInventory inventory) {
            if (data.paymentType == MonsterTaxiPaymentType.Item) {
                return inventory.UseItem(data.requiredItem, data.requiredItemCnt);
            }

            if (inventory.CurrentMoney < data.price) {
                return false;
            }

            inventory.CurrentMoney -= data.price;
            return true;
        }

        private IEnumerator InteractCoolTime() {
            yield return _cooltime;
            _isCoolingDown = false;
        }
    }
  }
