using System.Collections.Generic;
using DG.Tweening;
using NightTeam._03_RealScripts.Enemy;
using NightTeam._03_RealScripts.ModuleSystem;
using NightTeam._03_RealScripts.Player.Module;
using UnityEngine;

namespace NightTeam._03_RealScripts.Weapon
{
    public class N_UppercutBat : MonoBehaviour, IWeapon, N_IInteractable
    {
        [SerializeField] private float distance = 1f;
        [SerializeField] private float distanceY = 0.55f;

        private int _test = 0;
        
        private const float SwingHeight = -0.4f;
        [Header("가로 휘두르기")]
        [SerializeField, Min(1f)] private float damage = 45f;
        [SerializeField, Min(0f)] private float launchForwardSpeed = 18f;
        [SerializeField, Min(0f)] private float launchUpSpeed = 7f;
        [SerializeField, Min(0.1f)] private float reach = 3.6f;
        [SerializeField, Min(0.1f)] private float hitRadius = 1.8f;
        [SerializeField, Min(0.01f)] private float windupTime = 0.12f;
        [SerializeField, Min(0.01f)] private float swingTime = 0.12f;
        [SerializeField, Min(0f)] private float impactPause = 0.045f;
        [SerializeField, Min(0.01f)] private float recoveryTime = 0.2f;

        private readonly List<Material> _materials = new();
        private N_ImpactFeedback _feedback;
        private TrailRenderer _trail;
        private Sequence _swing;
        private N_ModuleOwner _owner;
        private bool _isRecovering;
        private float _recoveryProgress;
        private Vector3 _recoveryOffset;
        private Quaternion _recoveryRotation;
        private Quaternion _restRotation;
        private bool _equipped;

        public bool CanInteract { get; private set; } = true;
        public bool IsAttacking { get; private set; }

        public void Equip(N_ModuleOwner owner)
        {
            CanInteract = false;
            _equipped = true;
            _owner = owner;
            transform.localScale = Vector3.one;
            transform.localPosition = new Vector3(0f, 0.55f, 0f);
            transform.localRotation = Quaternion.Euler(-30f, 0f, -12f);
            _restRotation = transform.localRotation;
            foreach (var collider in GetComponentsInChildren<Collider>()) collider.enabled = false;
            CreateBat();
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
            if (!_equipped || IsAttacking || !isActiveAndEnabled || owner == null) return;
            IsAttacking = true;
            Vector3 forward = owner.GetModule<N_AttackHoldModule>().GetAimDirection();
            Quaternion aim = Quaternion.LookRotation(forward);
            Vector3 grip = owner.transform.position + forward * 0.9f;
            _trail.Clear();
            _swing = DOTween.Sequence().SetLink(gameObject);
            // 높이를 유지한 채 좌 -> 정면 -> 우로 휘두릅니다.
            _swing.Append(transform.DOMove(grip + Vector3.up * SwingHeight, windupTime).SetEase(Ease.OutQuad));
            _swing.Join(transform.DORotateQuaternion(HorizontalPose(aim, -85f), windupTime));
            _swing.AppendCallback(() => _trail.emitting = true);
            _swing.Append(transform.DORotateQuaternion(HorizontalPose(aim, 0f), swingTime * 0.5f).SetEase(Ease.InQuad));
            _swing.AppendCallback(() => Strike(owner.transform.position, forward));
            _swing.AppendInterval(impactPause);
            _swing.Append(transform.DORotateQuaternion(HorizontalPose(aim, 85f), swingTime * 0.5f).SetEase(Ease.OutCubic));
            _swing.AppendCallback(() => _trail.emitting = false);
            AppendRecovery(recoveryTime);
            _swing.OnComplete(RestorePose);
        }

        public void FaceAim(N_ModuleOwner owner, Vector3 direction)
        {
            if (!_equipped || IsAttacking) return;
            transform.position = owner.transform.position + direction * distance + Vector3.up * distanceY;
            transform.rotation = Quaternion.LookRotation(direction) * _restRotation;
        }

        private void AppendRecovery(float duration)
        {
            _swing.AppendCallback(() =>
            {
                _isRecovering = true;
                _recoveryProgress = 0f;
                _recoveryOffset = transform.position - _owner.transform.position;
                _recoveryRotation = transform.rotation;
            });
            _swing.Append(DOTween.To(() => _recoveryProgress, value => _recoveryProgress = value,
                1f, duration).SetEase(Ease.OutCubic));
        }

        private void LateUpdate()
        {
            if (!_isRecovering || _owner == null) return;
            Quaternion aim = Quaternion.LookRotation(_owner.GetModule<N_AttackHoldModule>().GetAimDirection());
            Vector3 flatOffset = Vector3.ProjectOnPlane(_recoveryOffset, Vector3.up);
            Quaternion startAim = flatOffset.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(flatOffset) : aim;
            // 이동 중에도 현재 마우스 방향의 대기 자세로 복귀하며, 중심을 거치는 경로를 만들지 않습니다.
            Vector3 offset = Quaternion.Slerp(startAim, aim, _recoveryProgress) * Vector3.forward *
                Mathf.Lerp(flatOffset.magnitude, distance, _recoveryProgress);
            offset.y = Mathf.Lerp(_recoveryOffset.y, distanceY, _recoveryProgress);
            transform.position = _owner.transform.position + offset;
            transform.rotation = Quaternion.Slerp(_recoveryRotation, aim * _restRotation, _recoveryProgress);
        }

        private static Quaternion HorizontalPose(Quaternion aim, float yaw) =>
            aim * Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);

        // 환불 전투는 클릭 순간의 타이밍으로 판정하고, 짧은 가로 스윙을 보여줍니다.
        public bool PlayReturnSwing(N_ModuleOwner owner, Vector3 direction)
        {
            if (!_equipped || IsAttacking || !isActiveAndEnabled || owner == null) return false;
            IsAttacking = true;
            Quaternion aim = Quaternion.LookRotation(Vector3.ProjectOnPlane(direction, Vector3.up).normalized);
            transform.position = owner.transform.position + aim * Vector3.forward * 0.7f + Vector3.up * 0.5f;
            transform.rotation = HorizontalPose(aim, -80f);
            _trail.Clear();
            _trail.emitting = true;
            _swing = DOTween.Sequence().SetLink(gameObject);
            _swing.Append(transform.DORotateQuaternion(HorizontalPose(aim, 85f), 0.12f).SetEase(Ease.OutQuad));
            _swing.AppendCallback(() => _trail.emitting = false);
            AppendRecovery(0.1f);
            _swing.OnComplete(RestorePose);
            return true;
        }

        private void Strike(Vector3 attacker, Vector3 forward)
        {
            var victims = new HashSet<N_TroublemakerCombat>();
            Vector3 low = attacker + Vector3.up * SwingHeight;
            Vector3 high = attacker + forward * reach + Vector3.up * SwingHeight;
            Vector3 impact = attacker + forward * 2.7f;
            bool hitEnemy = false;
            foreach (var collider in Physics.OverlapCapsule(low, high, hitRadius, ~0, QueryTriggerInteraction.Ignore))
            {
                var enemy = collider.GetComponentInParent<N_TroublemakerCombat>();
                if (enemy == null || !enemy.CanTakeDamage || !victims.Add(enemy)) continue;
                Vector3 delta = Vector3.ProjectOnPlane(enemy.BodyCenter - attacker, Vector3.up);
                if (delta.sqrMagnitude > 0.25f && Vector3.Dot(delta.normalized, forward) < -0.15f) continue;
                if (!N_CustomerNavigation.HasClearHit(attacker, enemy.BodyCenter)) continue;
                impact = enemy.BodyCenter;
                hitEnemy |= enemy.TakeLaunchDamage(damage, delta.sqrMagnitude > 0.01f ? delta.normalized : forward,
                    launchForwardSpeed, launchUpSpeed);
            }
            _feedback.Play(impact, hitEnemy ? 1.3f : 0.2f, 0.18f, hitEnemy ? 0.9f : 0.2f, showEffects: hitEnemy);
        }

        private void CreateBat()
        {
            if (transform.Find("Bat visual") != null) return;
            if (TryGetComponent<MeshRenderer>(out var original)) original.enabled = false;
            var visual = new GameObject("Bat visual").transform;
            visual.SetParent(transform, false);
            var grip = Material(new Color(0.09f, 0.1f, 0.12f));
            var steel = Material(new Color(0.66f, 0.72f, 0.8f));
            var band = Material(new Color(0.85f, 0.31f, 0.08f));
            Part(visual, "Grip", PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 0f), new Vector3(0.22f, 0.45f, 0.22f), grip);
            Part(visual, "Knob", PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.38f, 0.08f, 0.38f), band);
            Part(visual, "Barrel", PrimitiveType.Capsule, new Vector3(0f, 1.9f, 0f), new Vector3(0.54f, 1.12f, 0.54f), steel);
            Part(visual, "Band", PrimitiveType.Cylinder, new Vector3(0f, 1.25f, 0f), new Vector3(0.56f, 0.1f, 0.56f), band);
            var tip = new GameObject("Bat swing trail");
            tip.transform.SetParent(visual, false);
            tip.transform.localPosition = Vector3.up * 2.8f;
            _trail = tip.AddComponent<TrailRenderer>();
            var trailMaterial = new Material(Shader.Find("Sprites/Default"));
            _materials.Add(trailMaterial);
            _trail.sharedMaterial = trailMaterial;
            _trail.time = 0.15f;
            _trail.minVertexDistance = 0.04f;
            _trail.startWidth = 0.4f;
            _trail.endWidth = 0.02f;
            _trail.startColor = new Color(0.22f, 0.14f, 0.04f, 0.9f);
            _trail.endColor = new Color(1f, 0.8f, 0.35f, 0f);
            _trail.emitting = false;
        }

        private Material Material(Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            material.color = color;
            _materials.Add(material);
            return material;
        }

        private static void Part(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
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
            if (_trail != null) { _trail.emitting = false; _trail.Clear(); }
            IsAttacking = false;
            _isRecovering = false;
            if (_equipped && _owner != null)
                FaceAim(_owner, _owner.GetModule<N_AttackHoldModule>().GetAimDirection());
            _swing = null;
        }

        private void OnDisable() { _swing?.Kill(); RestorePose(); }

        private void OnDestroy()
        {
            foreach (var material in _materials) if (material != null) Destroy(material);
        }
    }
}
