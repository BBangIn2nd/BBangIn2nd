using System;
using NightTeam._01_Scripts.Agent;
using NightTeam._01_Scripts.CoreLib;
using UnityEngine;

namespace NightTeam._01_Scripts.Player
{
    public class N_PlayerController : MonoBehaviour
    {
        [SerializeField] private N_PlayerInputSO playerInput;
        
        [SerializeField] private N_AgentMovement movement;

        private void OnEnable()
        {
            playerInput.MoveDir.OnValueChanged += OnHandleMove;
            playerInput.OnInteractPressed += OnHandleInteract;
        }

        private void OnHandleMove(Vector2 prev, Vector2 now)
        {
            movement.SetMoveDir(now);
        }

        private void OnHandleInteract()
        {
            //TODO
            // 인터렉트 하기
        }
    }
}