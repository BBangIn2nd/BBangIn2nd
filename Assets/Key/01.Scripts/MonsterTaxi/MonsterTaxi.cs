using System.Collections;
using DG.Tweening;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Key._01.Scripts.MonsterTaxi {
    public class MonsterTaxi : MonoBehaviour, IInteractable {
        [SerializeField] private Transform targetPosition;
        [SerializeField] private MonsterTaxiData data;
        [SerializeField] private Image blackUI;

        private Player.Player _player;
        private WaitForSeconds _cooltime = new(1);
        private bool _isCoolingDown;
        private Sequence _rideSequence;
        private Player.Player _traveler;
        public string InteractionHint => data == null ? "E · 귀가 택시" :
            data.paymentType == MonsterTaxiPaymentType.Item
                ? $"E · 귀가 택시 · {(data.requiredItem != null ? data.requiredItem.DisplayName : "재료")} {Mathf.Max(1,data.requiredItemCnt)}개"
                : $"E · 귀가 택시 · {Mathf.Max(0,data.price):N0}원";

        private void OnTriggerEnter2D(Collider2D other) {
            Player.Player player = other.GetComponentInParent<Player.Player>();
            if (player != null) _player = player;
         }

        private void OnTriggerExit2D(Collider2D other) {
            Player.Player player = other.GetComponentInParent<Player.Player>();
            if (player == _player) _player = null;
        }

        public void Interact(PlayerInventory inventory) {
            if (_isCoolingDown || inventory == null || data == null || targetPosition == null) return;
            Player.Player traveler = inventory.GetComponent<Player.Player>();
            if (traveler == null || traveler.HealthCompo.IsDead) return;
            if (!PayCost(inventory)) { GameManager.Instance?.Notify("택시 요금이 부족합니다. " + InteractionHint); return; }
            _isCoolingDown = true;
            _traveler = traveler;
            traveler.MovementCompo.SetMovementLocked(true);
            traveler.MovementCompo.StopKnockback();
            _rideSequence = DOTween.Sequence();
            if (blackUI != null) {
                blackUI.gameObject.SetActive(true);
                _rideSequence.Append(blackUI.DOFade(1f, 0.5f));
            }
            _rideSequence.AppendCallback(() => {
                if (traveler == null) return;
                traveler.transform.position = targetPosition.position;
                Rigidbody2D body = traveler.GetComponent<Rigidbody2D>();
                if (body != null) {
                    body.position = targetPosition.position;
                    body.linearVelocity = Vector2.zero;
                }
                traveler.GetComponent<ShadowReveal>()?.ResetTrail();
                foreach (RevealPainter reveal in FindObjectsByType<RevealPainter>(FindObjectsSortMode.None))
                    reveal.ResetTrail();
            });
            _rideSequence.AppendInterval(0.2f);
            if (blackUI != null) _rideSequence.Append(blackUI.DOFade(0f, 0.5f));
            _rideSequence.OnComplete(() => {
                _rideSequence = null;
                if (blackUI != null) blackUI.gameObject.SetActive(false);
                if (traveler != null) traveler.MovementCompo.SetMovementLocked(false);
                _traveler = null;
                StartCoroutine(InteractCoolTime());
            });
        }

        private bool PayCost(PlayerInventory inventory) {
            if (data.paymentType == MonsterTaxiPaymentType.Item) {
                return data.requiredItem != null && inventory.UseItem(data.requiredItem, Mathf.Max(1, data.requiredItemCnt));
            }

            int price = Mathf.Max(0, data.price);
            if (inventory.CurrentMoney < price) {
                return false;
            }

            inventory.CurrentMoney -= price;
            return true;
        }

        private IEnumerator InteractCoolTime() {
            yield return _cooltime;
            _isCoolingDown = false;
        }

        private void OnDisable() {
            _rideSequence?.Kill();
            _rideSequence = null;
            if (_traveler != null) _traveler.MovementCompo.SetMovementLocked(false);
            _traveler = null;
            if (blackUI != null) {
                Color color = blackUI.color;
                color.a = 0f;
                blackUI.color = color;
                blackUI.gameObject.SetActive(false);
            }
            StopAllCoroutines();
            _isCoolingDown = false;
        }
    }
  }
