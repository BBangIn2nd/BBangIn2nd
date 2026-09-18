using NightTeam._03_RealScripts.ModuleSystem;
using NightTeam._03_RealScripts.Weapon;
using UnityEngine;
using NightTeam._03_RealScripts.Enemy;

namespace NightTeam._03_RealScripts.Player.Module
{
    // Attack 모듈 실행되면 일단 무기가 있는지 체크
    // 무기를 어디다가 달지?
    // 
    // 무기가 있으면 무기의 공격 실행 => 그러면 IWeapon 등등을 만들어야겠네
    // 공격되고 타격되는건 무기에서 구현
    
    public class N_AttackModule : MonoBehaviour, N_IModule
    {
        private N_ModuleOwner _owner;
        private N_RefundTroublemaker _refundDuel;
        public bool HasRefundDuel => _refundDuel != null && _refundDuel.IsEncounterActive;

        public void SetRefundDuel(N_RefundTroublemaker duel) => _refundDuel = duel;

        public void ClearRefundDuel(N_RefundTroublemaker duel)
        {
            if (_refundDuel == duel) _refundDuel = null;
        }
        
        public void Initialize(N_ModuleOwner owner)
        {
            _owner = owner;
        }

        public void TryAttack()
        {
            if (!(_owner.GetComponent<N_PlayerCombat>()?.CanAct ?? true)) return;
            if (_owner.GetModule<N_InteractModule>()?.HasShellGame ?? false) return;
            if (HasRefundDuel)
            {
                _refundDuel.PlayerSwing();
                return;
            }
            _owner.GetModule<N_AttackHoldModule>().TryAttack();
        }
    }
}
