using NightTeam._03_RealScripts.ModuleSystem;
using NightTeam._03_RealScripts.Weapon;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NightTeam._03_RealScripts.Player.Module
{
    public class N_AttackHoldModule : MonoBehaviour, N_IModule
    {
        [SerializeField] private bool startWithHammer = true;
        [SerializeField] private GameObject startingWeapon;
        [SerializeField] private bool enableWeaponHotkeys = true;
        private GameObject _holdingWeapon;


        private N_ModuleOwner _owner;
        private Vector3 _aimDirection = Vector3.forward;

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

        private void Update()
        {
            if (!enableWeaponHotkeys || Keyboard.current == null) return;
            if (Keyboard.current.qKey.wasPressedThisFrame || Keyboard.current.numpad0Key.wasPressedThisFrame)
            {
                SelectEmptyHands();
                return;
            }
            if (IsAttacking) return;
            if (Keyboard.current.digit1Key.wasPressedThisFrame) SelectHammer();
            else if (Keyboard.current.digit2Key.wasPressedThisFrame) SelectUppercutBat();
        }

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
            if (startingWeapon != null)
                GetWeapon(startingWeapon);
            else if (startWithHammer)
            {
                _holdingWeapon = new GameObject("Player hammer");
                _holdingWeapon.transform.SetParent(transform, false);
                _holdingWeapon.AddComponent<TestWeapon>().Equip(_owner);
            }
        }

        public bool GetWeapon(GameObject weapon)
        {
            if (weapon == null || !CanEquip) return false;
            DropWeapon();
            _holdingWeapon = Instantiate(weapon, transform);
            _holdingWeapon.transform.localPosition = Vector3.zero;
            foreach (var collider in _holdingWeapon.GetComponentsInChildren<Collider>())
                collider.enabled = false;
            if (_holdingWeapon.TryGetComponent<TestWeapon>(out var hammer)) hammer.Equip(_owner);
            if (_holdingWeapon.TryGetComponent<N_UppercutBat>(out var bat)) bat.Equip(_owner);
            return true;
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
