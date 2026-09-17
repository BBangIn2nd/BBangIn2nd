using System.Collections.Generic;
using DG.Tweening;
using NightTeam._03_RealScripts.Enemy;
using NightTeam._03_RealScripts.ModuleSystem;
using NightTeam._03_RealScripts.Player.Module;
using UnityEngine;

namespace NightTeam._03_RealScripts.Weapon
{
    public class TestWeapon : MonoBehaviour, N_IInteractable, IWeapon
    {
        [SerializeField] private float distance = 2.6f; 
        [SerializeField] private float distanceY = 0.6f; 
        
        [Header("망치")]
        [SerializeField, Min(1f)] private float damage = 35f;
        [SerializeField, Min(0f)] private float knockback = 18f;
        [SerializeField, Min(0.1f)] private float hitRadius = 2.6f;
        [SerializeField, Min(0.1f)] private float reach = 3.2f;
        [SerializeField, Min(0.01f)] private float windupTime = 0.11f;
        [SerializeField, Min(0.01f)] private float slamTime = 0.065f;
        [SerializeField, Min(0f)] private float impactPause = 0.065f;
        [SerializeField, Min(0.01f)] private float recoveryTime = 0.18f;

        private readonly List<Material> _materials = new();
        private Sequence _swing;
        private N_ImpactFeedback _feedback;
        private N_ModuleOwner _owner;
        private bool _isRecovering;
        private float _recoveryProgress;
        private Vector3 _recoveryOffset;
        private Quaternion _recoveryRotation;
        private bool _equipped;
        private Transform _visual;
        private Quaternion _attackRotation;
        private Vector3 _attackGrip;
        private bool _holdGrip;

        public bool CanInteract { get; private set; } = true;
        public bool IsAttacking { get; private set; }

        public void Equip(N_ModuleOwner owner)
        {
            CanInteract = false;
            _equipped = true;
            _owner = owner;
            transform.localScale = Vector3.one;
            transform.localPosition = new Vector3(0f, 0.6f, 0f);
            transform.localRotation = Quaternion.identity;
            foreach (var collider in GetComponentsInChildren<Collider>()) collider.enabled = false;
            CreateHammer();
            _visual = transform.Find("Hammer visual");
            _feedback = GetComponent<N_ImpactFeedback>();
            if (_feedback == null) _feedback = gameObject.AddComponent<N_ImpactFeedback>();
        }

        public void Interact(N_ModuleOwner owner)
        {
            if (!CanInteract) return;
            var holder = owner.GetModule<N_AttackHoldModule>();
            if (holder == null) return;
            if (!holder.GetWeapon(gameObject)) return;
            CanInteract = false;
            Destroy(gameObject);
        }

        public void Attack(N_ModuleOwner owner)
        {
            // 복귀가 끝날 때까지 입력을 버립니다. 입력을 예약하지 않습니다.
            if (!_equipped || IsAttacking || !isActiveAndEnabled || owner == null) return;
            IsAttacking = true;
            Vector3 forward = owner.GetModule<N_AttackHoldModule>().GetAimDirection();
            Vector3 impact = FindGround(owner.transform.position + forward * reach);
            // 상위 축은 조준만 담당합니다. 망치 자체는 로컬 Z만 회전하여 오른쪽 타격면을 바닥에 댑니다.
            transform.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(0f, -90f, 0f);
            Vector3 grip = impact - forward * 2.4f + Vector3.up * 0.94f;
            _attackRotation = transform.rotation;
            _attackGrip = grip;

            _swing = DOTween.Sequence().SetLink(gameObject);
            _swing.Append(transform.DOMove(grip, windupTime).SetEase(Ease.OutQuad));
            _swing.Join(_visual.DOLocalRotate(new Vector3(0f, 0f, 40f), windupTime).SetEase(Ease.OutQuad));
            _swing.AppendCallback(() => _holdGrip = true);
            _swing.Append(_visual.DOLocalRotate(new Vector3(0f, 0f, -90f), slamTime).SetEase(Ease.InCubic));
            _swing.AppendCallback(() => Hit(impact, forward, owner.transform.position));
            _swing.AppendInterval(impactPause);
            _swing.AppendCallback(BeginRecovery);
            _swing.Append(DOTween.To(() => _recoveryProgress, value => _recoveryProgress = value,
                1f, recoveryTime).SetEase(Ease.OutCubic));
            _swing.Join(_visual.DOLocalRotate(Vector3.zero, recoveryTime).SetEase(Ease.OutBack));
            _swing.OnComplete(RestorePose);
        }

        private void LateUpdate()
        {
            if (!IsAttacking) return;
            if (_isRecovering)
            {
                UpdateRecovery();
                return;
            }
            // 이동 입력이 플레이어를 뒤집어도 내려치는 방향과 실제 타격 위치는 유지합니다.
            transform.rotation = _attackRotation;
            if (_holdGrip) transform.position = _attackGrip;
        }

        public void FaceAim(N_ModuleOwner owner, Vector3 direction)
        {
            if (!_equipped || IsAttacking) return;
            transform.position = owner.transform.position + direction * distance + Vector3.up * distanceY;
            transform.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, -90f, 0f);
        }

        private void BeginRecovery()
        {
            _holdGrip = false;
            _isRecovering = true;
            _recoveryProgress = 0f;
            _recoveryOffset = transform.position - _owner.transform.position;
            _recoveryRotation = transform.rotation;
        }

        private void UpdateRecovery()
        {
            if (_owner == null) return;
            Quaternion aim = Quaternion.LookRotation(_owner.GetModule<N_AttackHoldModule>().GetAimDirection());
            Vector3 flatOffset = Vector3.ProjectOnPlane(_recoveryOffset, Vector3.up);
            Quaternion startAim = flatOffset.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(flatOffset) : aim;
            // 현재 조준 위치로 곧장 복귀합니다. 반대편을 조준해도 플레이어 중심을 가로지르지 않습니다.
            Vector3 offset = Quaternion.Slerp(startAim, aim, _recoveryProgress) * Vector3.forward *
                Mathf.Lerp(flatOffset.magnitude, distance, _recoveryProgress);
            offset.y = Mathf.Lerp(_recoveryOffset.y, distanceY, _recoveryProgress);
            transform.position = _owner.transform.position + offset;
            transform.rotation = Quaternion.Slerp(_recoveryRotation,
                aim * Quaternion.Euler(0f, -90f, 0f), _recoveryProgress);
        }

        private void Hit(Vector3 impact, Vector3 forward, Vector3 attackerPosition)
        {
            var victims = new HashSet<N_TroublemakerCombat>();
            bool hitEnemy = false;
            foreach (var collider in Physics.OverlapSphere(impact + Vector3.up, hitRadius, ~0, QueryTriggerInteraction.Ignore))
            {
                var enemy = collider.GetComponentInParent<N_TroublemakerCombat>();
                if (enemy == null || !enemy.CanTakeDamage || !victims.Add(enemy)) continue;
                if (!N_CustomerNavigation.HasClearHit(impact + Vector3.up * 0.7f, enemy.BodyCenter)) continue;
                if (!N_CustomerNavigation.HasClearHit(attackerPosition, enemy.BodyCenter)) continue;
                Vector3 away = Vector3.ProjectOnPlane(enemy.transform.position - attackerPosition, Vector3.up);
                hitEnemy |= enemy.TakeDamage(damage, away.sqrMagnitude > 0.01f ? away.normalized : forward, knockback);
            }
            _feedback.Play(impact, hitEnemy ? 1.25f : 0.45f, hitEnemy ? 0.2f : 0.25f, hitEnemy ? 0.85f : 0.45f);
        }

        private Vector3 FindGround(Vector3 point)
        {
            Vector3 result = point + Vector3.down * 2f;
            float closest = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(point + Vector3.up * 8f, Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!N_CustomerNavigation.IsEnvironment(hit.collider) || hit.normal.y < 0.6f || hit.distance >= closest) continue;
                closest = hit.distance;
                result = hit.point;
            }
            return result;
        }

        private void CreateHammer()
        {
            if (transform.Find("Hammer visual") != null) return;
            if (TryGetComponent<MeshRenderer>(out var original)) original.enabled = false;
            var visual = new GameObject("Hammer visual").transform;
            visual.SetParent(transform, false);
            var wood = CreateMaterial(new Color(0.27f, 0.12f, 0.055f));
            var metal = CreateMaterial(new Color(0.3f, 0.36f, 0.43f));
            var edge = CreateMaterial(new Color(0.75f, 0.81f, 0.86f));
            Part(visual, "Handle", new Vector3(0f, 1.15f, 0f), new Vector3(0.22f, 2.3f, 0.22f), wood);
            Part(visual, "Head", new Vector3(0f, 2.4f, 0f), new Vector3(1.8f, 0.8f, 0.9f), metal);
            Part(visual, "Left face", new Vector3(-0.85f, 2.4f, 0f), new Vector3(0.18f, 0.88f, 0.98f), edge);
            Part(visual, "Right face", new Vector3(0.85f, 2.4f, 0f), new Vector3(0.18f, 0.88f, 0.98f), edge);
        }

        private Material CreateMaterial(Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            material.color = color;
            _materials.Add(material);
            return material;
        }

        private static void Part(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            var collider = part.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
        }

        private void RestorePose()
        {
            IsAttacking = false;
            _holdGrip = false;
            _isRecovering = false;
            if (_visual != null) _visual.localRotation = Quaternion.identity;
            if (_equipped && _owner != null)
                FaceAim(_owner, _owner.GetModule<N_AttackHoldModule>().GetAimDirection());
            _swing = null;
        }

        private void OnDisable()
        {
            _swing?.Kill();
            RestorePose();
        }

        private void OnDestroy()
        {
            foreach (var material in _materials) if (material != null) Destroy(material);
        }
    }
}
