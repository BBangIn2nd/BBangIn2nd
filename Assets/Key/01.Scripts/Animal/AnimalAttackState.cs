using UnityEngine;

namespace Key._01.Scripts.Animal {
    /// <summary>
    /// 밤의 사나운 짐승: 다가와서 잠깐 몸을 웅크렸다가(예고) 일직선으로 돌진합니다.
    /// 부딪히면 체력이 깎이고 뒤로 밀려나며, 가방에서 재료 하나가 튀어나와 바닥에 떨어집니다(다시 주울 수 있음).
    /// 돌진 방향은 웅크릴 때 정해지므로 옆으로 비키면 피할 수 있습니다.
    /// </summary>
    internal class AnimalAttackState : AnimalState {
        public override AnimalStateType StateType => AnimalStateType.Attack;

        private enum Phase { Approach, WindUp, Charge, Recover }

        private Player.Player _player;
        private Phase _phase;
        private float _timer;
        private Vector2 _chargeDir, _chargeFrom;
        private bool _hitThisCharge;

        private const float ChargeRange = 2.8f;
        private const float WindUpTime = .6f;
        private const float ChargeDistance = 3.6f;
        private const float RecoverTime = 1.1f;

        public AnimalAttackState(Animal animal) : base(animal) {
        }

        public override void Enter(Transform target) {
            _player = target != null ? target.GetComponentInParent<Player.Player>() : animal.FindPlayer();
            _phase = Phase.Approach;
            _timer = 0f;
            animal.HideAttackRangeIndicator();
        }

        public override void Exit() {
            animal.HideAttackRangeIndicator();
            animal.SetVisualOffset(Vector2.zero);
        }

        public override void FixedUpdate() {
            float dt = Time.fixedDeltaTime;
            if (_player == null) _player = animal.FindPlayer();
            if (_player == null || _player.HealthCompo.IsDead) {
                animal.StopMoving();
                return;
            }
            Vector2 playerPosition = _player.transform.position;
            Vector2 toPlayer = playerPosition - animal.Position;
            float distance = toPlayer.magnitude;
            var night = Bbang.World.BbangNightfall.Instance;
            // 등불 켜진 안전지대 안으로는 쫓아오지 않습니다.
            bool playerSafe = night != null && night.PlayerSafe;

            switch (_phase) {
                case Phase.Approach:
                    if (playerSafe || !animal.Data.relentlessChase && distance > animal.Data.detectionRange * 1.6f) {
                        animal.StopMoving();
                        return;
                    }
                    if (distance <= ChargeRange) {
                        _phase = Phase.WindUp;
                        _timer = WindUpTime;
                        _chargeDir = toPlayer.sqrMagnitude > .001f ? toPlayer.normalized : Vector2.right;
                        animal.StopMoving();
                        animal.ShowAttackRangeIndicator();
                        Bbang.FX.BbangWorldFx.FloatText(animal.transform.position + Vector3.up * 1.1f, "!", true);
                        Bbang.FX.BbangSfx.Play("growl", .8f, Random.Range(.9f, 1.1f));
                        return;
                    }
                    animal.MoveTowards(playerPosition, animal.Data.chaseSpeed);
                    return;
                case Phase.WindUp:
                    _timer -= dt;
                    animal.StopMoving();
                    // 웅크리며 부르르 떱니다(예고).
                    animal.SetVisualOffset(new Vector2(Mathf.Sin(Time.time * 70f) * .05f, 0f) - _chargeDir * .08f * (1f - _timer / WindUpTime));
                    // 웅크리는 동안 조준을 조금 따라갑니다(마지막 순간엔 고정).
                    if (_timer > WindUpTime * .35f && toPlayer.sqrMagnitude > .001f)
                        _chargeDir = Vector2.Lerp(_chargeDir, toPlayer.normalized, dt * 4f).normalized;
                    if (_timer <= 0f) {
                        _phase = Phase.Charge;
                        _chargeFrom = animal.Position;
                        _hitThisCharge = false;
                        animal.SetVisualOffset(Vector2.zero);
                        animal.HideAttackRangeIndicator();
                        Bbang.FX.BbangSfx.Play("whoosh", .7f, 1.4f);
                    }
                    return;
                case Phase.Charge: {
                    float speed = Mathf.Max(7f, animal.Data.chaseSpeed * 2.8f);
                    animal.Move(_chargeDir, speed);
                    if (!_hitThisCharge && distance < .85f && !playerSafe) {
                        _hitThisCharge = true;
                        HitPlayer();
                    }
                    if ((animal.Position - _chargeFrom).magnitude >= ChargeDistance || _hitThisCharge) {
                        _phase = Phase.Recover;
                        _timer = RecoverTime;
                        animal.StopMoving();
                    }
                    return;
                }
                case Phase.Recover:
                    _timer -= dt;
                    animal.StopMoving();
                    if (_timer <= 0f) _phase = Phase.Approach;
                    return;
            }
        }

        private void HitPlayer() {
            var health = _player.HealthCompo;
            if (health == null || health.IsDead || health.IsInvincible) return;
            health.TakeDamage(animal.Data.attackDamage, animal.Position);
            Bbang.FX.BbangSfx.Play("hit", 1f, .6f);
            Bbang.FX.BbangWorldFx.Burst(_player.transform.position + Vector3.up * .4f, 10);
            // 들이받힌 충격으로 가방에서 재료 하나가 튀어나옵니다.
            var inventory = _player.InventoryCompo;
            if (inventory == null || inventory.InventoryDict.Count == 0) {
                GameFlowHUD.Instance?.Toast("사나운 짐승에게 들이받혔어요! 등불(F)로 쫓거나 식당으로 피하세요.", "warning", true);
                return;
            }
            var items = new System.Collections.Generic.List<Item.ItemSO>(inventory.InventoryDict.Keys);
            var lost = items[Random.Range(0, items.Count)];
            if (!inventory.UseItem(lost)) return;
            Vector2 away = _chargeDir.sqrMagnitude > .001f ? _chargeDir : Vector2.right;
            Bbang.World.BbangDroppedItem.Drop(lost, _player.transform.position + (Vector3)(away * 1.4f));
            GameFlowHUD.Instance?.Toast($"짐승에게 들이받혀 {Bbang.UI.BbangKo.IGa(lost.DisplayName)} 가방에서 튀어나갔어요! 주워 가세요.", "warning", true);
        }
    }
}
