using UnityEngine;
using System;

namespace Key._01.Scripts.Player {
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMovement : MonoBehaviour {
        public Vector2 FacingDirection { get; private set; } = Vector2.down;
        public event Action<Vector2> FacingDirectionChanged;

        [SerializeField] private float moveSpeed = 3f;
        [SerializeField] private float runSpeed = 5f;

        private Rigidbody2D _rb;
        private Player _player;
        private Vector2 _moveDir;
        /// <summary>부드럽게 출발 · 멈추도록 실제로 쓰는 속도(바로 최고 속도로 튀지 않게).</summary>
        private Vector2 _velocity;
        [SerializeField, Min(1f)] private float acceleration = 26f;
        [SerializeField, Min(1f)] private float deceleration = 34f;
        private Vector2 _knockbackVelocity;
        private float _knockbackTimer;
        private bool _isMovementLocked;

        private bool _isRunning;

        [Header("달리기 체력 (이상한 손님들)")]
        [SerializeField, Min(.5f)] private float staminaSeconds = 4.5f;
        [SerializeField, Min(.5f)] private float staminaRecoverSeconds = 6f;
        /// <summary>0~1. 달리면 줄고 걸으면 찹니다. 바닥나면 잠시 숨을 고릅니다.</summary>
        public float Stamina01 { get; private set; } = 1f;
        public bool Exhausted { get; private set; }
        /// <summary>
        /// 달리기 키를 지금 누르고 있는지. PlayerInput의 Sprint 메시지는 누를 때만 오고 뗄 때는 오지 않아
        /// (Button 액션 + SendMessages) 한 번 누르면 계속 달리는 문제가 있었습니다. 실제 키 상태를 직접 읽습니다.
        /// </summary>
        private static bool SprintHeld() {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed)) return true;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            return pad != null && pad.leftStickButton.isPressed;
        }

        public bool IsRunning => SprintHeld() && !Exhausted && _moveDir.sqrMagnitude > .01f;
        public Vector2 MoveDirection => _moveDir;
        /// <summary>우물 등에서 기력을 가득 채웁니다.</summary>
        public void RestoreStamina() { Stamina01 = 1f; Exhausted = false; }

        private void Awake() {
            _rb = GetComponent<Rigidbody2D>();
            _player = GetComponent<Player>();
        }

        private void OnEnable() {
            _player.InputCompo.Move += OnMoveKeyPressed;
            _player.InputCompo.Sprint += OnSprintKeyPressed;
        }

        private void OnDisable() {
            _player.InputCompo.Move -= OnMoveKeyPressed;
            _player.InputCompo.Sprint -= OnSprintKeyPressed;
            _isMovementLocked = false;
            StopKnockback();
        }

        private void OnMoveKeyPressed(Vector2 moveDir) {
            _moveDir = moveDir;
            if (_isMovementLocked) return;

            SetFacingDirection(_moveDir);
        }

        // 누름 신호만 기록합니다(실제 판정은 SprintHeld가 매 프레임 키 상태로 합니다).
        private void OnSprintKeyPressed(bool isPressed) {
            _isRunning = isPressed;
        }

        private void FixedUpdate() {
            if (_player.HealthCompo.IsDead || GameManager.Instance != null
                && (!GameManager.Instance.IsGameStarted || GameManager.Instance.IsGamePaused)
                || MiniGame.MinigameManager.Instance != null && MiniGame.MinigameManager.Instance.IsPlaying) {
                _rb.linearVelocity = Vector2.zero;
                _velocity = Vector2.zero;
                return;
            }
            if (_knockbackTimer > 0f) {
                float moveTime = Mathf.Min(_knockbackTimer, Time.fixedDeltaTime);
                // 14차: 밀려나는 길에 울타리 · 난간 · 벽이 있으면 그 앞에서 멈춥니다.
                // (예전엔 한 번에 밀어 넣어서, 난간에 붙어 있다 맞으면 난간 속으로 파고들어 움직임이 이상해졌어요.)
                Vector2 want = _knockbackVelocity * moveTime;
                Vector2 step = SafeStep(want);
                _rb.MovePosition(_rb.position + step);
                _knockbackTimer -= moveTime;
                if (_knockbackTimer <= 0f || step.sqrMagnitude < want.sqrMagnitude * .25f) StopKnockback();
                return;
            }

            if (_isMovementLocked) return;

            bool running = IsRunning;
            if (running) {
                Stamina01 = Mathf.Max(0f, Stamina01 - Time.fixedDeltaTime / (staminaSeconds * Bbang.Kitchen.BbangUpgrades.StaminaMultiplier));
                if (Stamina01 <= 0f) Exhausted = true;
            }
            else {
                Stamina01 = Mathf.Min(1f, Stamina01 + Time.fixedDeltaTime / staminaRecoverSeconds);
                if (Exhausted && Stamina01 >= .35f) Exhausted = false;
            }
            float speed = running ? runSpeed : Exhausted ? moveSpeed * .8f : moveSpeed;
            Vector2 target = _moveDir * speed;
            float rate = target.sqrMagnitude > _velocity.sqrMagnitude ? acceleration : deceleration;
            _velocity = Vector2.MoveTowards(_velocity, target, rate * Time.fixedDeltaTime);
            if (_velocity.sqrMagnitude > .0001f) _rb.MovePosition(_rb.position + _velocity * Time.fixedDeltaTime);
        }

        private readonly System.Collections.Generic.List<RaycastHit2D> _castHits = new(8);
        private ContactFilter2D _castFilter;
        private Collider2D _body;
        private bool _castReady;

        /// <summary>몸(트리거가 아닌 충돌체)을 delta 방향으로 미리 쓸어 보고, 막히기 직전까지만 움직일 거리를 돌려줍니다.</summary>
        private Vector2 SafeStep(Vector2 delta) {
            float dist = delta.magnitude;
            if (dist < 1e-5f) return Vector2.zero;
            if (!_castReady) {
                _castReady = true;
                foreach (var c in GetComponents<Collider2D>()) if (!c.isTrigger && c.enabled) { _body = c; break; }
                _castFilter = new ContactFilter2D { useTriggers = false };
                _castFilter.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
            }
            if (_body == null) return delta;
            Vector2 dir = delta / dist;
            int n = _body.Cast(dir, _castFilter, _castHits, dist + .03f);
            float allowed = dist;
            for (int i = 0; i < n && i < _castHits.Count; i++) {
                var hit = _castHits[i];
                if (hit.collider == null || hit.collider.isTrigger || hit.collider.attachedRigidbody == _rb) continue;
                allowed = Mathf.Min(allowed, Mathf.Max(0f, hit.distance - .03f));
            }
            return dir * allowed;
        }

        public void SetMovementLocked(bool isLocked) {
            if (_isMovementLocked == isLocked) return;

            _isMovementLocked = isLocked;
            if (isLocked) {
                _rb.linearVelocity = Vector2.zero;
                _velocity = Vector2.zero;
                return;
            }

            SetFacingDirection(_moveDir);
        }

        public void ApplyKnockback(Vector2 direction, float force, float duration) {
            if (direction.sqrMagnitude <= 0.001f || force <= 0f || duration <= 0f) return;

            _knockbackVelocity = direction.normalized * force;
            _knockbackTimer = duration;
        }

        public void StopKnockback() {
            _knockbackVelocity = Vector2.zero;
            _knockbackTimer = 0f;
        }

        private void SetFacingDirection(Vector2 direction) {
            if (direction == Vector2.zero || direction == FacingDirection) return;

            FacingDirection = direction;
            FacingDirectionChanged?.Invoke(FacingDirection);
        }
    }
}
