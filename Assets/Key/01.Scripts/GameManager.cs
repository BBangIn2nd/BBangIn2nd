using System;
using UnityEngine;

public enum GameState {
    Day,
    Night
}

public class GameManager : MonoBehaviour {
    public static GameManager Instance { get; private set; }
    public GameState CurrentGameState { get; private set; } = GameState.Day;
    public float GameTime { get; private set; }
    public int Date { get; private set; } = 1;

    [SerializeField] private float maxDayTime; //낮 제한시간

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
        
        if(GameTime >= maxDayTime && CurrentGameState != GameState.Day) {
            SetNight();
        }
    }

    public void GameStart() {
        Date = 1;
        GameTime = 0;
        CurrentGameState = GameState.Day;
    }

    public void SetDay() {
        Date++;
        CurrentGameState = GameState.Day;
        
        OnDayStart?.Invoke();
    }

    public void SetNight() {
        CurrentGameState = GameState.Night;
        
        OnNightStart?.Invoke();
    }
}
