#if UNITY_EDITOR
using System.Linq;
using Bbang.World;
using UnityEngine;

/// <summary>
/// 편집기 전용 시험 도구. 게임 빌드에는 들어가지 않습니다.
/// </summary>
public static class BbangDevTools {
    /// <summary>플레이 중 플레이어를 지역(Village · Volcano · Jungle · Frost · Crystal)의 열린 땅으로 옮깁니다.</summary>
    public static string TeleportRegion(string region) {
        var world = BbangDayWorld.Instance;
        if (world == null || world.Data == null || world.Player == null) return "no world";
        if (!System.Enum.TryParse(region, true, out WorldRegion want)) return "unknown region";
        var data = world.Data;
        var rng = new System.Random(region.GetHashCode());
        for (int i = 0; i < 20000; i++) {
            var cell = new Vector2Int(data.Center.x + rng.Next(-data.Half + 8, data.Half - 8), data.Center.y + rng.Next(-data.Half + 8, data.Half - 8));
            if (data.RegionAt(cell) != want || !data.IsOpen(cell.x, cell.y)) continue;
            // 지역 경계보다 조금 안쪽(주변 5칸도 같은 지역)
            bool deep = true;
            for (int o = -5; o <= 5 && deep; o += 5)
                for (int p = -5; p <= 5 && deep; p += 5)
                    if (data.RegionAt(cell.x + o, cell.y + p) != want) deep = false;
            if (!deep) continue;
            var pos = world.CellSurface(cell);
            var body = world.Player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = pos;
            world.Player.position = pos;
            return $"moved to {want} {cell}";
        }
        return "no open cell";
    }

    /// <summary>재료를 가방에 넣습니다. 인자: "itemID 개수" (예: "144 3").</summary>
    public static string Give(string arg) {
        var parts = (arg ?? "").Split(' ');
        if (parts.Length == 0 || !int.TryParse(parts[0], out int id)) return "usage: Give id [count]";
        int count = parts.Length > 1 && int.TryParse(parts[1], out int c) ? c : 1;
        var item = BbangCreatures.Item(id);
        var world = BbangDayWorld.Instance;
        var inv = world != null && world.PlayerComponent != null ? world.PlayerComponent.InventoryCompo : Object.FindFirstObjectByType<Key._01.Scripts.Player.PlayerInventory>();
        if (item == null || inv == null) return "missing item or inventory";
        return inv.AddItem(item, count) ? $"gave {item.DisplayName} x{count}" : "bag full";
    }

    /// <summary>근처 짐승 목록(시험용).</summary>
    public static string Creatures() =>
        string.Join(", ", BbangCreature.Live.Where(c => c != null).Select(c => c.Species.Name + (c.IsDead ? "(dead)" : ""))) + $" [{BbangCreature.Live.Count}]";

    // ── 사냥 시험: 짐승을 바로 옆에 풀고 칼로 베어 고기가 가방에 들어오는지 봅니다. ──
    private static BbangCreature _prey;
    private static int _swings;
    private static double _nextSwing;
    private static string _report = "";

    public static string TestHunt(string speciesId) {
        var world = BbangDayWorld.Instance;
        var species = BbangCreatures.Find(speciesId);
        if (world == null || world.Player == null || species == null) return "no world or species";
        var pos = world.Player.position + new Vector3(.7f, 0f, 0f);
        _prey = BbangCreature.Spawn(world, species, pos, world.Forage != null ? world.Forage.transform : null);
        _swings = 0;
        _nextSwing = UnityEditor.EditorApplication.timeSinceStartup + .6;
        _report = $"spawned {species.Name} hp={species.Hp}";
        UnityEditor.EditorApplication.update -= HuntTick;
        UnityEditor.EditorApplication.update += HuntTick;
        return _report;
    }

    private static void HuntTick() {
        if (!Application.isPlaying) { UnityEditor.EditorApplication.update -= HuntTick; return; }
        if (UnityEditor.EditorApplication.timeSinceStartup < _nextSwing) return;
        _nextSwing = UnityEditor.EditorApplication.timeSinceStartup + .6;
        var world = BbangDayWorld.Instance;
        var melee = world != null && world.PlayerComponent != null ? world.PlayerComponent.GetComponent<BbangMelee>() : null;
        if (_prey == null || _prey.IsDead || _swings >= 10 || melee == null) {
            var inv = world != null && world.PlayerComponent != null ? world.PlayerComponent.InventoryCompo : null;
            _report += $" | swings={_swings} dead={(_prey == null || _prey.IsDead)} bag=" + (inv != null ? string.Join(",", inv.InventoryDict.Select(p => p.Key.DisplayName + "x" + p.Value)) : "?");
            UnityEditor.EditorApplication.update -= HuntTick;
            return;
        }
        // 9차: 맞은 짐승은 달아나므로 쫓아가는 셈 치고 바로 옆으로 붙습니다.
        Vector3 gap = world.Player.position - _prey.transform.position;
        gap.z = 0f;
        if (gap.magnitude > .8f) MovePlayer(_prey.transform.position + gap.normalized * .7f);
        Vector2 dir = ((Vector2)(_prey.HitPoint - (melee.transform.position + Vector3.up * .4f))).normalized;
        melee.Swing(dir);
        _swings++;
    }

    public static string Report() => _report;

    /// <summary>9차: 플레이어가 오른쪽에서 한 대 맞은 것처럼(맞았을 때 연출 확인용).</summary>
    public static string Hurt() {
        var world = BbangDayWorld.Instance;
        var p = world != null ? world.PlayerComponent : null;
        if (p == null || p.HealthCompo == null) return "no player";
        p.HealthCompo.TakeDamage(10, (Vector2)world.Player.position + Vector2.right);
        return $"hp={p.HealthCompo.CurrentHealth}/{p.HealthCompo.MaxHealth} timeScale={Time.timeScale:0.00}";
    }

    /// <summary>9차: 가방 단계를 바로 맞춥니다(가방 칸 수 · HUD 가방 막대 확인용).</summary>
    public static string BagLevel(string arg) {
        int.TryParse(arg, out int level);
        var f = typeof(Bbang.Kitchen.BbangUpgrades).GetField("Levels", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
        if (f?.GetValue(null) is int[] levels) levels[(int)Bbang.Kitchen.UpgradeKind.Bag] = Mathf.Clamp(level, 0, 4);
        Bbang.Kitchen.BbangUpgrades.Apply();
        return $"bag slots={Bbang.Kitchen.BbangUpgrades.BagSlots} inv={GameManager.Instance.Inventory.MaxInventorySize}";
    }

    public static string TimeScale() => $"timeScale={Time.timeScale:0.00}";

    /// <summary>9차: 4 / F8 테스트 키와 같은 일(돈 +500,000원).</summary>
    public static string Money() {
        var hud = GameFlowHUD.Instance;
        if (hud == null) return "no hud";
        hud.TestGiveMoney();
        var game = GameManager.Instance;
        return $"money={game.Inventory.CurrentMoney:N0} debt={game.DebtRemaining:N0}";
    }

    /// <summary>9차: 칼을 한 번 휘두르고 바로 찍습니다(베기 그림 확인용).</summary>
    public static string SwingShot(string name) {
        var world = BbangDayWorld.Instance;
        var melee = world != null && world.PlayerComponent != null ? world.PlayerComponent.GetComponent<BbangMelee>() : null;
        if (melee == null) return "no melee";
        melee.Swing(Vector2.right);
        return Capture(name);
    }

    /// <summary>짐승을 바로 옆에 풀기만 합니다(다가갔을 때 뜨는 좌클릭 표시 확인용).</summary>
    public static string SpawnNear(string speciesId) {
        var world = BbangDayWorld.Instance;
        var species = BbangCreatures.Find(speciesId);
        if (world == null || world.Player == null || species == null) return "no world or species";
        // 식당 문 같은 E 대상에서 조금 떨어진 곳으로 옮긴 뒤 풉니다.
        MovePlayer(world.Player.position + new Vector3(0f, -2.2f, 0f));
        var c = BbangCreature.Spawn(world, species, world.Player.position + new Vector3(.9f, 0f, 0f), world.Forage != null ? world.Forage.transform : null);
        return $"spawned {species.Name} at {c.transform.position}";
    }

    private static void MovePlayer(Vector3 to) {
        var world = BbangDayWorld.Instance;
        if (world == null || world.Player == null) return;
        to.z = world.Player.position.z;
        var rb = world.Player.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.position = to; rb.linearVelocity = Vector2.zero; }
        world.Player.position = to;
    }

    /// <summary>근처 떨어진 물건(고기)을 모두 줍습니다.</summary>
    public static string Pickup() {
        var world = BbangDayWorld.Instance;
        var inv = world != null && world.PlayerComponent != null ? world.PlayerComponent.InventoryCompo : null;
        if (inv == null) return "no inventory";
        int n = 0;
        foreach (var drop in Object.FindObjectsByType<BbangDroppedItem>(FindObjectsSortMode.None)) {
            if (((Vector2)(drop.transform.position - world.Player.position)).sqrMagnitude > 9f) continue;
            drop.Interact(inv); n++;
        }
        return $"picked {n} | bag=" + string.Join(",", inv.InventoryDict.Select(p => p.Key.DisplayName + "x" + p.Value));
    }

    /// <summary>식당 문 앞으로 돌아갑니다.</summary>
    public static string GoHome() {
        var world = BbangDayWorld.Instance;
        if (world == null || world.Player == null) return "no world";
        var body = world.Player.GetComponent<Rigidbody2D>();
        if (body != null) body.position = world.PlayerStart;
        world.Player.position = world.PlayerStart;
        return "home " + world.PlayerStart;
    }

    /// <summary>튜토리얼 대화를 끕니다(Esc 두 번과 같음).</summary>
    public static string SkipTutorial() {
        var hud = GameFlowHUD.Instance;
        if (hud == null) return "no hud";
        var m = typeof(GameFlowHUD).GetMethod("SkipTutorial", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (m == null) return "no method";
        m.Invoke(hud, null);
        return "skipped";
    }

    /// <summary>HUD 화면 열기(prepare · shop · realty · research · settings · dex …). 시험용.</summary>
    public static string Page(string page) {
        var hud = GameFlowHUD.Instance;
        if (hud == null) return "no hud";
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        foreach (var name in new[] { "_realtyReturn", "_shopReturn" }) {
            var f = typeof(GameFlowHUD).GetField(name, flags);
            if (f != null && f.FieldType == typeof(string)) f.SetValue(hud, "prepare");
        }
        if (page == "settings") { hud.OpenSettings("prepare"); return "settings"; }
        var m = typeof(GameFlowHUD).GetMethod("ShowPage", flags);
        if (m == null) return "no ShowPage";
        m.Invoke(hud, new object[] { page, false });
        return "page " + page;
    }

    /// <summary>준비 화면의 "영업 시작"과 같습니다.</summary>
    public static string StartService() {
        var hud = GameFlowHUD.Instance;
        var game = GameManager.Instance;
        if (game == null) return "no game";
        if (hud != null) {
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(GameFlowHUD).GetField("_page", flags)?.SetValue(hud, "");
            var layer = typeof(GameFlowHUD).GetField("_modalLayer", flags)?.GetValue(hud) as RectTransform;
            if (layer != null) Bbang.UI.BbangUI.Clear(layer);
        }
        game.ResumeGame();
        game.StartService();
        return "service started";
    }

    /// <summary>주방에서 요리 하나를 바로 시작해 봅니다(메뉴 에셋 이름). 재료 확인 없이 미니게임만 엽니다.</summary>
    public static string TestCook(string menuName) {
        var kitchen = Bbang.Kitchen.BbangKitchen.Instance;
        var settings = GameManager.Instance != null ? GameManager.Instance.Settings : null;
        var menu = settings != null && settings.menus != null ? settings.menus.FirstOrDefault(m => m != null && m.name == menuName) : null;
        if (menu == null) return "no menu";
        var setup = new Bbang.Minigames.MinigameSetup {
            Title = Bbang.Kitchen.BbangCooking.Verb(menu.Method) + " · " + menu.DisplayName,
            Subtitle = Bbang.Kitchen.BbangCooking.Name(menu.Method),
            Icon = menu.sprite,
            TimeLimit = 12f,
            OnSuccess = () => Debug.Log("[Dev] cook ok " + menu.name),
            OnFail = () => Debug.Log("[Dev] cook fail " + menu.name),
        };
        var game = Bbang.Kitchen.BbangCooking.Open(menu, setup, 0, false);
        return game != null ? $"opened {game.GetType().Name} method={menu.Method} glass={menu.Glass} station={menu.Station}" : "open failed";
    }

    /// <summary>8차 알바 시험: "s c" = 서빙 s명 · 주방 c명으로 맞춥니다(돈 확인 없음).</summary>
    public static string Staff(string arg) {
        var parts = (arg ?? "").Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
        int s = parts.Length > 0 && int.TryParse(parts[0], out int a) ? a : 1;
        int c = parts.Length > 1 && int.TryParse(parts[1], out int b) ? b : 1;
        Bbang.Kitchen.BbangStaff.TestSet(s, c);
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        return $"staff server={Bbang.Kitchen.BbangStaff.Count(Bbang.Kitchen.StaffRole.Server)} cook={Bbang.Kitchen.BbangStaff.Count(Bbang.Kitchen.StaffRole.Cook)} helpers={(k != null ? k.Helpers.Count : -1)}";
    }

    /// <summary>시험용: 날짜를 바꿉니다(저장은 하지 않음).</summary>
    public static string SetDate(string arg) {
        var game = GameManager.Instance;
        if (game == null || !int.TryParse(arg, out int d)) return "no game";
        typeof(GameManager).GetProperty("Date")?.SetValue(game, d);
        return "date " + game.Date;
    }

    /// <summary>시험용: 튜토리얼 플래그(정수)를 바꿉니다.</summary>
    public static string TutFlags(string arg) {
        if (int.TryParse(arg, out int f)) BbangRunState.TutorialFlags = f;
        return "flags " + BbangRunState.TutorialFlags;
    }

    /// <summary>시험용: 떠 있는 대화를 한 줄 넘깁니다(글자가 찍히는 중이면 먼저 다 보여 줌).</summary>
    public static string TalkNext() {
        var hud = GameFlowHUD.Instance;
        if (hud == null) return "no hud";
        var m = typeof(GameFlowHUD).GetMethod("AdvanceTalk", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        m?.Invoke(hud, null);
        m?.Invoke(hud, null);
        return "talk next";
    }

    /// <summary>시험용: 오늘 영업을 바로 마칩니다(쉬어가기 창의 "오늘 영업 마치기").</summary>
    public static string EndService() {
        var game = GameManager.Instance;
        if (game == null) return "no game";
        game.ResumeGame();
        game.EndService();
        return "end service";
    }

    /// <summary>시험용: 포획 미니게임을 그 짐승 난이도로 엽니다(결과는 아무 데도 안 씀).</summary>
    public static string TestLasso(string speciesId) {
        var species = BbangCreatures.Find(speciesId);
        if (species == null) return "no species";
        var world = BbangDayWorld.Instance;
        var setup = new Bbang.Minigames.MinigameSetup {
            Title = species.Name + " 포획",
            Anchor = world != null ? world.Player : null,
            TimeLimit = 12f,
            Difficulty = species.Difficulty,
        };
        var game = Bbang.Minigames.BbangMinigame.Open<Bbang.Minigames.LassoMinigame>(setup, 0, false);
        game.Difficulty = species.Difficulty;
        return "lasso " + species.Name + " d=" + species.Difficulty;
    }

    /// <summary>시험용: 보상 카드를 하나 띄웁니다(아는 요리 중 첫 번째).</summary>
    public static string TestSpot() {
        var hud = GameFlowHUD.Instance;
        var menu = Bbang.Kitchen.BbangRecipes.Known.FirstOrDefault();
        if (hud == null || menu == null) return "no hud/menu";
        hud.Spotlight(menu.sprite, "", menu.DisplayName, "");
        return "spot " + menu.DisplayName;
    }

    /// <summary>알바 · 주문 상태 한 줄 요약.</summary>
    public static string StaffReport() {
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        if (k == null) return "no kitchen";
        var hs = string.Join(" | ", k.Helpers.Where(h => h != null).Select(h =>
            $"{h.Role} g={h.Grid.x:0.0},{h.Grid.y:0.0} carry={(h.Carrying != null ? h.Carrying.Menu.DisplayName : "-")} st={(h.Station != null ? h.Station.Label : "-")} guest={(h.Guest != null ? h.Guest.Table.Number.ToString() : "-")} [{h.DebugState}]"));
        return $"serving={k.Serving} guests={k.Guests.Count} orders={k.Orders.Count} served={k.Served} lost={k.Lost} :: {hs}";
    }

    /// <summary>지금 서 있는 곳의 지역 · 지형.</summary>
    public static string Where() {
        var world = BbangDayWorld.Instance;
        if (world == null) return "no world";
        var cell = world.PlayerCell;
        var zone = world.ZoneHere;
        return $"{cell} region={world.Data.RegionAt(cell)} biome={world.Data.At(cell)} zone={(zone != null ? zone.Name + " [" + zone.Main?.DisplayName + "/" + zone.Second?.DisplayName + "]" : "-")}";
    }

    /// <summary>
    /// 창이 가려져 있거나 최소화돼도 찍히는 화면 캡처(1920x1080). UI 캔버스를 잠깐 카메라 모드로 바꿔
    /// 메인 카메라와 함께 렌더 텍스처에 그린 뒤 Logs/BbangTools/shots/{name}.png로 저장합니다.
    /// </summary>
    public static string Capture(string name) {
        var cam = Camera.main;
        if (cam == null) return "no camera";
        if (string.IsNullOrEmpty(name)) name = "capture";
        const int W = 1920, H = 1080;
        const int uiMask = 1 << 5;
        // 1) 월드만(UI 층 빼고) 메인 카메라로
        var world = Grab(cam, W, H, cam.cullingMask & ~uiMask);
        // 2) UI만: 임시 카메라에 캔버스를 붙여 투명 배경에 그립니다(깊이 · 정렬 문제 없이 항상 월드 위).
        var go = new GameObject("Capture UI Camera");
        var ui = go.AddComponent<Camera>();
        ui.orthographic = true;
        ui.orthographicSize = 5f;
        ui.transform.position = new Vector3(0f, 0f, -5000f);
        ui.nearClipPlane = .1f;
        ui.farClipPlane = 100f;
        ui.clearFlags = CameraClearFlags.SolidColor;
        ui.backgroundColor = new Color(0f, 0f, 0f, 0f);
        var changed = new System.Collections.Generic.List<(Canvas canvas, RenderMode mode, Camera cam, float plane, int layer)>();
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) {
            if (!canvas.isRootCanvas || !canvas.isActiveAndEnabled || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            changed.Add((canvas, canvas.renderMode, canvas.worldCamera, canvas.planeDistance, canvas.gameObject.layer));
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = ui;
            canvas.planeDistance = 10f;
            canvas.gameObject.layer = 5;
        }
        Texture2D overlay = null;
        try {
            Canvas.ForceUpdateCanvases();
            overlay = Grab(ui, W, H, uiMask);
        }
        finally {
            foreach (var (canvas, mode, c, plane, layer) in changed) {
                if (canvas == null) continue;
                canvas.renderMode = mode;
                canvas.worldCamera = c;
                canvas.planeDistance = plane;
                canvas.gameObject.layer = layer;
            }
            Object.DestroyImmediate(go);
        }
        if (name.Contains("dbg")) {
            string d = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "Logs", "BbangTools", "shots");
            System.IO.Directory.CreateDirectory(d);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(d, name + "_world.png"), world.EncodeToPNG());
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(d, name + "_ui.png"), overlay.EncodeToPNG());
        }
        // 3) 합성: UI는 투명 검정 위에 알파 섞기로 그려져 rgb = c·a, a = a² 가 됩니다.
        var wp = world.GetPixels32();
        var up = overlay.GetPixels32();
        for (int i = 0; i < wp.Length; i++) {
            float a = Mathf.Sqrt(up[i].a / 255f);
            wp[i] = new Color32((byte)Mathf.Clamp(up[i].r + wp[i].r * (1f - a), 0, 255), (byte)Mathf.Clamp(up[i].g + wp[i].g * (1f - a), 0, 255),
                (byte)Mathf.Clamp(up[i].b + wp[i].b * (1f - a), 0, 255), 255);
        }
        world.SetPixels32(wp);
        world.Apply();
        string dir = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "Logs", "BbangTools", "shots");
        System.IO.Directory.CreateDirectory(dir);
        string path = System.IO.Path.Combine(dir, name + ".png");
        System.IO.File.WriteAllBytes(path, world.EncodeToPNG());
        Object.DestroyImmediate(world);
        Object.DestroyImmediate(overlay);
        return "captured " + path + " canvases=" + string.Join(",", changed.Select(c => c.canvas != null ? c.canvas.name + "@" + c.layer : "?"));
    }

    private static Texture2D Grab(Camera cam, int w, int h, int mask) {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var oldTarget = cam.targetTexture;
        int oldMask = cam.cullingMask;
        var prev = RenderTexture.active;
        try {
            cam.cullingMask = mask;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            return tex;
        }
        finally {
            RenderTexture.active = prev;
            cam.targetTexture = oldTarget;
            cam.cullingMask = oldMask;
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }

    /// <summary>가방을 채우고 "가방이 가득 찼어요" 창을 띄웁니다(시험용).</summary>
    public static string SwapTest() {
        string bag = FillBag("100 103:7 116:12 144:3 152 162:16 201:2 119:4");
        var hud = GameFlowHUD.Instance;
        var item = BbangCreatures.Item(170);
        if (hud == null || item == null) return "no hud";
        return bag + " | offer=" + hud.OfferBagSwap(item, 2, null, null);
    }

    /// <summary>낮을 끝내고 오후 준비로(귀가와 같음).</summary>
    public static string EnterPrep() {
        var hud = GameFlowHUD.Instance;
        var game = GameManager.Instance;
        if (hud == null || game == null) return "no game";
        hud.RunTransition(() => game.EnterPreparation());
        return "prep";
    }

    /// <summary>아는 요리 재료를 창고에 3접시분씩 채웁니다(밤 F9와 같음).</summary>
    public static string Stock() {
        var game = GameManager.Instance;
        if (game == null) return "no game";
        foreach (var menu in Bbang.Kitchen.BbangRecipes.Known)
            foreach (var pair in Bbang.Kitchen.BbangRecipes.Ingredients(menu)) game.Inventory.GiveBackIngredient(pair.Key, 3);
        return "stocked " + game.Inventory.StorageDict.Count;
    }

    /// <summary>정산 화면의 "다음 날"과 같습니다.</summary>
    public static string NextDay() {
        var hud = GameFlowHUD.Instance;
        var game = GameManager.Instance;
        if (hud == null || game == null) return "no game";
        typeof(GameFlowHUD).GetField("_page", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(hud, "");
        hud.RunTransition(() => { game.ResumeGame(); game.StartNextDay(); });
        return "next day";
    }

    /// <summary>하루 단계 · 밤 식당 상태(시험용).</summary>
    public static string Phase() {
        var game = GameManager.Instance;
        if (game == null) return "no game";
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        return $"phase={game.Phase} time={game.CurrentHour:00}:{game.CurrentMinute:00} kitchen={(k != null ? $"serving={k.Serving} remain={k.ServiceRemaining:0} soldout={k.SoldOut} closing={k.Closing} guests={k.Guests.Count} orders={k.Orders.Count} portions={Bbang.Kitchen.BbangKitchen.CountPortions()}" : "-")}";
    }

    /// <summary>현재 페이지를 닫습니다.</summary>
    public static string Close() {
        var hud = GameFlowHUD.Instance;
        if (hud == null) return "no hud";
        var m = typeof(GameFlowHUD).GetMethod("ClosePage", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        m?.Invoke(hud, null);
        return "closed";
    }

    /// <summary>플레이 루프가 도는지 확인(프레임 수 · 시간).</summary>
    public static string Tick() => $"frame={Time.frameCount} t={Time.unscaledTime:0.0} focus={Application.isFocused} bg={Application.runInBackground}";

    /// <summary>에디터가 뒤에 있어도 게임이 계속 돌게 합니다(시험용).</summary>
    public static string RunInBackground() { Application.runInBackground = true; return Tick(); }

    /// <summary>제목 화면의 "이어하기"와 같습니다(저장이 없으면 false).</summary>
    public static string Continue() {
        var hud = GameFlowHUD.Instance;
        var game = GameManager.Instance;
        if (hud == null || game == null) return "no hud";
        hud.RunTransition(() => { if (!game.ContinueCampaign()) Debug.Log("[Dev] no save"); });
        return "continue";
    }

    /// <summary>7차: 특산품 구역 요약(지역별 구역 수 · 재료별 구역 수 · 구역당 덤불 재료 종류).</summary>
    public static string Zones() {
        var zones = BbangZones.Current;
        if (zones == null) return "no zones";
        var sb = new System.Text.StringBuilder();
        foreach (var g in zones.Zones.Where(z => z.Main != null).GroupBy(z => z.Region)) {
            sb.Append($"[{g.Key} {g.Count()}] ");
            sb.Append(string.Join(", ", g.OrderBy(z => z.Distance01).Select(z => $"{z.Name}({z.Main.DisplayName}/{z.Second?.DisplayName} {z.Distance01:0.0})")));
            sb.Append("\n");
        }
        var world = BbangDayWorld.Instance;
        var settings = GameManager.Instance != null ? GameManager.Instance.Settings : null;
        if (settings != null) {
            var missing = settings.items.Where(i => i != null && i.habitat != Key._01.Scripts.Item.ForageHabitat.None && i.forageWeight > 0 && !zones.ZonesWith(i).Any()).Select(i => i.DisplayName);
            sb.Append("uncovered: " + string.Join(", ", missing) + "\n");
        }
        sb.Append("bounties: " + string.Join(", ", BbangRunState.TodayBounties.Select(b => b.Item != null ? b.Item.DisplayName + "x" + b.Count : "?")));
        return sb.ToString();
    }

    /// <summary>10차: 식당 건물의 충돌체 · 그림 · 격자 정보(외관을 새로 그릴 때 치수 맞추기용).</summary>
    public static string HouseInfo() {
        var house = Object.FindFirstObjectByType<Key._01.Scripts.House>();
        if (house == null) return "no house";
        var sb = new System.Text.StringBuilder();
        sb.Append($"house pos={house.transform.position} scale={house.transform.lossyScale}\n");
        foreach (var c in house.GetComponentsInChildren<Collider2D>(true)) {
            sb.Append($"  col {c.GetType().Name} '{c.name}' trig={c.isTrigger} en={c.enabled} bounds={c.bounds.min}..{c.bounds.max}");
            if (c is PolygonCollider2D p) sb.Append(" pts=" + string.Join(" ", p.points.Select(v => (Vector2)c.transform.TransformPoint(v)).Select(v => $"({v.x:0.00},{v.y:0.00})")));
            if (c is BoxCollider2D b) sb.Append($" size={b.size} off={b.offset}");
            sb.Append("\n");
        }
        foreach (var r in house.GetComponentsInChildren<SpriteRenderer>(true))
            sb.Append($"  sr '{r.name}' en={r.enabled} sprite={(r.sprite != null ? r.sprite.name : "-")} bounds={r.bounds.min}..{r.bounds.max} order={r.sortingOrder}\n");
        var sg = house.GetComponentInChildren<UnityEngine.Rendering.SortingGroup>();
        if (sg != null) sb.Append($"  sorting root y={sg.transform.position.y:0.00} layer={sg.sortingLayerName} order={sg.sortingOrder}\n");
        var worldP = BbangDayWorld.Instance;
        var pg = worldP != null && worldP.Player != null ? worldP.Player.GetComponent<UnityEngine.Rendering.SortingGroup>() : null;
        if (pg != null) sb.Append($"  player group layer={pg.sortingLayerName} order={pg.sortingOrder}\n");
        for (var t = house.transform.parent; t != null; t = t.parent) {
            var g = t.GetComponent<UnityEngine.Rendering.SortingGroup>();
            sb.Append($"  parent '{t.name}' pos={t.position} group={(g != null ? g.sortingLayerName + "/" + g.sortingOrder + (g.enabled ? "" : "(off)") : "-")}\n");
        }
        var cam = Camera.main;
        if (cam != null) sb.Append($"  cam sort={cam.transparencySortMode} axis={cam.transparencySortAxis} gs={UnityEngine.Rendering.GraphicsSettings.transparencySortMode}/{UnityEngine.Rendering.GraphicsSettings.transparencySortAxis}\n");
        var worldQ = BbangDayWorld.Instance;
        if (worldQ != null && worldQ.Player != null) {
            for (var t = worldQ.Player.parent; t != null; t = t.parent) {
                var g = t.GetComponent<UnityEngine.Rendering.SortingGroup>();
                if (g != null) sb.Append($"  player parent group '{t.name}' {g.sortingLayerName}/{g.sortingOrder}\n");
            }
            foreach (var r in worldQ.Player.GetComponentsInChildren<SpriteRenderer>(true))
                sb.Append($"  player sr '{r.name}' en={r.enabled} layer={r.sortingLayerName} order={r.sortingOrder}\n");
        }
        var grid = Object.FindFirstObjectByType<Grid>();
        if (grid != null) sb.Append($"grid cell={grid.cellSize} layout={grid.cellLayout} swizzle={grid.cellSwizzle}\n");
        var world = BbangDayWorld.Instance;
        if (world != null && world.Player != null) sb.Append($"player={world.Player.position} start={world.PlayerStart}\n");
        foreach (var c in Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None).Where(c => c.GetComponentInParent<Key._01.Scripts.House>() == null && Vector2.Distance(c.bounds.center, house.transform.position) < 6f).Take(12))
            sb.Append($"  near {c.GetType().Name} '{c.name}' trig={c.isTrigger} bounds={c.bounds.min}..{c.bounds.max}\n");
        return sb.ToString();
    }

    /// <summary>10차 시험: 타이틀에서 새 계약으로 바로 시작합니다(저장을 덮어쓰니 SaveInfo로 먼저 떠 두세요).</summary>
    public static string NewGame() {
        var game = GameManager.Instance;
        var hud = GameFlowHUD.Instance;
        if (game == null || hud == null) return "no game";
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        hud.RunTransition(() => {
            typeof(GameFlowHUD).GetField("_page", flags)?.SetValue(hud, "");
            var layer = typeof(GameFlowHUD).GetField("_modalLayer", flags)?.GetValue(hud) as RectTransform;
            if (layer != null) Bbang.UI.BbangUI.Clear(layer);
            game.NewCampaign();
        });
        return "new game";
    }

    /// <summary>10차 시험: 구인 공고(돈 없이) → 찾아온 사람들 요약.</summary>
    public static string StaffPost() {
        Bbang.Kitchen.BbangStaff.Post();
        return $"posts today={Bbang.Kitchen.BbangStaff.PostsToday} next cost={Bbang.Kitchen.BbangStaff.PostCost} | applicants: " + string.Join(" | ", Bbang.Kitchen.BbangStaff.Applicants.Select(m => $"{m.name} 걸음{m.pace} 손맛{m.taste} 싹싹{m.charm} {m.Wage}원"));
    }

    /// <summary>10차 시험: 찾아온 사람 채용. 인자 "번호 자리"(자리 0 = 서빙, 1 = 주방).</summary>
    public static string StaffHire(string arg) {
        var parts = (arg ?? "").Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
        int i = parts.Length > 0 && int.TryParse(parts[0], out int a) ? a : 0;
        int r = parts.Length > 1 && int.TryParse(parts[1], out int b) ? b : 0;
        var list = Bbang.Kitchen.BbangStaff.Applicants;
        if (i < 0 || i >= list.Count) return "no applicant " + i;
        bool ok = Bbang.Kitchen.BbangStaff.Hire(list[i], (Bbang.Kitchen.StaffRole)r);
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        return $"hire={ok} crew=" + string.Join(" | ", Bbang.Kitchen.BbangStaff.Crew.Select(m => $"{m.name}:{m.Role}")) + $" helpers={(k != null ? k.Helpers.Count : -1)} wages={Bbang.Kitchen.BbangStaff.DailyWages}";
    }

    /// <summary>10차 시험: 저장 → 불러오기 없이 알바 저장 형식만 왕복해 봅니다.</summary>
    public static string StaffRoundTrip() {
        var crew = Bbang.Kitchen.BbangStaff.SaveCrew();
        var apps = Bbang.Kitchen.BbangStaff.SaveApplicants();
        var json = JsonUtility.ToJson(new GameManager.CampaignSave { crew = crew, applicants = apps, staff = new[] { 1, 2 } });
        var back = JsonUtility.FromJson<GameManager.CampaignSave>(json);
        Bbang.Kitchen.BbangStaff.Restore(back.crew, back.applicants, back.staff);
        string after = string.Join(" | ", Bbang.Kitchen.BbangStaff.Crew.Select(m => $"{m.name}:{m.Role}:{m.pace}{m.taste}{m.charm}"));
        // 옛 저장(인원 수만) 옮기기
        var legacy = JsonUtility.FromJson<GameManager.CampaignSave>("{\"staff\":[1,2]}");
        var keep = Bbang.Kitchen.BbangStaff.SaveCrew();
        var keepApps = Bbang.Kitchen.BbangStaff.SaveApplicants();
        Bbang.Kitchen.BbangStaff.Restore(legacy.crew, legacy.applicants, legacy.staff);
        string migrated = string.Join(" | ", Bbang.Kitchen.BbangStaff.Crew.Select(m => $"{m.name}:{m.Role}:{m.pace}{m.taste}{m.charm}"));
        Bbang.Kitchen.BbangStaff.Restore(keep, keepApps, null);
        return $"roundtrip: {after} || legacy: {migrated}";
    }

    /// <summary>10차 시험: 앉아 기다리는 손님 모두에게 별 셋 요리를 바로 내줍니다(웃는 얼굴 확인용 · 계산 없음).</summary>
    public static string GuestSmile() {
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        if (k == null) return "no kitchen";
        int n = 0;
        foreach (var g in k.Guests.ToList())
            if (g != null && g.State == Bbang.Kitchen.GuestState.Waiting && g.Order != null) { g.ReceiveDish(new Bbang.Kitchen.BbangDish(g.Order.Menu, 3)); n++; }
        return "smiled " + n;
    }

    /// <summary>10차 시험: 플레이어를 식당 발자국 기준 자리(u v, 앞 꼭짓점 = 0 0, 뒤 꼭짓점 = 1 1)로 옮깁니다.</summary>
    public static string HouseSpot(string arg) {
        var world = BbangDayWorld.Instance;
        var house = Object.FindFirstObjectByType<Key._01.Scripts.House>();
        var art = house != null ? house.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(r => r.enabled && r.name == "Restaurant Art") : null;
        if (world == null || art == null) return "no house art";
        var v = (arg ?? "0 0").Split(' ', System.StringSplitOptions.RemoveEmptyEntries).Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        float a = 204f / art.sprite.pixelsPerUnit * art.transform.lossyScale.x;
        var f = art.transform.position;
        var to = f + new Vector3((v[0] - v[1]) * a, (v[0] + v[1]) * a, 0f);
        var body = world.Player.GetComponent<Rigidbody2D>();
        if (body != null) body.position = to;
        world.Player.position = to;
        return $"player -> {to} (a={a:0.00})";
    }

    /// <summary>10차 시험: 식당 정렬 묶음의 순서를 바꿔 봅니다(앞뒤 문제 진단용).</summary>
    public static string HouseOrder(string arg) {
        var house = Object.FindFirstObjectByType<Key._01.Scripts.House>();
        var g = house != null ? house.GetComponentInChildren<UnityEngine.Rendering.SortingGroup>() : null;
        if (g == null) return "no group";
        if (int.TryParse(arg, out int o)) g.sortingOrder = o;
        return $"house group '{g.name}' order={g.sortingOrder} y={g.transform.position.y:0.00}";
    }

    /// <summary>10차 진단: 메인 카메라가 쓰는 렌더러 · 파이프라인 · 정렬 방식. 인자 "axis"면 카메라에 (0,1,0) 축 정렬을 직접 겁니다.</summary>
    public static string CamInfo(string arg) {
        var cam = Camera.main;
        if (cam == null) return "no camera";
        if (arg == "axis") { cam.transparencySortMode = TransparencySortMode.CustomAxis; cam.transparencySortAxis = Vector3.up; }
        if (arg == "default") cam.transparencySortMode = TransparencySortMode.Default;
        var data = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        string renderer = "-";
        try { renderer = data != null && data.scriptableRenderer != null ? data.scriptableRenderer.GetType().Name : "-"; } catch (System.Exception e) { renderer = "err " + e.Message; }
        return $"cam '{cam.name}' ortho={cam.orthographic} size={cam.orthographicSize:0.0} pos={cam.transform.position} rot={cam.transform.eulerAngles} sort={cam.transparencySortMode}/{cam.transparencySortAxis} " +
               $"renderer={renderer} type={(data != null ? data.renderType.ToString() : "-")} quality={(QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline.name : "-")} " +
               $"default={(UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline != null ? UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline.name : "-")} level={QualitySettings.GetQualityLevel()}";
    }

    /// <summary>10차 진단: 식당 정렬 묶음 기준점 높이(y)만 옮깁니다(그림은 제자리).</summary>
    public static string HouseRoot(string arg) {
        var house = Object.FindFirstObjectByType<Key._01.Scripts.House>();
        var g = house != null ? house.GetComponentInChildren<UnityEngine.Rendering.SortingGroup>() : null;
        if (g == null || !float.TryParse(arg, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y)) return "no group";
        var kids = new System.Collections.Generic.List<(Transform t, Vector3 p)>();
        foreach (Transform c in g.transform) kids.Add((c, c.position));
        var p0 = g.transform.position;
        g.transform.position = new Vector3(p0.x, y, p0.z);
        foreach (var (t, p) in kids) t.position = p;
        return $"house root y={g.transform.position.y:0.00}";
    }

    /// <summary>10차 진단: 가장 가까운 나무 밑동 기준으로 플레이어를 뒤(+dy) · 앞(-dy)에 세웁니다. 인자 "dy".</summary>
    public static string TreeTest(string arg) {
        var world = BbangDayWorld.Instance;
        if (world == null) return "no world";
        float dy = float.TryParse(arg, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float d) ? d : .3f;
        var me = world.Player.position;
        SpriteRenderer best = null;
        float bd = float.MaxValue;
        foreach (var r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)) {
            if (r.name != "Tree" && r.name != "FruitTree") continue;
            float dd = (r.transform.position - me).sqrMagnitude;
            if (dd < bd) { bd = dd; best = r; }
        }
        if (best == null) return "no tree";
        var to = best.transform.position + new Vector3(.15f, dy, 0f);
        to.z = me.z;
        var body = world.Player.GetComponent<Rigidbody2D>();
        if (body != null) body.position = to;
        world.Player.position = to;
        return $"tree '{best.name}' at {best.transform.position} sortPoint={best.spriteSortPoint} layer={best.sortingLayerName}/{best.sortingOrder} player -> {to}";
    }

    /// <summary>10차 시험: 밤 식당에서 요리사 · 알바를 격자 좌표에 세웁니다. 인자 "cx cy [hx hy]..." (알바는 고용된 순서대로).</summary>
    public static string PlaceActors(string arg) {
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        if (k == null) return "no kitchen";
        var v = (arg ?? "").Split(' ', System.StringSplitOptions.RemoveEmptyEntries).Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        if (v.Length >= 2 && k.Chef != null) k.Chef.Teleport(new Vector2(v[0], v[1]));
        int i = 0;
        foreach (var h in k.Helpers.Where(h => h != null)) {
            int at = 2 + i * 2;
            if (v.Length < at + 2) break;
            h.ResetTo(new Vector2(v[at], v[at + 1]));
            i++;
        }
        return $"placed chef + {i} helpers (W={k.W} D={k.D})";
    }

    /// <summary>가방에 재료를 넣습니다(가방 꽉 참 팝업 시험용). 인자: "id[:개수] ..." (예: "100 103:7 144", 개수 기본 5).</summary>
    public static string FillBag(string arg) {
        var world = BbangDayWorld.Instance;
        var inv = world != null && world.PlayerComponent != null ? world.PlayerComponent.InventoryCompo : Object.FindFirstObjectByType<Key._01.Scripts.Player.PlayerInventory>();
        if (inv == null) return "no inventory";
        int n = 0;
        foreach (var part in (arg ?? "").Split(' ')) {
            var bits = part.Split(':');
            if (!int.TryParse(bits[0], out int id)) continue;
            int count = bits.Length > 1 && int.TryParse(bits[1], out int c) ? c : 5;
            var item = BbangCreatures.Item(id);
            if (item != null && inv.AddItem(item, count)) n += count;
        }
        return $"added {n} | bag=" + string.Join(",", inv.InventoryDict.Select(p => p.Key.DisplayName + "x" + p.Value));
    }

    // ── 14차: 난동꾼 · 밤 체력 시험 ─────────────────────────────────
    /// <summary>아는 요리 재료를 창고에 3개씩(밤 0 키와 같음).</summary>
    public static string FillStock() {
        var game = GameManager.Instance;
        if (game == null) return "no game";
        foreach (var menu in Bbang.Kitchen.BbangRecipes.Known)
            foreach (var pair in Bbang.Kitchen.BbangRecipes.Ingredients(menu)) game.Inventory.GiveBackIngredient(pair.Key, 3);
        return "portions=" + Bbang.Kitchen.BbangKitchen.CountPortions();
    }

    /// <summary>앉아 있는 손님 하나를 난동꾼으로 바꿔 바로 난동을 시작합니다.</summary>
    public static string BrawlNow() {
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        return k != null ? k.DebugRampage() : "no kitchen";
    }

    /// <summary>다음 손님 성격을 고정합니다(0 무작위 · 1 재촉 · 2 미식가 · 3 변덕 · 4 먹튀 · 5 난동꾼, 밤 7 키와 같음).</summary>
    public static string ForceTrait(string arg) {
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        if (k == null || !int.TryParse(arg, out int t)) return "no kitchen";
        typeof(Bbang.Kitchen.BbangKitchen).GetField("_forceTrait", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(k, (Bbang.Kitchen.GuestTrait)t);
        return "force " + (Bbang.Kitchen.GuestTrait)t;
    }

    /// <summary>오늘 밤 난동꾼을 한 명 두고, n번째 손님으로 오게 합니다(밤마다 굴리는 확률 대신).</summary>
    public static string BrawlerDue(string arg) {
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        if (k == null || !int.TryParse(arg, out int n)) return "no kitchen";
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        typeof(Bbang.Kitchen.BbangKitchen).GetField("_brawlersLeft", flags)?.SetValue(k, 1);
        typeof(Bbang.Kitchen.BbangKitchen).GetField("_brawlerDue", flags)?.SetValue(k, n);
        return BrawlInfo();
    }

    /// <summary>가장 가까운 난동꾼 쪽으로 배트를 휘두릅니다(좌클릭과 같음).</summary>
    public static string BatSwing() {
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        if (k == null || k.Chef == null) return "no kitchen";
        var g = k.Guests.Where(o => o != null && o.Rampaging).OrderBy(o => Vector2.Distance(o.Grid, k.Chef.Grid)).FirstOrDefault();
        var aim = g != null ? g.Grid - k.Chef.Grid : Vector2.right;
        bool hit = k.SwingBat(aim);
        return $"swing hit={hit} winding={(g != null && g.Winding)} bruises={(g != null ? g.Bruises : -1)} dist={(g != null ? Vector2.Distance(g.Grid, k.Chef.Grid) : -1f):0.00} | " + BrawlInfo();
    }

    /// <summary>요리사를 난동꾼 바로 옆(격자 거리 d, 기본 0.9)으로 옮깁니다.</summary>
    public static string ChefNearBrawler(string arg) {
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        if (k == null || k.Chef == null) return "no kitchen";
        var g = k.Guests.FirstOrDefault(o => o != null && o.Rampaging);
        if (g == null) return "no brawler";
        float d = float.TryParse(arg, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : .9f;
        foreach (var dir in new[] { new Vector2(1, 0), new Vector2(0, 1), new Vector2(-1, 0), new Vector2(0, -1), new Vector2(1, 1).normalized, new Vector2(-1, -1).normalized }) {
            var at = g.Grid + dir * d;
            int x = Mathf.RoundToInt(at.x), y = Mathf.RoundToInt(at.y);
            if (k.IsBlocked(x, y)) continue;
            k.DebugChefTo(at);
            return "chef -> " + at + " | " + BrawlInfo();
        }
        return "no free spot";
    }

    /// <summary>요리사를 격자 "x y"로 옮깁니다.</summary>
    public static string ChefTo(string arg) {
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        if (k == null) return "no kitchen";
        var v = (arg ?? "").Split(' ', System.StringSplitOptions.RemoveEmptyEntries).Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        if (v.Length < 2) return "need x y";
        k.DebugChefTo(new Vector2(v[0], v[1]));
        return "chef " + k.Chef.Grid;
    }

    /// <summary>요리사를 한 대 때립니다(피해량, 기본 30). 무적 시간은 무시합니다.</summary>
    public static string ChefHit(string arg) {
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        if (k == null || k.Chef == null) return "no kitchen";
        int dmg = int.TryParse(arg, out int d) ? d : 30;
        typeof(Bbang.Kitchen.BbangKitchen).GetField("_chefSafeUntil", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(k, 0f);
        bool ok = k.HitChef(k.Chef.Grid + new Vector2(1f, 0f), dmg);
        return $"hit={ok} | " + BrawlInfo();
    }

    /// <summary>14차 시험: 요리 목록 · 새 고급 요리(아이콘 · 재료 · 해금) · 지금 만들 수 있는 요리와 주문 가중치.</summary>
    public static string RecipeReport() {
        var all = Bbang.Kitchen.BbangRecipes.All.ToList();
        var fresh = new[] { "AshFigRoast", "SulfurChiliSaute", "EmberFigPunch", "ObsidianGoatGrill", "PhoenixPotatoStew", "DurianPudding", "ChocoBanana",
            "MangoSmoothie", "LotusSteam", "BogFrogSaute", "WatercressSalad", "GlacierBingsu", "SnowHoneyApple", "SnowPotatoRoast", "VenisonMintGrill",
            "CrystalClamSteam", "StarFruitPlate", "MoonMushroomGrill", "WildFeast" };
        var sb = new System.Text.StringBuilder();
        sb.Append($"all={all.Count} known={Bbang.Kitchen.BbangRecipes.Known.Count()} learnedToday={Bbang.Kitchen.BbangRecipes.LearnedToday.Count}\n");
        foreach (var n in fresh) {
            var m = all.FirstOrDefault(x => x.name == n);
            if (m == null) { sb.Append($"  MISSING {n}\n"); continue; }
            var ing = Bbang.Kitchen.BbangRecipes.Ingredients(m);
            sb.Append($"  {n} '{m.DisplayName}' sprite={(m.sprite != null ? m.sprite.name : "NULL")} ing={string.Join("+", ing.Select(p => p.Key.DisplayName + "x" + p.Value))} " +
                      $"unlock={(m.unlockOnFind != null ? m.unlockOnFind.DisplayName : "research " + m.unlockPrice)} known={Bbang.Kitchen.BbangRecipes.IsUnlocked(m)} station={m.Station} method={m.cookMethod} w={Bbang.Kitchen.BbangKitchen.PriceWeight(m)}\n");
        }
        var cookable = Bbang.Kitchen.BbangRecipes.Known.Where(m => Bbang.Kitchen.BbangRecipes.CookableFromStorage(m) > 0).OrderByDescending(Bbang.Kitchen.BbangKitchen.PriceWeight).ToList();
        int total = cookable.Sum(Bbang.Kitchen.BbangKitchen.PriceWeight);
        sb.Append("cookable: " + string.Join(", ", cookable.Select(m => $"{m.DisplayName}({m.price}원 {100f * Bbang.Kitchen.BbangKitchen.PriceWeight(m) / Mathf.Max(1, total):0}%)")));
        return sb.ToString();
    }

    /// <summary>14차 시험: 알아 둔 재료(도감 발견 처리)만 하고 레시피는 모르는 옛 저장 상태를 흉내 냅니다. "id id ..."</summary>
    public static string DiscoverOnly(string arg) {
        var d = ItemDiscovery.EnsureInstance();
        int n = 0;
        foreach (var part in (arg ?? "").Split(' ', System.StringSplitOptions.RemoveEmptyEntries))
            if (int.TryParse(part, out int id)) { d.Discover(id); n++; }
        var caught = Bbang.Kitchen.BbangRecipes.CatchUpFound();
        return $"discovered {n} → caught up: " + string.Join(", ", caught.Select(m => m.DisplayName));
    }

    public static string BrawlInfo() {
        var game = GameManager.Instance;
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        string guests = k != null ? string.Join(" ; ", k.Guests.Where(g => g != null).Select(g => $"{g.name}:{g.State}:{g.Trait}:{g.Grid.x:0.0},{g.Grid.y:0.0}")) : "-";
        return $"phase={game?.Phase} date={game?.Date} money={game?.Inventory.CurrentMoney} ts={Time.timeScale:0.00} paused={game?.IsGamePaused} "
               + (k != null ? $"brawlersLeft={typeof(Bbang.Kitchen.BbangKitchen).GetField("_brawlersLeft", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(k)} due={typeof(Bbang.Kitchen.BbangKitchen).GetField("_brawlerDue", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(k)} arrived={k.GuestsArrived} " : "")
               + (k != null ? $"hp={k.ChefHp} down={k.ChefDown} loss={k.BrawlLoss} launched={k.BrawlersLaunched} revenue={k.Revenue} lost={k.Lost} chef={k.Chef?.Grid} guests=[{guests}]" : "kitchen=-");
    }

    /// <summary>15차: 오늘 밤 들어온 손님 수와 성격별 수 · 진상 비율.</summary>
    public static string TraitStats() {
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        if (k == null) return "no kitchen";
        var c = k.DebugTraitCount;
        int total = k.GuestsArrived, bad = total - c[0];
        return $"date={GameManager.Instance?.Date} guests={total} 진상={bad} ({(total > 0 ? bad * 100f / total : 0f):0}%) "
               + $"보통={c[0]} 재촉={c[1]} 미식가={c[2]} 변덕={c[3]} 먹튀={c[4]} 난동꾼={c[5]}";
    }

    /// <summary>15차: 손님 인내심 배율(편집기 전용, 1 = 보통). 작게 하면 손님이 빨리 떠나 많이 드나들어요.</summary>
    public static string Patience(string arg) {
        if (float.TryParse(arg, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float s))
            Bbang.Kitchen.BbangKitchen.TestPatienceScale = s;
        return "patience x" + Bbang.Kitchen.BbangKitchen.TestPatienceScale;
    }

    /// <summary>15차: 오늘 밤 요리사가 맞지 않게(손님 비율을 끝까지 세려고). 다음 영업부터는 원래대로.</summary>
    public static string ChefSafe() {
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        if (k == null) return "no kitchen";
        typeof(Bbang.Kitchen.BbangKitchen).GetField("_chefSafeUntil", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(k, float.MaxValue);
        return "chef safe";
    }

    /// <summary>15차: 게임 배속(0.5 이상).</summary>
    public static string Speed(string arg) {
        if (float.TryParse(arg, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float s))
            Time.timeScale = Mathf.Max(.5f, s);
        return $"timeScale={Time.timeScale:0.00}";
    }

    /// <summary>낮에 플레이어를 쓰러뜨립니다(멈칫 도중 쓰러짐 창이 열리는 경우 재현).</summary>
    public static string KillPlayer() {
        var world = BbangDayWorld.Instance;
        var p = world != null ? world.PlayerComponent : null;
        if (p == null || p.HealthCompo == null) return "no player";
        p.HealthCompo.TakeDamage(p.HealthCompo.CurrentHealth, (Vector2)world.Player.position + Vector2.right);
        return $"hp={p.HealthCompo.CurrentHealth} ts={Time.timeScale:0.00} paused={GameManager.Instance?.IsGamePaused}";
    }

    // ── 15차 시험 도구 ─────────────────────────────────────────────
    private const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;

    /// <summary>제품 이름(창 제목 · 저장 폴더 이름)을 바꿉니다. 플레이 중이 아닐 때 부르세요.</summary>
    public static string SetProductName(string name) {
        if (string.IsNullOrWhiteSpace(name)) return "product=" + UnityEditor.PlayerSettings.productName;
        UnityEditor.PlayerSettings.productName = name.Trim();
        UnityEditor.AssetDatabase.SaveAssets();
        return $"product={UnityEditor.PlayerSettings.productName} company={UnityEditor.PlayerSettings.companyName} data={Application.persistentDataPath}";
    }

    /// <summary>시간 · 빠르기 상태(느려짐 버그 확인용).</summary>
    public static string TimeInfo() =>
        $"ts={Time.timeScale:0.000} dt={Time.deltaTime:0.0000} udt={Time.unscaledDeltaTime:0.0000} fixed={Time.fixedDeltaTime:0.0000} paused={GameManager.Instance?.IsGamePaused} phase={GameManager.Instance?.Phase} state={GameManager.Instance?.CurrentGameState}";

    /// <summary>낮 시간을 밤 n단계로(1 밤 · 2 깊은 밤 · 3 자정).</summary>
    public static string NightTime(string arg) {
        var game = GameManager.Instance;
        if (game == null) return "no game";
        int n = int.TryParse(arg, out int v) ? v : 1;
        var t = typeof(GameManager);
        float s2 = (float)t.GetProperty("NightStage2StartTime", Any).GetValue(game);
        float s3 = (float)t.GetProperty("NightStage3StartTime", Any).GetValue(game);
        float target = n >= 3 ? s3 : n == 2 ? s2 : game.NightStage1StartTime;
        t.GetProperty("GameTime").GetSetMethod(true).Invoke(game, new object[] { target + .5f });
        t.GetMethod("UpdateGameState", Any).Invoke(game, null);
        game.OnGameTimeChanged?.Invoke();
        return $"state={game.CurrentGameState} time={game.GameTime:0}";
    }

    public static string SetHp(string arg) {
        var p = BbangDayWorld.Instance != null ? BbangDayWorld.Instance.PlayerComponent : null;
        if (p == null) return "no player";
        int hp = int.TryParse(arg, out int v) ? v : 1;
        typeof(Key._01.Scripts.Player.PlayerHealth).GetProperty("CurrentHealth").GetSetMethod(true).Invoke(p.HealthCompo, new object[] { hp });
        return "hp=" + p.HealthCompo.CurrentHealth;
    }

    /// <summary>플레이어를 가까운 울타리 칸(식당 등불 밖)에 바짝 붙여 세웁니다. 인자: 울타리 쪽으로 얼마나 붙일지(0~1).</summary>
    public static string FenceSpot(string arg) {
        var world = BbangDayWorld.Instance;
        if (world == null || world.Player == null) return "no world";
        float k = float.TryParse(arg, out float f) ? f : .8f;
        var data = world.Data;
        var home = world.PlayerStart;
        for (int r = 12; r < 90; r++)
            for (int dx = -r; dx <= r; dx++)
                for (int dy = -r; dy <= r; dy++) {
                    if (Mathf.Abs(dx) != r && Mathf.Abs(dy) != r) continue;
                    var cell = data.Center + new Vector2Int(dx, dy);
                    if (!data.Contains(cell.x, cell.y) || data.DecorAt(cell.x, cell.y) != Decor.Fence) continue;
                    var center = world.CellSurface(cell);
                    if (((Vector2)(center - home)).magnitude < 11f) continue;
                    bool flip = (data.Style[data.Index(cell.x, cell.y)] & 1) == 1;
                    float hx = world.Grid.cellSize.x * .5f, hy = world.Grid.cellSize.y * .5f;
                    var fence = center + new Vector3(flip ? -hx * .5f : hx * .5f, -hy * .5f, 0f);
                    var pos = Vector3.Lerp(center, fence, k);
                    var body = world.Player.GetComponent<Rigidbody2D>();
                    if (body != null) body.position = pos;
                    world.Player.position = pos;
                    return $"fence cell {cell} pos={pos} fence={fence}";
                }
        return "no fence";
    }

    /// <summary>플레이어 둘레에 그림자 괴물 n마리를 바로 쫓아오게 풀어 놓습니다.</summary>
    public static string Shades(string arg) {
        var world = BbangDayWorld.Instance;
        if (world == null || world.Nightfall == null) return "no world";
        int n = int.TryParse(arg, out int v) ? v : 2;
        var list = (System.Collections.Generic.List<BbangShade>)typeof(BbangNightfall).GetField("_shades", Any).GetValue(world.Nightfall);
        for (int i = 0; i < n; i++) {
            float a = i * Mathf.PI * 2f / n + .3f;
            list.Add(BbangShade.Spawn(world.Nightfall, world.Player.position + new Vector3(Mathf.Cos(a) * 2.2f, Mathf.Sin(a) * 1.4f, 0f)));
        }
        return $"shades={list.Count} safe={world.Nightfall.PlayerSafe}";
    }

    private static Vector3 _walkFrom;
    private static double _walkStart, _walkUntil;
    private static Vector2 _walkDir;
    private static string _walkReport = "none";

    private static void SetMove(Key._01.Scripts.Player.Player p, Vector2 dir) =>
        typeof(Key._01.Scripts.Player.PlayerMovement).GetField("_moveDir", Any).SetValue(p.MovementCompo, dir);

    /// <summary>낮 플레이어를 "dx dy 초"만큼 걷게 하고(입력 대신) 실제 속도를 WalkReport로 알려 줍니다.</summary>
    public static string Walk(string arg) {
        var world = BbangDayWorld.Instance;
        var p = world != null ? world.PlayerComponent : null;
        if (p == null) return "no player";
        var parts = (arg ?? "").Split(' ');
        float dx = parts.Length > 0 && float.TryParse(parts[0], out float a) ? a : 1f;
        float dy = parts.Length > 1 && float.TryParse(parts[1], out float b) ? b : 0f;
        float secs = parts.Length > 2 && float.TryParse(parts[2], out float c) ? c : 1.5f;
        _walkDir = new Vector2(dx, dy).normalized;
        _walkFrom = world.Player.position;
        _walkStart = UnityEditor.EditorApplication.timeSinceStartup;
        _walkUntil = _walkStart + secs;
        _walkReport = "walking";
        UnityEditor.EditorApplication.update -= WalkTick;
        UnityEditor.EditorApplication.update += WalkTick;
        SetMove(p, _walkDir);
        return $"walk {_walkDir} from {_walkFrom} ts={Time.timeScale:0.00}";
    }

    private static void WalkTick() {
        var world = BbangDayWorld.Instance;
        var p = world != null ? world.PlayerComponent : null;
        if (p == null) { UnityEditor.EditorApplication.update -= WalkTick; _walkReport = "lost player"; return; }
        if (UnityEditor.EditorApplication.timeSinceStartup < _walkUntil) { SetMove(p, _walkDir); return; }
        UnityEditor.EditorApplication.update -= WalkTick;
        SetMove(p, Vector2.zero);
        float d = Vector2.Distance(_walkFrom, world.Player.position);
        double secs = UnityEditor.EditorApplication.timeSinceStartup - _walkStart;
        _walkReport = $"moved {d:0.00} in {secs:0.00}s = {d / secs:0.00}/s ts={Time.timeScale:0.00} exhausted={p.MovementCompo.Exhausted} stamina={p.MovementCompo.Stamina01:0.00} pos={world.Player.position}";
    }

    public static string WalkReport() => _walkReport;

    /// <summary>쓰러짐 창의 "식당으로 돌아가기"와 같습니다.</summary>
    public static string DeathReturn() {
        var hud = GameFlowHUD.Instance;
        var game = GameManager.Instance;
        if (hud == null || game == null) return "no game";
        typeof(GameFlowHUD).GetField("_page", Any)?.SetValue(hud, "");
        var layer = typeof(GameFlowHUD).GetField("_modalLayer", Any)?.GetValue(hud) as RectTransform;
        if (layer != null) Bbang.UI.BbangUI.Clear(layer);
        hud.RunTransition(() => { game.ResumeGame(); game.EnterPreparation(); });
        return "returning";
    }

    /// <summary>밤 짐승을 플레이어에게서 (dx, dy) 떨어진 곳에 풉니다.</summary>
    public static string Beast(string arg) {
        var world = BbangDayWorld.Instance;
        if (world == null || world.Player == null) return "no world";
        var parts = (arg ?? "").Split(' ');
        float dx = parts.Length > 0 && float.TryParse(parts[0], out float a) ? a : 6f;
        float dy = parts.Length > 1 && float.TryParse(parts[1], out float b) ? b : 0f;
        if (BbangNightBeast.Current != null) Object.DestroyImmediate(BbangNightBeast.Current.gameObject);
        var beast = BbangNightBeast.Spawn(world, world.Player.position + new Vector3(dx, dy, 0f));
        return "beast at " + beast.transform.position;
    }

    public static string BeastInfo() {
        var b = BbangNightBeast.Current;
        var world = BbangDayWorld.Instance;
        if (b == null) return "no beast";
        var mode = typeof(BbangNightBeast).GetField("_mode", Any).GetValue(b);
        float dist = world != null && world.Player != null ? Vector2.Distance(b.transform.position, world.Player.position) : -1f;
        return $"mode={mode} pos={b.transform.position} dist={dist:0.00} hp={world?.PlayerComponent?.HealthCompo.CurrentHealth} path={((System.Collections.IList)typeof(BbangNightBeast).GetField("_path", Any).GetValue(b)).Count}";
    }

    // ── 16차 시험 도구 ─────────────────────────────────────────────
    /// <summary>가장 가까운 그림자를 n번(공격력 1) 벱니다. 남은 체력과 떨어진 재료를 알려 줘요.</summary>
    public static string ShadeHits(string arg) {
        var world = BbangDayWorld.Instance;
        if (world == null || world.Nightfall == null || world.Player == null) return "no world";
        int n = int.TryParse(arg, out int v) ? v : 1;
        var shade = world.Nightfall.Shades.Where(s => s != null && s.CanBeHit)
            .OrderBy(s => Vector2.Distance(s.transform.position, world.Player.position)).FirstOrDefault();
        if (shade == null) return "no shade";
        for (int i = 0; i < n && shade.CanBeHit; i++) shade.TakeHit(1, world.Player.position);
        return $"shade hp={shade.Hp}/{BbangShade.MaxHp} alive={shade.CanBeHit} {Drops()}";
    }

    /// <summary>밤 짐승에게 damage만큼 한 번에(멈칫 규칙은 그대로). 남은 체력을 알려 줘요.</summary>
    public static string BeastHit(string arg) {
        var b = BbangNightBeast.Current;
        var world = BbangDayWorld.Instance;
        if (b == null || world == null) return "no beast";
        int d = int.TryParse(arg, out int v) ? v : 1;
        // 시험용: 등불 · 스며들기 중에도 맞게 알파를 채우고 쫓는 상태로 둡니다.
        typeof(BbangNightBeast).GetField("_alpha", Any).SetValue(b, 1f);
        var modeField = typeof(BbangNightBeast).GetField("_mode", Any);
        if (modeField.GetValue(b).ToString() is "Flee" or "Sink" or "Rise") modeField.SetValue(b, System.Enum.Parse(modeField.FieldType, "Approach"));
        b.TakeHit(d, world.Player.position);
        return $"beast hp={b.Hp}/{BbangNightBeast.MaxHp} mode={modeField.GetValue(b)} {Drops()}";
    }

    /// <summary>땅에 떨어진 재료 목록.</summary>
    public static string Drops() =>
        "drops=[" + string.Join(", ", Object.FindObjectsByType<BbangDroppedItem>(FindObjectsSortMode.None).Select(d => d.HintName)) + "]";

    /// <summary>떠돌이 상인 도구 단계를 바로 바꿉니다("종류 단계", 종류 0 가방 · 1 시계 · 2 장화 · 3 칼). 저장 복구 전제.</summary>
    public static string SetUpgrade(string arg) {
        var parts = (arg ?? "").Trim('"').Split(' ');
        if (parts.Length < 2 || !int.TryParse(parts[0], out int k) || !int.TryParse(parts[1], out int lv)) return "usage: SetUpgrade \"kind level\"";
        var levels = (int[])typeof(Bbang.Kitchen.BbangUpgrades).GetField("Levels", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
        levels[k] = Mathf.Clamp(lv, 0, Bbang.Kitchen.BbangUpgrades.All[k].MaxLevel);
        Bbang.Kitchen.BbangUpgrades.Apply();
        return $"{(Bbang.Kitchen.UpgradeKind)k}={levels[k]} dayScale={Bbang.Kitchen.BbangUpgrades.DayLengthScale:0.000}";
    }

    private static double _rateAt;
    private static float _rateFrom;
    /// <summary>낮 시계가 흐르는 빠르기: 처음 부르면 기준을 잡고, 다음에 부르면 실제 1초당 게임 분을 알려 줘요.</summary>
    public static string DayRate() {
        var game = GameManager.Instance;
        if (game == null) return "no game";
        double now = UnityEditor.EditorApplication.timeSinceStartup;
        string result = _rateAt > 0 ? $"rate={(game.GameTime - _rateFrom) / (now - _rateAt):0.000} min/s over {now - _rateAt:0.0}s ts={Time.timeScale:0.00}" : "start";
        _rateAt = now;
        _rateFrom = game.GameTime;
        return result + $" time={game.GameTime:0.0} state={game.CurrentGameState}";
    }

    /// <summary>식당 넓히기 단계를 바로 바꿉니다(저장 복구 전제의 시험용).</summary>
    public static string RoomLevel(string arg) {
        int n = int.TryParse(arg, out int v) ? v : 0;
        var levels = (int[])typeof(Bbang.Kitchen.BbangUpgrades).GetField("Levels", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
        levels[(int)Bbang.Kitchen.UpgradeKind.Room] = Mathf.Clamp(n, 0, 3);
        var ev = typeof(Bbang.Kitchen.BbangUpgrades).GetField("Changed", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)?.GetValue(null) as System.Action;
        ev?.Invoke();
        var k = Bbang.Kitchen.BbangKitchen.Instance;
        return $"room={n} tables={Bbang.Kitchen.BbangUpgrades.Tables} cap={Bbang.Kitchen.BbangKitchenLayout.Capacity(n)} stations={(k != null ? string.Join(",", k.Stations.Select(st => st.Label + "@" + st.UseGrid)) : "-")}";
    }

    /// <summary>손님 그림 수 · 다음 손님들을 이 번호부터 차례로(-1이면 원래대로 무작위).</summary>
    public static string GuestFrom(string arg) {
        Bbang.Kitchen.BbangKitchen.DebugVariantFrom = int.TryParse(arg, out int v) ? v : -1;
        var pal = Bbang.Kitchen.BbangKitchenPalette.Load();
        return $"guests={(pal != null ? pal.guests.Length : -1)} happy={(pal != null ? pal.guestsHappy.Length : -1)} from={Bbang.Kitchen.BbangKitchen.DebugVariantFrom}";
    }
}
#endif
