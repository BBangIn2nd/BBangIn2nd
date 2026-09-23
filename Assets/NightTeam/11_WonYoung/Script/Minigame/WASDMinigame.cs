using System;
using Hyunwoo.Scripts.CoreLib;
using Key._01.Scripts.MiniGame;
using UnityEngine;
using UnityEngine.InputSystem;
using InputKey = UnityEngine.InputSystem.Key;

public class WASDMinigame : AbstractMinigame
{
    [Header("QTE Settings")] 
    [SerializeField] private int _selectCount;

    private static readonly InputKey[] Directions = {
        InputKey.W, InputKey.A, InputKey.S, InputKey.D
    };//wasd InputKey라는 배열로 저장
    
    private int _currentHitCount;//맞춘 횟수
    private InputKey _currentDirection;//맞춰야 하는 키
    
    public event Action<KeyCode> OnDirectionChanged;//키코드 매개변수로 사용하는 이벤트 맞춰야 하는 키 바꾸는 이벤트
    public event Action<int, int> OnHitSucceeded;//성공 이벤트
    public event Action OnHitFailed;//실패 이벤트

    public KeyCode CurrentDirection => ToKeyCode(_currentDirection);//UI는 KeyCode를 원함 => currentDirection은 InputKey 타입이니 바꿔줘야함
    public int CurrentHitCount => _currentHitCount;//미니게임에 힛 카운트 보내주기
    public int RequiredHitCount => _selectCount;//목표 횟수 보내기
    
    protected override void Init() //부모꺼 받음(초기화)
    {
        base.Init();
        _currentHitCount = 0;
        PickNewDirection();
    }
    
    protected override void Update() 
    {
        base.Update();
        if (!isPlaying) return;//플레이중 아닐때 리턴
        CheckInput();//안걸리면 플레이 중인거니까 체크 인풋 해줌
    }
    
    private void CheckInput()
    {
        var keyboard = Keyboard.current;//입력값 저장
        if (keyboard == null) return;//입력 안했으면 리턴

        foreach (var key in Directions)//배열 쫙 돌아주자
        {
            if (!keyboard[key].wasPressedThisFrame) continue;//이번 프레임에 안눌렀으면 다음키로 넘어감

            Debug.Log($"[WASDMinigame] 누른 키={key}, 필요한 키={_currentDirection}, 일치={key == _currentDirection}");

            
            if (key == _currentDirection)//입력 값이랑 맞으면
            {
                HandleCorrectKey();//한 키 성공 함수로 감
            } 
            else 
            {
                OnHitFailed?.Invoke();//아니면 잘못했다 이벤트 실행
            }

            break;
        }
    }
 
    private void HandleCorrectKey()//맞았을때
    {
        _currentHitCount++;//맞은 횟수 +1
        OnHitSucceeded?.Invoke(_currentHitCount, _selectCount);//맞았다 이벤트에 이 두개 넣어서 실행
 
        if (_currentHitCount >= _selectCount)//성공 체크
        {
            Succeed();
        } 
        else 
        {
            PickNewDirection();//끝 아닐때 새로운 방향 고르는 함수
        }
    }
    
    private void PickNewDirection()//방향 정해주는 함수
    {
        _currentDirection = Directions[UnityEngine.Random.Range(0, Directions.Length)];//랜덤으로 아까  배열 하나 뽑음
        Debug.Log($"[WASDMinigame] 새 방향 = {_currentDirection}");//방향 지정 디버그
        OnDirectionChanged?.Invoke(ToKeyCode(_currentDirection));//키코드를 매개변수로 이벤트 실행
    }
 
    private void Succeed() //성공 함수
    {
        if (_interactable != null)
        {
            bool collected = CompleteGame();//수집해주는거
            if (!collected)
            {
                Debug.Log("[WASDMinigame] 아이템 획득 실패 (인벤토리 조건 등)");
            }
        }
        else
        {
            Debug.Log("[WASDMinigame] 테스트 모드로 성공 처리 (상호작용 대상 미연결)");
        }

        StopGame();
    }

    private static KeyCode ToKeyCode(InputKey key) => key switch // InputKey값을 KeyCode값으로 바꿔줌
    {
        InputKey.W => KeyCode.W,
        InputKey.A => KeyCode.A,
        InputKey.S => KeyCode.S,
        InputKey.D => KeyCode.D,
        _ => KeyCode.None
    };
}