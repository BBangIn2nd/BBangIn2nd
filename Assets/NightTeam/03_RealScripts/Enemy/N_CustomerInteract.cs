using System;
using System.Collections;
using NightTeam._03_RealScripts.Enemy.BubbleChat;
using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;
using Random = UnityEngine.Random;
using TMPro;

// 1. enemy에게 MenuSO 받기 : 구현
// 1-1. 일단 Random으로 MenuSO 받는 시스템 구현하기 : 구현
// 2. MenuSO를 CookBox에 전달하기 : 구현
// 2-1. 위에 쌓기 : astra 딸깍
// 3. CookBox가 들어오는 FoodSO 보고 제대로 만들고 있는지 판단하기 => 원영이 코드 결합
// 4. 다 만들면 음식 들기
// 4-1. 손님이 요구한 음식이랑 맞는지 확인
// 5. 손님에게 가져다주면 손님이 돈 주고 다음 손님 들어오기

// 오늘 안에 다 못만들면 정말로 망함!!

namespace NightTeam._03_RealScripts.Enemy
{
    public enum TroublemakerKind { Hammer, Bat, Refund, ShellGame }

    public enum CustomerState
    {
        Order,
        Check,
        Exit,
        Chase,
        Dead,
        RefundDuel,
        ShellGame
    }
    
    public partial class N_CustomerInteract : MonoBehaviour, N_IInteractable
    {
        [SerializeField] private GameObject bubbleChatPrefab;
        [SerializeField, Min(1f)] private float troublemakerHealth = 100f;
        [SerializeField, Min(0.1f)] private float troublemakerSpeed = 4.5f;
        
        private MenuSO _menu;
        private GameObject _bubbleChatObj;

        private CustomerState _customerState;
        private bool _hasReachedCounter;
        private N_TroublemakerCombat _combat;
        private N_RefundTroublemaker _refundDuel;
        private bool _defeatCompleted;
        private Coroutine _orderRoutine;

        public event Action<N_CustomerInteract> OnChecked;
        public event Action OnTroublemakerImpact;
        
        public bool CanInteract { get; private set; }
        public bool IsTroublemaker { get; private set; }
        public bool HasRevealed { get; private set; }
        public TroublemakerKind Kind { get; private set; }
        public string Complaint { get; private set; }
        public string TypeTaunt => Kind switch
        {
            TroublemakerKind.Hammer => "이딴 건 망치로 다 부숴버려!",
            TroublemakerKind.Bat => "한 판 붙자! 배트 들어!",
            TroublemakerKind.ShellGame => "내 컵 속 동전을 맞혀 봐.",
            _ => "환불해 줘요! 이거나 받아!"
        };
        public string WeaponHint => EncounterInstruction;
        public bool IsHostile => _customerState == CustomerState.Chase || _customerState == CustomerState.RefundDuel ||
            _customerState == CustomerState.ShellGame;
        public bool IsDead => _customerState == CustomerState.Dead;
        public bool WasRefunded { get; private set; }
        public bool IsSpeaking => _bubbleChatObj != null && _bubbleChatObj.TryGetComponent<N_BubbleChat>(out var bubble) && bubble.IsTyping;
        public TMP_FontAsset DialogueFont => bubbleChatPrefab != null ? bubbleChatPrefab.GetComponentInChildren<TMP_Text>(true)?.font : null;

        public void ConfigureRefund(N_ModuleOwner player, CoinManager wallet, N_RefundTroublemaker.Settings settings)
        {
            if (!IsTroublemaker) return;
            Kind = TroublemakerKind.Refund;
            _refundDuel = GetComponent<N_RefundTroublemaker>();
            if (_refundDuel == null) _refundDuel = gameObject.AddComponent<N_RefundTroublemaker>();
            _refundDuel.Configure(this, player, wallet, settings);
        }

        public void SayTroublemakerLine(string message) => ShowEncounterLine(message);

        public void FinishRefundEncounter(bool won)
        {
            if (_customerState != CustomerState.RefundDuel) return;
            WasRefunded = !won;
            _customerState = won ? CustomerState.Dead : CustomerState.Exit;
            _defeatCompleted = won;
            if (won) CompleteServicePayment();
            CanInteract = false;
            BubbleChatDestroy();
            OnChecked?.Invoke(this);
        }

        public void ConfigureCombat(N_CustomerNavigation navigation, Transform player,
            TroublemakerKind kind = TroublemakerKind.Hammer, float health = -1f)
        {
            if (!IsTroublemaker) return;
            Kind = kind == TroublemakerKind.Bat ? TroublemakerKind.Bat : TroublemakerKind.Hammer;
            _refundDuel = null;
            _combat = GetComponent<N_TroublemakerCombat>();
            if (_combat == null) _combat = gameObject.AddComponent<N_TroublemakerCombat>();
            _combat.Configure(this, navigation, player, health > 0f ? health : troublemakerHealth,
                troublemakerSpeed * (Kind == TroublemakerKind.Bat ? 1.55f : 1.3f));
        }

        public void SetMenu(MenuSO menu)
        {
            _menu = menu;
        }

        public void SetTroublemaker(bool isTroublemaker)
        {
            IsTroublemaker = isTroublemaker;
        }

        public void ArriveAtCounter()
        {
            if (_hasReachedCounter || _customerState == CustomerState.Exit || IsDead) return;
            _hasReachedCounter = true;
            _orderRoutine = StartCoroutine(PresentOrder());
        }

        private IEnumerator PresentOrder()
        {
            CanInteract = false;

            if (_customerState == CustomerState.Order)
            {
                // 플레이어 입력 없이 기존 주문 처리 코드를 실행합니다.
                Order();
            }

            yield return WaitForBubbleChat();
            _orderRoutine = null;
            CanInteract = _customerState == CustomerState.Check && _menu != null;
        }

        private IEnumerator WaitForBubbleChat()
        {
            var bubble = _bubbleChatObj != null ? _bubbleChatObj.GetComponent<N_BubbleChat>() : null;
            while (bubble != null && bubble.IsTyping)
                yield return null;
        }

        private void OnEnable()
        {
            if (_hasReachedCounter && (_customerState == CustomerState.Order || _customerState == CustomerState.Check))
                _orderRoutine = StartCoroutine(PresentOrder());
        }

        public void BeginDefeat()
        {
            if (!IsHostile) return;
            _customerState = CustomerState.Dead;
            CanInteract = false;
            BubbleChatDestroy();
        }

        public void CompleteDefeat()
        {
            if (!IsDead || _defeatCompleted) return;
            _defeatCompleted = true;
            CompleteServicePayment();
            OnChecked?.Invoke(this);
        }

        private void LateUpdate()
        {
            UpdateCustomerBehavior();
            if (_bubbleChatObj != null)
                _bubbleChatObj.transform.position = transform.position + Vector3.up * 8f;
            UpdateCustomerSprite();
        }

        private void OnDisable()
        {
            CanInteract = false;
            if (_orderRoutine == null) return;
            StopCoroutine(_orderRoutine);
            _orderRoutine = null;
        }
        
        public void Interact(N_ModuleOwner owner)
        {
            if (!CanInteract) return;

            switch (_customerState)
            {
                case CustomerState.Check:
                    var holdModule = owner.GetModule<N_HoldModule>();
                    if (holdModule == null || holdModule.HoldingMenu == null) return;
                    
                    MenuSO servedMenu = holdModule.HoldingMenu;
                    holdModule.DropItem();
                    TryServe(servedMenu);
                    break;
                case CustomerState.Exit:
                    Exit();
                    break;
            }
        }

        public bool TryServe(MenuSO menu)
        {
            if (!CanInteract || _customerState != CustomerState.Check || menu == null) return false;
            if (!Check(menu))
            {
                ShowBubbleChat(GetWrongOrderLine());
                return false;
            }
            if (IsTroublemaker)
            {
                RevealTroublemaker();
                return true;
            }
            CompleteServicePayment();
            ShowBubbleChat(GetSatisfiedLine());
            _customerState = CustomerState.Exit;
            CanInteract = false;
            OnChecked?.Invoke(this);
            return true;
        }

        private void Order()
        {
            if (_menu == null)
            {
                LeaveWithoutService();
                return;
            }
            ShowBubbleChat(GetOrderLine());
            _customerState = CustomerState.Check;
        }

        private bool Check(MenuSO menu) => _menu == menu; 

        private void Exit()
        {
            
        }
        
        private void ShowBubbleChat(string message)
        {
            BubbleChatDestroy();
            if (bubbleChatPrefab == null) return;
            _bubbleChatObj = Instantiate(bubbleChatPrefab, transform.position + Vector3.up * 8f, Quaternion.identity);

            if (_bubbleChatObj.TryGetComponent<N_BubbleChat>(out var bubble)) bubble.ShowBubbleChat(message);
        }

        // 굉장히 구시대적인 코드 => 나중에 기회된다면 고쳐보기
        public void BubbleChatDestroy()
        {
            Destroy(_bubbleChatObj);
            _bubbleChatObj = null;
        }

        private void OnDestroy()
        {
            BubbleChatDestroy();
        }
    }
}
