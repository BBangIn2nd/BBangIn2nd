#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Bbang.World;
using Key._01.Scripts.Item;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 9차: UI 글자 넘침 점검(편집기 전용, ClaudeBridge의 invoke로 부릅니다).
/// 지금 화면의 모든 글자(TextMeshProUGUI)를 훑어 다음을 ClaudeTools/bridge/audit/{이름}.txt에 적습니다.
/// - 틀밖: 글자가 들어 있는 칸(가장 가까운 그림 틀)의 테두리를 넘어감
/// - 칸밖: 글자가 자기 칸보다 커서 삐져나감(줄바꿈 없음 · 넘침 허용일 때)
/// - …잘림: 말줄임으로 잘림
/// - 겹침: 다른 글자와 겹침
/// - 화면밖: 화면 가장자리를 넘어감
/// </summary>
public static class BbangUiAudit {
    private static string Dir => Path.Combine(Directory.GetCurrentDirectory(), "ClaudeTools", "bridge", "audit");

    public static string Overflow(string name) {
        Directory.CreateDirectory(Dir);
        var sb = new StringBuilder();
        var seen = new List<(TMP_Text text, Rect rect, Canvas canvas)>();
        int issues = 0, total = 0;
        Canvas.ForceUpdateCanvases();
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) {
            if (canvas == null || !canvas.isRootCanvas || !canvas.isActiveAndEnabled || canvas.renderMode == RenderMode.WorldSpace) continue;
            float sf = Mathf.Max(.01f, canvas.scaleFactor);
            float sw = Screen.width / sf, sh = Screen.height / sf;
            foreach (var t in canvas.GetComponentsInChildren<TextMeshProUGUI>(false)) {
                if (t == null || !t.isActiveAndEnabled || t.color.a < .05f || Alpha(t.transform) < .3f) continue;
                t.ForceMeshUpdate();
                string plain = t.GetParsedText();
                if (string.IsNullOrWhiteSpace(plain)) continue;
                var tb = t.textBounds;
                if (tb.size.x <= .5f || tb.size.y <= .5f) continue;
                total++;
                var rt = t.rectTransform;
                Rect text = ScreenRect(rt, tb.min, tb.max, sf);
                Rect own = ScreenRect(rt, rt.rect.min, rt.rect.max, sf);
                var found = new List<string>();
                if (t.isTextTruncated) found.Add("…잘림");
                float vtol = Mathf.Max(8f, t.fontSize * .3f);
                if (t.overflowMode == TextOverflowModes.Overflow && (text.width > own.width + 3f || text.height > own.height + vtol * 2f))
                    found.Add($"칸밖 {text.width - own.width:0}x{text.height - own.height:0}");
                var box = Container(t.transform, out var inner, out bool masked);
                if (box != null) {
                    Rect br = ScreenRect(box, inner.min, inner.max, sf);
                    float l = br.xMin - text.xMin, r = text.xMax - br.xMax, b = br.yMin - text.yMin, tp = text.yMax - br.yMax;
                    // 스크롤 칸(마스크) 위아래로 가려진 줄은 정상(스크롤해서 봄). 가로로 넘치는 것만 봅니다.
                    if (masked) { b = tp = 0f; if (text.yMax < br.yMin || text.yMin > br.yMax) l = r = 0f; }
                    if (l > 2f || r > 2f || b > vtol || tp > vtol)
                        found.Add($"틀밖[{box.name}] L{l:0} R{r:0} B{b:0} T{tp:0}");
                }
                // 스크롤 마스크 밖으로 가려진 줄은 화면 밖 · 겹침 검사에서 뺍니다.
                if (HiddenByMask(t.transform, text, sf)) { if (found.Count == 0) continue; }
                else if (text.xMin < -2f || text.yMin < -2f || text.xMax > sw + 2f || text.yMax > sh + 2f) found.Add("화면밖");
                seen.Add((t, text, canvas));
                if (found.Count == 0) continue;
                issues++;
                sb.AppendLine($"{PathOf(t.transform)} \"{Short(plain)}\" size={t.fontSize:0} :: {string.Join(" · ", found)}");
            }
        }
        // 서로 겹치는 글자(같은 캔버스, 서로 부모 · 자식이 아닌 것)
        int overlaps = 0;
        for (int i = 0; i < seen.Count; i++)
            for (int j = i + 1; j < seen.Count; j++) {
                var a = seen[i];
                var b = seen[j];
                if (a.canvas != b.canvas) continue;
                if (a.text.transform.IsChildOf(b.text.transform) || b.text.transform.IsChildOf(a.text.transform)) continue;
                float w = Mathf.Min(a.rect.xMax, b.rect.xMax) - Mathf.Max(a.rect.xMin, b.rect.xMin);
                float h = Mathf.Min(a.rect.yMax, b.rect.yMax) - Mathf.Max(a.rect.yMin, b.rect.yMin);
                if (w <= 5f || h <= Mathf.Max(8f, Mathf.Min(a.text.fontSize, b.text.fontSize) * .35f)) continue;
                overlaps++;
                sb.AppendLine($"겹침 {w:0}x{h:0}: {PathOf(a.text.transform)} \"{Short(a.text.GetParsedText())}\"  <>  {PathOf(b.text.transform)} \"{Short(b.text.GetParsedText())}\"");
            }
        string path = Path.Combine(Dir, name + ".txt");
        File.WriteAllText(path, $"{name}: 글자 {total}개 · 문제 {issues} · 겹침 {overlaps}\n" + sb);
        return $"audit {name}: texts={total} issues={issues} overlaps={overlaps}";
    }

    private static float Alpha(Transform t) {
        float a = 1f;
        for (var p = t; p != null; p = p.parent) {
            var g = p.GetComponent<CanvasGroup>();
            if (g != null) {
                a *= g.alpha;
                if (g.ignoreParentGroups) break;
            }
        }
        return a;
    }

    /// <summary>글자를 담은 가장 가까운 그림 틀(보이는 스프라이트가 있는 Image). 테두리 두께의 60%만큼 안쪽을 기준으로 봅니다.</summary>
    private static RectTransform Container(Transform from, out Rect inner, out bool masked) {
        inner = default;
        masked = false;
        for (var p = from.parent; p != null; p = p.parent) {
            var cv = p.GetComponent<Canvas>();
            if (cv != null && cv.isRootCanvas) return null;
            var mask = p.GetComponent<RectMask2D>();
            if (mask != null) { var mr = (RectTransform)p; inner = mr.rect; masked = true; return mr; }
            var img = p.GetComponent<Image>();
            if (img == null || !img.enabled || img.sprite == null || img.color.a < .1f) continue;
            var rt = (RectTransform)p;
            var r = rt.rect;
            Vector4 border = img.type == Image.Type.Sliced || img.type == Image.Type.Tiled
                ? img.sprite.border / Mathf.Max(.0001f, img.pixelsPerUnit * img.pixelsPerUnitMultiplier) * .6f
                : Vector4.zero;
            inner = Rect.MinMaxRect(r.xMin + border.x, r.yMin + border.y, r.xMax - border.z, r.yMax - border.w);
            return rt;
        }
        return null;
    }

    /// <summary>위쪽 어딘가의 마스크(스크롤 칸) 밖에 완전히 가려진 글자인지.</summary>
    private static bool HiddenByMask(Transform from, Rect text, float sf) {
        for (var p = from.parent; p != null; p = p.parent) {
            var cv = p.GetComponent<Canvas>();
            if (cv != null && cv.isRootCanvas) return false;
            if (p.GetComponent<RectMask2D>() == null && p.GetComponent<Mask>() == null) continue;
            var mr = (RectTransform)p;
            Rect m = ScreenRect(mr, mr.rect.min, mr.rect.max, sf);
            if (!m.Overlaps(text)) return true;
        }
        return false;
    }

    private static Rect ScreenRect(RectTransform rt, Vector2 min, Vector2 max, float sf) {
        Vector3 a = rt.TransformPoint(new Vector3(min.x, min.y, 0f));
        Vector3 b = rt.TransformPoint(new Vector3(max.x, max.y, 0f));
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x) / sf, Mathf.Min(a.y, b.y) / sf, Mathf.Max(a.x, b.x) / sf, Mathf.Max(a.y, b.y) / sf);
    }

    private static string PathOf(Transform t) {
        var names = new List<string>();
        for (var p = t; p != null && names.Count < 4; p = p.parent) names.Add(p.name);
        names.Reverse();
        return string.Join("/", names);
    }

    private static string Short(string s) {
        s = (s ?? "").Replace("\n", "⏎");
        return s.Length > 40 ? s.Substring(0, 40) + "…" : s;
    }

    // ── 화면 여는 도우미 ────────────────────────────────────────────
    /// <summary>GameFlowHUD의 문자열 필드를 바꿉니다("_bookTab dex").</summary>
    public static string HudField(string arg) {
        var hud = GameFlowHUD.Instance;
        var parts = (arg ?? "").Split(new[] { ' ' }, 2);
        if (hud == null || parts.Length < 2) return "usage";
        var f = typeof(GameFlowHUD).GetField(parts[0], System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        if (f == null) return "no field";
        object v = f.FieldType == typeof(bool) ? bool.Parse(parts[1]) : f.FieldType == typeof(int) ? int.Parse(parts[1]) : (object)parts[1];
        f.SetValue(hud, v);
        return $"{parts[0]}={v}";
    }

    /// <summary>수첩 › 도감에서 재료 하나(번호, 없으면 첫 재료)의 상세 팝업을 엽니다.</summary>
    public static string Dex(string arg) {
        var hud = GameFlowHUD.Instance;
        var settings = GameManager.Instance != null ? GameManager.Instance.Settings : null;
        if (hud == null || settings == null) return "no hud";
        int.TryParse(arg, out int id);
        var item = settings.items.FirstOrDefault(i => i != null && (id == 0 || i.itemID == id));
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        typeof(GameFlowHUD).GetField("_bookTab", flags)?.SetValue(hud, "dex");
        typeof(GameFlowHUD).GetField("_dexItem", flags)?.SetValue(hud, item);
        typeof(GameFlowHUD).GetMethod("ShowPage", flags)?.Invoke(hud, new object[] { "book", false });
        return "dex " + (item != null ? item.DisplayName : "-");
    }

    /// <summary>채집 미니게임(1 연타 · 2 타이밍 · 3 순서 · 4 받기 · 5 당기기 · 6 캐기)을 가장 긴 이름의 재료로 엽니다.</summary>
    public static string Gather(string arg) {
        int.TryParse(arg, out int i);
        var style = (GatherStyle)Mathf.Clamp(i, 1, 6);
        var settings = GameManager.Instance != null ? GameManager.Instance.Settings : null;
        var item = settings != null ? settings.items.Where(x => x != null && x.Icon != null).OrderByDescending(x => x.DisplayName.Length).FirstOrDefault() : null;
        var world = BbangDayWorld.Instance;
        var setup = new Bbang.Minigames.MinigameSetup {
            Title = item != null ? item.DisplayName + " 채집" : "재료 채집",
            Badge = BbangGather.Badge(item != null ? Key._01.Scripts.Player.PlayerSkillLevel.LevelOf(item) : 0),
            Icon = item != null ? item.Icon : null,
            Anchor = world != null ? world.Player : null,
            TimeLimit = 30f,
        };
        var game = BbangGather.Open(style, setup, 0, false);
        return $"gather {style} {(game != null ? game.GetType().Name : "-")}";
    }

    /// <summary>조리 미니게임(1~10 = 썰기 · 손질 · 볶기 · 굽기 · 끓이기 · 젓기 · 반죽 · 붓기 · 담기 · 으깨기)을 그 방식의 가장 긴 이름 요리로 엽니다.</summary>
    public static string Cook(string arg) {
        int.TryParse(arg, out int i);
        var method = (CookMethod)Mathf.Clamp(i, 1, 10);
        var settings = GameManager.Instance != null ? GameManager.Instance.Settings : null;
        var menu = settings != null && settings.menus != null
            ? settings.menus.Where(m => m != null && m.Method == method).OrderByDescending(m => m.DisplayName.Length).FirstOrDefault() : null;
        if (menu == null) return "no menu for " + method;
        int mastery = Bbang.Kitchen.BbangRecipes.Mastery(menu);
        var setup = new Bbang.Minigames.MinigameSetup { Title = menu.DisplayName, Icon = menu.sprite, TimeLimit = 30f,
            Badge = $"숙련도 {mastery}/{Bbang.Kitchen.BbangRecipes.MaxMastery}" };
        var game = Bbang.Kitchen.BbangCooking.Open(menu, setup, 0, false);
        return $"cook {method} {menu.DisplayName} {(game != null ? game.GetType().Name : "-")}";
    }

    /// <summary>저장 파일을 ClaudeTools/bridge/audit/save_{이름}.json으로 복사하고 날짜 · 돈 · 단계 · 튜토리얼을 알려 줍니다.</summary>
    public static string SaveInfo(string name) {
        string path = System.IO.Path.Combine(Application.persistentDataPath, "bbang-campaign-v1.json");
        if (!File.Exists(path)) return "no save at " + path;
        Directory.CreateDirectory(Dir);
        File.Copy(path, Path.Combine(Dir, "save_" + (string.IsNullOrEmpty(name) ? "now" : name) + ".json"), true);
        var data = JsonUtility.FromJson<GameManager.CampaignSave>(File.ReadAllText(path));
        return $"save date={data.date} phase={data.phase} money={data.money} tutorial={data.tutorial} seed={data.worldSeed} written={File.GetLastWriteTime(path):HH:mm:ss}";
    }

    /// <summary>SaveInfo로 떠 둔 저장(audit/save_{이름}.json)을 되돌려 놓습니다(시험 뒤 사용자 저장 복구용).</summary>
    public static string RestoreSave(string name) {
        string from = Path.Combine(Dir, "save_" + name + ".json");
        if (!File.Exists(from)) return "no backup " + name;
        string path = System.IO.Path.Combine(Application.persistentDataPath, "bbang-campaign-v1.json");
        File.Copy(from, path, true);
        return "restored " + name + " -> " + SaveInfo("restored");
    }

    /// <summary>장소 옛이야기 쪽지(가장 긴 이야기 한 조각)를 엽니다.</summary>
    public static string Story() {
        var hud = GameFlowHUD.Instance;
        if (hud == null) return "no hud";
        string longest = "";
        string title = "";
        foreach (var kind in BbangStories.StoryKinds)
            foreach (var page in BbangStories.For(kind))
                if (page.Length > longest.Length) { longest = page; title = BbangStories.MythTitle(kind); }
        hud.ShowStory(title, null, longest, "scroll");
        return "story " + longest.Length;
    }

    /// <summary>피퍼 대화 상자에 긴 줄을 띄웁니다(대화 상자 넘침 확인용).</summary>
    public static string Talk() {
        var hud = GameFlowHUD.Instance;
        var m = typeof(GameFlowHUD).GetMethod("Say", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (hud == null || m == null) return "no";
        m.Invoke(hud, new object[] { "audit", true, 0, "", new[] {
            "근데 창고 봤어요? 텅텅 비었던데. 오늘 밤 장사하려면 뭐라도 구해 와야겠다. 저기 덤불 보이죠? 가까이 가서 <b>E</b> 눌러서 뒤져 봐요." } });
        return "talk";
    }

    /// <summary>큰 지역 진입 두루마리(Village · Volcano · Jungle · Frost · Crystal).</summary>
    public static string Region(string arg) {
        var hud = GameFlowHUD.Instance;
        if (hud == null || !System.Enum.TryParse<WorldRegion>(arg, out var region)) return "no";
        hud.ShowRegionTitle(region);
        return "region " + region;
    }

    // ── 9차: 미니게임 횟수 · 상태 글자 점검 ─────────────────────────────
    // 게임마다 가장 길게 찍힐 수 있는 값(최대 횟수, 100%, 가장 긴 상태 말)을 넣어 보고
    // (1) 본문 칸 밖으로 나가는지 (2) 먹색 그림(칼 · 틀 · 게이지 등)과 겹쳐 글자가 묻히는지 적습니다.
    private static readonly Dictionary<string, string[]> Worst = new() {
        ["MashMinigame._count"] = new[] { "100%" },
        ["KneadMinigame._count"] = new[] { "100%" },
        ["LassoMinigame._percent"] = new[] { "100%" },
        ["CatchMinigame._count"] = new[] { "8 / 8" },
        ["ChopMinigame._count"] = new[] { "8 / 8" },
        ["StirMinigame._count"] = new[] { "6 / 6바퀴" },
        ["PlateMinigame._count"] = new[] { "5 / 5" },
        ["TossMinigame._count"] = new[] { "눌어붙어요!", "너무 일러요!", "완성!" },
        ["DigMinigame._count"] = new[] { "너무 깊어요!", "돌에 걸렸다!", "캤다!" },
        ["TugMinigame._state"] = new[] { "쑥 빠졌다!", "영차!" },
        ["SimmerMinigame._state"] = new[] { "넘쳤다!", "더 세게", "약하게" },
        ["PourMinigame._state"] = new[] { "잔을 채우세요", "넘친다!", "조금 더!" },
    };

    public static string MinigameWorst(string name) {
        var game = Bbang.Minigames.BbangMinigame.Active;
        if (game == null) return "no minigame";
        Directory.CreateDirectory(Dir);
        const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
        var body = typeof(Bbang.Minigames.BbangMinigame).GetField("Body", F)?.GetValue(game) as RectTransform;
        var card = typeof(Bbang.Minigames.BbangMinigame).GetField("_card", F)?.GetValue(game) as RectTransform;
        if (body == null || card == null) return "no body";
        Canvas.ForceUpdateCanvases();
        var sb = new StringBuilder();
        string type = game.GetType().Name;
        Rect bodyR = ScreenRect(body, body.rect.min, body.rect.max, 1f);
        Rect cardR = ScreenRect(card, card.rect.min, card.rect.max, 1f);
        sb.AppendLine($"{name}: {type} card={R(cardR)} body={R(bodyR)} (화면 픽셀, 아래가 0)");
        int issues = 0;
        foreach (var f in game.GetType().GetFields(F)) {
            if (f.FieldType != typeof(TextMeshProUGUI)) continue;
            var t = f.GetValue(game) as TextMeshProUGUI;
            if (t == null) continue;
            string key = type + "." + f.Name;
            var values = Worst.TryGetValue(key, out var w) ? w : new[] { t.text };
            string widest = null;
            float widestW = -1f;
            foreach (var v in values) {
                t.text = v;
                t.ForceMeshUpdate();
                var tb = t.textBounds;
                Rect r = ScreenRect(t.rectTransform, tb.min, tb.max, 1f);
                if (r.width > widestW) { widestW = r.width; widest = v; }
                var found = new List<string>();
                Rect own = ScreenRect(t.rectTransform, t.rectTransform.rect.min, t.rectTransform.rect.max, 1f);
                if (r.width > own.width + 3f) found.Add($"칸밖 {r.width - own.width:0}px");
                float l = bodyR.xMin - r.xMin, rr = r.xMax - bodyR.xMax, b = bodyR.yMin - r.yMin, tp = r.yMax - bodyR.yMax;
                if (l > 1f || rr > 1f || b > 1f || tp > 1f) found.Add($"본문밖 L{l:0} R{rr:0} B{b:0} T{tp:0}");
                foreach (var img in card.GetComponentsInChildren<Image>(false)) {
                    if (img == null || !img.enabled || img.transform == card || t.transform.IsChildOf(img.transform)) continue;
                    if (img.color.a < .3f || Alpha(img.transform) < .3f) continue;
                    float lum = img.color.r * .3f + img.color.g * .59f + img.color.b * .11f;
                    bool icon = img.type == Image.Type.Simple && img.sprite != null && lum > .8f;
                    if (lum > .55f && !icon) continue; // 밝은 바탕(종이 · 칸)은 글자가 잘 보임
                    Rect ir = ScreenRect(img.rectTransform, img.rectTransform.rect.min, img.rectTransform.rect.max, 1f);
                    float ox = Mathf.Min(r.xMax, ir.xMax) - Mathf.Max(r.xMin, ir.xMin);
                    float oy = Mathf.Min(r.yMax, ir.yMax) - Mathf.Max(r.yMin, ir.yMin);
                    if (ox > 3f && oy > 3f) found.Add($"겹침[{img.name}{(icon ? " 그림" : "")}] {ox:0}x{oy:0}");
                }
                if (found.Count > 0) issues++;
                sb.AppendLine($"  {f.Name} \"{v}\" size={t.fontSize:0} rect={R(r)} {(found.Count == 0 ? "OK" : string.Join(" · ", found))}");
            }
            // 가장 넓은 값을 띄워 둔 채로 찍습니다(게임은 잠시 멈춤).
            t.text = widest;
            t.ForceMeshUpdate();
        }
        Time.timeScale = 0f;
        Canvas.ForceUpdateCanvases();
        sb.Insert(0, $"문제 {issues}\n");
        File.WriteAllText(Path.Combine(Dir, name + ".txt"), sb.ToString());
        BbangDevTools.Capture(name);
        return $"minigame {name}: {type} issues={issues} card={R(cardR)}";
    }

    /// <summary>9차: 떠 있는 미니게임을 바로 성공/실패로 끝냅니다(끝 글자 확인용). 실패 이유는 일부러 긴 말을 넘겨 봅니다.</summary>
    public static string MinigameEnd(string arg) {
        var game = Bbang.Minigames.BbangMinigame.Active;
        if (game == null) return "no minigame";
        Time.timeScale = 1f;
        const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var t = typeof(Bbang.Minigames.BbangMinigame);
        if (arg == "success") t.GetMethod("Succeed", F).Invoke(game, null);
        else t.GetMethod("Fail", F).Invoke(game, new object[] { "냄비가 넘쳤어요" });
        var result = game.transform.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault(x => x.name == "Result");
        return "ended " + arg + " -> " + (result != null ? result.text : "?");
    }

    /// <summary>9차: 지금 떠 있는 피퍼 대화 줄(전체 글).</summary>
    public static string TalkText() {
        var hud = GameFlowHUD.Instance;
        if (hud == null) return "no hud";
        var f = typeof(GameFlowHUD).GetField("_talkText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var t = f?.GetValue(hud) as TextMeshProUGUI;
        return t != null ? "talk: " + t.text : "no talk";
    }

    private static string R(Rect r) => $"({r.xMin:0},{r.yMin:0})-({r.xMax:0},{r.yMax:0})";

    /// <summary>떠 있는 미니게임을 닫습니다.</summary>
    public static string CloseMinigame() {
        Time.timeScale = 1f;
        var g = Bbang.Minigames.BbangMinigame.Active;
        if (g != null) g.Cancel();
        return g != null ? "closed" : "none";
    }
}
#endif
