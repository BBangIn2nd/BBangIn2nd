using System;
using System.Collections;
using NightTeam._03_RealScripts.Enemy.BubbleChat;
using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;
using Random = UnityEngine.Random;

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
    public enum CustomerState
    {
        Order,
        Check,
        Exit
    }
    
    public class N_CustomerInteract : MonoBehaviour, N_IInteractable
    {
        [SerializeField] private GameObject bubbleChatPrefab;
        [Tooltip("진상 멘트가 끝까지 출력된 뒤 주문을 시작하기까지 기다리는 시간입니다.")]
        [SerializeField, Min(0f)] private float troubleMakerOrderDelay = 1f;
        
        private MenuSO _menu;
        private GameObject _bubbleChatObj;

        private CustomerState _customerState;
        private bool _hasReachedCounter;
        private bool _hasShownIntroduction;
        private Coroutine _orderRoutine;

        private string[] _zinsangChats =
        {
            "내가 손님인데\n내가 하라는 대로 하세요",
            "돈 내는 사람이 왕인데\n말대꾸는 하지 마세요.",
            "서비스 마음에 안 들면\n여기 장사 못 하게 할 수도 있어요.",
            "내가 누군지 알고\n그렇게 대하는 거예요?",
            "직원 교육을 대체\n어떻게 시킨 거예요?",
            "여긴 손님한테\n이런 식으로 대해요?",
            "난 돈 냈으니까\n내 요구는 전부 들어줘야죠.",
            "오늘 조금이라도 마음에\n안 들면 바로 신고할 겁니다.",
            "사장 나오라고 해요.\n직원이랑은 말 안 할 테니까.",
            "별점 하나 받고 싶지\n않으면 제대로 하세요.",
        };

        public event Action<N_CustomerInteract> OnChecked;
        public event Action OnTroublemakerImpact;
        
        public bool CanInteract { get; private set; }
        public bool IsTroublemaker { get; private set; }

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
            if (_hasReachedCounter || _customerState == CustomerState.Exit) return;
            _hasReachedCounter = true;
            _orderRoutine = StartCoroutine(PresentOrder());
        }

        private IEnumerator PresentOrder()
        {
            CanInteract = false;

            if (_customerState == CustomerState.Order)
            {
                if (IsTroublemaker)
                {
                    if (!_hasShownIntroduction)
                    {
                        _hasShownIntroduction = true;
                        ShowBubbleChat(_zinsangChats[Random.Range(0, _zinsangChats.Length)]);
                        OnTroublemakerImpact?.Invoke();
                    }

                    yield return WaitForBubbleChat();
                    yield return new WaitForSeconds(troubleMakerOrderDelay);
                }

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
            if (_hasReachedCounter && _customerState != CustomerState.Exit)
                _orderRoutine = StartCoroutine(PresentOrder());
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
                        if (IsTroublemaker) OnTroublemakerImpact?.Invoke();
                        
                        ShowBubbleChat("다시 만들어 와요!\n" + _menu.enemyChat.Replace('\n', ' '));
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
            ShowBubbleChat(_menu.enemyChat);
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
            string chat = IsTroublemaker ? "<color=#C0392B>[진상]</color> " + message : message;
            _bubbleChatObj = Instantiate(bubbleChatPrefab, transform.position + Vector3.up * 8f, Quaternion.identity);

            _bubbleChatObj.GetComponent<N_BubbleChat>().ShowBubbleChat(chat);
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
