using UnityEngine;

using Key._01.Scripts.Interface;
using UnityEngine.InputSystem;

namespace Key._01.Scripts.Player {
    public class PlayerInteract : MonoBehaviour {
        [SerializeField] private BoxCollider2D interactionCollider;
        [SerializeField, Min(0f)] private float interactionDistance = 0.65f;
        [SerializeField] private ContactFilter2D whatIsItem;

        private PlayerMovement _movement;
        private readonly Collider2D[] _overlapResults = new Collider2D[8];

        private void Awake() {
            _movement = GetComponent<PlayerMovement>();

            SetFacingDirection(_movement != null ? _movement.FacingDirection : Vector2.down);
        }

        private void OnEnable() {
            if (_movement != null) {
                _movement.FacingDirectionChanged += SetFacingDirection;
            }
        }

        private void OnDisable() {
            if (_movement != null) {
                _movement.FacingDirectionChanged -= SetFacingDirection;
            }
        }

        public void OnInteract(InputValue input) {
            if (!input.isPressed) {
                return;
            }

            int hitCount = interactionCollider.Overlap(whatIsItem, _overlapResults);
            for (int i = 0; i < hitCount; i++) {
                Collider2D hitCollider = _overlapResults[i];

                IItem item = hitCollider.GetComponent(typeof(IItem)) as IItem;
                if (item == null) {
                    continue;
                }

                item.Interact();
                return;
            }
        }

        private void SetFacingDirection(Vector2 direction) {
            if (interactionCollider == null || direction.sqrMagnitude <= 0f) {
                return;
            }

            direction.Normalize();
            Transform colliderTransform = interactionCollider.transform;
            colliderTransform.localPosition = direction * interactionDistance;
            colliderTransform.localRotation = Quaternion.FromToRotation(Vector3.right, direction);
        }
    }
}
