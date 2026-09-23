using Key._01.Scripts.Item;
using UnityEngine;

namespace Key._01.Scripts.Player {
    [RequireComponent(typeof(PlayerInventory), typeof(PlayerMovement))]
    public class PlayerInteract : MonoBehaviour {
        [SerializeField] private Collider2D interactionCollider;
        [SerializeField] private ContactFilter2D whatIsItem;
        
        [SerializeField, Min(0f)] private float interactionDistance = 0.65f;

        private Player _player;
        private readonly Collider2D[] _overlapResults = new Collider2D[32];
        
        private void Awake() {
            _player = GetComponent<Player>();
        }

        private void OnEnable() {
            _player.MovementCompo.FacingDirectionChanged += SetFacingDirection;
            _player.InputCompo.Interact += OnInteractKeyPressed;
            SetFacingDirection(_player.MovementCompo.FacingDirection);
        }

        private void OnDisable() {
            _player.MovementCompo.FacingDirectionChanged -= SetFacingDirection;
            _player.InputCompo.Interact -= OnInteractKeyPressed;
        }

        public void OnInteractKeyPressed() {
            int hitCount = interactionCollider.Overlap(whatIsItem, _overlapResults);
            IInteractable closestInteractable = null;
            float closestDistance = float.MaxValue;
            Vector2 playerPosition = transform.position;

            for (int i = 0; i < hitCount; i++) {
                Collider2D hitCollider = _overlapResults[i];
                IInteractable interactable = hitCollider.GetComponentInParent(typeof(IInteractable)) as IInteractable;
                if (interactable == null) continue;

                float distance = ((Vector2)hitCollider.ClosestPoint(playerPosition) - playerPosition).sqrMagnitude;
                if (distance >= closestDistance) continue;

                closestDistance = distance;
                closestInteractable = interactable;
            }

            closestInteractable?.Interact(_player.InventoryCompo);
        }

        private void SetFacingDirection(Vector2 direction) {
            direction.Normalize();
            Transform colliderTransform = interactionCollider.transform;
            colliderTransform.localPosition = direction * interactionDistance;
            colliderTransform.localRotation = Quaternion.FromToRotation(Vector3.right, direction);
        }
    }
}
