using System;
using NightTeam._01_Scripts.Agent;
using NightTeam._01_Scripts.CoreLib;
using UnityEngine;

namespace NightTeam._01_Scripts.Player
{
    public class N_PlayerController : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private N_PlayerInputSO playerInput;
        
        [Header("Components")]
        [SerializeField] private N_AgentMovement movement;
        [SerializeField] private N_InteractModule interact;
        [SerializeField] private N_RendererModule render;

        private void OnEnable()
        {
            render.GetOwnerTransform(transform);
            
            playerInput.MoveDir.OnValueChanged += OnHandleMove;
            playerInput.MoveDir.OnValueChanged += OnHandleFlip;
            playerInput.OnInteractPressed += OnHandleInteract;
        }

        private void OnDisable()
        {
            playerInput.MoveDir.OnValueChanged -= OnHandleMove;
            playerInput.OnInteractPressed -= OnHandleInteract;
        }

        private void OnHandleMove(Vector2 prev, Vector2 now)
        {
            movement.SetMoveDir(now);
        }
        
        private void OnHandleFlip(Vector2 prev, Vector2 now)
        {
            render.ChangeMoveX(now.x);
        }
        
        private void OnHandleInteract()
        {
            interact.Interact();   
        }
    }
}