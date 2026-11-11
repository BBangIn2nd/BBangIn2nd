using UnityEngine;

/// <summary>
/// 플레이어(식당 사장) 이름. 계약서의 양수인 칸에서 정하고, 대사 · 엔딩 · 이름표에 들어갑니다.
/// 캠페인 저장에 함께 남고, 다음 새 계약 때 쓰도록 마지막 이름을 PlayerPrefs에도 기억합니다.
/// </summary>
public static class BbangProfile {
    public const string DefaultName = "춘팔";
    public const int MaxLength = 8;
    private const string PrefKey = "bbang.playerName";
    private static string _name;

    public static string PlayerName {
        get {
            if (string.IsNullOrEmpty(_name)) _name = Clean(PlayerPrefs.GetString(PrefKey, DefaultName));
            return _name;
        }
        set {
            _name = Clean(value);
            PlayerPrefs.SetString(PrefKey, _name);
            PlayerPrefs.Save();
        }
    }

    /// <summary>저장 파일에서 불러온 이름(기억해 둔 기본값은 바꾸지 않습니다).</summary>
    public static void Restore(string saved) => _name = Clean(saved);

    public static string Clean(string value) {
        if (value == null) return DefaultName;
        value = value.Replace("\n", "").Replace("\r", "").Replace("<", "").Replace(">", "").Trim();
        if (value.Length > MaxLength) value = value.Substring(0, MaxLength);
        return value.Length == 0 ? DefaultName : value;
    }

    /// <summary>문장 속 기본 이름("춘팔")을 지금 이름으로 바꿉니다.</summary>
    public static string Fill(string text) =>
        string.IsNullOrEmpty(text) || PlayerName == DefaultName ? text : text.Replace(DefaultName, PlayerName);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _name = null;
}
