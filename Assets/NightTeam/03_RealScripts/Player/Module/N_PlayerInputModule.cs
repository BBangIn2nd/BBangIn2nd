using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

namespace NightTeam._03_RealScripts.Player.Module
{
    public class N_PlayerInputModule : MonoBehaviour, N_IModule, N_IAfterInitModule
    {
        [SerializeField] private N_PlayerInputSO playerInput;
        
        private N_MovementModule _movementModule;
        private N_InteractModule _interactModule;
        private N_RenderModule _renderModule;
        private N_AttackModule _attackModule;
        private bool _subscribed;
        private bool _inputWasAllowed;

        private bool CanReceiveInput
        {
            get
            {
                if (!isActiveAndEnabled) return false;
                var game = GameManager.Instance;
                return game == null || game.IsGameStarted && !game.IsGamePaused && !game.IsTransitioning &&
                    (game.Phase == DailyPhase.Preparation || game.Phase == DailyPhase.Service);
            }
        }

        public void Initialize(N_ModuleOwner owner)
        {
            _movementModule = owner.GetModule<N_MovementModule>();
            _interactModule = owner.GetModule<N_InteractModule>();
            _renderModule = owner.GetModule<N_RenderModule>();
            _attackModule = owner.GetModule<N_AttackModule>();
        }
        
        public void AfterInit()
        {
            Subscribe();
        }

        private void Subscribe()
        {
            if (_subscribed || !isActiveAndEnabled || playerInput == null || _movementModule == null) return;
            playerInput.MoveDir.OnValueChanged += OnHandleMove;
            playerInput.MoveDir.OnValueChanged += OnHandleChangeForward;
            playerInput.OnInteractPressed += OnHandleInteract;
            playerInput.OnAttackPressed += OnHandleAttack;
            _subscribed = true;
            _inputWasAllowed = CanReceiveInput;
            _movementModule.SetMovement(_inputWasAllowed ? playerInput.MoveDir.Value : Vector2.zero);
        }

        private void Unsubscribe()
        {
            if (!_subscribed || playerInput == null) return;
            playerInput.MoveDir.OnValueChanged -= OnHandleMove;
            playerInput.MoveDir.OnValueChanged -= OnHandleChangeForward;
            playerInput.OnInteractPressed -= OnHandleInteract;
            playerInput.OnAttackPressed -= OnHandleAttack;
            _subscribed = false;
        }

        private void OnEnable() => Subscribe();

        private void OnDisable()
        {
            Unsubscribe();
            if (_movementModule != null) _movementModule.SetMovement(Vector2.zero);
            _inputWasAllowed = false;
        }

        private void OnDestroy() => Unsubscribe();

        private void Update()
        {
            bool allowed = CanReceiveInput;
            if (_movementModule != null && (!allowed || allowed != _inputWasAllowed))
                _movementModule.SetMovement(allowed && playerInput != null ? playerInput.MoveDir.Value : Vector2.zero);
            _inputWasAllowed = allowed;
        }

        private void OnHandleChangeForward(Vector2 prev, Vector2 now)
        {
            if (!CanReceiveInput || _renderModule == null || Mathf.Approximately(now.x, 0f)) return;
            
            _renderModule.ChangeForward(now.x > 0f);
        }

        private void OnHandleInteract()
        {
            if (CanReceiveInput && _interactModule != null) _interactModule.StartInteraction();
        }

        private void OnHandleMove(Vector2 prev, Vector2 now)
        {
            if (_movementModule != null) _movementModule.SetMovement(CanReceiveInput ? now : Vector2.zero);
        }

        private void OnHandleAttack()
        {
            if (CanReceiveInput && _attackModule != null) _attackModule.TryAttack();
        }
    }
}
