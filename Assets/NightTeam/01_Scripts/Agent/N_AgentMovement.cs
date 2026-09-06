using System;
using UnityEngine;

namespace NightTeam._01_Scripts.Agent
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class N_AgentMovement : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 5f;
        
        private Rigidbody2D _rb;

        private Vector2 _moveDir;
        
        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
        }

        private void FixedUpdate()
        {
            _rb.linearVelocity = _moveDir * moveSpeed;  
        }
        
        public void SetMoveDir(Vector2 moveDir)
        {
            _moveDir = moveDir.normalized;
        }

        public void StopMove()
        {
            _moveDir = Vector2.zero;
        }
    }
}
