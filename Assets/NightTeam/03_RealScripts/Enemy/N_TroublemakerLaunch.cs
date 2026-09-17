using NightTeam._03_RealScripts.Weapon;
using UnityEngine;

namespace NightTeam._03_RealScripts.Enemy
{
    // 현재 손님은 뼈대가 없는 스프라이트/도형이므로 몸 전체를 물리로 회전시킵니다.
    public class N_TroublemakerLaunch : MonoBehaviour
    {
        private N_TroublemakerCombat _combat;
        private Rigidbody _body;
        private N_ImpactFeedback _feedback;
        private Quaternion _uprightRotation;
        private Vector3 _fallbackPosition;
        private Vector3 _contactFoot;
        private float _startedAt;
        private float _lastFloorContact = -100f;
        private float _lastImpact = -100f;
        private bool _bounced;

        public bool IsFlying { get; private set; }

        public void Launch(N_TroublemakerCombat combat, Vector3 velocity, Vector3 fallbackPosition)
        {
            _combat = combat;
            if (!IsFlying)
            {
                _uprightRotation = transform.rotation;
                _fallbackPosition = fallbackPosition;
            }
            _body = GetComponent<Rigidbody>();
            if (_body == null) _body = gameObject.AddComponent<Rigidbody>();
            _feedback = GetComponent<N_ImpactFeedback>();
            if (_feedback == null) _feedback = gameObject.AddComponent<N_ImpactFeedback>();
            _body.isKinematic = false;
            _body.useGravity = true;
            _body.constraints = RigidbodyConstraints.None;
            _body.linearDamping = 0.12f;
            _body.angularDamping = 0.15f;
            _body.maxAngularVelocity = 20f;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _body.linearVelocity = velocity;
            Vector3 direction = Vector3.ProjectOnPlane(velocity, Vector3.up).normalized;
            _body.angularVelocity = Vector3.Cross(Vector3.up, direction) * 11f + Vector3.up * 2f;
            _body.WakeUp();
            IsFlying = true;
            _startedAt = Time.time;
            _lastFloorContact = -100f;
            _bounced = false;
        }

        public void Push(Vector3 velocity)
        {
            if (IsFlying) _body.AddForce(velocity, ForceMode.VelocityChange);
        }

        private void FixedUpdate()
        {
            if (!IsFlying) return;
            // 높이 뜨되 오래 떠 있지 않게, 추가 중력으로 빠르게 떨어뜨립니다.
            _body.AddForce(Physics.gravity * 1.2f, ForceMode.Acceleration);
            float elapsed = Time.time - _startedAt;
            bool landed = elapsed > 0.65f && Time.time - _lastFloorContact < 0.12f &&
                          Mathf.Abs(_body.linearVelocity.y) < 1.2f && _body.linearVelocity.sqrMagnitude < 16f;
            bool timedOut = elapsed > (_combat.IsDead ? 1.2f : 3f) || transform.position.y < _fallbackPosition.y - 20f;
            if (landed || timedOut) Finish(landed);
        }

        private void OnCollisionEnter(Collision collision) => Contact(collision, true);
        private void OnCollisionStay(Collision collision) => Contact(collision, false);

        private void Contact(Collision collision, bool entering)
        {
            if (!IsFlying || !N_CustomerNavigation.IsEnvironment(collision.collider)) return;
            for (int i = 0; i < collision.contactCount; i++)
            {
                ContactPoint contact = collision.GetContact(i);
                if (contact.normal.y < 0.55f) continue;
                _contactFoot = new Vector3(_body.worldCenterOfMass.x, contact.point.y, _body.worldCenterOfMass.z);
                _lastFloorContact = Time.time;
                if (!_bounced && Time.time - _startedAt > 0.18f)
                {
                    _bounced = true;
                    _body.AddForce(Vector3.up * 2.8f, ForceMode.VelocityChange);
                    _feedback.Play(contact.point, 0.35f, 0.18f, 0.4f);
                    _lastImpact = Time.time;
                }
                return;
            }
            if (entering && collision.relativeVelocity.sqrMagnitude > 9f && Time.time - _lastImpact > 0.25f)
            {
                _lastImpact = Time.time;
                _feedback.Play(transform.position, 0.25f, 0.14f, 0.3f, showEffects: false);
            }
        }

        private void Finish(bool landed)
        {
            StopPhysics();
            IsFlying = false;
            transform.rotation = _uprightRotation;
            _combat.ResumeAfterLaunch(landed ? _contactFoot : _fallbackPosition, _fallbackPosition, landed);
        }

        private void StopPhysics()
        {
            if (_body == null) return;
            if (!_body.isKinematic)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }
            _body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            _body.isKinematic = true;
            _body.useGravity = false;
        }

        private void OnDisable()
        {
            if (!IsFlying) return;
            StopPhysics();
            IsFlying = false;
            transform.SetPositionAndRotation(_fallbackPosition, _uprightRotation);
        }
    }
}
