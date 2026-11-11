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
    private GameFlowSettingsSO Pace => Settings;
    /// <summary>하루가 시작되는 시각(분). 설정이 있으면 설정을 따릅니다.</summary>
    public float DayStartMinutes => Pace != null ? Pace.dayStartHour * 60f : startHour * 60f;
    public float DuskMinutes => Pace != null ? Pace.duskHour * 60f : NightStage1StartTime - 60f;
    public float NightStartMinutes => NightStage1StartTime;
    /// <summary>0 = 아침, 1 = 밤이 시작되는 순간.</summary>
    public float DayProgress01 => Mathf.Clamp01(Mathf.InverseLerp(DayStartMinutes, NightStage1StartTime, GameTime));
    /// <summary>0 = 해질녘 전, 1 = 밤. 해질녘 동안 서서히 오릅니다.</summary>
    public float Dusk01 => Mathf.Clamp01(Mathf.InverseLerp(DuskMinutes, NightStage1StartTime, GameTime));
    public float NightStage1StartTime => Pace != null ? Pace.nightHour * 60f : endHour * 60f + nightStage1StartMinute;

    private float NightStage2StartTime {
        get {
            if (Pace != null) return Mathf.Max(Pace.deepNightHour * 60f, NightStage1StartTime + 30f);
            float startTime = nightStage2StartHour * 60f + nightStage2StartMinute;
            if (startTime <= NightStage1StartTime) startTime += 24f * 60f;
            return startTime;
        }
    }

    private float NightStage3StartTime => Pace != null
        ? Mathf.Max(Pace.midnightHour * 60f, NightStage2StartTime + 30f)
        : NightStage2StartTime + nightStage2Duration;

    /// <summary>실제 1초에 흐르는 게임 분.</summary>
    private float GameMinutesPerSecond => Pace != null
        ? (NightStage1StartTime - DayStartMinutes) / Mathf.Max(30f, Pace.dayRealSeconds)
        : gameMinutesPerTick / Mathf.Max(.1f, realSecondsPerTick);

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
            InitializeCampaign();
            GameTime = DayStartMinutes;
        }
    }


    private void Update() {
#if UNITY_EDITOR
        // 편집기 전용 테스트: F10 또는 9 = 낮 시간을 1시간 빨리 감기
        if (IsGameStarted && Phase == DailyPhase.Exploration && UnityEngine.InputSystem.Keyboard.current != null &&
            (UnityEngine.InputSystem.Keyboard.current.f10Key.wasPressedThisFrame || UnityEngine.InputSystem.Keyboard.current.digit9Key.wasPressedThisFrame)) {
            GameTime = Mathf.Min(GameTime + 60f, NightStage3StartTime);
            OnGameTimeChanged?.Invoke();
            UpdateGameState();
        }
#endif
        if (!IsGameStarted || IsGamePaused || Phase != DailyPhase.Exploration || CurrentGameState == GameState.NightStage3) return;

        if (Pace != null) {
            // 부드럽게 흐르는 시계. 10분 단위로만 변경 알림을 보냅니다.
            float before = GameTime;
            float rate = GameMinutesPerSecond;
            // 16차 느림보 시계(떠돌이 상인): 낮(밤이 되기 전)만 천천히 흘러요. 밤은 그대로.
            if (CurrentGameState == GameState.Day) rate /= Bbang.Kitchen.BbangUpgrades.DayLengthScale;
            GameTime = Mathf.Min(GameTime + Time.deltaTime * rate, NightStage3StartTime);
            if (Mathf.FloorToInt(before / 10f) != Mathf.FloorToInt(GameTime / 10f)) OnGameTimeChanged?.Invoke();
            UpdateGameState();
            return;
        }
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
        GameTime = DayStartMinutes;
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
        GameTime = DayStartMinutes;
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

        // 14차: 맞았을 때의 멈칫(0.05배속) 도중이면 멈칫 전 빠르기를 기억합니다(창을 닫아도 느린 채로 남던 버그).
        _timeScaleBeforePause = Bbang.World.BbangHitStop.SettleForPause();
        Time.timeScale = 0f;
        IsGamePaused = true;
        OnGamePaused?.Invoke();
    }

    public void ResumeGame() {
        if (!IsGamePaused) return;

        // 한 번 더 막아 둡니다: 이 게임에서 느린 빠르기로 "계속" 도는 경우는 없어요(멈칫은 0.06초뿐).
        Time.timeScale = _timeScaleBeforePause > 0f && _timeScaleBeforePause < .5f ? 1f : _timeScaleBeforePause;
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
