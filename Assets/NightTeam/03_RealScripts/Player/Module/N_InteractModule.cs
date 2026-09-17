using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;
using NightTeam._03_RealScripts.Enemy;

namespace NightTeam._03_RealScripts.Player.Module
{
    public class N_InteractModule : MonoBehaviour, N_IModule
    {
        [SerializeField] private Vector3 interactBoxSize = Vector3.one;
        [SerializeField] private LayerMask interactLayer;

        private N_IInteractable _currentInteractable;
        private N_ModuleOwner _owner;

        private bool _isStop;
        private N_ShellGameTroublemaker _shellGame;
        public bool HasShellGame => _shellGame != null && _shellGame.IsEncounterActive;
        public void SetShellGame(N_ShellGameTroublemaker game) => _shellGame = game;
        public void ClearShellGame(N_ShellGameTroublemaker game)
        {
            if (_shellGame == game) _shellGame = null;
        }

        private Collider[] _interactObj = new Collider[20];

        public void Initialize(N_ModuleOwner owner)
        {
            _owner = owner;
        }

        public void StartInteraction()
        {
            if (_isStop || !(_owner.GetComponent<N_PlayerCombat>()?.CanAct ?? true)) return;
            if (HasShellGame)
            {
                _shellGame.TryInteract(_owner);
                return;
            }

            _currentInteractable = FindTarget();
            if (_currentInteractable != null && _currentInteractable.CanInteract)
            {
                _currentInteractable.Interact(_owner);
            }
        }

        public void StopInteract(bool isStop)
        {
            _isStop = isStop;
        }

        private N_IInteractable FindTarget()
        {
            var coll = Physics.OverlapBoxNonAlloc(transform.position, interactBoxSize,
                _interactObj, Quaternion.identity, interactLayer);

            float minDistance = float.MaxValue;
            int num = -1;

            for (int i = 0; i < coll; i++)
            {
                float mag = Vector3.SqrMagnitude(_interactObj[i].transform.position - _owner.transform.position);

                if (mag < minDistance)
                {
                    minDistance = mag;
                    num = i;
                }
            }

            if (num == -1) return null;

            //Debug.Log(_interactObj[num].gameObject.name);
            N_IInteractable target = _interactObj[num].gameObject.GetComponent<N_IInteractable>();

            return target;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(transform.position, interactBoxSize);
        }
    }
}
