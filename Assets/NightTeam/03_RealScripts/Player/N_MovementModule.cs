using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

namespace NightTeam._03_RealScripts.Player
{
    public class N_MovementModule : MonoBehaviour, N_IModule
    {
        [SerializeField] private float moveSpeed;
        [SerializeField] private float gravity;

        private Vector2 _movement;

        private CharacterController _charControl;
        
        public void Initialize(N_ModuleOwner owner)
        {
            _charControl = owner.GetComponent<CharacterController>();    
        }

        public void SetMovement(Vector2 movement)
        {
            _movement = movement;
        }

        public void MoveUpdate()
        {
            Move();
        }

        private void Move()
        {
            Vector3 h = (transform.right * _movement.x + transform.forward * _movement.y) * moveSpeed;
            h.y = gravity;
            
            _charControl.Move(h *  Time.deltaTime);
        }

        private void ApplyGravity()
        {
            _charControl.Move(_movement * Time.deltaTime);
        }
    }
}