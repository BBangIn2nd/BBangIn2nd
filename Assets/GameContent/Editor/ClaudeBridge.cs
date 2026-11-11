#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 편집기 전용 작업 도우미. 프로젝트의 ClaudeTools/bridge/cmd.txt 에 명령을 적어 두면
/// 편집기가 (창이 뒤에 있어도) 읽어서 실행하고, 결과를 ClaudeTools/bridge/out.txt 에 남깁니다.
/// 컴파일 오류는 ClaudeTools/bridge/compile.txt 에 모입니다. 게임에는 들어가지 않습니다.
///
/// 명령(한 줄에 하나): refresh · play · stop · pause · open 씬경로 · shot 이름 · invoke 형식 메서드 [문자열 인자]
///                   menu 메뉴경로 · wait 초 · status
/// </summary>
[InitializeOnLoad]
public static class ClaudeBridge {
    private static readonly string Dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ClaudeTools", "bridge"));
    private static string Cmd => Path.Combine(Dir, "cmd.txt");
    private static string Out => Path.Combine(Dir, "out.txt");
    private static string CompileLog => Path.Combine(Dir, "compile.txt");
    private static double _next;
    private static double _waitUntil;
    private static string[] _queue;
    private static int _at;
    private static readonly StringBuilder Report = new StringBuilder();

    static ClaudeBridge() {
        try { Directory.CreateDirectory(Dir); } catch { return; }
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        CompilationPipeline.compilationStarted -= OnCompileStart;
        CompilationPipeline.compilationStarted += OnCompileStart;
        CompilationPipeline.assemblyCompilationFinished -= OnAssemblyDone;
        CompilationPipeline.assemblyCompilationFinished += OnAssemblyDone;
        CompilationPipeline.compilationFinished -= OnCompileDone;
        CompilationPipeline.compilationFinished += OnCompileDone;
        Append(Path.Combine(Dir, "events.txt"), $"{Stamp()} domain loaded (playing={EditorApplication.isPlaying})");
    }

    private static string Stamp() => DateTime.Now.ToString("HH:mm:ss");

    private static void Append(string path, string line) {
        try { File.AppendAllText(path, line + "\n"); } catch { }
    }

    private static void OnCompileStart(object _) {
        try { File.WriteAllText(CompileLog, $"{Stamp()} compile started\n"); } catch { }
    }

    private static void OnAssemblyDone(string assembly, CompilerMessage[] messages) {
        var sb = new StringBuilder();
        int errors = 0;
        foreach (var m in messages) {
            if (m.type != CompilerMessageType.Error) continue;
            errors++;
            sb.Append($"ERR {m.file}:{m.line}:{m.column} {m.message}\n");
        }
        sb.Insert(0, $"{Stamp()} {Path.GetFileName(assembly)} errors={errors}\n");
        Append(CompileLog, sb.ToString().TrimEnd());
    }

    private static void OnCompileDone(object _) => Append(CompileLog, $"{Stamp()} compile finished");

    private static void Tick() {
        double now = EditorApplication.timeSinceStartup;
        if (now < _next) return;
        _next = now + .4;
        if (_queue != null) { Continue(now); return; }
        if (!File.Exists(Cmd)) return;
        string text;
        try { text = File.ReadAllText(Cmd); File.Delete(Cmd); } catch { return; }
        _queue = text.Replace("\r", "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#")).ToArray();
        _at = 0;
        Report.Clear();
        Report.Append($"{Stamp()} begin ({_queue.Length} commands)\n");
        Continue(now);
    }

    private static void Continue(double now) {
        if (now < _waitUntil) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        while (_queue != null && _at < _queue.Length) {
            string line = _queue[_at++];
            string result;
            try { result = Run(line, now); }
            catch (Exception e) { result = "EXC " + e.GetType().Name + ": " + (e.InnerException?.Message ?? e.Message); }
            Report.Append($"{Stamp()} > {line}\n{result}\n");
            Flush();
            if (_waitUntil > now) return; // wait, play and refresh yield a few frames
        }
        Report.Append($"{Stamp()} end\n");
        Flush();
        _queue = null;
    }

    private static void Flush() {
        try { File.WriteAllText(Out, Report.ToString()); } catch { }
    }

    private static string Run(string line, double now) {
        int sp = line.IndexOf(' ');
        string op = sp < 0 ? line : line.Substring(0, sp);
        string arg = sp < 0 ? "" : line.Substring(sp + 1).Trim();
        switch (op) {
            case "status":
                return $"playing={EditorApplication.isPlaying} paused={EditorApplication.isPaused} compiling={EditorApplication.isCompiling} scene={EditorSceneManager.GetActiveScene().path}";
            case "refresh":
                if (EditorApplication.isPlaying) return "skip: playing";
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                _waitUntil = now + 2;
                return "refreshed";
            case "play":
                EditorApplication.isPlaying = true;
                _waitUntil = now + 3;
                return "entering play";
            case "stop":
                EditorApplication.isPlaying = false;
                _waitUntil = now + 2;
                return "stopped";
            case "pause":
                EditorApplication.isPaused = !EditorApplication.isPaused;
                return "paused=" + EditorApplication.isPaused;
            case "open":
                if (EditorApplication.isPlaying) return "skip: playing";
                EditorSceneManager.OpenScene(arg);
                return "opened " + arg;
            case "wait":
                _waitUntil = now + (double.TryParse(arg, out var s) ? s : 1);
                return "waiting " + arg;
            case "shot": {
                string dir = Path.Combine(Dir, "shots");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, (arg.Length > 0 ? arg : "shot") + ".png");
                ScreenCapture.CaptureScreenshot(path);
                _waitUntil = now + 1;
                return "shot " + path;
            }
            case "menu":
                return EditorApplication.ExecuteMenuItem(arg) ? "ran" : "menu not found";
            case "invoke":
                return Invoke(arg);
            default:
                return "unknown command";
        }
    }

    private static string Invoke(string arg) {
        var parts = arg.Split(new[] { ' ' }, 3);
        if (parts.Length < 2) return "usage: invoke Type Method [arg]";
        Type type = null;
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies()) {
            type = asm.GetType(parts[0]);
            if (type != null) break;
        }
        if (type == null) return "type not found";
        var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var methods = type.GetMethods(flags).Where(m => m.Name == parts[1]).ToArray();
        if (methods.Length == 0) return "method not found";
        object value;
        var noArg = methods.FirstOrDefault(m => m.GetParameters().Length == 0);
        var oneArg = methods.FirstOrDefault(m => m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(string));
        if (parts.Length == 3 && oneArg != null) value = oneArg.Invoke(null, new object[] { parts[2] });
        else if (noArg != null) value = noArg.Invoke(null, null);
        else return "no matching overload";
        return "=> " + (value?.ToString() ?? "null");
    }
}
#endif
