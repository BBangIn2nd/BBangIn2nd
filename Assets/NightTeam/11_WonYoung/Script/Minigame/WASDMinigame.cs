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
    };
    
    private int _currentHitCount;
    private InputKey _currentDirection;
    
    public event Action<KeyCode> OnDirectionChanged;
    public event Action<int, int> OnHitSucceeded;
    public event Action OnHitFailed;

    public KeyCode CurrentDirection => ToKeyCode(_currentDirection);
    public int CurrentHitCount => _currentHitCount;
    public int RequiredHitCount => _selectCount;
    
    protected override void Init() 
    {
        base.Init();
        _currentHitCount = 0;
        PickNewDirection();
    }
    
    protected override void Update() 
    {
        base.Update();
        if (!isPlaying) return;
        CheckInput();
    }
    
    private void CheckInput()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        foreach (var key in Directions) {
            if (!keyboard[key].wasPressedThisFrame) continue;

            Debug.Log($"[WASDMinigame] 누른 키={key}, 필요한 키={_currentDirection}, 일치={key == _currentDirection}");

            
            if (key == _currentDirection) {
                HandleCorrectKey();
            } else {
                OnHitFailed?.Invoke();
            }

            break;
        }
    }
 
    private void HandleCorrectKey()
    {
        _currentHitCount++;
        OnHitSucceeded?.Invoke(_currentHitCount, _selectCount);
 
        if (_currentHitCount >= _selectCount)
        {
            Succeed();
        } 
        else 
        {
            PickNewDirection();
        }
    }
    
    private void PickNewDirection()
    {
        _currentDirection = Directions[UnityEngine.Random.Range(0, Directions.Length)];
        Debug.Log($"[WASDMinigame] 새 방향 = {_currentDirection}");
        OnDirectionChanged?.Invoke(ToKeyCode(_currentDirection));
    }
 
    private void Succeed() 
    {
        if (_interactable != null)
        {
            bool collected = CompleteGame();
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

    private static KeyCode ToKeyCode(InputKey key) => key switch
    {
        InputKey.W => KeyCode.W,
        InputKey.A => KeyCode.A,
        InputKey.S => KeyCode.S,
        InputKey.D => KeyCode.D,
        _ => KeyCode.None
    };
}