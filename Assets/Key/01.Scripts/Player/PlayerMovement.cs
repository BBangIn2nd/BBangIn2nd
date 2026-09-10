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
        }

        private void OnMoveKeyPressed(Vector2 moveDir) {
            _moveDir = moveDir;

            if (_moveDir == Vector2.zero || _moveDir == FacingDirection) return;

            FacingDirection = _moveDir;
            FacingDirectionChanged?.Invoke(FacingDirection);
        }

        private void OnSprintKeyPressed(bool isPressed) {
            _isRunning = isPressed;
        }

        private void FixedUpdate() {
            Vector2 isoDir = new Vector2(_moveDir.x + _moveDir.y, (_moveDir.y - _moveDir.x) * 0.5f);
            _rb.MovePosition(_rb.position + isoDir * (_isRunning ? runSpeed : moveSpeed) * Time.fixedDeltaTime);
        }
    }
}
