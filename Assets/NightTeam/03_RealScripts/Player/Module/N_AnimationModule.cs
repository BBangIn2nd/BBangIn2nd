using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

namespace NightTeam._03_RealScripts.Player.Module
{
    public class N_AnimationModule : N_MonoModule, N_IAfterInitModule
    {
        private Animator _animator;

        private readonly int _onMoveHash =  Animator.StringToHash("OnMove"); 

        public void AfterInit()
        {
            _animator = Owner.GetComponentInChildren<Animator>();
        }

        public void SetOnMoveHash(bool sum)
        {
            _animator.SetBool(_onMoveHash, sum);
        }
    }
}
