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
        private Vector2 _knockbackVelocity;
        private float _knockbackTimer;
        private bool _isMovementLocked;

        private bool _isRunning;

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

        private void OnSprintKeyPressed(bool isPressed) {
            _isRunning = isPressed;
        }

        private void FixedUpdate() {
            if (_player.HealthCompo.IsDead || GameManager.Instance != null
                && (!GameManager.Instance.IsGameStarted || GameManager.Instance.IsGamePaused)
                || MiniGame.MinigameManager.Instance != null && MiniGame.MinigameManager.Instance.IsPlaying) {
                _rb.linearVelocity = Vector2.zero;
                return;
            }
            if (_knockbackTimer > 0f) {
                float moveTime = Mathf.Min(_knockbackTimer, Time.fixedDeltaTime);
                _rb.MovePosition(_rb.position + _knockbackVelocity * moveTime);
                _knockbackTimer -= moveTime;
                if (_knockbackTimer <= 0f) StopKnockback();
                return;
            }

            if (_isMovementLocked) return;

            _rb.MovePosition(_rb.position + _moveDir * (_isRunning ? runSpeed : moveSpeed) * Time.fixedDeltaTime);
        }

        public void SetMovementLocked(bool isLocked) {
            if (_isMovementLocked == isLocked) return;

            _isMovementLocked = isLocked;
            if (isLocked) {
                _rb.linearVelocity = Vector2.zero;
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
