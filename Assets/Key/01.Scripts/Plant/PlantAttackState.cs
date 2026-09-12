using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.Plant {
    internal class PlantAttackState : PlantState {
        public override PlantStateType StateType => PlantStateType.Attack;

        private Player.Player _player;
        private float _attackTimer;

        public PlantAttackState(Plant plant) : base(plant) {
        }

        public override void Enter() {
            _player = plant.FindPlayer();
            _attackTimer = 0f;
        }

        public override void FixedUpdate() {
            if (_attackTimer > 0f) _attackTimer -= Time.fixedDeltaTime;

            if (_player == null) _player = plant.FindPlayer();
            if (_player == null || _player.HealthCompo.IsDead) return;

            float distanceSqr = ((Vector2)_player.transform.position - plant.Position).sqrMagnitude;
            if (distanceSqr > plant.Data.attackRange * plant.Data.attackRange || _attackTimer > 0f) return;

            _player.HealthCompo.TakeDamage(plant.Data.attackDamage, plant.Position);
            _attackTimer = Mathf.Max(0.1f, plant.Data.attackCooldown);
        }
    }
}
