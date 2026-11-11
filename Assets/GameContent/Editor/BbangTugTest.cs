#if UNITY_EDITOR
using System.IO;
using System.Reflection;
using System.Text;
using Bbang.Minigames;
using Bbang.World;
using Key._01.Scripts.Item;
using UnityEngine;
using InputKey = UnityEngine.InputSystem.Key;

/// <summary>
/// 9차: 물가 · 늪 덤불의 당기기 미니게임을 사람처럼 직접 해 보는 자동 플레이어(편집기 전용).
/// A · D를 번갈아 초당 rate번 누르고, "!"가 뜨면 반응 시간(약 0.28초) 뒤에 손을 멈췄다가 "!"가 사라지고 0.22초 뒤에 다시 당깁니다.
/// invoke BbangTugTest Play "난이도 초당횟수 [idle]" → ClaudeTools/bridge/audit/tug.txt에 결과를 한 줄씩 적어요.
/// idle을 붙이면 게이지가 50을 넘은 뒤 2초 동안 손을 놓고, 그동안 게이지가 줄었는지 봅니다.
/// </summary>
public static class BbangTugTest {
    private static TugMinigame _game;
    private static float _rate, _start, _nextPress, _hard;
    private static int _side, _frame = -1;
    private static InputKey _pressKey = InputKey.None;
    private static bool _idleTest, _idleDone;
    private static float _idleFrom = -1f, _idleValue;
    private static readonly StringBuilder Log = new();
    private static float _lastYankSeen = -1f, _valueAtYank;
    private static int _yanks, _yankDrops;
    private static bool _shotTaken;
    private static string _name;
    private static readonly System.Random Rng = new();

    private const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
    private static float Field(string name) => (float)typeof(TugMinigame).GetField(name, F).GetValue(_game);

    public static string Play(string arg) {
        var parts = (arg ?? "").Split(' ');
        _hard = parts.Length > 0 && float.TryParse(parts[0], out var h) ? h : 0f;
        _rate = parts.Length > 1 && float.TryParse(parts[1], out var r) ? r : 5f;
        _idleTest = parts.Length > 2 && parts[2] == "idle";
        _name = $"tug_h{_hard:0.0}_r{_rate:0.0}{(_idleTest ? "_idle" : "")}";
        var world = BbangDayWorld.Instance;
        var style = GatherStyle.당기기;
        var setup = new MinigameSetup {
            Title = "물가 덤불",
            Badge = BbangGather.Badge(0),
            Icon = Bbang.UI.BbangTheme.Icon("hand"),
            Anchor = world != null ? world.Player : null,
            TimeLimit = BbangGather.TimeLimit(style, _hard),
            Difficulty = _hard,
        };
        _game = BbangGather.Open(style, setup, 0, false) as TugMinigame;
        if (_game == null) return "no tug";
        _start = Time.time;
        _nextPress = Time.time + .25f;
        _side = 0;
        _idleDone = false;
        _idleFrom = -1f;
        _lastYankSeen = -1f;
        _yanks = _yankDrops = 0;
        _shotTaken = false;
        BbangMinigame.TestPressed = Pressed;
        UnityEditor.EditorApplication.update -= Watch;
        UnityEditor.EditorApplication.update += Watch;
        return $"playing {_name} limit={setup.TimeLimit:0.0}s";
    }

    /// <summary>미니게임이 매 프레임 "A를 눌렀나?"라고 물으면, 사람처럼 정한 이번 프레임의 키를 돌려줍니다.</summary>
    private static bool Pressed(InputKey key) {
        if (_game == null || !_game.IsRunning) return false;
        if (Time.frameCount != _frame) {
            _frame = Time.frameCount;
            _pressKey = InputKey.None;
            float t = Time.time;
            float yankUntil = Field("_yankUntil");
            float yankStart = yankUntil - .6f;
            // 사람 눈: "!"를 보고 0.28초 뒤에 멈추고, 사라지고 0.22초 뒤에 다시 당깁니다.
            bool paused = t >= yankStart + .28f && t < yankUntil + .22f;
            float value = Field("_value");
            if (_idleTest && !_idleDone && value >= 50f) {
                if (_idleFrom < 0f) { _idleFrom = t; _idleValue = value; }
                if (t - _idleFrom < 2f) paused = true;
                else {
                    _idleDone = true;
                    Log.AppendLine($"  손 놓기 2초: {_idleValue:0.0} → {value:0.0} ({(value >= _idleValue - .01f ? "안 줄어듦" : "줄어듦!")})");
                }
            }
            if (!paused && t >= _nextPress) {
                _pressKey = _side == 0 ? InputKey.A : InputKey.D;
                _side ^= 1;
                float gap = 1f / _rate;
                _nextPress = t + Mathf.Max(.06f, gap + (float)(Rng.NextDouble() - .5) * gap * .5f);
            }
        }
        return key == _pressKey;
    }

    private static void Watch() {
        if (!Application.isPlaying || _game == null) { Stop("중단"); return; }
        float yankUntil = Field("_yankUntil");
        float value = Field("_value");
        if (yankUntil > _lastYankSeen + .01f && Time.time < yankUntil) {
            // 새 "!"가 떴음: 그때 게이지를 적어 두고, 끝났을 때 줄었는지 봅니다.
            _lastYankSeen = yankUntil;
            _valueAtYank = value;
            _yanks++;
        }
        else if (_lastYankSeen > 0f && Time.time >= _lastYankSeen && _valueAtYank >= 0f) {
            if (value < _valueAtYank - .01f) _yankDrops++;
            _valueAtYank = -1f;
        }
        // "!" 한가운데(반응해서 손을 멈춘 뒤)에 한 장 찍습니다.
        if (!_shotTaken && Time.time < yankUntil && Time.time > yankUntil - .15f && value > 10f) {
            _shotTaken = true;
            BbangDevTools.Capture(_name);
        }
        if (!_game.IsRunning) {
            bool ok = false;
            foreach (var t in _game.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)) if (t.name == "Result") ok = t.text.StartsWith("성공");
            Stop($"{(ok ? "성공" : "실패")} {Time.time - _start:0.0}s 게이지 {value:0} 실수 {_game.Mistakes} \"!\" {_yanks}번(그동안 줄어든 적 {_yankDrops}번)");
        }
    }

    private static void Stop(string result) {
        UnityEditor.EditorApplication.update -= Watch;
        BbangMinigame.TestPressed = null;
        string line = $"{_name}: {result}";
        Log.Insert(0, line + "\n");
        string dir = Path.Combine(Directory.GetCurrentDirectory(), "ClaudeTools", "bridge", "audit");
        Directory.CreateDirectory(dir);
        File.AppendAllText(Path.Combine(dir, "tug.txt"), Log.ToString());
        Log.Clear();
        _game = null;
    }

    public static string Clear() {
        string path = Path.Combine(Directory.GetCurrentDirectory(), "ClaudeTools", "bridge", "audit", "tug.txt");
        if (File.Exists(path)) File.Delete(path);
        return "cleared";
    }
}
#endif
