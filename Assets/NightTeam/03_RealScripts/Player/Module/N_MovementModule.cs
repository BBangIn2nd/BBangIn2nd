using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

namespace NightTeam._03_RealScripts.Player.Module
{
    public class N_MovementModule : MonoBehaviour, N_IModule
    {
        [SerializeField] private float moveSpeed;
        [SerializeField] private float gravity;

        private Vector2 _movement;

        private Vector3 _right;
        private Vector3 _forward;

        private bool _isStop;

        private CharacterController _charControl;
        private N_ModuleOwner _owner;
        
        public void Initialize(N_ModuleOwner owner)
        {
            _charControl = owner.GetComponent<CharacterController>();    
            _owner = owner;
            
            _right = transform.right;
            _forward = transform.forward;
        }

        public void SetMovement(Vector2 movement)
        {
            _movement = movement;
        }

        public void MoveUpdate()
        {
            if (!(_owner.GetComponent<N_PlayerCombat>()?.CanAct ?? true))
            {
                if (_charControl.enabled) _charControl.Move(Vector3.up * gravity * Time.deltaTime);
                return;
            }
            if (_isStop) return;
             
            Move();
        }

        public void StopMove(bool isStop)
        {
            _isStop = isStop;
            _movement = Vector2.zero;
        }

        private void Move()
        {
            Vector3 h = (_right * _movement.x + _forward * _movement.y) * moveSpeed;
            h.y = gravity;
            
            _charControl.Move(h *  Time.deltaTime);
        }

        private void ApplyGravity()
        {
            _charControl.Move(_movement * Time.deltaTime);
        }
    }
}
