using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public enum GameState {
    Day,
    NightStage1,
    NightStage2,
    NightStage3
}

[DefaultExecutionOrder(-100)]
public partial class GameManager : MonoBehaviour {
    public static GameManager Instance { get; private set; }
    public GameState CurrentGameState { get; private set; } = GameState.Day;
    public float GameTime { get; private set; }
    public int Date { get; private set; } = 1;

    public bool IsGameStarted { get; private set; }
    public bool IsGamePaused { get; private set; }
    public bool IsDay => CurrentGameState == GameState.Day;
    public bool IsNight => CurrentGameState != GameState.Day;
    public bool CanFarm => IsGameStarted && Phase == DailyPhase.Exploration && CurrentGameState == GameState.Day;

    public int CurrentHour => Mathf.FloorToInt(GameTime / 60f) % 24;
    public int CurrentMinute => Mathf.FloorToInt(GameTime % 60f);
    public string CurrentTimeText => $"{CurrentHour:00}:{CurrentMinute:00}";

    public float RemainingDayTime => IsDay
        ? Mathf.Max(0f, NightStage1StartTime - GameTime)
        : 0f;

    [SerializeField, Range(0, 23)] private int startHour = 10;

    [SerializeField, InspectorName("Night Stage 1 Start Hour"), Range(1, 24)]
    private int endHour = 21;

    [SerializeField, InspectorName("Night Stage 1 Start Minute"), Range(0, 59)]
    private int nightStage1StartMinute;

    [SerializeField, InspectorName("Night Stage 2 Start Hour"), Range(0, 23)]
    private int nightStage2StartHour = 22;

    [SerializeField, InspectorName("Night Stage 2 Start Minute"), Range(0, 59)]
    private int nightStage2StartMinute;

    [SerializeField, Min(0.1f)] private float realSecondsPerTick = 30f;
    [SerializeField, Min(1)] private int gameMinutesPerTick = 15;

    [SerializeField, InspectorName("Night Stage 3 Start Delay (Game Minutes)"), Min(1)]
    private int nightStage2Duration = 60;

    [SerializeField] private Image blackUI;

    public Action OnGameStart;
    public Action OnDayStart;
    public Action OnNightStart;

    public Action OnNightStage1Start;
    public Action OnNightStage2Start;
    public Action OnNightStage3Start;

    public Action OnGameTimeChanged;
    public Action OnGamePaused;
    public Action OnGameResumed;

    private float _realTimeAccumulator;
    private float _timeScaleBeforePause = 1f;
    private float NightStage1StartTime => endHour * 60f + nightStage1StartMinute;

    private float NightStage2StartTime {
        get {
            float startTime = nightStage2StartHour * 60f + nightStage2StartMinute;
            if (startTime <= NightStage1StartTime) startTime += 24f * 60f;
            return startTime;
        }
    }

    private float NightStage3StartTime => NightStage2StartTime + nightStage2Duration;

    [SerializeField]private GameObject mainMenuUI;

    private void OnValidate() {
        endHour = Mathf.Clamp(endHour, startHour + 1, 24);
        nightStage1StartMinute = Mathf.Clamp(nightStage1StartMinute, 0, 59);
        nightStage2StartHour = Mathf.Clamp(nightStage2StartHour, 0, 23);
        nightStage2StartMinute = Mathf.Clamp(nightStage2StartMinute, 0, 59);
        nightStage2Duration = Mathf.Max(1, nightStage2Duration);
    }

    private void Awake() {
        if (Instance != null && Instance != this) {
            if (blackUI != null) blackUI.gameObject.SetActive(false);
            if (mainMenuUI != null) mainMenuUI.SetActive(false);
            Destroy(this.gameObject);
        }
        else {
            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(this.gameObject);
            GameTime = startHour * 60f;
            InitializeCampaign();
        }
    }


    private void Update() {
        if (!IsGameStarted || IsGamePaused || Phase != DailyPhase.Exploration || CurrentGameState == GameState.NightStage3) return;

        _realTimeAccumulator += Time.deltaTime;
        while (_realTimeAccumulator >= realSecondsPerTick) {
            _realTimeAccumulator -= realSecondsPerTick;
            GameTime = Mathf.Min(GameTime + gameMinutesPerTick, NightStage3StartTime);
            OnGameTimeChanged?.Invoke();
            UpdateGameState();

            if (CurrentGameState == GameState.NightStage3) return;
        }
    }

    public void GameStart() {
        if (IsGameStarted) return;

        if (blackUI != null) blackUI.DOFade(0f, 1f).SetEase(Ease.InOutBack).SetLink(blackUI.gameObject)
            .OnComplete(() => { if (blackUI != null) blackUI.gameObject.SetActive(false); });

        Date = 1;
        GameTime = startHour * 60f;
        _realTimeAccumulator = 0f;
        CurrentGameState = GameState.Day;
        IsGameStarted = true;
        BeginCampaign();

        OnGameStart?.Invoke();
        OnGameTimeChanged?.Invoke();
        OnDayStart?.Invoke();
        
        if (mainMenuUI != null) mainMenuUI.SetActive(false);
    }

    public void SetDay() {
        if (!IsGameStarted || CurrentGameState == GameState.Day) return;

        Date++;
        GameTime = startHour * 60f;
        _realTimeAccumulator = 0f;
        CurrentGameState = GameState.Day;

        OnGameTimeChanged?.Invoke();
        OnDayStart?.Invoke();
    }

    public void SetNight() {
        SetNightStage1();
    }

    public void SetNightStage1() {
        if (!IsGameStarted || CurrentGameState != GameState.Day) return;

        CurrentGameState = GameState.NightStage1;

        OnNightStart?.Invoke();
        OnNightStage1Start?.Invoke();
    }

    public void SetNightStage2() {
        if (!IsGameStarted || CurrentGameState != GameState.NightStage1) return;

        CurrentGameState = GameState.NightStage2;
        OnNightStage2Start?.Invoke();
    }

    public void SetNightStage3() {
        if (!IsGameStarted || CurrentGameState != GameState.NightStage2) return;

        CurrentGameState = GameState.NightStage3;
        OnNightStage3Start?.Invoke();
    }

    public void PauseGame() {
        if (IsGamePaused) return;

        _timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;
        IsGamePaused = true;
        OnGamePaused?.Invoke();
    }

    public void ResumeGame() {
        if (!IsGamePaused) return;

        Time.timeScale = _timeScaleBeforePause;
        IsGamePaused = false;
        OnGameResumed?.Invoke();
    }

    private void UpdateGameState() {
        if (CurrentGameState == GameState.Day && GameTime >= NightStage1StartTime)
            SetNightStage1();
        if (CurrentGameState == GameState.NightStage1 && GameTime >= NightStage2StartTime)
            SetNightStage2();
        if (CurrentGameState == GameState.NightStage2 && GameTime >= NightStage3StartTime)
            SetNightStage3();
    }

    private void OnDestroy() {
        if (Instance != this) return;

        if (IsGamePaused) Time.timeScale = _timeScaleBeforePause;
        DisposeCampaign();
        Instance = null;
    }
}
