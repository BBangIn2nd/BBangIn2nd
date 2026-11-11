#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using Bbang.Minigames;
using Bbang.World;
using Key._01.Scripts.Item;
using UnityEngine;
using InputKey = UnityEngine.InputSystem.Key;

/// <summary>
/// 15차: 받기(떨어지는 열매 받기) 미니게임을 사람처럼 해 보는 자동 플레이어(편집기 전용).
/// 열매가 보인 뒤 반응 시간(0.25초)이 지나야 쫓아가고, 판단은 0.15초마다 한 번만 바꿔요(사람 손처럼 조금 늦게).
/// 가시는 피하려고 하지 않아요(바구니 위로 떨어지면 그대로 맞음).
/// invoke BbangCatchTest Play "난이도 [숙련도]" → ClaudeTools/bridge/audit/catch.txt에 한 줄씩.
/// </summary>
public static class BbangCatchTest {
    private static CatchMinigame _game;
    private static float _start, _decideAt, _hard, _targetX;
    private static bool _hasTarget;
    private static int _skill;
    private static string _name;
    private const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
    private const float Reaction = .25f;
    private static readonly System.Collections.Generic.Dictionary<Object, float> Seen = new();

    public static string Play(string arg) {
        var parts = (arg ?? "").Split(' ');
        _hard = parts.Length > 0 && float.TryParse(parts[0], out var h) ? h : 0f;
        _skill = parts.Length > 1 && int.TryParse(parts[1], out var s) ? s : 0;
        _name = $"catch_h{_hard:0.0}_s{_skill}";
        var world = BbangDayWorld.Instance;
        var style = GatherStyle.받기;
        var setup = new MinigameSetup {
            Title = "과수원 덤불",
            Badge = BbangGather.Badge(_skill),
            Icon = Bbang.UI.BbangTheme.Icon("apple"),
            Anchor = world != null ? world.Player : null,
            TimeLimit = BbangGather.TimeLimit(style, _hard),
            Difficulty = _hard,
        };
        _game = BbangGather.Open(style, setup, _skill, false) as CatchMinigame;
        if (_game == null) return "no catch";
        _start = Time.time;
        _hasTarget = false;
        Seen.Clear();
        BbangMinigame.TestHeld = Held;
        UnityEditor.EditorApplication.update -= Watch;
        UnityEditor.EditorApplication.update += Watch;
        return $"playing {_name} limit={setup.TimeLimit:0.0}s";
    }

    private static float BasketX => (float)typeof(CatchMinigame).GetField("_basketX", F).GetValue(_game);

    private static void Decide() {
        if (Time.time < _decideAt) return;
        _decideAt = Time.time + .15f;
        var drops = (IList)typeof(CatchMinigame).GetField("_drops", F).GetValue(_game);
        float bestY = float.MaxValue;
        _hasTarget = false;
        foreach (var d in drops) {
            var t = d.GetType();
            var rect = (RectTransform)t.GetField("Rect").GetValue(d);
            bool bad = (bool)t.GetField("Bad").GetValue(d);
            if (rect == null) continue;
            if (!Seen.ContainsKey(rect)) Seen[rect] = Time.time;
            if (bad || Time.time - Seen[rect] < Reaction) continue;
            float y = -rect.anchoredPosition.y; // 클수록 아래(바구니에 가까움)
            if (-y < bestY) { bestY = -y; _targetX = rect.anchoredPosition.x; _hasTarget = true; }
        }
    }

    private static bool Held(InputKey key) {
        if (_game == null || !_game.IsRunning) return false;
        Decide();
        if (!_hasTarget) return false;
        float dx = _targetX - BasketX;
        if (key == InputKey.D) return dx > 14f;
        if (key == InputKey.A) return dx < -14f;
        return false;
    }

    private static void Watch() {
        if (!Application.isPlaying || _game == null) { Stop("중단"); return; }
        if (_game.IsRunning) return;
        bool ok = false;
        foreach (var t in _game.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)) if (t.name == "Result") ok = t.text.StartsWith("성공");
        int caught = (int)typeof(CatchMinigame).GetField("_caught", F).GetValue(_game);
        int need = (int)typeof(CatchMinigame).GetField("_required", F).GetValue(_game);
        int missed = (int)typeof(CatchMinigame).GetField("_missed", F).GetValue(_game);
        int allowed = (int)typeof(CatchMinigame).GetField("_missesAllowed", F).GetValue(_game);
        Stop($"{(ok ? "성공" : "실패")} {Time.time - _start:0.0}s 받음 {caught}/{need} 놓침 {missed}/{allowed}");
    }

    private static void Stop(string result) {
        UnityEditor.EditorApplication.update -= Watch;
        BbangMinigame.TestHeld = null;
        string dir = Path.Combine(Directory.GetCurrentDirectory(), "ClaudeTools", "bridge", "audit");
        Directory.CreateDirectory(dir);
        File.AppendAllText(Path.Combine(dir, "catch.txt"), $"{_name}: {result}\n");
        _game = null;
    }

    /// <summary>열려 있는 끓이기 미니게임을 대신 눌러요(바늘이 구간 가운데보다 낮으면 Space). 게이지가 차는 모습 확인용.</summary>
    public static string Simmer() {
        var game = Object.FindFirstObjectByType<SimmerMinigame>();
        if (game == null) return "no simmer";
        var temp = typeof(SimmerMinigame).GetField("_temp", F);
        var center = typeof(SimmerMinigame).GetField("_bandCenter", F);
        BbangMinigame.TestHeld = k => game != null && game.IsRunning && k == InputKey.Space
                                      && (float)temp.GetValue(game) < (float)center.GetValue(game) - .02f;
        return "holding simmer";
    }

    public static string Clear() {
        string path = Path.Combine(Directory.GetCurrentDirectory(), "ClaudeTools", "bridge", "audit", "catch.txt");
        if (File.Exists(path)) File.Delete(path);
        return "cleared";
    }
}
#endif
