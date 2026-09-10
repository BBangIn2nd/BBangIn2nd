using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Key._01.Scripts.Player {
    public class PlayerInputHandler : MonoBehaviour {
        public event Action Attack;
        public event Action Space;
        public event Action Move;
        public event Action Interact;

        private bool _canInteract = true;
        private WaitForSeconds _coolTime = new(1f);

        public void OnAttack() {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;
            
            Attack?.Invoke();
            Debug.Log("OnAttack");
        }

        public void OnSpace() {
            Space?.Invoke();
        }

        public void OnMove() {
            Move?.Invoke();
        }

        public void OnInteract() {
            if (!_canInteract) return;
            
            Interact?.Invoke();
            StartCoroutine(InteractCoolTime());
        }
        
        private IEnumerator InteractCoolTime() {
            _canInteract = false;
            yield return _coolTime;
            _canInteract = true;
        }
    }
}