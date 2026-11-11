#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;

namespace Bbang {
    /// <summary>
    /// 편집기 전용: 플레이 중 경고 · 오류를 스택과 함께 프로젝트의 Logs/bbang-play.log에 남깁니다.
    /// (게임 창이 최대화돼 있어도 오류 내용을 확인할 수 있게)
    /// </summary>
    internal static class BbangLogTap {
        private static string _path;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Hook() {
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
            try {
                _path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "bbang-play.log"));
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                File.WriteAllText(_path, $"=== Play {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===\n");
            }
            catch { _path = null; }
        }

        private static void OnLog(string message, string stack, LogType type) {
            if (_path == null) return;
            if (type == LogType.Log && !message.StartsWith("[Bbang]")) return;
            try { File.AppendAllText(_path, $"[{DateTime.Now:HH:mm:ss}] {type}: {message}\n{(type == LogType.Log ? "" : stack)}\n"); }
            catch { }
        }
    }
}
#endif
