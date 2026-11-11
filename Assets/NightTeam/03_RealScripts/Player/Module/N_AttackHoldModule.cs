using NightTeam._03_RealScripts.ModuleSystem;
using NightTeam._03_RealScripts.Weapon;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NightTeam._03_RealScripts.Player.Module
{
    public class N_AttackHoldModule : MonoBehaviour, N_IModule
    {
        [Header("마우스 방향 무기 공전")]
        [Tooltip("플레이어 중심에서 무기 손잡이까지의 수평 거리입니다. 자식 오브젝트의 Position과 무관합니다.")]
        [SerializeField, Min(0.1f)] private float weaponOrbitRadius = 3.2f;
        [Tooltip("플레이어 중심을 기준으로 한 무기 손잡이의 높이입니다.")]
        [SerializeField] private float weaponOrbitHeight = 0.6f;
        [Tooltip("커서 방향을 약 95% 따라잡는 시간입니다. 0이면 즉시 이동하며, 공격 입력에는 지연을 주지 않습니다.")]
        [SerializeField, Range(0f, 0.2f)] private float weaponFollowTime = 0.08f;

        public float WeaponFollowTime => Mathf.Max(0f, weaponFollowTime);

        private GameObject _holdingWeapon;


        private N_ModuleOwner _owner;
        private Vector3 _aimDirection = Vector3.forward;

        public Vector3 GetWeaponOrbitPosition(Vector3 direction)
        {
            Vector3 flatDirection = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (flatDirection.sqrMagnitude < 0.0001f) flatDirection = _aimDirection;
            // 플레이어의 회전이나 장착 모듈의 로컬 위치 대신 월드 공간의 마우스 방향을 사용합니다.
            return _owner.transform.position + flatDirection.normalized * Mathf.Max(0.1f, weaponOrbitRadius)
                + Vector3.up * weaponOrbitHeight;
        }

        public bool CanEquip => _owner != null && !IsAttacking &&
            !(_owner.GetModule<N_InteractModule>()?.HasShellGame ?? false) &&
            !(_owner.GetModule<N_HoldModule>()?.HasCargo ?? false) &&
            (_owner.GetComponent<N_PlayerCombat>()?.CanAct ?? true);

        public Vector3 AimOrigin
        {
            get
            {
                Vector3 origin = _owner.transform.position;
                if (_owner.TryGetComponent<CharacterController>(out var body)) origin.y = body.bounds.min.y;
                return origin;
            }
        }

        public Vector3 GetAimDirection()
        {
            if (Mouse.current != null && Camera.main != null)
                UpdateAim(Mouse.current.position.ReadValue(), Camera.main);
            return _aimDirection;
        }

        public Vector3 UpdateAim(Vector2 screenPosition, Camera camera)
        {
            if (_owner == null || camera == null) return _aimDirection;
            var floor = new Plane(Vector3.up, AimOrigin);
            Ray ray = camera.ScreenPointToRay(screenPosition);
            if (floor.Raycast(ray, out float distance))
            {
                Vector3 direction = Vector3.ProjectOnPlane(ray.GetPoint(distance) - AimOrigin, Vector3.up);
                if (direction.sqrMagnitude > 0.04f) _aimDirection = direction.normalized;
            }
            return _aimDirection;
        }

        private void LateUpdate()
        {
            if (_holdingWeapon == null || IsAttacking) return;
            Vector3 direction = GetAimDirection();
            if (_holdingWeapon.TryGetComponent<TestWeapon>(out var hammer)) hammer.FaceAim(_owner, direction);
            if (_holdingWeapon.TryGetComponent<N_UppercutBat>(out var bat)) bat.FaceAim(_owner, direction);
        }

        public bool IsHolding => _holdingWeapon != null;
        public bool IsAttacking => _holdingWeapon != null &&
            ((_holdingWeapon.TryGetComponent<TestWeapon>(out var hammer) && hammer.IsAttacking) ||
             (_holdingWeapon.TryGetComponent<N_UppercutBat>(out var bat) && bat.IsAttacking));

        public void SelectEmptyHands() => DropWeapon();

        public void SelectHammer()
        {
            if (!CanEquip || (_holdingWeapon != null && _holdingWeapon.GetComponent<TestWeapon>() != null)) return;
            DropWeapon();
            _holdingWeapon = new GameObject("Player hammer");
            _holdingWeapon.transform.SetParent(transform, false);
            _holdingWeapon.AddComponent<TestWeapon>().Equip(_owner);
        }

        public void SelectUppercutBat()
        {
            if (!CanEquip || (_holdingWeapon != null && _holdingWeapon.GetComponent<N_UppercutBat>() != null)) return;
            DropWeapon();
            _holdingWeapon = new GameObject("Player horizontal bat");
            _holdingWeapon.transform.SetParent(transform, false);
            _holdingWeapon.AddComponent<N_UppercutBat>().Equip(_owner);
        }

        public void Initialize(N_ModuleOwner owner)
        {
            _owner = owner;
            _aimDirection = Vector3.ProjectOnPlane(owner.transform.forward, Vector3.up).normalized;
            DropWeapon();
        }

        public void TryAttack()
        {
            if (_holdingWeapon == null || !(_owner.GetComponent<N_PlayerCombat>()?.CanAct ?? true)) return;

            _holdingWeapon.GetComponent<IWeapon>()?.Attack(_owner);
        }

        private void DropWeapon()
        {
            // 무기 내려놓는거 만들기

            if (_holdingWeapon != null) _holdingWeapon.SetActive(false);
            Destroy(_holdingWeapon);
            _holdingWeapon =  null;
        }
    }
}
