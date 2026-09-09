using UnityEngine;
using DG.Tweening;

namespace Key._01.Scripts.Animal {
    [RequireComponent(typeof(Rigidbody2D))]
    public class Animal : MonoBehaviour, IDamageable {
        [SerializeField] private AnimalDataSO data;

        private float _currentFleeSpeed;
        private Tween _fleeTween;

        private Rigidbody2D _rb;
        private int _currentHealth;
        private Vector2 _wanderCenter;
        private Vector2 _wanderTarget;
        private Vector2 _fleeDirection;

        private float _wanderTimer, _fleeTimer;
        private bool _isDead;

        private BoxCollider2D spawnRange;
        private Transform player;
        private SpriteRenderer _sr;

        private void Awake() {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _sr = GetComponentInChildren<SpriteRenderer>();
            _sr.sprite = data.sprite;
            _rb.position = transform.position;
        }

        private void Init() {
            _fleeTween?.Kill();
            _currentFleeSpeed = 0f;

            _currentHealth = Mathf.Max(1, data.maxHealth);
            _isDead = false;
            _fleeTimer = 0f;
            _fleeDirection = Vector2.zero;

            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;

            _rb.simulated = true;
            _wanderCenter = _rb.position;
            player = null;
        }

        private void FixedUpdate() {
            if (_isDead) return;

            if (_fleeTimer > 0f) {
                _fleeTimer -= Time.fixedDeltaTime;
                if (player != null) {
                    Vector2 away = _rb.position - (Vector2)player.position;
                    if (away.sqrMagnitude > 0.001f)
                        _fleeDirection = away.normalized;
                }

                Vector2 isoFleeDir = new Vector2(_fleeDirection.x + _fleeDirection.y,
                    (_fleeDirection.y - _fleeDirection.x) * 0.5f);

                if (Mathf.Abs(isoFleeDir.x) > 0.01f) {
                    transform.rotation = Quaternion.Euler(0f, isoFleeDir.x < 0f ? 180f : 0f, 0f);
                }

                _rb.MovePosition(_rb.position + isoFleeDir * (_currentFleeSpeed * Time.fixedDeltaTime));

                if (_fleeTimer <= 0f) {
                    _wanderCenter = _rb.position;
                    ChooseWanderTarget();
                }

                return;
            }

            _wanderTimer -= Time.fixedDeltaTime;
            if (_wanderTimer <= 0f) ChooseWanderTarget();

            Vector2 wanderDir = (_wanderTarget - _rb.position).normalized;
            Vector2 isoWanderDir = new Vector2(wanderDir.x + wanderDir.y, (wanderDir.y - wanderDir.x) * 0.5f);

            if (Mathf.Abs(isoWanderDir.x) > 0.01f) {
                transform.rotation = Quaternion.Euler(0f, isoWanderDir.x < 0f ? 180f : 0f, 0f);
            }

            _rb.MovePosition(_rb.position + isoWanderDir * (data.moveSpeed * Time.fixedDeltaTime));
        }

        public void TakeDamage(int damage, Transform attacker) {
            if (_isDead || damage <= 0) return;

            _currentHealth = Mathf.Max(0, _currentHealth - damage);
            if (_currentHealth == 0) {
                Die();
                return;
            }

            if (attacker != null) player = attacker;
            if (player == null) {
                var target = FindFirstObjectByType<Key._01.Scripts.Player.Player>();
                if (target != null) player = target.transform;
            }

            Vector2 away = player != null
                ? _rb.position - (Vector2)player.position
                : Random.insideUnitCircle;
            _fleeDirection = away.sqrMagnitude > 0.001f ? away.normalized : Vector2.right;
            _fleeTimer = Mathf.Max(0.1f, data.fleeDuration);

            _fleeTween?.Kill();
            _currentFleeSpeed = Mathf.Max(data.fleeSpeed, data.moveSpeed + 0.1f);
            _fleeTween = DOTween.To(() => _currentFleeSpeed, x => _currentFleeSpeed = x, 0f, _fleeTimer)
                .SetEase(Ease.OutCubic);
        }

        private void Die() {
            _fleeTween?.Kill();
            _isDead = true;
            _rb.linearVelocity = Vector2.zero;
            _rb.simulated = false;
            if (data.dropItem != null && data.dropItem.prefab != null) {
                for (int i = 0; i < data.dropCount; i++) {
                    Vector2 offset = Random.insideUnitCircle * 0.3f;
                    PoolManager.Instance.Spawn(data.dropItem.prefab,
                        transform.position + (Vector3)offset);
                }
            }

            PoolManager.Instance.Return(gameObject);
        }

        private void OnEnable() {
            Init();
            ChooseWanderTarget();
        }



        private void ChooseWanderTarget() {
            _wanderTarget = _wanderCenter + Random.insideUnitCircle * data.moveDistance;
            _wanderTimer = Mathf.Max(0.1f, data.wanderInterval);
        }

        public void TakeDamage(int damage) {
            TakeDamage(damage, null);
            Debug.Log($"{_currentHealth}");
        }
    }
}
