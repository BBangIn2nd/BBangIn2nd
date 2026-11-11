using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using NightTeam._03_RealScripts.Enemy;
using NightTeam._03_RealScripts.Player.Module;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class GameManager {
    public GameFlowSettingsSO Settings { get; private set; }
    public PlayerInventory Inventory { get; private set; }
    public DailyPhase Phase { get; private set; } = DailyPhase.Exploration;
    public int DebtRemaining { get; private set; }
    public int TodayRevenue { get; private set; }
    public int TodayServed { get; private set; }
    public int TodayLost { get; private set; }
    public HuntingWeaponSO EquippedHuntingWeapon { get; private set; }
    public HuntingWeaponSO StoredHuntingWeapon { get; private set; }
    public bool IsTransitioning { get; private set; }
    public string Notice { get; private set; } = "";
    public event Action OnCampaignChanged;
    private N_CustomerManager _service;
    private GameFlowHUD _hud;
    private bool _loadingSave;
    #if UNITY_EDITOR
    public static string ValidationSavePath;
    #endif
    public string SavePath {
        get {
            #if UNITY_EDITOR
            if (!string.IsNullOrEmpty(ValidationSavePath)) return ValidationSavePath;
            #endif
            return Path.Combine(Application.persistentDataPath, "bbang-campaign-v1.json");
        }
    }
    public bool HasSave => File.Exists(SavePath);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapCampaign() {
        var config = Resources.Load<GameFlowSettingsSO>("Bbang/GameFlowSettings");
        if (config == null) return;
        string scene = SceneManager.GetActiveScene().name;
        if (scene != config.dayScene && scene != config.restaurantScene) return;
        if (Instance == null) new GameObject("GameManager").AddComponent<GameManager>();
    }

    private void InitializeCampaign() {
        Settings = Resources.Load<GameFlowSettingsSO>("Bbang/GameFlowSettings");
        Inventory = GetComponent<PlayerInventory>();
        if (Inventory == null) Inventory = gameObject.AddComponent<PlayerInventory>();
        DebtRemaining = Settings != null ? Settings.debtAmount : 10000;
        RestaurantCondition = MaxRestaurantCondition;
        SceneManager.sceneLoaded += HandleCampaignScene;
    }
    private void Start() {
        if (Instance != this || Settings == null) return;
        HideLegacyTitle();
        _hud = gameObject.AddComponent<GameFlowHUD>();
        StartCoroutine(BindScene());
    }
    private void HideLegacyTitle() {
        if (mainMenuUI != null) mainMenuUI.SetActive(false);
        if (blackUI != null) blackUI.gameObject.SetActive(false);
        var canvasMenu = GameObject.Find("MainMenuUI");
        if (canvasMenu != null) canvasMenu.SetActive(false);
    }
    private void BeginCampaign() {
        if (Settings == null) return;
        Inventory.ResetInventory(Settings.startingMoney);
        EquippedHuntingWeapon = StoredHuntingWeapon = null;
        PlayerSkillLevel.ResetProgress();
        ItemDiscovery.ResetProgress();
        ShadowReveal.ResetProgress();
        RevealPainter.ResetProgress();
        DebtRemaining = Settings.debtAmount;
        RestaurantCondition = MaxRestaurantCondition;
        TodayRepairCost = 0;
        Phase = DailyPhase.Exploration;
        TodayRevenue = TodayServed = TodayLost = 0;
        Notify(Settings.neighborGreeting);
        if (SceneManager.GetActiveScene().name != Settings.dayScene) StartCoroutine(ChangeScene(Settings.dayScene));
        SaveCampaign();
    }
    public void NewCampaign() {
        if (IsTransitioning) return;
        ResumeGame();
        IsGameStarted = false;
        GameStart();
        if (SceneManager.GetActiveScene().name == Settings.dayScene) StartCoroutine(ChangeScene(Settings.dayScene));
    }
    private void HandleCampaignScene(Scene scene, LoadSceneMode mode) {
        if (Instance == this && Settings != null) StartCoroutine(BindScene());
    }
    private IEnumerator BindScene() {
        // Configure before customer Start can open the queue.
        _service = FindFirstObjectByType<N_CustomerManager>();
        if (_service != null) {
            _service.ConfigureService(Settings.customers, Settings.customersPerNight);
            _service.OnServiceCompleted -= EndService;
            _service.OnServiceCompleted += EndService;
        }
        yield return null;
        HideLegacyTitle();
        if (_loadingSave) _loadingSave = false;
        OnCampaignChanged?.Invoke();
    }
    private IEnumerator ChangeScene(string scene) {
        if (IsTransitioning) yield break;
        if (!Application.CanStreamedLevelBeLoaded(scene)) { Notify("장면을 열 수 없습니다: " + scene); yield break; }
        IsTransitioning = true;
        ResumeGame();
        yield return SceneManager.LoadSceneAsync(scene);
        IsTransitioning = false;
        OnCampaignChanged?.Invoke();
    }
    public void EnterPreparation() {
        if (!IsGameStarted || IsTransitioning || Phase != DailyPhase.Exploration) return;
        ResumeGame();
        Inventory.StoreBag();
        Phase = DailyPhase.Preparation;
        Notify("재료를 식당 창고에 보관했습니다. 준비 시간은 무제한입니다.");
        SaveCampaign();
        StartCoroutine(ChangeScene(Settings.restaurantScene));
    }
    public void StartService() {
        if (Phase != DailyPhase.Preparation || IsTransitioning || _service == null) return;
        if (RestaurantCondition <= 0) { Notify("식당을 수리한 뒤 영업을 시작하세요."); return; }
        SaveCampaign();
        ResumeGame();
        Phase = DailyPhase.Service;
        TodayRevenue = TodayServed = TodayLost = 0;
        Notice = "손님을 맞이하세요. E 상호작용 / 마우스 공격";
        _service.BeginService();
        OnCampaignChanged?.Invoke();
    }
    public void EndService() {
        if (Phase != DailyPhase.Service) return;
        if (_service != null) {
            TodayRevenue = _service.Revenue;
            TodayServed = _service.ServedCount;
            TodayLost = _service.LostCustomerCount;
            _service.StopService();
        }
        ReturnHeldIngredients();
        Phase = DailyPhase.Results;
        Notice = "영업을 마쳤습니다. 수익은 지갑에 들어 있습니다.";
        SaveCampaign();
        OnCampaignChanged?.Invoke();
    }
    public void StartNextDay() {
        if (Phase != DailyPhase.Results || IsTransitioning) return;
        if (EquippedHuntingWeapon == null && StoredHuntingWeapon != null) {
            EquippedHuntingWeapon = StoredHuntingWeapon; StoredHuntingWeapon = null;
        }
        Date++;
        GameTime = startHour * 60f;
        _realTimeAccumulator = 0;
        CurrentGameState = GameState.Day;
        Phase = DailyPhase.Exploration;
        TodayRepairCost = 0;
        Notice = "새로운 하루입니다. 재료를 모아 식당으로 돌아오세요.";
        SaveCampaign();
        StartCoroutine(ChangeScene(Settings.dayScene));
    }
    public void RepayDebt(int amount) {
        if (!IsGameStarted || Phase != DailyPhase.Preparation && Phase != DailyPhase.Results) return;
        int payment = Mathf.Min(amount, DebtRemaining, Inventory.CurrentMoney);
        if (payment <= 0 || !Inventory.TrySpendMoney(payment)) return;
        DebtRemaining -= payment;
        if (DebtRemaining == 0) {
            Phase = DailyPhase.Ending;
            Notice = "모든 빚을 갚았습니다. 이제 이 식당은 춘팔의 것입니다.";
        } else Notify($"{payment:N0}원을 갚았습니다.");
        SaveCampaign();
        OnCampaignChanged?.Invoke();
    }
    public bool BuyIngredient(ItemSO item) {
        if (Phase != DailyPhase.Preparation || item == null || item.purchasePrice <= 0) return false;
        if (!Inventory.TrySpendMoney(item.purchasePrice)) { Notify("돈이 부족합니다."); return false; }
        Inventory.GiveBackIngredient(item);
        ItemDiscovery.EnsureInstance().Discover(item.itemID);
        Notify(item.itemName + "을(를) 창고에 보관했습니다.");
        SaveCampaign(); return true;
    }
    public void Notify(string text) { Notice = text ?? ""; OnCampaignChanged?.Invoke(); }
    public bool TryEquipHuntingWeapon(HuntingWeaponSO weapon) {
        if (!IsGameStarted || Phase != DailyPhase.Exploration || weapon == null || EquippedHuntingWeapon != null) return false;
        EquippedHuntingWeapon = weapon;
        Notify(weapon.DisplayName + " 획득 · 돼지를 향해 이동한 뒤 좌클릭 공격 · Shift 달리기");
        return true;
    }
    public bool StoreHuntingWeapon() {
        if (Phase != DailyPhase.Preparation || EquippedHuntingWeapon == null || StoredHuntingWeapon != null) return false;
        StoredHuntingWeapon = EquippedHuntingWeapon; EquippedHuntingWeapon = null;
        Notify("무기 한 자루를 식당에 보관했습니다."); SaveCampaign(); return true;
    }
    public bool TakeStoredHuntingWeapon() {
        if (Phase != DailyPhase.Preparation || StoredHuntingWeapon == null || EquippedHuntingWeapon != null) return false;
        EquippedHuntingWeapon = StoredHuntingWeapon; StoredHuntingWeapon = null;
        Notify("보관한 무기를 챙겼습니다."); SaveCampaign(); return true;
    }
    private void ReturnHeldIngredients() {
        foreach (var hold in FindObjectsByType<N_HoldModule>(FindObjectsSortMode.None)) hold.ReturnIngredients();
        foreach (var station in FindObjectsByType<N_CookBox>(FindObjectsSortMode.None)) station.CancelAndReturnIngredients();
    }

    [Serializable] public class ItemAmount { public int id; public int count; }
    [Serializable] public class CampaignSave {
        public int version = 1, date, money, debt, phase, revenue, served, lost;
        public bool hasRestaurantCondition;
        public int restaurantCondition, repairCost;
        public int equippedWeapon = -1, storedWeapon = -1;
        public float time;
        public ItemAmount[] bag, storage, proficiency;
        public int[] discoveries;
        public System.Collections.Generic.List<ShadowReveal.ProgressEntry> revealedTiles;
        public System.Collections.Generic.List<RevealPainter.ProgressEntry> revealedAreas;
    }
    private ItemAmount[] SerializeItems(IReadOnlyDictionary<ItemSO, int> entries) => entries
        .Where(p => p.Key != null).Select(p => new ItemAmount { id = p.Key.itemID, count = p.Value }).ToArray();
    public bool SaveCampaign() {
        if (!IsGameStarted || Settings == null || Phase == DailyPhase.Service) return false;
        // A checkpoint restores an uncluttered kitchen. In-flight food is represented by its ingredients.
        var stored = Inventory.StorageDict.ToDictionary(p => p.Key, p => p.Value);
        void Store(ItemSO item, int count) { if (item == null || count <= 0) return; stored.TryGetValue(item,out int n); stored[item] = (int)Math.Min(int.MaxValue,(long)n+count); }
        foreach(var hold in FindObjectsByType<N_HoldModule>(FindObjectsSortMode.None)) {
            foreach(var item in hold.GetRecoverableIngredients()) Store(item,1);
        }
        foreach(var station in FindObjectsByType<N_CookBox>(FindObjectsSortMode.None)) foreach(var item in station.GetRecoverableIngredients()) Store(item,1);
        var data = new CampaignSave { date = Date, money = Inventory.CurrentMoney, debt = DebtRemaining,
            hasRestaurantCondition = true, restaurantCondition = RestaurantCondition, repairCost = TodayRepairCost,
            phase = (int)Phase, time = GameTime, revenue = TodayRevenue, served = TodayServed, lost = TodayLost,
            equippedWeapon = EquippedHuntingWeapon != null ? EquippedHuntingWeapon.weaponId : -1,
            storedWeapon = StoredHuntingWeapon != null ? StoredHuntingWeapon.weaponId : -1,
            bag = SerializeItems(Inventory.InventoryDict), storage = SerializeItems(stored),
            discoveries = ItemDiscovery.EnsureInstance().GetProgress(),
            revealedTiles = ShadowReveal.GetProgress(), revealedAreas = RevealPainter.GetProgress(),
            proficiency = PlayerSkillLevel.GetProgress().Select(p => new ItemAmount { id = p.Key, count = p.Value }).ToArray() };
        try {
            Directory.CreateDirectory(Application.persistentDataPath);
            string temporary = SavePath + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
            if (File.Exists(SavePath)) File.Replace(temporary, SavePath, SavePath + ".bak");
            else File.Move(temporary, SavePath);
            return true;
        } catch (Exception error) { Debug.LogWarning("저장 실패: " + error.Message); Notify("저장에 실패했습니다. 저장 공간을 확인해 주세요."); return false; }
    }
    public bool ContinueCampaign() {
        if (IsTransitioning || !HasSave) return false;
        try {
            var data = JsonUtility.FromJson<CampaignSave>(File.ReadAllText(SavePath));
            if (data == null || data.version != 1 || data.date < 1 || data.debt < 0 || data.money < 0 ||
                float.IsNaN(data.time) || float.IsInfinity(data.time) || !Enum.IsDefined(typeof(DailyPhase), data.phase))
                throw new InvalidDataException("저장 형식이 올바르지 않습니다.");
            var items = Settings.items.Where(i => i != null).ToDictionary(i => i.itemID);
            IEnumerable<KeyValuePair<ItemSO, int>> Resolve(ItemAmount[] values) => (values ?? Array.Empty<ItemAmount>())
                .Where(v => v != null && items.ContainsKey(v.id) && v.count > 0)
                .Select(v => new KeyValuePair<ItemSO, int>(items[v.id], v.count));
            var bag = Resolve(data.bag).ToArray();
            var storage = Resolve(data.storage).ToArray();
            var proficiency = (data.proficiency ?? Array.Empty<ItemAmount>()).Where(v => v != null)
                .GroupBy(v => v.id).ToDictionary(g => g.Key, g => Mathf.Max(0,g.Last().count));
            Inventory.Restore(bag, storage, data.money);
            EquippedHuntingWeapon = Settings.huntingWeapons.FirstOrDefault(w=>w!=null && w.weaponId==data.equippedWeapon);
            StoredHuntingWeapon = Settings.huntingWeapons.FirstOrDefault(w=>w!=null && w.weaponId==data.storedWeapon);
            ItemDiscovery.EnsureInstance().RestoreProgress(data.discoveries);
            ShadowReveal.RestoreProgress(data.revealedTiles);
            RevealPainter.RestoreProgress(data.revealedAreas);
            PlayerSkillLevel.RestoreProgress(proficiency);
            Date = data.date; GameTime = Mathf.Max(startHour * 60f, data.time); DebtRemaining = data.debt;
            Phase = (DailyPhase)data.phase;
            if (Phase == DailyPhase.Service) Phase = DailyPhase.Preparation;
            CurrentGameState = GameState.Day;
            IsGameStarted = true; _loadingSave = true;
            TodayRevenue = data.revenue; TodayServed = data.served; TodayLost = data.lost;
            RestaurantCondition = data.hasRestaurantCondition ? Mathf.Clamp(data.restaurantCondition, 0, MaxRestaurantCondition) : MaxRestaurantCondition;
            TodayRepairCost = Mathf.Max(0, data.repairCost);
            Notice = "저장한 진행을 불러왔습니다.";
            UpdateGameState();
            StartCoroutine(ChangeScene(Phase == DailyPhase.Exploration ? Settings.dayScene : Settings.restaurantScene));
            return true;
        } catch (Exception error) { Notify("저장을 불러오지 못했습니다: " + error.Message); return false; }
    }
    private void DisposeCampaign() {
        SceneManager.sceneLoaded -= HandleCampaignScene;
        if (_service != null) _service.OnServiceCompleted -= EndService;
    }
}
