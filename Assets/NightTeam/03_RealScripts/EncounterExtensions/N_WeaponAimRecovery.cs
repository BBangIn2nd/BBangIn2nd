using DG.Tweening;
using NightTeam._03_RealScripts.ModuleSystem;
using NightTeam._03_RealScripts.Player.Module;
using UnityEngine;

namespace NightTeam._03_RealScripts.Weapon
{
    // 망치, 배트, 환불 스윙이 같은 복귀 경로를 사용합니다.
    public sealed class N_WeaponAimRecovery
    {
        private readonly Transform _weapon;
        private readonly N_ModuleOwner _owner;
        private readonly N_AttackHoldModule _holder;
        private readonly Quaternion _idleRotation;
        private Vector3 _startOffset;
        private Quaternion _positionAim;
        private Quaternion _rotation;
        private float _progress;
        private float _appliedProgress;
        private Quaternion _followAim;
        private bool _hasFollowAim;
        private int _followFrame = -1;

        public bool IsRecovering { get; private set; }

        public N_WeaponAimRecovery(Transform weapon, N_ModuleOwner owner, Quaternion idleRotation)
        {
            _weapon = weapon;
            _owner = owner;
            _holder = owner.GetModule<N_AttackHoldModule>();
            _idleRotation = idleRotation;
        }

        public void AppendTo(Sequence sequence, float duration)
        {
            sequence.AppendCallback(() =>
            {
                IsRecovering = true;
                _progress = _appliedProgress = 0f;
                _startOffset = _weapon.position - _owner.transform.position;
                Vector3 flat = Vector3.ProjectOnPlane(_startOffset, Vector3.up);
                _positionAim = Quaternion.LookRotation(flat.sqrMagnitude > 0.0001f ? flat : _holder.GetAimDirection());
                _rotation = _weapon.rotation;
            });
            sequence.Append(DOTween.To(() => _progress, value => _progress = value,
                1f, duration).SetEase(Ease.OutCubic));
        }

        public void Tick()
        {
            if (!IsRecovering || _owner == null || _weapon == null) return;
            Quaternion target = FollowAim(_holder.GetAimDirection());
            Vector3 direction = target * Vector3.forward;
            Vector3 targetOffset = _holder.GetWeaponOrbitPosition(direction) - _owner.transform.position;
            Vector3 flatTarget = Vector3.ProjectOnPlane(targetOffset, Vector3.up);
            Quaternion positionTarget = flatTarget.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(flatTarget) : _positionAim;
            // 이전 프레임부터 남은 복귀량만 보간하므로, 마우스가 반대편을 지나도 경로가 뒤집히지 않습니다.
            float blend = Mathf.Clamp01((_progress - _appliedProgress) / Mathf.Max(0.0001f, 1f - _appliedProgress));
            _positionAim = Quaternion.Slerp(_positionAim, positionTarget, blend);
            _rotation = Quaternion.Slerp(_rotation, target * _idleRotation, blend);
            _appliedProgress = _progress;
            float radius = Mathf.Lerp(Vector3.ProjectOnPlane(_startOffset, Vector3.up).magnitude, flatTarget.magnitude, _progress);
            Vector3 offset = _positionAim * Vector3.forward * radius;
            offset.y = Mathf.Lerp(_startOffset.y, targetOffset.y, _progress);
            _weapon.SetPositionAndRotation(_owner.transform.position + offset, _rotation);
        }

        public void RestoreAim()
        {
            if (IsRecovering)
            {
                // 복귀 도중에도 조준 목표가 움직일 수 있으므로, 마지막으로 그린 각도에서 따라가기를 잇습니다.
                // 완료 프레임에 목표 각도로 강제 이동하면 짧은 환불 스윙에서 위치가 튑니다.
                _followAim = _positionAim;
                _hasFollowAim = true;
                _followFrame = Time.frameCount;
            }
            IsRecovering = false;
            if (_owner == null || _weapon == null) return;
            ApplyAim(_holder.GetAimDirection());
        }

        public void ApplyAim(Vector3 direction)
        {
            if (_owner == null || _weapon == null || _holder == null) return;
            Quaternion aim = FollowAim(direction);
            _weapon.SetPositionAndRotation(_holder.GetWeaponOrbitPosition(aim * Vector3.forward),
                aim * _idleRotation);
        }

        private Quaternion FollowAim(Vector3 direction)
        {
            Quaternion target = Quaternion.LookRotation(direction);
            float followTime = _holder.WeaponFollowTime;
            if (!_hasFollowAim || followTime <= 0f)
            {
                _followAim = target;
                _hasFollowAim = true;
            }
            else if (_followFrame != Time.frameCount)
            {
                // 위치를 직선 보간하지 않고 원 위의 각도를 보간하여 플레이어를 가로지르지 않습니다.
                // 프레임 속도와 무관하게 followTime 안에 새 방향을 약 95% 따라잡습니다.
                float blend = 1f - Mathf.Exp(-3f * Time.deltaTime / followTime);
                _followAim = Quaternion.Slerp(_followAim, target, blend);
            }
            _followFrame = Time.frameCount;
            return _followAim;
        }
    }
}
