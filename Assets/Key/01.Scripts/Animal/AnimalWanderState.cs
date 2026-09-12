using UnityEngine;

namespace Key._01.Scripts.Animal {
    internal class AnimalWanderState : AnimalState {
        public override AnimalStateType StateType => AnimalStateType.Wander;

        private Vector2 _wanderCenter;
        private Vector2 _wanderTarget;
        private float _wanderTimer;

        public AnimalWanderState(Animal animal) : base(animal) {
        }

        public override void Enter(Transform target) {
            _wanderCenter = animal.Position;
            ChooseWanderTarget();
        }

        public override void FixedUpdate() {
            _wanderTimer -= Time.fixedDeltaTime;
            if (_wanderTimer <= 0f || (animal.Position - _wanderTarget).sqrMagnitude <= 0.01f)
                ChooseWanderTarget();

            animal.MoveTowards(_wanderTarget, animal.Data.moveSpeed);
        }

        private void ChooseWanderTarget() {
            _wanderTarget = _wanderCenter + Random.insideUnitCircle * animal.Data.moveDistance;
            _wanderTimer = Mathf.Max(0.1f, animal.Data.wanderInterval);
        }
    }
}
