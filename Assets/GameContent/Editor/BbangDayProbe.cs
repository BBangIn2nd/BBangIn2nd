#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Key._01.Scripts;
using Key._01.Scripts.Animal;
using Key._01.Scripts.Item;
using Key._01.Scripts.MiniGame;
using Key._01.Scripts.Player;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using InputKey = UnityEngine.InputSystem.Key;
using Object = UnityEngine.Object;

// Diagnostic run only: never calls project setup, saves a scene, or directly collects a resource.
[InitializeOnLoad]
public static class BbangDayProbe
{
    private const string SessionKey = "Bbang.DayProbe.Running";
    private const string ExitKey = "Bbang.DayProbe.ExitPending";
    private const string ExitCodeKey = "Bbang.DayProbe.ExitCode";
    private const string Folder = "Logs/DayProbe";
    private static readonly InputKey[] MoveKeys = { InputKey.W, InputKey.D, InputKey.S, InputKey.A };
    private static readonly Vector2[] MapPositions = {
        new Vector2(-6f, -.5f), new Vector2(-1f, -4.1f), new Vector2(6f, -2.3f),
        new Vector2(8f, 1.7f), new Vector2(10f, .5f)
    };
    private static readonly string[] MapNames = { "orchard", "vegetable-garden", "hunting-ground", "forest", "return-taxi" };
    private static readonly Vector2[] WalkPositions = {
        new Vector2(-2.4f, -1.65f), new Vector2(-6f, -.5f), new Vector2(-3f, -2.7f),
        new Vector2(-1f, -4.1f), new Vector2(3.8f, -2.85f), new Vector2(6f, -2.3f),
        new Vector2(9.7f, .2f), new Vector2(10f, .5f)
    };
    private static readonly string[] WalkNames = { "west-path", "orchard", "south-path", "fields", "east-path", "hunting-ground", "taxi-path", "return-taxi" };
    private static StringBuilder _report = new StringBuilder();
    private static int _stage, _direction, _mapIndex, _checks, _spacePresses, _inventoryBefore;
    private static double _ready, _deadline, _approachDeadline, _spaceDeadline;
    private static float _totalMovement;
    private static Vector2 _spawnPosition, _moveStart, _preMapPosition;
    private static GameManager _game;
    private static Player _player;
    private static Rigidbody2D _body;
    private static Keyboard _keyboard;
    private static Mouse _mouse;
    private static PlayerInput _input;
    private static InputActionMap _observedActionMap;
    private static InputSettings _originalInputSettings, _probeInputSettings;
    private static bool _originalRunInBackground;
    private static int _moveEvents, _interactEvents, _spaceEvents;
    private static NormalItem _resource;
    private static Collider2D _resourceCollider;
    private static ItemSO _gatheredItem;
    private static HuntingWeaponPickup _weaponPickup;
    private static HuntingWeaponSO _pickedWeapon;
    private static Animal _huntTarget;
    private static AnimalDataSO _huntData;
    private static Collider2D _huntCollider;
    private static Transform _attackPoint;
    private static int _walkIndex, _huntClicks, _meatBefore, _attackEvents;
    private static double _walkDeadline, _huntDeadline;
    private static float _walkDistance;
    private static Vector2 _walkPrevious, _mousePoint;
    private static string _error;

    static BbangDayProbe()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
        EditorApplication.update += Tick;
        Application.logMessageReceived += OnLog;
    }

    [MenuItem("이상한 손님들/검증/낮 실제 입력 진단")]
    public static void Run()
    {
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run requires Edit Mode.");
            Directory.CreateDirectory(Folder);
            SessionState.SetBool(ExitKey, false);
            SessionState.SetBool(SessionKey, true);
            EditorSceneManager.OpenScene(BbangProjectSetup.DayScene);
            EditorApplication.EnterPlaymode();
        }
        catch (Exception error) { Finish(false, error.ToString()); }
    }

    private static void OnPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(SessionKey, false))
        {
            _stage = _direction = _mapIndex = _checks = _spacePresses = 0;
            _totalMovement = 0f;
            _moveEvents = _interactEvents = _spaceEvents = _attackEvents = 0;
            _error = null;
            _report = new StringBuilder();
            _ready = EditorApplication.timeSinceStartup + 2;
            _deadline = _ready + 240;
            GameManager.ValidationSavePath = Path.GetFullPath("Logs/day-probe-save.json");
            Record("DAY_PROBE: actual UI callbacks and InputSystem keyboard state events; no direct NewCampaign/Collect calls.");
            Record("Save sandbox: " + GameManager.ValidationSavePath);
        }
        if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(ExitKey, false))
        {
            SessionState.SetBool(ExitKey, false);
            EditorApplication.Exit(SessionState.GetInt(ExitCodeKey, 1));
        }
    }

    private static void OnLog(string message, string stack, LogType type)
    {
        if (SessionState.GetBool(SessionKey, false) && EditorApplication.isPlaying &&
            (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
            _error = message + "\n" + stack;
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(SessionKey, false) || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup < _ready) return;
        try
        {
            if (_error != null) throw new Exception(_error);
            if (EditorApplication.timeSinceStartup > _deadline) throw new TimeoutException("Day probe stage " + _stage);
            _game = GameManager.Instance;
            if (_game == null) return;
            switch (_stage)
            {
                case 0:
                    Check(!_game.IsGameStarted, "Contract screen starts before gameplay");
                    Capture("00-title");
                    ClickButton("새 계약 시작"); Advance(1, .25); break;
                case 1:
                    ClickButton("춘팔 · 도장 찍기"); Advance(2, .25); break;
                case 2:
                    Capture("01-signed-contract");
                    ClickButton("식당으로 떠나기"); Advance(3, 2); break;
                case 3:
                    if (_game.IsTransitioning || !_game.IsGameStarted || SceneManager.GetActiveScene().name != _game.Settings.dayScene) return;
                    _player = Object.FindFirstObjectByType<Player>();
                    Check(_player != null, "Day player exists after UI departure");
                    _body = _player.GetComponent<Rigidbody2D>();
                    Check(_body != null && _body.simulated, "Day Rigidbody2D is simulated");
                    Check(!_game.IsGamePaused && Time.timeScale > 0f && _game.Phase == DailyPhase.Exploration, "UI departure resumes exploration");
                    _spawnPosition = _body.position;
                    ConfigureProbeInput();
                    DumpWorld("START");
                    Capture("02-start-world");
                    CheckConfiguredSpawns();
                    Advance(4, .2); break;
                case 4:
                    _moveStart = _body.position;
                    QueueKeys(MoveKeys[_direction]);
                    Record("MOVE_BEGIN " + MoveKeys[_direction] + " position=" + _moveStart.ToString("F3"));
                    Advance(5, 1.05); break;
                case 5:
                    QueueKeys();
                    Vector2 displacement = _body.position - _moveStart;
                    _totalMovement += displacement.magnitude;
                    Record("MOVE_END " + MoveKeys[_direction] + " delta=" + displacement.ToString("F3") + " distance=" + displacement.magnitude.ToString("F3") +
                        " facing=" + _player.MovementCompo.FacingDirection + " paused=" + _game.IsGamePaused);
                    DumpInput("MOVE_END " + MoveKeys[_direction]);
                    Capture("03-move-" + MoveKeys[_direction]);
                    _direction++;
                    if (_direction < MoveKeys.Length) Advance(4, .15);
                    else
                    {
                        Check(_totalMovement > .3f, "Real keyboard movement changes player position");
                        _resource = Object.FindObjectsByType<NormalItem>(FindObjectsSortMode.None)
                            .Where(item => item.ItemData != null && item.ItemData.minigameData != null &&
                                item.ItemData.minigameData.minigameType == MinigameType.Jack)
                            .OrderBy(item => Vector2.Distance(item.transform.position, _body.position)).FirstOrDefault();
                        Check(_resource != null, "An active Jack resource is available for real input approach");
                        _gatheredItem = _resource.ItemData;
                        _resourceCollider = _resource.GetComponentsInChildren<Collider2D>().FirstOrDefault(c => c.enabled);
                        Check(_resourceCollider != null, "Nearest resource has an enabled Collider2D");
                        Record("APPROACH_TARGET " + PathOf(_resource.transform) + " item=" + _resource.ItemData.itemName +
                            " position=" + _resource.transform.position.ToString("F3") + " bounds=" + _resourceCollider.bounds +
                            " minigame=" + (_resource.ItemData.minigameData != null ? _resource.ItemData.minigameData.name : "missing"));
                        _approachDeadline = EditorApplication.timeSinceStartup + 15;
                        Advance(6, .15);
                    }
                    break;
                case 6:
                    Check(_resource != null && _resource.gameObject.activeInHierarchy, "Approach target remains active");
                    Vector2 center = _resourceCollider.bounds.center;
                    Vector2 toResource = center - _body.position;
                    float edgeDistance = Vector2.Distance(_resourceCollider.ClosestPoint(_body.position), _body.position);
                    if (_player.InteractCompo.GetNearbyTarget() == _resource)
                    {
                        QueueKeys();
                        Record("APPROACH_REACHED actual-input-only position=" + _body.position.ToString("F3") + " distance-to-collider=" + edgeDistance);
                        DumpInteraction();
                        Advance(7, .2);
                    }
                    else if (EditorApplication.timeSinceStartup > _approachDeadline)
                    {
                        QueueKeys(); DumpWorld("APPROACH_TIMEOUT"); Capture("04-approach-timeout");
                        throw new TimeoutException("Actual keyboard approach could not reach nearest resource; no teleport used. Distance=" + edgeDistance);
                    }
                    else
                    {
                        var keys = new System.Collections.Generic.List<InputKey>();
                        if (Mathf.Abs(toResource.x) > .15f) keys.Add(toResource.x > 0 ? InputKey.D : InputKey.A);
                        if (Mathf.Abs(toResource.y) > .15f) keys.Add(toResource.y > 0 ? InputKey.W : InputKey.S);
                        QueueKeys(keys.ToArray());
                        _ready = EditorApplication.timeSinceStartup + .05;
                    }
                    break;
                case 7:
                    _inventoryBefore = _game.Inventory.GetCount(_gatheredItem);
                    Record("GATHER_BEFORE item=" + _gatheredItem.DisplayName + " bag-count=" + _inventoryBefore);
                    Capture("04-at-resource");
                    QueueKeys(InputKey.E); Advance(8, .12); break;
                case 8:
                    QueueKeys(); Advance(9, .5); break;
                case 9:
                    DumpInteraction();
                    Capture("05-after-E");
                    Check(MinigameManager.Instance != null && MinigameManager.Instance.IsPlaying, "Real E input starts the resource minigame");
                    Check(Object.FindFirstObjectByType<MinigameJack>() != null, "Actual resource minigame is Jack");
                    Record("MINIGAME_STARTED via InputSystem E (not via Collect/Interact method calls). " + MinigameManager.Instance.InstructionText);
                    _spacePresses = 0;
                    _spaceDeadline = EditorApplication.timeSinceStartup + 15;
                    Advance(20, .075); break;
                case 10:
                    QueueKeys();
                    _body.linearVelocity = Vector2.zero;
                    _body.position = MapPositions[_mapIndex];
                    Physics2D.SyncTransforms();
                    Record("MAP_RENDER_ONLY_TELEPORT (시각점검용 위치 이동) " + MapNames[_mapIndex] + " to " + _body.position +
                        "; this checks camera/map rendering, NOT walkability or successful exploration input.");
                    Advance(11, 1.5); break;
                case 11:
                    DumpWorld("MAP_" + MapNames[_mapIndex]);
                    Capture("06-map-" + MapNames[_mapIndex]);
                    _mapIndex++;
                    if (_mapIndex < MapPositions.Length) Advance(10, .2);
                    else
                    {
                        _body.position = _preMapPosition; Physics2D.SyncTransforms();
                        Advance(12, .3);
                    }
                    break;
                case 12: Finish(true, _checks + " checks; configured spawns, UI contract, actual WASD/E/SPACE gathering, knife pickup, walking all four regions, mouse hunting into the bag and separately labeled render-only map survey completed."); break;
                case 20:
                    int currentCount = _game.Inventory.GetCount(_gatheredItem);
                    if (currentCount > _inventoryBefore)
                    {
                        QueueKeys();
                        Check(currentCount > _inventoryBefore, "Real SPACE input completes Jack and increases bag ingredient count");
                        Record("GATHER_SUCCESS actual-keyboard-only item=" + _gatheredItem.DisplayName + " before=" + _inventoryBefore +
                            " after=" + currentCount + " gained=" + (currentCount - _inventoryBefore) + " SPACE-presses=" + _spacePresses);
                        Capture("05-gather-success");
                        Advance(22, .6);
                    }
                    else if (MinigameManager.Instance == null || !MinigameManager.Instance.IsPlaying ||
                        _spacePresses >= 50 || EditorApplication.timeSinceStartup > _spaceDeadline)
                    {
                        QueueKeys();
                        RecordGatherProgress("GATHER_FAILED");
                        Capture("05-gather-failed");
                        throw new InvalidOperationException("Actual SPACE presses did not increase the bag. Presses=" + _spacePresses +
                            ", item=" + _gatheredItem.DisplayName + ", before=" + _inventoryBefore + ", after=" + currentCount);
                    }
                    else
                    {
                        QueueKeys(InputKey.Space);
                        Advance(21, .075);
                    }
                    break;
                case 21:
                    QueueKeys();
                    _spacePresses++;
                    RecordGatherProgress("SPACE_RELEASE");
                    Advance(20, .075); break;
                case 22:
                    Check(!MinigameManager.Instance.IsPlaying, "Successful Jack ends through actual input");
                    _weaponPickup = Object.FindObjectsByType<HuntingWeaponPickup>(FindObjectsSortMode.None)
                        .Where(p => p.Weapon != null).OrderBy(p => Vector2.Distance(p.transform.position, _body.position)).FirstOrDefault();
                    Check(_weaponPickup != null, "A configured hunting weapon is available for actual E pickup");
                    _pickedWeapon = _weaponPickup.Weapon;
                    _approachDeadline = EditorApplication.timeSinceStartup + 15;
                    Record("KNIFE_APPROACH " + PathOf(_weaponPickup.transform) + " position=" + _weaponPickup.transform.position);
                    Advance(30, .1); break;
                case 30:
                    if (_player.InteractCompo.GetNearbyTarget() == _weaponPickup)
                    {
                        QueueKeys(); Advance(31, .15);
                    }
                    else
                    {
                        RequireWalkTime(_approachDeadline, "knife-pickup", _weaponPickup.transform.position);
                        QueueToward(_weaponPickup.transform.position);
                        _ready = EditorApplication.timeSinceStartup + .05;
                    }
                    break;
                case 31:
                    QueueKeys(InputKey.E); Advance(32, .12); break;
                case 32:
                    QueueKeys(); Advance(33, .3); break;
                case 33:
                    Check(_game.EquippedHuntingWeapon == _pickedWeapon, "Real E input equips the hunting knife");
                    Record("KNIFE_EQUIPPED actual-input-only weapon=" + _pickedWeapon.DisplayName + " damage=" + _pickedWeapon.attackDamage);
                    Capture("07-knife-equipped");
                    _walkIndex = 0; _walkDistance = 0f; _walkPrevious = _body.position;
                    BeginWalk(); break;
                case 40:
                    _walkDistance += Vector2.Distance(_walkPrevious, _body.position);
                    _walkPrevious = _body.position;
                    if (Vector2.Distance(_body.position, WalkPositions[_walkIndex]) <= .45f)
                    {
                        QueueKeys();
                        Check(true, "Actual WASD walk reaches " + WalkNames[_walkIndex]);
                        Record("ROUTE_WALK_REACHED " + WalkNames[_walkIndex] + " target=" + WalkPositions[_walkIndex] +
                            " actual=" + _body.position + " cumulative-distance=" + _walkDistance.ToString("F2") + " teleport=false");
                        Advance(41, .2);
                    }
                    else
                    {
                        RequireWalkTime(_walkDeadline, WalkNames[_walkIndex], WalkPositions[_walkIndex]);
                        QueueToward(WalkPositions[_walkIndex]);
                        _ready = EditorApplication.timeSinceStartup + .05;
                    }
                    break;
                case 41:
                    if (_walkIndex % 2 == 1) Capture("08-walk-" + WalkNames[_walkIndex]);
                    _walkIndex++;
                    if (_walkIndex < WalkPositions.Length) BeginWalk();
                    else
                    {
                        Record("ROUTE_WALK_PASS orchard/fields/hunting-ground/taxi reached by actual WASD; total=" + _walkDistance.ToString("F2") + "; no teleport used.");
                        Advance(50, .1);
                    }
                    break;
                case 50:
                    _huntTarget = Object.FindObjectsByType<Animal>(FindObjectsSortMode.None)
                        .OrderBy(a => Vector2.Distance(a.transform.position, _body.position)).FirstOrDefault();
                    Check(_huntTarget != null, "A live animal is available for real mouse hunting");
                    _huntData = new SerializedObject(_huntTarget).FindProperty("data").objectReferenceValue as AnimalDataSO;
                    Check(_huntData != null && _huntData.dropItem != null, "Hunting target has authored meat reward data");
                    _huntCollider = _huntTarget.GetComponentsInChildren<Collider2D>().FirstOrDefault(c => c.enabled && !c.isTrigger);
                    Check(_huntCollider != null, "Hunting target has a physical collider");
                    _attackPoint = new SerializedObject(_player.AttackCompo).FindProperty("attackPoint").objectReferenceValue as Transform;
                    Check(_attackPoint != null, "Actual player attack point is configured");
                    _meatBefore = _game.Inventory.GetCount(_huntData.dropItem);
                    _huntClicks = 0;
                    _huntDeadline = EditorApplication.timeSinceStartup + 45;
                    Record("HUNT_BEGIN target=" + PathOf(_huntTarget.transform) + " health=" + _huntData.maxHealth + " meat=" + _huntData.dropItem.DisplayName +
                        " before=" + _meatBefore + " damage-per-click=" + _pickedWeapon.attackDamage);
                    Advance(51, .05); break;
                case 51:
                    if (_game.Inventory.GetCount(_huntData.dropItem) > _meatBefore)
                    {
                        QueueKeys(); QueueMouse(false);
                        Check(_attackEvents > 0, "Real mouse button events reach the player Attack action");
                        Check(true, "Real mouse hunting awards meat to the bag");
                        Record("HUNT_SUCCESS actual-input-only clicks=" + _huntClicks + " before=" + _meatBefore +
                            " after=" + _game.Inventory.GetCount(_huntData.dropItem) + "; existing animal death rule transfers meat directly to bag when space is available.");
                        Capture("09-hunting-success");
                        _preMapPosition = _body.position;
                        Advance(10, .3);
                        break;
                    }
                    if (_huntTarget == null || !_huntTarget.gameObject.activeInHierarchy ||
                        EditorApplication.timeSinceStartup > _huntDeadline || _huntClicks >= 12)
                    {
                        QueueKeys(); QueueMouse(false);
                        Record("HUNT_FAILED clicks=" + _huntClicks + " attack-actions=" + _attackEvents + " bag-before=" + _meatBefore +
                            " bag-after=" + _game.Inventory.GetCount(_huntData.dropItem) + " player=" + _body.position +
                            " animal=" + (_huntTarget != null ? _huntTarget.transform.position.ToString("F3") : "missing") +
                            " animal-active=" + (_huntTarget != null && _huntTarget.gameObject.activeInHierarchy) +
                            " facing=" + _player.MovementCompo.FacingDirection + " attack-point=" + _attackPoint.position +
                            " attack-range=" + _player.AttackCompo.CurrentAttackRange);
                        DumpWorld("HUNT_FAILED");
                        Capture("09-hunting-failed");
                        throw new InvalidOperationException("Actual input hunting did not award meat within 45 seconds / 12 clicks; route walk result remains recorded separately.");
                    }
                    Vector2 toAnimal = (Vector2)_huntCollider.bounds.center - _body.position;
                    float attackGap = Vector2.Distance(_huntCollider.ClosestPoint(_attackPoint.position), _attackPoint.position);
                    float safeAttackGap = Mathf.Max(.1f, Mathf.Min(_player.AttackCompo.CurrentAttackRange.x, _player.AttackCompo.CurrentAttackRange.y) * .5f - .25f);
                    if (Vector2.Dot(_player.MovementCompo.FacingDirection.normalized, toAnimal.normalized) >= .7f && attackGap <= safeAttackGap)
                    {
                        QueueKeys();
                        _mousePoint = new Vector2(Screen.width * .5f, Screen.height * .5f);
                        QueueMouse(false); Advance(52, .08);
                    }
                    else { QueueToward(_huntCollider.bounds.center, .04f); _ready = EditorApplication.timeSinceStartup + .05; }
                    break;
                case 52:
                    _huntClicks++;
                    Record("HUNT_CLICK " + _huntClicks + " player=" + _body.position + " animal=" + _huntTarget.transform.position +
                        " facing=" + _player.MovementCompo.FacingDirection + " state=" + _huntTarget.CurrentState);
                    QueueMouse(true); Advance(53, .08); break;
                case 53:
                    QueueMouse(false); Advance(51, _player.AttackCompo.CurrentAttackCastTime + .2); break;
            }
        }
        catch (Exception error) { Finish(false, error.ToString()); }
    }

    private static void ClickButton(string label)
    {
        var button = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.isActiveAndEnabled && b.interactable &&
            b.GetComponentsInChildren<TMP_Text>().Any(t => t.text == label));
        Check(button != null, "Visible UI button exists: " + label);
        Record("UI_ONCLICK " + label + " path=" + PathOf(button.transform));
        button.onClick.Invoke();
    }

    private static void QueueKeys(params InputKey[] keys)
    {
        if (_keyboard != null && _keyboard.added) InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));
    }

    private static void QueueMouse(bool pressed)
    {
        if (_mouse != null && _mouse.added)
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = _mousePoint }.WithButton(MouseButton.Left, pressed));
    }

    private static void QueueToward(Vector2 destination, float deadZone = .12f)
    {
        Vector2 direction = destination - _body.position;
        var keys = new List<InputKey>();
        if (Mathf.Abs(direction.x) > deadZone) keys.Add(direction.x > 0 ? InputKey.D : InputKey.A);
        if (Mathf.Abs(direction.y) > deadZone) keys.Add(direction.y > 0 ? InputKey.W : InputKey.S);
        QueueKeys(keys.ToArray());
    }

    private static void BeginWalk()
    {
        _walkDeadline = EditorApplication.timeSinceStartup + 15;
        Record("ROUTE_WALK_BEGIN " + WalkNames[_walkIndex] + " from=" + _body.position + " to=" + WalkPositions[_walkIndex]);
        Advance(40, .05);
    }

    private static void RequireWalkTime(double deadline, string label, Vector2 target)
    {
        if (EditorApplication.timeSinceStartup <= deadline) return;
        QueueKeys();
        Record("ACTUAL_WALK_TIMEOUT " + label + " target=" + target + " player=" + _body.position +
            " distance=" + Vector2.Distance(target, _body.position) + " hint=" + _player.InteractCompo.InteractionHint);
        DumpWorld("WALK_TIMEOUT_" + label);
        Capture("08-walk-timeout-" + label);
        throw new TimeoutException("Actual WASD walk could not reach " + label + "; no teleport or physics position changes were used.");
    }

    private static void CheckConfiguredSpawns()
    {
        var spawn = Object.FindFirstObjectByType<SpawnManager>();
        Check(spawn != null, "Exploration SpawnManager exists");
        var region = new SerializedObject(spawn).FindProperty("regionData").objectReferenceValue as RegionSpawnSO;
        Check(region != null, "Exploration uses an authored region spawn SO");
        var expectedItems = new Dictionary<ItemSO, int>();
        var expectedWeapons = new Dictionary<HuntingWeaponSO, int>();
        foreach (var entry in region.items ?? Array.Empty<RegionSpawnSO.Entry>())
        {
            Check(entry != null && (entry.count <= 0 || entry.prefab != null), "Authored resource spawn entry has a valid prefab");
            if (entry.count <= 0) continue;
            var item = entry.prefab.GetComponent<NormalItem>();
            var weapon = entry.prefab.GetComponent<HuntingWeaponPickup>();
            if (item != null && item.ItemData != null)
                expectedItems[item.ItemData] = (expectedItems.TryGetValue(item.ItemData, out int itemCount) ? itemCount : 0) + entry.count;
            if (weapon != null && weapon.Weapon != null)
                expectedWeapons[weapon.Weapon] = (expectedWeapons.TryGetValue(weapon.Weapon, out int weaponCount) ? weaponCount : 0) + entry.count;
        }
        var actualItems = Object.FindObjectsByType<NormalItem>(FindObjectsSortMode.None);
        var actualWeapons = Object.FindObjectsByType<HuntingWeaponPickup>(FindObjectsSortMode.None);
        int expectedTotal = expectedItems.Values.Sum();
        Record("SPAWN_TOTAL resources expected=" + expectedTotal + " actual=" + actualItems.Length +
            " weapons expected=" + expectedWeapons.Values.Sum() + " actual=" + actualWeapons.Length);
        // Per-SO counts expose missing lemons or depleted rows even when another item
        // happens to make the overall resource count look correct.
        foreach (var entry in expectedItems)
        {
            int actual = actualItems.Count(item => item.ItemData == entry.Key);
            Record("SPAWN_ITEM " + entry.Key.DisplayName + " expected=" + entry.Value + " actual=" + actual);
            Check(actual == entry.Value, "Configured initial spawn count for " + entry.Key.DisplayName);
        }
        foreach (var entry in expectedWeapons)
        {
            int actual = actualWeapons.Count(weapon => weapon.Weapon == entry.Key);
            Record("SPAWN_WEAPON " + entry.Key.DisplayName + " expected=" + entry.Value + " actual=" + actual);
            Check(actual == entry.Value, "Configured initial spawn count for " + entry.Key.DisplayName);
        }
        Check(expectedTotal > 0 && actualItems.Length == expectedTotal, "All configured initial gatherable resources spawned");
        Check(actualWeapons.Length == expectedWeapons.Values.Sum(), "All configured initial hunting weapon pickups spawned");
        int expectedAnimals = (region.animals ?? Array.Empty<RegionSpawnSO.Entry>()).Where(e => e != null && e.prefab != null).Sum(e => e.count);
        int actualAnimals = Object.FindObjectsByType<Animal>(FindObjectsSortMode.None).Length;
        int expectedPlants = (region.plants ?? Array.Empty<RegionSpawnSO.Entry>()).Where(e => e != null && e.prefab != null).Sum(e => e.count);
        int actualPlants = Object.FindObjectsByType<Key._01.Scripts.Plant.Plant>(FindObjectsSortMode.None).Length;
        Record("SPAWN_ACTORS animals=" + actualAnimals + "/" + expectedAnimals + " dangerous-plants=" + actualPlants + "/" + expectedPlants);
        Check(actualAnimals == expectedAnimals && actualPlants == expectedPlants, "Configured animal and dangerous plant counts spawned");
    }

    private static void ConfigureProbeInput()
    {
        // A batch editor has no focused Game View and may have no OS mouse. Give the
        // real PlayerInput a complete, isolated control scheme after scene departure.
        // These settings are a temporary runtime clone; no project asset is changed.
        _originalInputSettings = InputSystem.settings;
        _originalRunInBackground = Application.runInBackground;
        _probeInputSettings = Object.Instantiate(_originalInputSettings);
        _probeInputSettings.name = "Day Probe Temporary Input Settings";
        _probeInputSettings.hideFlags = HideFlags.HideAndDontSave;
        _probeInputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        _probeInputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = _probeInputSettings;
        Application.runInBackground = true;
        _keyboard = InputSystem.AddDevice<Keyboard>("DayProbeKeyboard");
        _mouse = InputSystem.AddDevice<Mouse>("DayProbeMouse");
        InputSystem.EnableDevice(_keyboard);
        InputSystem.EnableDevice(_mouse);
        _keyboard.MakeCurrent();
        _mouse.MakeCurrent();
        _input = _player.GetComponent<PlayerInput>();
        Check(_input != null && _input.isActiveAndEnabled && _input.actions != null, "New scene PlayerInput is enabled with an action asset");
        DumpInput("BEFORE_PAIRING");
        if (!_input.user.valid)
        {
            // PlayerInput owns its InputUser. Let it initialize one with the now
            // available devices instead of creating a detached, unrelated InputUser.
            _input.enabled = false;
            _input.enabled = true;
            Record("PROBE_INPUT: re-enabled PlayerInput to initialize its own InputUser after test devices became available.");
        }
        Check(_input.user.valid, "PlayerInput owns a valid InputUser");
        _input.neverAutoSwitchControlSchemes = true;
        Check(_input.SwitchCurrentControlScheme(_keyboard, _mouse), "Keyboard and mouse match a real PlayerInput control scheme");
        _input.ActivateInput();
        if (_input.currentActionMap == null)
            _input.SwitchCurrentActionMap(_input.defaultActionMap);
        _observedActionMap = _input.currentActionMap;
        Check(_observedActionMap != null && _observedActionMap.enabled, "Player action map is enabled after pairing");
        Check(_input.devices.Any(d => d == _keyboard) && _input.devices.Any(d => d == _mouse), "Both independent test devices are paired to PlayerInput");
        _observedActionMap.actionTriggered += OnProbeAction;
        DumpInput("AFTER_PAIRING");
        Record("PROBE_INPUT: only device pairing and temporary batch focus routing were configured; gameplay receives queued device state events.");
    }

    private static void OnProbeAction(InputAction.CallbackContext context)
    {
        if (!context.performed) return;
        string action = context.action.name;
        if (action == "Move") _moveEvents++;
        else if (action == "Interact") _interactEvents++;
        else if (action == "Space") _spaceEvents++;
        else if (action == "Attack") _attackEvents++;
        else return;
        Record("INPUT_ACTION " + action + " device=" + context.control?.device.deviceId + " control=" + context.control?.path +
            (action == "Move" ? " value=" + context.ReadValue<Vector2>() : ""));
    }

    private static void DumpInput(string label)
    {
        if (_input == null) { Record("INPUT " + label + " missing PlayerInput"); return; }
        Record("INPUT " + label + " player=" + PathOf(_input.transform) + " playerInput-id=" + _input.GetInstanceID() +
            " active=" + _input.inputIsActive + " enabled=" + _input.isActiveAndEnabled + " scheme=" + _input.currentControlScheme +
            " user-valid=" + _input.user.valid + " missing-required-devices=" + _input.hasMissingRequiredDevices +
            " devices=" + string.Join(",", _input.devices.Select(d => d.displayName + "#" + d.deviceId + ":enabled=" + d.enabled)) +
            " action-map=" + _input.currentActionMap?.name + " map-enabled=" + (_input.currentActionMap != null && _input.currentActionMap.enabled) +
            " callbacks(Move/E/Space/Attack)=" + _moveEvents + "/" + _interactEvents + "/" + _spaceEvents + "/" + _attackEvents +
            " keyboard=" + (_keyboard != null ? _keyboard.deviceId.ToString() : "missing") + " mouse=" + (_mouse != null ? _mouse.deviceId.ToString() : "missing") +
            " focused=" + Application.isFocused + " background=" + InputSystem.settings.backgroundBehavior +
            " editor-routing=" + InputSystem.settings.editorInputBehaviorInPlayMode + " update=" + InputSystem.settings.updateMode);
        if (_input.currentActionMap != null)
            foreach (var action in _input.currentActionMap.actions)
                Record("INPUT_BINDING " + action.name + " enabled=" + action.enabled + " phase=" + action.phase +
                    " controls=" + string.Join(",", action.controls.Select(c => c.path + "#" + c.device.deviceId)));
    }

    private static void DumpInteraction()
    {
        Record("INTERACTION player=" + _body.position + " facing=" + _player.MovementCompo.FacingDirection +
            " minigame=" + (MinigameManager.Instance != null && MinigameManager.Instance.IsPlaying) + " paused=" + _game.IsGamePaused +
            " target=" + (_player.InteractCompo.GetNearbyTarget() as Component)?.name + " hint=" + _player.InteractCompo.InteractionHint);
        foreach (var collider in _player.GetComponentsInChildren<Collider2D>())
            Record("PLAYER_COLLIDER " + PathOf(collider.transform) + " enabled=" + collider.enabled + " trigger=" + collider.isTrigger + " bounds=" + collider.bounds);
    }

    private static void RecordGatherProgress(string label)
    {
        var jack = Object.FindFirstObjectByType<MinigameJack>();
        Record(label + " SPACE-presses=" + _spacePresses + " progress=" + (jack != null ? jack.current.ToString("F2") : "inactive") +
            " bag-count=" + _game.Inventory.GetCount(_gatheredItem) + " before=" + _inventoryBefore +
            " playing=" + (MinigameManager.Instance != null && MinigameManager.Instance.IsPlaying) +
            " hint=" + (MinigameManager.Instance != null ? MinigameManager.Instance.InstructionText : "missing manager"));
    }

    private static void DumpWorld(string label)
    {
        var camera = MainCamera();
        var resources = Object.FindObjectsByType<NormalItem>(FindObjectsSortMode.None);
        var allResources = Object.FindObjectsByType<NormalItem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled).ToArray();
        var planes = camera != null ? GeometryUtility.CalculateFrustumPlanes(camera) : null;
        Record("\nWORLD " + label + " scene=" + SceneManager.GetActiveScene().name + " player=" + (_body != null ? _body.position.ToString("F3") : "missing") +
            " started=" + _game.IsGameStarted + " phase=" + _game.Phase + " state=" + _game.CurrentGameState + " paused=" + _game.IsGamePaused + " timeScale=" + Time.timeScale + " time=" + _game.CurrentTimeText);
        Record("COUNTS resources-active=" + resources.Length + " resources-including-inactive=" + allResources.Length +
            " animals=" + Object.FindObjectsByType<Animal>(FindObjectsSortMode.None).Length +
            " renderers-enabled=" + renderers.Length + " renderers-isVisible=" + renderers.Count(r => r.isVisible) +
            " renderers-in-frustum=" + (planes != null ? renderers.Count(r => GeometryUtility.TestPlanesAABB(planes, r.bounds)) : 0));
        if (camera != null) Record("CAMERA " + PathOf(camera.transform) + " pos=" + camera.transform.position + " rot=" + camera.transform.eulerAngles +
            " ortho=" + camera.orthographic + " size=" + camera.orthographicSize + " mask=" + camera.cullingMask + " clip=" + camera.nearClipPlane + ":" + camera.farClipPlane);
        foreach (var resource in resources.OrderBy(r => Vector2.Distance(r.transform.position, _body.position)).Take(60))
        {
            var sprites = resource.GetComponentsInChildren<SpriteRenderer>();
            Record("RESOURCE " + PathOf(resource.transform) + " pos=" + resource.transform.position + " distance=" + Vector2.Distance(resource.transform.position, _body.position).ToString("F2") +
                " item=" + (resource.ItemData != null ? resource.ItemData.itemName : "missing") + " visible=" + sprites.Any(r => r.enabled && r.isVisible) +
                " frustum=" + (planes != null && sprites.Any(r => r.enabled && GeometryUtility.TestPlanesAABB(planes, r.bounds))));
        }
        foreach (var renderer in renderers.OrderBy(r => Vector2.Distance(r.bounds.center, _body.position)).Take(100))
        {
            var sprite = renderer as SpriteRenderer;
            Record("RENDERER " + PathOf(renderer.transform) + " bounds=" + renderer.bounds + " layer=" + renderer.gameObject.layer + " sorting=" + renderer.sortingLayerName + ":" + renderer.sortingOrder +
                " visible=" + renderer.isVisible + " material=" + (renderer.sharedMaterial != null ? renderer.sharedMaterial.name : "missing") +
                (sprite != null ? " sprite=" + (sprite.sprite != null ? sprite.sprite.name : "missing") + " color=" + sprite.color + " mask=" + sprite.maskInteraction : ""));
        }
        foreach (var collider in Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None).OrderBy(c => Vector2.Distance(c.bounds.center, _body.position)).Take(60))
            Record("COLLIDER " + PathOf(collider.transform) + " bounds=" + collider.bounds + " enabled=" + collider.enabled + " trigger=" + collider.isTrigger + " layer=" + collider.gameObject.layer);
        File.WriteAllText(Path.Combine(Folder, "report-progress.txt"), _report.ToString());
    }

    private static Camera MainCamera() => Camera.main != null ? Camera.main : Camera.allCameras.FirstOrDefault(c => c.targetTexture == null && !c.name.Contains("Minimap"));

    private static string PathOf(Transform transform)
    {
        string result = transform.name;
        while (transform.parent != null) { transform = transform.parent; result = transform.name + "/" + result; }
        return result;
    }

    private static void Capture(string name)
    {
        Directory.CreateDirectory(Folder);
        var camera = MainCamera();
        if (camera == null) throw new InvalidOperationException("No scene camera for capture.");
        var overlays = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
        var oldCameras = overlays.Select(c => c.worldCamera).ToArray();
        var oldDistances = overlays.Select(c => c.planeDistance).ToArray();
        var texture = RenderTexture.GetTemporary(1440, 900, 24, RenderTextureFormat.ARGB32);
        var previousTarget = camera.targetTexture;
        var previousActive = RenderTexture.active;
        Texture2D image = null;
        try
        {
            camera.targetTexture = texture;
            foreach (var canvas in overlays) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = camera.nearClipPlane + 1f; }
            Canvas.ForceUpdateCanvases();
            camera.Render(); RenderTexture.active = texture;
            image = new Texture2D(1440, 900, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1440, 900), 0, 0); image.Apply();
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), image.EncodeToPNG());
            Record("CAPTURE " + name + ".png");
        }
        finally
        {
            for (int i = 0; i < overlays.Length; i++)
                if (overlays[i] != null) { overlays[i].renderMode = RenderMode.ScreenSpaceOverlay; overlays[i].worldCamera = oldCameras[i]; overlays[i].planeDistance = oldDistances[i]; }
            if (image != null) Object.DestroyImmediate(image);
            camera.targetTexture = previousTarget; RenderTexture.active = previousActive; RenderTexture.ReleaseTemporary(texture);
            Canvas.ForceUpdateCanvases();
        }
    }

    private static void Check(bool value, string reason)
    {
        if (!value) throw new InvalidOperationException("DAY_PROBE_CHECK_FAILED: " + reason);
        _checks++;
    }
    private static void Advance(int stage, double wait) { _stage = stage; _ready = EditorApplication.timeSinceStartup + wait; Record("STAGE " + stage); }
    private static void Record(string line) { _report.AppendLine(line); }

    private static void Finish(bool success, string message)
    {
        QueueKeys();
        QueueMouse(false);
        if (_input != null) DumpInput("FINISH");
        SessionState.SetBool(SessionKey, false);
        SessionState.SetInt(ExitCodeKey, success ? 0 : 1);
        SessionState.SetBool(ExitKey, true);
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Path.Combine(Folder, "result.txt"), (success ? "PASS\n" : "FAIL\n") + message + "\n\n" + _report);
        Debug.Log("BBANG_DAY_PROBE_" + (success ? "PASS: " : "FAIL: ") + message);
        if (_observedActionMap != null) _observedActionMap.actionTriggered -= OnProbeAction;
        if (_keyboard != null && _keyboard.added) InputSystem.RemoveDevice(_keyboard);
        if (_mouse != null && _mouse.added) InputSystem.RemoveDevice(_mouse);
        if (_probeInputSettings != null)
        {
            InputSystem.settings = _originalInputSettings;
            Object.DestroyImmediate(_probeInputSettings);
            Application.runInBackground = _originalRunInBackground;
        }
        if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
        else { SessionState.SetBool(ExitKey, false); EditorApplication.Exit(success ? 0 : 1); }
    }
}
#endif
