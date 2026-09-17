using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

namespace NightTeam._03_RealScripts.Player.Module
{
    public class N_PlayerInputModule : MonoBehaviour, N_IModule, N_IAfterInitModule
    {
        [SerializeField] private N_PlayerInputSO playerInput;
        
        private N_MovementModule _movementModule;
        private N_InteractModule _interactModule;
        private N_RenderModule _renderModule;
        private N_AttackModule _attackModule;
        
        private N_AnimationModule _animationModule;

        public void Initialize(N_ModuleOwner owner)
        {
            _movementModule = owner.GetModule<N_MovementModule>();
            _interactModule = owner.GetModule<N_InteractModule>();
            _renderModule = owner.GetModule<N_RenderModule>();
            _attackModule = owner.GetModule<N_AttackModule>();
            _animationModule = owner.GetModule<N_AnimationModule>();
        }
        
        public void AfterInit()
        {
            playerInput.MoveDir.OnValueChanged += OnHandleMove;
            playerInput.MoveDir.OnValueChanged += OnHandleChangeMoveVal;
            playerInput.OnInteractPressed += OnHandleInteract;
            playerInput.OnAttackPressed += OnHandleAttack;
        }

        private void OnHandleChangeMoveVal(Vector2 prev, Vector2 now)
        {
            _animationModule.SetOnMoveHash(!Mathf.Approximately(now.magnitude, 0f));
            
            if (Mathf.Approximately(now.x, 0f)) return;
            
            _renderModule.Flip(now.x > 0f);
        }

        private void OnHandleInteract()
        {
            _interactModule.StartInteraction();
        }

        private void OnHandleMove(Vector2 prev, Vector2 now)
        {
            _movementModule.SetMovement(now);
        }

        private void OnHandleAttack()
        {
            _attackModule.TryAttack();
        }
    }
}
