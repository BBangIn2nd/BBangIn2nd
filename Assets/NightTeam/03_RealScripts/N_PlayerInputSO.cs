using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NightTeam._03_RealScripts
{
    [CreateAssetMenu(fileName = "PlayerInput", menuName = "SO/PlayerInputSO")]
    public class N_PlayerInputSO : ScriptableObject, N_Controls.IPlayerActions
    {
        private N_Controls _controls;
        
        public N_NotifyValue<Vector2> MoveDir { get; private set; } = new();

        public event Action OnSprintPressed;
        public event Action OnInteractPressed;
        public event Action OnAttackPressed;
        
        
        private void OnEnable()
        {
            if (_controls == null)
            {
                _controls = new N_Controls();
                _controls.Enable();
            }

            _controls.Player.SetCallbacks(this);
        }

        private void OnDisable()
        {
            _controls.Disable();
        }

        public void OnMove(InputAction.CallbackContext context)
        {
            MoveDir.Value = context.ReadValue<Vector2>();
        }

        public void OnSprint(InputAction.CallbackContext context)
        {
            if (context.performed)
                OnSprintPressed?.Invoke();
        }

        public void OnInteract(InputAction.CallbackContext context)
        {
            if (!context.started) return;

            OnInteractPressed?.Invoke();
        }

        public void OnAttack(InputAction.CallbackContext context)
        {
            if (!context.started) return;
            OnAttackPressed?.Invoke();
        }
    }
}
