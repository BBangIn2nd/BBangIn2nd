using DG.Tweening;
using UnityEngine;

namespace Key._01.Scripts.Animal {
    internal class AnimalFleeState : AnimalState {
        public override AnimalStateType StateType => AnimalStateType.Flee;

        private Transform _target;
        private Vector2 _fleeDirection;
        private float _fleeTimer;
        private float _currentFleeSpeed;
        private Tween _fleeTween;

        public AnimalFleeState(Animal animal) : base(animal) {
        }

        public override void Enter(Transform target) {
            _target = target != null ? target : animal.FindPlayer()?.transform;
            UpdateFleeDirection();
            _fleeTimer = Mathf.Max(0.1f, animal.Data.fleeDuration);
            _currentFleeSpeed = Mathf.Max(animal.Data.fleeSpeed, animal.Data.moveSpeed + 0.1f);
            _fleeTween = DOTween.To(() => _currentFleeSpeed, value => _currentFleeSpeed = value, 0f, _fleeTimer)
                .SetEase(Ease.OutCubic);
        }

        public override void Exit() {
            _fleeTween?.Kill();
            _fleeTween = null;
        }

        public override void FixedUpdate() {
            _fleeTimer -= Time.fixedDeltaTime;
            UpdateFleeDirection();
            animal.Move(_fleeDirection, _currentFleeSpeed);

            if (_fleeTimer <= 0f) animal.ChangeToWander();
        }

        private void UpdateFleeDirection() {
            Vector2 away = _target != null
                ? animal.Position - (Vector2)_target.position
                : Random.insideUnitCircle;
            _fleeDirection = away.sqrMagnitude > 0.001f ? away.normalized : Vector2.right;
        }
    }
}
