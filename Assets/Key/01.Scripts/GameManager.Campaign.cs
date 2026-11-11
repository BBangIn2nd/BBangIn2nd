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
    private Bbang.Kitchen.BbangKitchen _kitchen;
    /// <summary>새 2D 밤 식당(없으면 옛 3D 식당을 씁니다).</summary>
    public Bbang.Kitchen.BbangKitchen Kitchen => _kitchen;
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

    /// <summary>
    /// 15차: 게임 이름을 "이상한 손님들"로 바꾸면서 제품 이름(PlayerSettings.productName)도 바꿨어요. 저장 폴더가
    /// persistentDataPath(…/회사/제품 이름)라 예전 이름 폴더(BBangIn2nd)에 남은 저장을 처음 한 번 새 폴더로 옮겨 와요.
    /// 새 폴더에 이미 저장이 있으면 건드리지 않아요.
    /// </summary>
    private static readonly string[] LegacyProductFolders = { "BBangIn2nd" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void MigrateLegacySave() {
        try {
            string dir = Application.persistentDataPath;
            string file = Path.Combine(dir, "bbang-campaign-v1.json");
            if (File.Exists(file)) return;
            var parent = Directory.GetParent(dir);
            if (parent == null) return;
            foreach (var folder in LegacyProductFolders) {
                string old = Path.Combine(parent.FullName, folder, "bbang-campaign-v1.json");
                if (!File.Exists(old) || string.Equals(Path.GetFullPath(old), Path.GetFullPath(file), StringComparison.OrdinalIgnoreCase)) continue;
                Directory.CreateDirectory(dir);
                File.Copy(old, file);
                Debug.Log("[Bbang] 예전 저장을 옮겨 왔어요: " + old + " → " + file);
                return;
            }
        }
        catch (Exception error) {
            Debug.LogWarning("[Bbang] 예전 저장 옮기기 실패: " + error.Message);
        }
    }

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
        Bbang.Kitchen.BbangUpgrades.Apply();
        SceneManager.sceneLoaded += HandleCampaignScene;
    }
    private void Start() {
        if (Instance != this || Settings == null) return;
        HideLegacyTitle();
        _hud = gameObject.AddComponent<GameFlowHUD>();
        StartCoroutine(BindScene(SceneManager.GetActiveScene()));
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
        Bbang.World.BbangRunState.NewCampaign();
        Bbang.Kitchen.BbangRecipes.NewCampaign();
        Bbang.Kitchen.BbangUpgrades.NewCampaign();
        Bbang.Kitchen.BbangStaff.NewCampaign();
        Phase = DailyPhase.Exploration;
        TodayRevenue = TodayServed = TodayLost = 0;
        // 이웃 피퍼 타커는 식당 문 앞에서 직접 인사합니다(튜토리얼).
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
        if (Instance == this && Settings != null) StartCoroutine(BindScene(scene));
    }
    private IEnumerator BindScene(Scene scene) {
        if (_kitchen != null) _kitchen.ServiceCompleted -= EndService;
        _kitchen = scene.IsValid() && scene.name == Settings.restaurantScene ? Bbang.Kitchen.BbangKitchen.Ensure(scene) : null;
        if (_kitchen != null) {
            _kitchen.ServiceCompleted -= EndService;
            _kitchen.ServiceCompleted += EndService;
            _service = null;
        }
        // Configure before customer Start can open the queue.
        else _service = FindFirstObjectByType<N_CustomerManager>();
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
        int bountyReward = Bbang.World.BbangRunState.ClaimBounties(Inventory);
        Inventory.StoreBag();
        Bbang.Kitchen.BbangRecipes.CatchUpFound();
        Phase = DailyPhase.Preparation;
        Notify(bountyReward > 0
            ? $"주문서 보상 {bountyReward:N0}원을 받았습니다. 재료는 창고에 보관했습니다."
            : "재료를 식당 창고에 보관했습니다. 준비 시간은 무제한입니다.");
        SaveCampaign();
        StartCoroutine(ChangeScene(Settings.restaurantScene));
    }
    public void StartService() {
        if (Phase != DailyPhase.Preparation || IsTransitioning || (_service == null && _kitchen == null)) return;
        if (RestaurantCondition <= 0) { Notify("식당을 수리한 뒤 영업을 시작하세요."); return; }
        SaveCampaign();
        ResumeGame();
        Phase = DailyPhase.Service;
        TodayRevenue = TodayServed = TodayLost = 0;
        if (_kitchen != null) {
            Notice = "손님을 맞이하세요. 주문표를 보고 조리대에서 E로 요리하세요.";
            _kitchen.BeginService();
        }
        else {
            Notice = "손님을 맞이하세요. E 상호작용 / 마우스 공격";
            _service.BeginService();
        }
        OnCampaignChanged?.Invoke();
    }
    public void EndService() {
        if (Phase != DailyPhase.Service) return;
        if (_kitchen != null) {
            TodayRevenue = _kitchen.Revenue;
            TodayServed = _kitchen.Served;
            TodayLost = _kitchen.Lost;
            _kitchen.StopService();
        }
        else if (_service != null) {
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
    /// <summary>14차: 밤 영업 중 요리사가 쓰러짐 → 영업을 마감하고(정산 창 없이) 바로 다음 날로.</summary>
    public void KnockedOutAtNight() {
        if (Phase != DailyPhase.Service || IsTransitioning) return;
        EndService();
        StartNextDay();
    }
    public void StartNextDay() {
        if (Phase != DailyPhase.Results || IsTransitioning) return;
        if (EquippedHuntingWeapon == null && StoredHuntingWeapon != null) {
            EquippedHuntingWeapon = StoredHuntingWeapon; StoredHuntingWeapon = null;
        }
        Date++;
        Bbang.Kitchen.BbangRecipes.LearnedToday.Clear();
        GameTime = DayStartMinutes;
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
            Notice = $"모든 빚을 갚았습니다. 이제 이 식당은 {BbangProfile.PlayerName}의 것입니다.";
        } else Notify($"{payment:N0}원을 갚았습니다.");
        SaveCampaign();
        OnCampaignChanged?.Invoke();
    }
    public bool BuyIngredient(ItemSO item) => BuyIngredient(item, item != null ? item.purchasePrice : 0);
    public bool BuyIngredient(ItemSO item, int price) {
        if (Phase != DailyPhase.Preparation || item == null || price <= 0) return false;
        if (!Inventory.TrySpendMoney(price)) { Notify("돈이 부족합니다."); return false; }
        Inventory.GiveBackIngredient(item);
        ItemDiscovery.EnsureInstance().Discover(item.itemID);
        Notify(Bbang.UI.BbangKo.EulReul(item.DisplayName) + " 창고에 보관했어요.");
        SaveCampaign(); return true;
    }
    /// <summary>같은 문장을 다시 알려도 새 알림으로 보이도록 알릴 때마다 1씩 늘어납니다.</summary>
    public int NoticeSerial { get; private set; }
    public void Notify(string text) { Notice = text ?? ""; NoticeSerial++; OnCampaignChanged?.Invoke(); }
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
        public int worldSeed;
        public string fog;
        public int[] landmarks;
        public string[] recipes;
        public int reputation;
        public string[] mastery;
        public int[] upgrades;
        public int[] staff;
        /// <summary>10차: 알바 한 명 한 명(이름 · 자리 · 능력치)과 구인 공고를 보고 찾아온 사람들.</summary>
        public Bbang.Kitchen.StaffMember[] crew;
        public Bbang.Kitchen.StaffMember[] applicants;
        /// <summary>12차: 오늘 붙인 구인 공고 수 · 그 날짜(다시 붙일수록 값이 두 배).</summary>
        public int staffPosts;
        public int staffPostDay;
        public int[] stories;
        public int tutorial;
        public string playerName;
        public int worldVersion;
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
            worldSeed = Bbang.World.BbangRunState.WorldSeed, fog = Bbang.World.BbangRunState.FogToString(),
            landmarks = Bbang.World.BbangRunState.DiscoveredLandmarks.ToArray(),
            recipes = Bbang.Kitchen.BbangRecipes.Save(), reputation = Bbang.Kitchen.BbangRecipes.Reputation,
            mastery = Bbang.Kitchen.BbangRecipes.SaveMastery(),
            upgrades = Bbang.Kitchen.BbangUpgrades.Save(),
            staff = new[] { Bbang.Kitchen.BbangStaff.Count(Bbang.Kitchen.StaffRole.Server), Bbang.Kitchen.BbangStaff.Count(Bbang.Kitchen.StaffRole.Cook) },
            crew = Bbang.Kitchen.BbangStaff.SaveCrew(), applicants = Bbang.Kitchen.BbangStaff.SaveApplicants(),
            staffPosts = Bbang.Kitchen.BbangStaff.SavePosts().count, staffPostDay = Bbang.Kitchen.BbangStaff.SavePosts().day,
            stories = Bbang.World.BbangRunState.SaveStories(), tutorial = Bbang.World.BbangRunState.TutorialFlags,
            playerName = BbangProfile.PlayerName, worldVersion = Bbang.World.BbangRunState.WorldVersion,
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
            Bbang.World.BbangRunState.WorldSeed = data.worldSeed;
            Bbang.World.BbangRunState.EnsureSeed();
            // 지도가 넓어진(6차) 뒤의 저장만 안개 · 발견한 장소를 그대로 씁니다. 예전 저장은 새 지도로 다시 탐험해요.
            bool sameWorld = data.worldVersion == Bbang.World.BbangRunState.WorldVersion;
            Bbang.World.BbangRunState.FogFromString(sameWorld ? data.fog : null);
            Bbang.World.BbangRunState.DiscoveredLandmarks.Clear();
            if (sameWorld && data.landmarks != null) foreach (int id in data.landmarks) Bbang.World.BbangRunState.DiscoveredLandmarks.Add(id);
            Bbang.World.BbangRunState.TodayBounties.Clear();
            Bbang.Kitchen.BbangRecipes.Restore(data.recipes, data.reputation);
            Bbang.Kitchen.BbangRecipes.RestoreMastery(data.mastery);
            // 14차: 새로 생긴 고급 재료 요리는, 그 재료를 예전에 이미 얻었으면 바로 떠올립니다.
            Bbang.Kitchen.BbangRecipes.CatchUpFound();
            Bbang.Kitchen.BbangUpgrades.Restore(data.upgrades);
            Bbang.Kitchen.BbangStaff.Restore(data.crew, data.applicants, data.staff);
            Bbang.Kitchen.BbangStaff.RestorePosts(data.staffPosts, data.staffPostDay);
            Bbang.World.BbangRunState.RestoreStories(data.stories);
            BbangProfile.Restore(data.playerName);
            // 튜토리얼 필드가 없던 옛 저장은 이미 익숙한 사장님으로 봅니다.
            Bbang.World.BbangRunState.TutorialFlags = data.tutorial != 0 ? data.tutorial : (data.date > 1 ? -1 : 0);
            Bbang.World.BbangRunState.TodayBountyDate = -1;
            Date = data.date; GameTime = Mathf.Max(DayStartMinutes, data.time); DebtRemaining = data.debt;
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
        if (_kitchen != null) _kitchen.ServiceCompleted -= EndService;
    }
}
