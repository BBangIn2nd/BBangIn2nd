using System;
using NightTeam._03_RealScripts.Enemy.BubbleChat;
using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

// 1. enemy에게 MenuSO 받기 : 구현
// 1-1. 일단 Random으로 MenuSO 받는 시스템 구현하기 : 구현
// 2. MenuSO를 CookBox에 전달하기 : 구현
// 2-1. 위에 쌓기 : astra 딸깍
// 3. CookBox가 들어오는 FoodSO 보고 제대로 만들고 있는지 판단하기 => 원영이 코드 결합
// 4. 다 만들면 음식 들기
// TODO : 4-1. 손님이 요구한 음식이랑 맞는지 확인
// TODO : 5. 손님에게 가져다주면 손님이 돈 주고 다음 손님 들어오기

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
        
        private MenuSO _menu;
        private GameObject _bubbleChatObj;

        private CustomerState _customerState;

        public event Action OnChecked;
        
        public bool CanInteract { get; private set; } = true;

        public void SetMenu(MenuSO menu)
        {
            _menu = menu;
        }
        
        public void Interact(N_ModuleOwner owner)
        {
            switch (_customerState)
            {
                case CustomerState.Order:
                    Order();        
                    break;
                case CustomerState.Check:
                    if (owner.GetModule<N_HoldModule>().HoldingMenu == null) return;
                    
                    if (Check(owner.GetModule<N_HoldModule>().HoldingMenu))
                    {
                        Debug.Log("주문 성공!");    
                    } else
                    {
                        Debug.Log("주문 실패....");
                    }

                    owner.GetModule<N_HoldModule>().DropItem();
                    _customerState = CustomerState.Exit;
                    OnChecked?.Invoke();
                    break;
                case CustomerState.Exit:
                    Exit();
                    break;
            }
        }

        private void Order()
        {
            ShowBubbleChat();
            _customerState = CustomerState.Check;
        }

        private bool Check(MenuSO menu) => _menu == menu; 

        private void Exit()
        {
            
        }
        
        private void ShowBubbleChat()
        {
            _bubbleChatObj = Instantiate(bubbleChatPrefab, transform.position + new Vector3(0f, 5f, 0f), Quaternion.identity);
            
            _bubbleChatObj.GetComponent<N_BubbleChat>().ShowBubbleChat(_menu.enemyChat);
        }

        // 굉장히 구시대적인 코드 => 나중에 기회된다면 고쳐보기
        public void BubbleChatDestroy()
        {
            Destroy(_bubbleChatObj);
            
            Destroy(gameObject, 2.5f);
        }
    }
}
