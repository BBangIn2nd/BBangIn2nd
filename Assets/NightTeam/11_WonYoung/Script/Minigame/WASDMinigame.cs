using System;
using Hyunwoo.Scripts.CoreLib;
using Key._01.Scripts.MiniGame;
using UnityEngine;

public class WASDMinigame : AbstractMinigame
{
    [Header("QTE Settings")] 
    [SerializeField] private int _selectCount; // 맞춰야 하는 횟수

    private static readonly KeyCode[] Directions = {
        KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D
    }; // 키코드 저장
    
    private int _currentHitCount; // 맞은거 카운트
    private KeyCode _currentDirection; // 지금 눌러야 하는 키 저장해주는 변수
    
    public event Action<KeyCode> OnDirectionChanged; //키코드 바꿔즈눈거
    public event Action<int, int> OnHitSucceeded; // (현재 성공 횟수, 목표 횟수)
    public event Action OnHitFailed; // 실패
    
    protected override void Init() 
    { // 초기화
        base.Init(); // timeLimit = data.timeLimit 해주는거
        _currentHitCount = 0; // 맞은 카운트 0으로 하기
        PickNewDirection();//새로운거 뽑음
    }
    
    protected override void Update() 
    {
        base.Update(); /*  if (!isPlaying) return;
        currentTime -= Time.deltaTime; => 제한시간
        if (currentTime > 0) return; => 제한시간 체크
        currentTime = 0; => 제한시간 초기화
        StopGame(); => 미니게임 멈춤*/ 
        if (!isPlaying) return; // 플레이 중이 아닐때 return
 
        CheckInput(); // 위에꺼 재끼면 여기로
    }
    
    private void CheckInput() //들어온 키 맞는지 확인하는거
    {
        foreach (var key in Directions) {// key에 KeyCode[] Directions이거 집어 넣음
            if (!Input.GetKeyDown(key)) continue;// 눌리지 않았다면 다음 원소를 검사
 
            if (key == _currentDirection) { // 눌린게 원한느거랑 같으면
                HandleCorrectKey(); //이 함수 실행
            } else {
                OnHitFailed?.Invoke(); // 아니면 실패 이벤트 실행
            }
 
            break; // 한 프레임에 키 입력 하나만 처리
        }
    }
 
    private void HandleCorrectKey() //정답일때 실행할 함수
    {
        _currentHitCount++;//카운트 하나 올림
        OnHitSucceeded?.Invoke(_currentHitCount, _selectCount);//성공 이벤트 샐행
 
        if (_currentHitCount >= _selectCount) //만약 성공 카운트보다 높으면?
        {
            Succeed();//성공!!
        } 
        else 
        {
            PickNewDirection();//성공 아니면?
        }
    }
    
    private void PickNewDirection() //미성공시 실행
    {
        _currentDirection = Directions[UnityEngine.Random.Range(0, Directions.Length)];//새로 디렉션 바꿈
        OnDirectionChanged?.Invoke(_currentDirection);//이벤트 실행
    }
 
    private void Succeed() 
    {
        bool collected = CompleteGame(); // isPlaying = false, 아이템 획득 + 스킬 레벨업
        if (!collected) 
        {
            Debug.Log("[WasdDirectionMinigame] 아이템 획득 실패 (인벤토리 조건 등)");
        }
        StopGame(); // gameObject 비활성화 + OnDisable에서 참조 정리까지 마무리
    }
}
