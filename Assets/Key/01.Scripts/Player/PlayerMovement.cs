using UnityEngine;
using System;
using UnityEngine.InputSystem;

namespace Key._01.Scripts.Player {
    public class PlayerMovement : MonoBehaviour {

        [SerializeField] private float moveSpeed = 5f;
        private Rigidbody2D _rb;
        private Vector2 _moveDir;

        /// <summary>마지막으로 이동 입력이 들어온 방향입니다.</summary>
        public Vector2 FacingDirection { get; private set; } = Vector2.down;
        public event Action<Vector2> FacingDirectionChanged;

        private void Awake() {
            _rb = GetComponent<Rigidbody2D>();
        }

        public void OnMove(InputValue input) {
            _moveDir = input.Get<Vector2>().normalized;

            // 입력을 뗐을 때에는 마지막으로 바라본 방향을 유지한다.
            if (_moveDir.sqrMagnitude <= 0f) {
                return;
            }

            FacingDirection = _moveDir;
            FacingDirectionChanged?.Invoke(FacingDirection);
        }
    }
}
