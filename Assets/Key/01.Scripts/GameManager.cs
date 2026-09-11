using System;
using UnityEngine;

public enum GameState {
    Day,
    Night
}

[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour {
    public static GameManager Instance { get; private set; }
    public GameState CurrentGameState { get; private set; } = GameState.Day;
    public float GameTime { get; private set; }
    public int Date { get; private set; } = 1;

    [SerializeField, Min(0.1f)] private float maxDayTime = 300f; //낮 제한시간

    public Action OnGameStart;
    public Action OnDayStart;
    public Action OnNightStart;

    private void Awake() {
        if (Instance != null && Instance != this) {
            Destroy(this.gameObject);
        }
        else {
            Instance = this;
            DontDestroyOnLoad(this.gameObject);
        }
    }

    private void Update() {
        GameTime += Time.deltaTime;
        
        if(GameTime >= maxDayTime && CurrentGameState == GameState.Day) {
            SetNight();
        }
    }

    private void Start() {
        GameStart();
    }

    public void GameStart() {
        Date = 1;
        GameTime = 0;
        CurrentGameState = GameState.Day;

        OnGameStart?.Invoke();
        OnDayStart?.Invoke();
    }

    public void SetDay() {
        Date++;
        GameTime = 0;
        CurrentGameState = GameState.Day;
        
        OnDayStart?.Invoke();
    }

    public void SetNight() {
        GameTime = 0;
        CurrentGameState = GameState.Night;
        
        OnNightStart?.Invoke();
    }
}
