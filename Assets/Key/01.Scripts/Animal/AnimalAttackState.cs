using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.Animal {
    internal class AnimalAttackState : AnimalState {
        public override AnimalStateType StateType => AnimalStateType.Attack;

        private Player.Player _player;
        private float _attackTimer;

        public AnimalAttackState(Animal animal) : base(animal) {
        }

        public override void Enter(Transform target) {
            _player = target != null ? target.GetComponentInParent<Player.Player>() : animal.FindPlayer();
            _attackTimer = 0f;
        }

        public override void FixedUpdate() {
            if (_attackTimer > 0f) _attackTimer -= Time.fixedDeltaTime;

            if (_player == null) _player = animal.FindPlayer();
            if (_player == null || _player.HealthCompo.IsDead) {
                animal.StopMoving();
                return;
            }

            Vector2 playerPosition = _player.transform.position;
            float distanceSqr = (playerPosition - animal.Position).sqrMagnitude;
            if (distanceSqr > animal.Data.detectionRange * animal.Data.detectionRange) {
                animal.StopMoving();
                return;
            }

            if (distanceSqr > animal.Data.attackRange * animal.Data.attackRange) {
                animal.MoveTowards(playerPosition, animal.Data.chaseSpeed);
                return;
            }

            animal.StopMoving();
            if (_attackTimer > 0f) return;

            _player.HealthCompo.TakeDamage(animal.Data.attackDamage, animal.Position);
            _attackTimer = Mathf.Max(0.1f, animal.Data.attackCooldown);
        }
    }
}
