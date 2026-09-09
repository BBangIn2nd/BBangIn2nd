using Key._01.Scripts.Item;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Key._01.Scripts.Player {
    [RequireComponent(typeof(PlayerInventory), typeof(PlayerMovement))]
    public class PlayerInteract : MonoBehaviour {
        [SerializeField] private BoxCollider2D interactionCollider;
        [SerializeField] private ContactFilter2D whatIsItem;
        
        [SerializeField, Min(0f)] private float interactionDistance = 0.65f;
        [SerializeField] private float interactCoolTime = 0.5f;

        private PlayerInventory _inventory;
        private PlayerMovement _movement;
        private readonly Collider2D[] _overlapResults = new Collider2D[8];
        
        private float _interactCooltime;
        private bool _canInteract => Time.time >= _interactCooltime;
        

        private void Awake() {
            _inventory = GetComponent<PlayerInventory>();
            _movement = GetComponent<PlayerMovement>();

        }

        private void OnEnable() {
            _movement.FacingDirectionChanged += SetFacingDirection;
            SetFacingDirection(_movement.FacingDirection);
        }

        private void OnDisable() {
            _movement.FacingDirectionChanged -= SetFacingDirection;
        }

        public void OnInteract(InputValue input) {
            if (!input.isPressed || !_canInteract)
                return;

            int hitCount = interactionCollider.Overlap(whatIsItem, _overlapResults);
            for (int i = 0; i < hitCount; i++) {
                Collider2D hitCollider = _overlapResults[i];

                IInteractable interactable = hitCollider.GetComponent(typeof(IInteractable)) as IInteractable;
                if (interactable == null) {
                    continue;
                }

                interactable.Interact(_inventory);
                _interactCooltime = Time.time + interactCoolTime;
                return;
            }
        }

        private void SetFacingDirection(Vector2 direction) {
            direction.Normalize();
            Transform colliderTransform = interactionCollider.transform;
            colliderTransform.localPosition = direction * interactionDistance;
            colliderTransform.localRotation = Quaternion.FromToRotation(Vector3.right, direction);
        }
    }
}
