using UnityEngine;

namespace Key._01.Scripts.Plant {
    internal class PlantAttackState : PlantState {
        public override PlantStateType StateType => PlantStateType.Attack;

        private Player.Player _player;
        private float _attackTimer;
        private float _castTimer;
        private bool _isCasting;

        public PlantAttackState(Plant plant) : base(plant) {
        }

        public override void Enter() {
            _player = plant.FindPlayer();
            _attackTimer = 0f;
            CancelCast();
        }

        public override void Exit() {
            CancelCast();
        }

        public override void FixedUpdate() {
            if (_attackTimer > 0f) _attackTimer -= Time.fixedDeltaTime;

            if (_player == null) _player = plant.FindPlayer();
            if (_player == null || _player.HealthCompo.IsDead) {
                CancelCast();
                return;
            }

            float distanceSqr = ((Vector2)_player.transform.position - plant.Position).sqrMagnitude;
            float attackRangeSqr = plant.AttackRange * plant.AttackRange;

            if (_isCasting) {
                _castTimer -= Time.fixedDeltaTime;
                if (_castTimer > 0f) return;

                FinishAttack(distanceSqr <= attackRangeSqr);
                return;
            }

            if (distanceSqr > attackRangeSqr || _attackTimer > 0f) return;

            StartCast();
        }

        private void StartCast() {
            _isCasting = true;
            _castTimer = Mathf.Max(0.1f, plant.Data.attackCastTime);
            plant.ShowAttackRangeIndicator();
        }

        private void CancelCast() {
            _isCasting = false;
            _castTimer = 0f;
            plant.HideAttackRangeIndicator();
        }

        private void FinishAttack(bool canDamage) {
            CancelCast();
            if (canDamage)
                _player.HealthCompo.TakeDamage(plant.Data.attackDamage, plant.Position);

            _attackTimer = Mathf.Max(0.1f, plant.Data.attackCooldown);
        }
    }
}
