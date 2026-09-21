using System.Collections.Generic;
using System.Collections;
using Key._01.Scripts.Animal;
using UnityEngine;

namespace Key._01.Scripts.Player {
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerAttack : MonoBehaviour {
        [SerializeField] private Vector2 attackRange = Vector2.one;
        [SerializeField] private Transform attackPoint;
        [SerializeField] private LayerMask targetLayers = ~0;
        [SerializeField, Min(1)] private int attackDamage = 1;
        [SerializeField, Min(0.1f)] private float attackCastTime = 0.3f;
        [SerializeField] private SpriteRenderer attackRangeIndicator;

        private readonly List<Collider2D> _hits = new List<Collider2D>(8);
        private readonly HashSet<IDamageable> _damagedTargets = new HashSet<IDamageable>();
        private Player _player;
        private float _attackDistance;
        private bool _isAttacking;

        private void Awake() {
            _player = GetComponent<Player>();
            _attackDistance = Vector2.Distance(transform.position, attackPoint.position);
            HideAttackRangeIndicator();
        }

        private void OnEnable() {
            _player.MovementCompo.FacingDirectionChanged += SetFacingDirection;
            _player.InputCompo.Attack += OnAttackKeyPressed;
            SetFacingDirection(_player.MovementCompo.FacingDirection);
        }

        private void OnDisable() {
            _player.MovementCompo.FacingDirectionChanged -= SetFacingDirection;
            _player.InputCompo.Attack -= OnAttackKeyPressed;
            StopAllCoroutines();
            _player.MovementCompo.SetMovementLocked(false);
            HideAttackRangeIndicator();
            _isAttacking = false;
        }

        private void SetFacingDirection(Vector2 direction) {
            attackPoint.position = transform.position + (Vector3)(direction * _attackDistance);
            attackPoint.rotation = Quaternion.FromToRotation(Vector3.right, direction);
        }

        public void OnAttackKeyPressed() {
            if (_isAttacking) return;

            StartCoroutine(AttackCoroutine());
        }

        private IEnumerator AttackCoroutine() {
            _isAttacking = true;
            _player.MovementCompo.SetMovementLocked(true);
            ShowAttackRangeIndicator();

            yield return new WaitForSeconds(attackCastTime);

            ApplyAttackDamage();
            HideAttackRangeIndicator();
            _player.MovementCompo.SetMovementLocked(false);
            _isAttacking = false;
        }

        private void ApplyAttackDamage() {
            var filter = new ContactFilter2D {
                useLayerMask = true,
                layerMask = targetLayers,
                useTriggers = true
            };
            Physics2D.OverlapBox(attackPoint.position, attackRange,
                attackPoint.eulerAngles.z, filter, _hits);

            _damagedTargets.Clear();
            foreach (var hit in _hits) {
                if (hit == null || hit.transform.IsChildOf(transform)) continue;

                var damageable = hit.GetComponentInParent<IDamageable>();
                if (damageable != null && _damagedTargets.Add(damageable)) {
                    damageable.TakeDamage(attackDamage);
                }
            }
        }

        private void ShowAttackRangeIndicator() {
            if (attackRangeIndicator == null) return;

            SetAttackRangeIndicatorSize();
            attackRangeIndicator.enabled = true;
        }

        private void HideAttackRangeIndicator() {
            if (attackRangeIndicator != null)
                attackRangeIndicator.enabled = false;
        }

        private void SetAttackRangeIndicatorSize() {
            Vector3 lossyScale = attackPoint.lossyScale;
            attackRangeIndicator.transform.localScale = new Vector3(
                attackRange.x / Mathf.Abs(lossyScale.x),
                attackRange.y / Mathf.Abs(lossyScale.y),
                1f
            );
        }
    }
}
