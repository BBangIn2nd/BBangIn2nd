using UnityEngine;

namespace Key._01.Scripts {
    public class Animal : MonoBehaviour {
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private float moveDistance = 5f;
        
        private Vector3 startPosition;
        private Vector3 targetPosition;
        private bool movingRight = true;

        private void Start() {
            startPosition = transform.position;
            targetPosition = startPosition + new Vector3(moveDistance, 0, 0);
        }

        private void Update() {
            Move();
        }

        private void Move() {
            if (movingRight) {
                transform.position =
                    Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
                if (transform.position == targetPosition) {
                    movingRight = false;
                }
            }
        }
    }
}