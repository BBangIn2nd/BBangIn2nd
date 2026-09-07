using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

namespace NightTeam._03_RealScripts.Player
{
    public class N_PlayerInputModule : MonoBehaviour, N_IModule, N_IAfterInitModule
    {
        [SerializeField] private N_PlayerInputSO playerInput;
        
        private N_MovementModule _movementModule;


        public void Initialize(N_ModuleOwner owner)
        {
            _movementModule = owner.GetModule<N_MovementModule>();
        }
        
        
        public void AfterInit()
        {
            playerInput.MoveDir.OnValueChanged += OnHandleMove;
        }

        private void OnHandleMove(Vector2 prev, Vector2 now)
        {
            _movementModule.SetMovement(now);
        }
    }
}