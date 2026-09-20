using UnityEngine;

namespace Key._01.Scripts.Animal {
    internal class AnimalAttackState : AnimalState {
        public override AnimalStateType StateType => AnimalStateType.Attack;

        private Player.Player _player;
        private float _attackTimer;
        private float _castTimer;
        private bool _isCasting;

        public AnimalAttackState(Animal animal) : base(animal) {
        }

        public override void Enter(Transform target) {
            _player = target != null ? target.GetComponentInParent<Player.Player>() : animal.FindPlayer();
            _attackTimer = 0f;
            CancelCast();
        }

        public override void Exit() {
            CancelCast();
        }

        public override void FixedUpdate() {
            if (_attackTimer > 0f) _attackTimer -= Time.fixedDeltaTime;

            if (_player == null) _player = animal.FindPlayer();
            if (_player == null || _player.HealthCompo.IsDead) {
                CancelCast();
                animal.StopMoving();
                return;
            }

            Vector2 playerPosition = _player.transform.position;
            float distanceSqr = (playerPosition - animal.Position).sqrMagnitude;
            float attackRangeSqr = animal.AttackRange * animal.AttackRange;

            if (_isCasting) {
                animal.StopMoving();
                _castTimer -= Time.fixedDeltaTime;
                if (_castTimer > 0f) return;

                FinishAttack(distanceSqr <= attackRangeSqr);
                return;
            }

            if (_attackTimer > 0f) {
                animal.StopMoving();
                return;
            }

            if (distanceSqr > animal.Data.detectionRange * animal.Data.detectionRange) {
                animal.StopMoving();
                return;
            }

            if (distanceSqr > attackRangeSqr) {
                animal.MoveTowards(playerPosition, animal.Data.chaseSpeed);
                return;
            }

            animal.StopMoving();
            StartCast();
        }

        private void StartCast() {
            _isCasting = true;
            _castTimer = Mathf.Max(0.1f, animal.Data.attackCastTime);
            animal.ShowAttackRangeIndicator();
        }

        private void CancelCast() {
            _isCasting = false;
            _castTimer = 0f;
            animal.HideAttackRangeIndicator();
        }

        private void FinishAttack(bool canDamage) {
            CancelCast();
            if (canDamage)
                _player.HealthCompo.TakeDamage(animal.Data.attackDamage, animal.Position);

            _attackTimer = Mathf.Max(0.1f, animal.Data.attackCooldown);
        }
    }
}
