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
    
    public class N_CustomerInteract : MonoBehaviour, N_IInteractable
    {
        [SerializeField] private GameObject bubbleChatPrefab;
        [SerializeField, Min(0.1f)] private float troublemakerSpeed = 4.5f;
        
        private MenuSO _menu;
        private GameObject _bubbleChatObj;

        private CustomerState _customerState;
        private bool _hasReachedCounter;
        private N_TroublemakerCombat _combat;
        private N_RefundTroublemaker _refundDuel;
        private N_ShellGameTroublemaker _shellGame;
        private bool _combatDialogueDismissed;
        private bool _defeatCompleted;
        private Coroutine _orderRoutine;

        private static readonly string[] Complaints =
        {
            "음식이 너무 짜요",
            "너희 어머니의 음식 같네요",
        };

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
            TroublemakerKind.ShellGame => "잘 봐. 이제 섞는다.",
            _ => "환불해 줘요! 이거나 받아"
        };
        public string WeaponHint => Kind switch
        {
            /*TroublemakerKind.Hammer => "1키 망치 · 좌클릭",
            TroublemakerKind.Bat => "2키 배트 · 좌클릭",
            TroublemakerKind.ShellGame => "컵을 가리키고 E",
            _ => "2키 배트 · 가까워지면 좌클릭"*/
        };
        public bool IsHostile => _customerState == CustomerState.Chase || _customerState == CustomerState.RefundDuel ||
            _customerState == CustomerState.ShellGame;
        public bool IsDead => _customerState == CustomerState.Dead;
        public bool WasRefunded { get; private set; }
        public bool IsSpeaking => _bubbleChatObj != null && _bubbleChatObj.GetComponent<N_BubbleChat>().IsTyping;
        public TMP_FontAsset DialogueFont => bubbleChatPrefab != null ? bubbleChatPrefab.GetComponentInChildren<TMP_Text>(true)?.font : null;

        public void ConfigureRefund(N_ModuleOwner player, CoinManager wallet, N_RefundTroublemaker.Settings settings)
        {
            if (!IsTroublemaker) return;
            Kind = TroublemakerKind.Refund;
            _refundDuel = GetComponent<N_RefundTroublemaker>();
            if (_refundDuel == null) _refundDuel = gameObject.AddComponent<N_RefundTroublemaker>();
            _refundDuel.Configure(this, player, wallet, settings);
        }

        public void SayTroublemakerLine(string message)
        {
            if (!_combatDialogueDismissed) ShowBubbleChat(message);
        }

        public void DismissCombatDialogue()
        {
            _combatDialogueDismissed = true;
            BubbleChatDestroy();
        }

        public void ConfigureShellGame(N_ModuleOwner player, BoxCollider table, N_ShellGameTroublemaker.Settings settings)
        {
            if (!IsTroublemaker) return;
            Kind = TroublemakerKind.ShellGame;
            _shellGame = GetComponent<N_ShellGameTroublemaker>();
            if (_shellGame == null) _shellGame = gameObject.AddComponent<N_ShellGameTroublemaker>();
            _shellGame.Configure(this, player, table, settings);
        }

        public void FinishShellEncounter(bool won)
        {
            if (_customerState != CustomerState.ShellGame) return;
            FinishMinigameEncounter(won);
        }

        public void FinishRefundEncounter(bool won)
        {
            if (_customerState != CustomerState.RefundDuel) return;
            WasRefunded = !won;
            FinishMinigameEncounter(won);
        }

        private void FinishMinigameEncounter(bool won)
        {
            _customerState = won ? CustomerState.Dead : CustomerState.Exit;
            _defeatCompleted = won;
            CanInteract = false;
            BubbleChatDestroy();
            OnChecked?.Invoke(this);
        }

        public void ConfigureCombat(N_CustomerNavigation navigation, Transform player,
            TroublemakerKind kind = TroublemakerKind.Hammer, float health = 100f)
        {
            if (!IsTroublemaker) return;
            Kind = kind == TroublemakerKind.Bat ? TroublemakerKind.Bat : TroublemakerKind.Hammer;
            _refundDuel = null;
            _combat = GetComponent<N_TroublemakerCombat>();
            if (_combat == null) _combat = gameObject.AddComponent<N_TroublemakerCombat>();
            _combat.Configure(this, navigation, player, Mathf.Max(1f, health),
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

        private void RevealTroublemaker()
        {
            if (HasRevealed) return;
            HasRevealed = true;
            CanInteract = false;
            Complaint = Complaints[Random.Range(0, Complaints.Length)];
            _customerState = Kind == TroublemakerKind.Refund ? CustomerState.RefundDuel :
                Kind == TroublemakerKind.ShellGame ? CustomerState.ShellGame : CustomerState.Chase;
            ShowBubbleChat(Complaint + "\n" + TypeTaunt);
            OnTroublemakerImpact?.Invoke();
            if (Kind == TroublemakerKind.Refund) _refundDuel?.BeginEncounter();
            else if (Kind == TroublemakerKind.ShellGame) _shellGame?.BeginEncounter();
            else _combat?.BeginChase();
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
            CanInteract = true;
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
            OnChecked?.Invoke(this);
        }

        private void LateUpdate()
        {
            if (IsHostile && _bubbleChatObj != null)
                _bubbleChatObj.transform.position = transform.position + Vector3.up * 8f;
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
                    
                    bool correctOrder = Check(holdModule.HoldingMenu);
                    holdModule.DropItem();

                    if (!correctOrder)
                    {
                        ShowBubbleChat("다시 만들어 와요!\n" + _menu.enemyChat[Random.Range(0, _menu.enemyChat.Length)].Replace('\n', ' '));
                        return;
                    }

                    
                    if (IsTroublemaker)
                    {
                        RevealTroublemaker();
                        return;
                    }

                    Debug.Log("주문 성공!");
                    

                    _customerState = CustomerState.Exit;
                    CanInteract = false;
                    OnChecked?.Invoke(this);    
                    break;
                case CustomerState.Exit:
                    Exit();
                    break;
            }
        }

        private void Order()
        {
            ShowBubbleChat(_menu.enemyChat[Random.Range(0, _menu.enemyChat.Length)]);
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

            _bubbleChatObj.GetComponent<N_BubbleChat>().ShowBubbleChat(message);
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
