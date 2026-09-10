using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Key._01.Scripts.Player {
    public class PlayerInputHandler : MonoBehaviour {
        public event Action Attack;
        public event Action Space;
        public event Action<Vector2> Move;
        public event Action<bool> Sprint;
        public event Action Interact;

        public void OnAttack(InputValue input) {
            if (!input.isPressed || EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;
            
            Attack?.Invoke();
            Debug.Log("OnAttack");
        }

        public void OnSpace(InputValue input) {
            if (!input.isPressed) return;

            Space?.Invoke();
        }

        public void OnMove(InputValue input) {
            Move?.Invoke(input.Get<Vector2>().normalized);
        }

        public void OnSprint(InputValue input) {
            Sprint?.Invoke(input.isPressed);
        }

        public void OnInteract(InputValue input) {
            if (!input.isPressed) return;
            
            Interact?.Invoke();
        }
    }
}
