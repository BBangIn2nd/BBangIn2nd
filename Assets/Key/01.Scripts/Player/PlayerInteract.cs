using UnityEngine;

using Key._01.Scripts.Interface;
using UnityEngine.InputSystem;

namespace Key._01.Scripts.Player {
    public class PlayerInteract : MonoBehaviour {
        [SerializeField] private BoxCollider2D interactionCollider;
        [SerializeField] private ContactFilter2D whatIsItem;
        
        [SerializeField, Min(0f)] private float interactionDistance = 0.65f;
        [SerializeField] private float interactCoolTime = 0.5f;

        private Player _player;
        private PlayerMovement _movement;
        private readonly Collider2D[] _overlapResults = new Collider2D[8];
        
        private float _interactCooltime = 0.5f;
        private bool _canInteract = true;
        

        private void Awake() {
            _player = GetComponent<Player>();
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

        private void Update() {
            CheckCoolTIme();
        }

        private void CheckCoolTIme() {
            if (_interactCooltime <= 0f) {
                _canInteract = true;
            }
            else {
                _interactCooltime -= Time.deltaTime;
                _canInteract = false;
            }
        }

        public void OnInteract(InputValue input) {
            if (!_canInteract) {
                Debug.Log("Cannot Interact Now");
                return;
            }

            int hitCount = interactionCollider.Overlap(whatIsItem, _overlapResults);
            for (int i = 0; i < hitCount; i++) {
                Collider2D hitCollider = _overlapResults[i];

                IInteractable interactable = hitCollider.GetComponent(typeof(IInteractable)) as IInteractable;
                if (interactable == null) {
                    continue;
                }

                interactable.Interact(_player.InventoryCompo);
                _interactCooltime = interactCoolTime;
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
