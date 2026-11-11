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
        private readonly Collider2D[] _nearbyResults = new Collider2D[32];
        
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
            if (interactionCollider == null || _player.HealthCompo.IsDead
                || GameManager.Instance != null && (!GameManager.Instance.IsGameStarted || GameManager.Instance.IsGamePaused)
                || MiniGame.MinigameManager.Instance != null && MiniGame.MinigameManager.Instance.IsPlaying
                // 대화 · 쪽지를 E로 넘기다 닫은 직후의 E가 바로 옆 문(귀가)이나 장소로 새지 않게 잠깐 막습니다.
                || GameFlowHUD.Instance != null && GameFlowHUD.Instance.InteractLocked) return;
            IInteractable target = GetNearbyTarget();
            if (target != null) target.Interact(_player.InventoryCompo);
        }

        // The hint and E input use exactly the same target. A small proximity margin makes
        // a visible pickup usable without aligning a 0.2-unit trigger pixel-perfectly.
        public IInteractable GetNearbyTarget() {
            if (interactionCollider == null) return null;
            ContactFilter2D filter = whatIsItem;
            filter.useTriggers = true;
            IInteractable selected = null;
            float nearest = float.PositiveInfinity;
            void Consider(Collider2D[] hits, int count) {
                for (int i = 0; i < count; i++) {
                    var hit = hits[i];
                    if (hit == null || hit.transform.IsChildOf(transform)) continue;
                    var target = hit.GetComponentInParent<IInteractable>();
                    if (target == null) continue;
                    float distance = ((Vector2)transform.position - hit.ClosestPoint(transform.position)).sqrMagnitude;
                    if (distance >= nearest) continue;
                    nearest = distance;
                    selected = target;
                }
            }
            Consider(_overlapResults, interactionCollider.Overlap(filter, _overlapResults));
            Consider(_nearbyResults, Physics2D.OverlapCircle(transform.position, 0.9f, filter, _nearbyResults));
            return selected;
        }

        public string InteractionHint {
            get {
                var target = GetNearbyTarget();
                if (target is Bbang.World.IBbangHint custom) return "E · " + custom.HintName + " " + custom.HintVerb;
                if (target is AbstractInteractable ingredient)
                    return GameManager.Instance != null && !GameManager.Instance.CanFarm
                        ? "날이 저물어 채집할 수 없습니다. 식당으로 돌아가세요."
                        : "E · " + (ingredient.ItemData != null ? ingredient.ItemData.DisplayName : "재료") + " 채집";
                if (target is HuntingWeaponPickup weapon) return "E · " + (weapon.Weapon != null ? weapon.Weapon.DisplayName : "사냥 무기") + " 줍기";
                if (target is Key._01.Scripts.House) return "E · 식당으로 돌아가 영업 준비";
                if (target is Key._01.Scripts.MonsterTaxi.MonsterTaxi taxi) return taxi.InteractionHint;
                if (target is Key._01.Scripts.Animal.HuntingDrop) return "E · 사냥한 고기 챙기기";
                return target != null ? "E · 상호작용" : "";
            }
        }

        private void SetFacingDirection(Vector2 direction) {
            if (interactionCollider == null) return;
            direction.Normalize();
            Transform colliderTransform = interactionCollider.transform;
            colliderTransform.localPosition = direction * interactionDistance;
            colliderTransform.localRotation = Quaternion.FromToRotation(Vector3.right, direction);
        }
    }
}
