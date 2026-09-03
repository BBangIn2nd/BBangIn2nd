using UnityEngine;
using System;
using UnityEngine.InputSystem;

namespace Key._01.Scripts.Player {
    public class PlayerMovement : MonoBehaviour {

        [SerializeField] private float moveSpeed = 5f;
        private Rigidbody2D _rb;
        private Vector2 _moveDir;

        public Vector2 FacingDirection { get; private set; } = Vector2.down;
        public event Action<Vector2> FacingDirectionChanged;

        private void Awake() {
            _rb = GetComponent<Rigidbody2D>();
        }

        public void OnMove(InputValue input) {
            _moveDir = input.Get<Vector2>().normalized;
            
            FacingDirection = _moveDir;
            FacingDirectionChanged?.Invoke(FacingDirection);
        }

        private void FixedUpdate() {
            _rb.MovePosition(_rb.position + _moveDir * moveSpeed * Time.fixedDeltaTime);
        }
    }
}
