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
        [SerializeField] private SpriteRenderer weaponRenderer;

        public HuntingWeaponSO EquippedWeapon => GameManager.Instance != null ? GameManager.Instance.EquippedHuntingWeapon : null;
        public int CurrentAttackDamage => EquippedWeapon != null ? Mathf.Max(1, EquippedWeapon.attackDamage) : attackDamage;
        public float CurrentAttackCastTime => EquippedWeapon != null ? Mathf.Max(0.1f, EquippedWeapon.attackCastTime) : attackCastTime;
        public Vector2 CurrentAttackRange => EquippedWeapon != null ? EquippedWeapon.attackRange : attackRange;

        private readonly List<Collider2D> _hits = new List<Collider2D>(8);
        private readonly HashSet<IDamageable> _damagedTargets = new HashSet<IDamageable>();
        private Player _player;
        private float _attackDistance;
        private bool _isAttacking;
        private HuntingWeaponSO _shownWeapon;

        private void Awake() {
            _player = GetComponent<Player>();
            _attackDistance = attackPoint != null ? Vector2.Distance(transform.position, attackPoint.position) : 0f;
            HideAttackRangeIndicator();
        }

        private void OnEnable() {
            _player.MovementCompo.FacingDirectionChanged += SetFacingDirection;
            _player.InputCompo.Attack += OnAttackKeyPressed;
            SetFacingDirection(_player.MovementCompo.FacingDirection);
            RefreshWeaponVisual();
        }

        private void Update() {
            if (_shownWeapon != EquippedWeapon) RefreshWeaponVisual();
        }

        private void RefreshWeaponVisual() {
            _shownWeapon = EquippedWeapon;
            if (_shownWeapon != null && weaponRenderer == null && attackPoint != null) {
                var visual = new GameObject("Hunting Weapon");
                visual.transform.SetParent(attackPoint, false);
                weaponRenderer = visual.AddComponent<SpriteRenderer>();
                SpriteRenderer body = GetComponentInChildren<SpriteRenderer>();
                if (body != null) {
                    weaponRenderer.sortingLayerID = body.sortingLayerID;
                    weaponRenderer.sortingOrder = body.sortingOrder + 1;
                }
            }
            if (weaponRenderer == null) return;
            weaponRenderer.sprite = _shownWeapon != null ? _shownWeapon.sprite : null;
            weaponRenderer.enabled = weaponRenderer.sprite != null;
            if (_shownWeapon != null) WorldSpriteVisual.Fit(weaponRenderer, _shownWeapon.visualHeight);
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
            if (attackPoint == null) return;
            attackPoint.position = transform.position + (Vector3)(direction * _attackDistance);
            attackPoint.rotation = Quaternion.FromToRotation(Vector3.right, direction);
        }

        public void OnAttackKeyPressed() {
            if (_isAttacking || attackPoint == null || _player.HealthCompo.IsDead
                || GameManager.Instance != null && (!GameManager.Instance.IsGameStarted || GameManager.Instance.IsGamePaused)
                || MiniGame.MinigameManager.Instance != null && MiniGame.MinigameManager.Instance.IsPlaying) return;

            StartCoroutine(AttackCoroutine());
        }

        private IEnumerator AttackCoroutine() {
            _isAttacking = true;
            _player.MovementCompo.SetMovementLocked(true);
            ShowAttackRangeIndicator();

            yield return new WaitForSeconds(CurrentAttackCastTime);

            if (!_player.HealthCompo.IsDead) ApplyAttackDamage();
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
            Physics2D.OverlapBox(attackPoint.position, CurrentAttackRange,
                attackPoint.eulerAngles.z, filter, _hits);

            _damagedTargets.Clear();
            foreach (var hit in _hits) {
                if (hit == null || hit.transform.IsChildOf(transform)) continue;

                var damageable = hit.GetComponentInParent<IDamageable>();
                if (damageable != null && _damagedTargets.Add(damageable)) {
                    damageable.TakeDamage(CurrentAttackDamage);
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
            Vector2 range = CurrentAttackRange;
            attackRangeIndicator.transform.localScale = new Vector3(
                range.x / Mathf.Max(0.0001f, Mathf.Abs(lossyScale.x)),
                range.y / Mathf.Max(0.0001f, Mathf.Abs(lossyScale.y)),
                1f
            );
        }
    }
}
