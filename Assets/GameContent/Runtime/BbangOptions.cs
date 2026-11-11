using System.Collections.Generic;
using System.Linq;
using Bbang.FX;
using UnityEngine;

/// <summary>
/// 설정 창의 값(소리 · 화면 · 흔들림 · 대사 속도). PlayerPrefs에 저장되어 게임을 다시 켜도 유지됩니다.
/// </summary>
public static class BbangOptions {
    public static float Master { get; private set; } = 1f;
    public static float Sfx { get; private set; } = .7f;
    public static float Ambience { get; private set; } = .7f;
    public static bool Fullscreen { get; private set; } = true;
    public static int ResolutionIndex { get; private set; } = -1;
    /// <summary>화면 흔들림 배율(0 끔 · .5 약하게 · 1 보통).</summary>
    public static float Shake { get; private set; } = 1f;
    /// <summary>대사 속도 0 느리게 · 1 보통 · 2 빠르게 · 3 바로.</summary>
    public static int TextSpeed { get; private set; } = 1;

    public static float TextSpeedMultiplier => TextSpeed switch { 0 => .6f, 1 => 1f, 2 => 1.9f, _ => 400f };
    public static readonly string[] TextSpeedNames = { "느리게", "보통", "빠르게", "바로" };

    private static bool _loaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot() {
        _loaded = false;
        Load();
    }

    public static void Load() {
        if (_loaded) return;
        _loaded = true;
        Master = Mathf.Clamp01(PlayerPrefs.GetFloat("bbang.opt.master", 1f));
        Sfx = Mathf.Clamp01(PlayerPrefs.GetFloat("bbang.opt.sfx", .7f));
        Ambience = Mathf.Clamp01(PlayerPrefs.GetFloat("bbang.opt.ambience", .7f));
        Fullscreen = PlayerPrefs.GetInt("bbang.opt.fullscreen", Screen.fullScreen ? 1 : 0) == 1;
        ResolutionIndex = PlayerPrefs.GetInt("bbang.opt.resolution", -1);
        Shake = Mathf.Clamp01(PlayerPrefs.GetFloat("bbang.opt.shake", 1f));
        TextSpeed = Mathf.Clamp(PlayerPrefs.GetInt("bbang.opt.textSpeed", 1), 0, 3);
        ApplyAudio();
    }

    private static void Save() {
        PlayerPrefs.SetFloat("bbang.opt.master", Master);
        PlayerPrefs.SetFloat("bbang.opt.sfx", Sfx);
        PlayerPrefs.SetFloat("bbang.opt.ambience", Ambience);
        PlayerPrefs.SetInt("bbang.opt.fullscreen", Fullscreen ? 1 : 0);
        PlayerPrefs.SetInt("bbang.opt.resolution", ResolutionIndex);
        PlayerPrefs.SetFloat("bbang.opt.shake", Shake);
        PlayerPrefs.SetInt("bbang.opt.textSpeed", TextSpeed);
        PlayerPrefs.Save();
    }

    private static float Step(float value, int direction) => Mathf.Clamp01(Mathf.Round((value + direction * .1f) * 10f) / 10f);

    public static void StepMaster(int direction) { Master = Step(Master, direction); ApplyAudio(); Save(); }
    public static void StepSfx(int direction) { Sfx = Step(Sfx, direction); ApplyAudio(); Save(); BbangSfx.Play("click"); }
    public static void StepAmbience(int direction) { Ambience = Step(Ambience, direction); ApplyAudio(); Save(); }
    public static void StepShake(int direction) { Shake = Mathf.Clamp01(Shake + direction * .5f); Save(); }
    public static void StepTextSpeed(int direction) { TextSpeed = (TextSpeed + direction + 4) % 4; Save(); }

    public static void ToggleFullscreen() {
        Fullscreen = !Fullscreen;
        Save();
        ApplyScreen();
    }

    /// <summary>고를 수 있는 해상도(같은 크기는 하나로, 작은 것부터).</summary>
    public static List<Vector2Int> Resolutions {
        get {
            var list = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Where(r => r.x >= 960 && r.y >= 540)
                .Distinct().OrderBy(r => r.x * r.y).ToList();
            var current = new Vector2Int(Screen.width, Screen.height);
            if (list.Count == 0 || !list.Contains(current) && ResolutionIndex < 0) { list.Add(current); list = list.Distinct().OrderBy(r => r.x * r.y).ToList(); }
            return list;
        }
    }

    public static Vector2Int CurrentResolution {
        get {
            var list = Resolutions;
            if (ResolutionIndex >= 0 && ResolutionIndex < list.Count) return list[ResolutionIndex];
            return new Vector2Int(Screen.width, Screen.height);
        }
    }

    public static void StepResolution(int direction) {
        var list = Resolutions;
        if (list.Count == 0) return;
        int index = ResolutionIndex >= 0 && ResolutionIndex < list.Count ? ResolutionIndex : Mathf.Max(0, list.IndexOf(new Vector2Int(Screen.width, Screen.height)));
        ResolutionIndex = (index + direction + list.Count) % list.Count;
        Save();
        ApplyScreen();
    }

    public static void ApplyAudio() {
        AudioListener.volume = Master;
        BbangSfx.Volume = Sfx;
        BbangSfx.AmbienceVolume = Ambience;
    }

    public static void ApplyScreen() {
        var mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        var size = CurrentResolution;
        Screen.SetResolution(size.x, size.y, mode);
    }
}
