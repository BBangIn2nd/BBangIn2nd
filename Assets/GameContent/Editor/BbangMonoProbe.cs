#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Bbang.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// 9차: 흑백이 한 프레임이라도 풀리는지 지켜보는 검사기(편집기 전용).
/// 캔버스가 그려지기 바로 직전(Canvas.willRenderCanvases, UI 재구성이 끝난 뒤)마다 화면 캔버스의 모든 그림 · 글자를 훑어
/// - 그림(Image · RawImage 등): 실제로 그려질 재질이 흑백 셰이더가 아닌 것
/// - 글자(TextMeshPro): 정점 색에 색이 남아 있는 것
/// - 월드: 게임 카메라의 후처리가 꺼져 있거나 흑백 볼륨이 꺼진 것
/// 을 ClaudeTools/bridge/audit/mono_{이름}.txt에 적습니다. invoke BbangMonoProbe Begin 이름 → Mark 장면이름 … → End.
/// </summary>
public static class BbangMonoProbe {
    private sealed class Hit { public string Label, Reason; public int Frame, Count; }
    private static readonly Dictionary<string, Hit> Hits = new();
    private static readonly List<Graphic> Scratch = new();
    private static string _name = "probe", _label = "-";
    private static int _frames, _badFrames;
    private static bool _on;
    private static readonly HashSet<string> Labels = new();

    public static string Begin(string name) {
        Hits.Clear();
        Labels.Clear();
        _name = string.IsNullOrEmpty(name) ? "probe" : name;
        _label = "시작";
        _frames = _badFrames = 0;
        if (!_on) { Canvas.willRenderCanvases += Check; _on = true; }
        return "probe on " + _name;
    }

    public static string Mark(string label) {
        _label = label;
        Labels.Add(label);
        return "mark " + label;
    }

    public static string End() {
        if (_on) { Canvas.willRenderCanvases -= Check; _on = false; }
        var sb = new StringBuilder();
        sb.AppendLine($"{_name}: 검사한 프레임 {_frames} · 색이 샌 프레임 {_badFrames} · 문제 {Hits.Count}곳");
        sb.AppendLine("장면: " + string.Join(", ", Labels));
        foreach (var pair in Hits.OrderBy(p => p.Value.Frame))
            sb.AppendLine($"[{pair.Value.Label}] 프레임 {pair.Value.Frame} ×{pair.Value.Count} {pair.Key} :: {pair.Value.Reason}");
        string dir = Path.Combine(Directory.GetCurrentDirectory(), "ClaudeTools", "bridge", "audit");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "mono_" + _name + ".txt"), sb.ToString());
        return $"probe off {_name}: frames={_frames} bad={_badFrames} spots={Hits.Count}";
    }

    private static void Check() {
        if (!Application.isPlaying) return;
        var mono = BbangMonochrome.Material;
        if (mono == null) return;
        _frames++;
        bool bad = false;
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) {
            if (canvas == null || !canvas.isRootCanvas || !canvas.isActiveAndEnabled || canvas.renderMode == RenderMode.WorldSpace) continue;
            canvas.GetComponentsInChildren(false, Scratch);
            foreach (var g in Scratch) {
                if (g == null || !g.isActiveAndEnabled || g is TMP_SubMeshUI) continue;
                var cr = g.canvasRenderer;
                if (cr == null || cr.cull) continue;
                if (cr.GetInheritedAlpha() * g.color.a < .02f) continue;
                string reason = null;
                if (g is TMP_Text t) {
                    var info = t.textInfo;
                    if (info?.meshInfo != null)
                        foreach (var mi in info.meshInfo) {
                            var cs = mi.colors32;
                            if (cs == null) continue;
                            for (int i = 0; i < Mathf.Min(cs.Length, mi.vertexCount); i++) {
                                var c = cs[i];
                                if (c.a > 8 && (Mathf.Abs(c.r - c.g) > 3 || Mathf.Abs(c.g - c.b) > 3)) { reason = $"글자 색 남음 ({c.r},{c.g},{c.b})"; break; }
                            }
                            if (reason != null) break;
                        }
                    var tint = cr.GetColor();
                    if (reason == null && (Mathf.Abs(tint.r - tint.g) > .02f || Mathf.Abs(tint.g - tint.b) > .02f)) reason = "글자 틴트 색";
                }
                else {
                    var m = cr.materialCount > 0 ? cr.GetMaterial(0) : null;
                    if (m == null || m.shader != mono.shader) {
                        // 거의 투명한 칸(Clear)이나 흰/회색 그림만 있는 건 색이 보이지 않지만, 규칙상 모두 적습니다.
                        var img = g as Image;
                        reason = $"흑백 재질 아님({(m != null ? m.name : "없음")}) {g.GetType().Name}{(img != null && img.sprite != null ? " " + img.sprite.name : "")} 색={ColorUtility.ToHtmlStringRGBA(g.color)}";
                    }
                }
                if (reason == null) continue;
                bad = true;
                string path = PathOf(g.transform);
                if (Hits.TryGetValue(path, out var hit)) hit.Count++;
                else Hits[path] = new Hit { Label = _label, Reason = reason, Frame = Time.frameCount, Count = 1 };
            }
            Scratch.Clear();
        }
        // 월드: 화면에 그리는 게임 카메라는 후처리가 켜져 있어야 흑백 볼륨이 먹습니다.
        foreach (var cam in Camera.allCameras) {
            if (cam == null || cam.cameraType != CameraType.Game || cam.targetTexture != null || !cam.isActiveAndEnabled) continue;
            if (cam.name == "Capture UI Camera") continue; // 시험 캡처용 임시 카메라(UI만 그림)
            var data = cam.GetUniversalAdditionalCameraData();
            if (data == null || data.renderType != CameraRenderType.Base) continue;
            if (!data.renderPostProcessing || (data.volumeLayerMask.value & 1) == 0) {
                bad = true;
                string path = "카메라 " + cam.name;
                if (Hits.TryGetValue(path, out var hit)) hit.Count++;
                else Hits[path] = new Hit { Label = _label, Reason = "후처리 꺼짐(월드가 컬러로 보임)", Frame = Time.frameCount, Count = 1 };
            }
        }
        if (bad) _badFrames++;
    }

    /// <summary>화면에서 이름이 name인 버튼 중 index번째(0부터)를 누릅니다(onClick 호출).</summary>
    public static string Click(string arg) {
        var parts = (arg ?? "").Split(' ');
        string name = parts[0].Replace('_', ' ');
        int index = parts.Length > 1 && int.TryParse(parts[1], out var i) ? i : 0;
        var buttons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .Where(b => b != null && b.isActiveAndEnabled && b.gameObject.name == name)
            .OrderByDescending(b => ((RectTransform)b.transform).position.y).ThenBy(b => ((RectTransform)b.transform).position.x).ToList();
        if (index >= buttons.Count) return $"no button {name} #{index} (found {buttons.Count})";
        buttons[index].onClick.Invoke();
        return $"clicked {name} #{index}";
    }

    // 설정 값(소리 · 흔들림 · 대사 속도)을 시험 전후로 그대로 되돌리기 위한 보관.
    private static readonly string[] FloatKeys = { "bbang.opt.master", "bbang.opt.sfx", "bbang.opt.ambience", "bbang.opt.shake" };
    private static readonly Dictionary<string, float> SavedFloats = new();
    private static int _savedTextSpeed;

    public static string SaveOptions() {
        SavedFloats.Clear();
        foreach (var k in FloatKeys) if (PlayerPrefs.HasKey(k)) SavedFloats[k] = PlayerPrefs.GetFloat(k);
        _savedTextSpeed = PlayerPrefs.GetInt("bbang.opt.textSpeed", 1);
        return "options saved " + string.Join(",", SavedFloats.Select(p => p.Key.Substring(10) + "=" + p.Value.ToString("0.0")));
    }

    public static string RestoreOptions() {
        foreach (var k in FloatKeys) {
            if (SavedFloats.TryGetValue(k, out var v)) PlayerPrefs.SetFloat(k, v);
            else PlayerPrefs.DeleteKey(k);
        }
        PlayerPrefs.SetInt("bbang.opt.textSpeed", _savedTextSpeed);
        PlayerPrefs.Save();
        typeof(BbangOptions).GetField("_loaded", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.SetValue(null, false);
        BbangOptions.Load();
        return $"options restored master={BbangOptions.Master:0.0} sfx={BbangOptions.Sfx:0.0} amb={BbangOptions.Ambience:0.0}";
    }

    private static string PathOf(Transform t) {
        var parts = new List<string>();
        for (int i = 0; t != null && i < 6; i++, t = t.parent) parts.Add(t.name);
        parts.Reverse();
        return string.Join("/", parts);
    }
}
#endif
