using NightTeam._03_RealScripts.ModuleSystem;
using NightTeam._03_RealScripts.Player.Module;
using UnityEngine;

namespace NightTeam._03_RealScripts.Enemy
{
    [DisallowMultipleComponent]
    public sealed class N_EncounterAutoWeapon : MonoBehaviour
    {
        private N_CustomerInteract _customer;
        private N_AttackHoldModule _holder;
        private N_PlayerCombat _playerCombat;
        private bool _active;
        private bool _pendingEquip;
        private bool _wasKnockedOut;

        public void Configure(N_CustomerInteract customer, N_ModuleOwner player)
        {
            Unsubscribe();
            _customer = customer;
            _holder = player != null ? player.GetModule<N_AttackHoldModule>() : null;
            _playerCombat = player != null ? player.GetComponent<N_PlayerCombat>() : null;
            if (_customer == null) return;
            _customer.OnTroublemakerImpact += OnReveal;
            _customer.OnChecked += OnFinished;
        }

        private void OnReveal()
        {
            if (_holder == null || _active) return;
            _active = true;
            _holder.SelectEmptyHands();
            _pendingEquip = _customer.Kind != TroublemakerKind.ShellGame;
            TryEquip();
        }

        private void Update()
        {
            if (!_active) return;
            if (_customer == null || (!_customer.IsHostile && !_customer.IsDead))
            {
                Finish();
                return;
            }
            bool knockedOut = _playerCombat != null && _playerCombat.IsKnockedOut;
            if (_wasKnockedOut && !knockedOut && _customer.IsHostile)
                _pendingEquip = _customer.Kind != TroublemakerKind.ShellGame;
            _wasKnockedOut = knockedOut;
            TryEquip();
        }

        private void TryEquip()
        {
            if (!_pendingEquip || _holder == null || !_holder.CanEquip || !_customer.IsHostile) return;
            // 음식/재료는 버리지 않습니다. 손이 비거나 기절에서 회복하면 다시 시도합니다.
            if (_customer.Kind == TroublemakerKind.Hammer) _holder.SelectHammer();
            else _holder.SelectUppercutBat();
            if (_holder.IsHolding) _pendingEquip = false;
        }

        private void OnFinished(N_CustomerInteract customer) => Finish();

        private void Finish()
        {
            if (_active && _holder != null) _holder.SelectEmptyHands();
            _active = false;
            _pendingEquip = false;
            _wasKnockedOut = false;
        }

        private void Unsubscribe()
        {
            if (_customer == null) return;
            _customer.OnTroublemakerImpact -= OnReveal;
            _customer.OnChecked -= OnFinished;
        }

        private void OnDisable()
        {
            if (!_active) return;
            if (_holder != null) _holder.SelectEmptyHands();
            _pendingEquip = _customer != null && _customer.Kind != TroublemakerKind.ShellGame;
        }

        private void OnDestroy()
        {
            Finish();
            Unsubscribe();
        }
    }
}
