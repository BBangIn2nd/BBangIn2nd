using System;
using System.Collections.Generic;
using System.Linq;
using Bbang.FX;
using Bbang.Minigames;
using Bbang.UI;
using GameContent.Customers;
using Key._01.Scripts.Item;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Bbang.Kitchen {
    /// <summary>
    /// 밤 식당. 기존 3D 방 대신 2D Restaurant Bundle로 아이소메트릭 식당을 짓고,
    /// 손님 입장 → 주문 → 조리대 미니게임 → 서빙 → 계산까지의 영업을 진행합니다.
    /// 손님은 창고 재료(와 이미 만든 음식)로 만들 수 있는 요리만 주문합니다.
    /// </summary>
    public sealed partial class BbangKitchen : MonoBehaviour {
        public static BbangKitchen Instance { get; private set; }
        /// <summary>마지막 영업의 결과(정산 화면용).</summary>
        public static NightSummary LastNight { get; private set; }
        public event Action ServiceCompleted;

        public readonly List<KitchenTable> Tables = new();
        public readonly List<BbangStation> Stations = new();
        public readonly List<BbangOrder> Orders = new();
        public readonly List<BbangGuest> Guests = new();
        public BbangChef Chef { get; private set; }
        public Camera Camera { get; private set; }
        public BbangDish Held { get; private set; }
        public bool Serving { get; private set; }
        public bool SoldOut { get; private set; }
        public int GuestsTonight { get; private set; }
        public int GuestsArrived { get; private set; }
        public int Served { get; private set; }
        public int Lost { get; private set; }
        public int Revenue { get; private set; }
        public int Tips { get; private set; }
        public int RepDelta { get; private set; }
        public float StarSum { get; private set; }
        public int GuestsDone => Served + Lost;
        public int MaxSeated { get; private set; } = 3;
        /// <summary>오늘 밤 영업 시간(초). 이 시간 동안 손님이 끊임없이 들어옵니다.</summary>
        public float ServiceTotal { get; private set; } = 150f;
        public float ServiceElapsed { get; private set; }
        public float ServiceRemaining => Mathf.Max(0f, ServiceTotal - ServiceElapsed);
        /// <summary>마감 시간이 지나 더 이상 손님을 받지 않는 중.</summary>
        public bool Closing => Serving && ServiceElapsed >= ServiceTotal;
        public int Troublemakers { get; private set; }
        public int Dashed { get; private set; }
        public int CaughtDashers { get; private set; }

        public bool HasPrompt { get; private set; }
        public string PromptText { get; private set; } = "";
        public bool PromptActionable { get; private set; }
        public Vector3 PromptPoint { get; private set; }
        /// <summary>안내 말풍선 그림(BbangTheme.Icon 이름).</summary>
        public string PromptIcon { get; private set; } = "pot";
        /// <summary>14차: E 대신 마우스(좌클릭) 딱지를 띄울지(난동꾼 앞).</summary>
        public bool PromptMouse { get; private set; }

        private object _target;
        private float _spawnAt, _endAt = -1f;
        private int _orderSeq;
        private readonly Dictionary<MenuSO, int> _servedCount = new();
        private Vector3 _camBase;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Instance = null; LastNight = null; }

        private static GameManager Game => GameManager.Instance;
#if UNITY_EDITOR
        public static float TestPatienceScale = 1f;
        /// <summary>편집기 시험용: 오늘 밤 들어온 손님 성격별 수(GuestTrait 순서).</summary>
        public readonly int[] DebugTraitCount = new int[6];
#endif
        private static GameFlowSettingsSO Settings => Game != null ? Game.Settings : null;

        // ── 생성 ─────────────────────────────────────────────────────
        /// <summary>이 장면에 식당이 이미 있으면 그것을, 없으면 새로 짓습니다(여러 곳에서 불러도 한 번만 짓습니다).</summary>
        public static BbangKitchen Ensure(Scene scene) {
            if (Instance != null && Instance.gameObject.scene == scene) return Instance;
            return Create(scene);
        }

        private static BbangKitchen Create(Scene scene) {
            var palette = BbangKitchenPalette.Load();
            if (palette == null || !palette.IsComplete) {
                Debug.LogWarning("[Bbang] 식당 그림이 모자라 기존 밤 장면을 그대로 사용합니다.");
                return null;
            }
            DisableLegacy(scene);
            var go = new GameObject("Bbang Kitchen");
            SceneManager.MoveGameObjectToScene(go, scene);
            var kitchen = go.AddComponent<BbangKitchen>();
            kitchen._palette = palette;
            kitchen.Build();
            return kitchen;
        }

        /// <summary>옛 3D 식당(플레이어 · 손님 줄 · 카메라 · 조명)을 끕니다. 장면 파일은 그대로 둡니다.</summary>
        private static void DisableLegacy(Scene scene) {
            foreach (var root in scene.GetRootGameObjects()) {
                string n = root.name;
                if (n == "EventSystem" || n == "Global Volume" || n.StartsWith("Bbang")) continue;
                root.SetActive(false);
            }
        }

        private void Awake() => Instance = this;

        private void OnDestroy() {
            if (Instance == this) Instance = null;
            BbangUpgrades.Changed -= OnUpgradesChanged;
            DisposeStaff();
            BbangGlowLight.Active.Clear();
            if (_shadeTex != null) Destroy(_shadeTex);
        }

        private void Build() {
            ApplyRoomSize();
            BuildCamera();
            BuildRoom();
            Chef = new GameObject("Chef").AddComponent<BbangChef>();
            Chef.transform.SetParent(transform, false);
            Chef.Init(this, _palette.chef, ChefStart);
            InitStaff();
            BuildMerchant();
            BuildRealtor();
            BbangUpgrades.Changed -= OnUpgradesChanged;
            BbangUpgrades.Changed += OnUpgradesChanged;
            gameObject.AddComponent<BbangKitchenHud>().Init(this);
            BbangSfx.Ambience("night", .18f);
        }

        private void BuildCamera() {
            var camGo = new GameObject("Kitchen Camera");
            camGo.transform.SetParent(transform, false);
            camGo.tag = "MainCamera";
            Camera = camGo.AddComponent<Camera>();
            Camera.orthographic = true;
            Camera.orthographicSize = 5.1f;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color(.05f, .05f, .055f, 1f);
            Camera.nearClipPlane = .1f;
            Camera.farClipPlane = 100f;
            // 10차: 앞뒤 정렬은 화면 위아래(y) 기준. 실제 파이프라인(UniversalRenderer)은 Renderer2D의 축 설정을 안 써서 카메라에 직접 겁니다.
            Camera.transparencySortMode = TransparencySortMode.CustomAxis;
            Camera.transparencySortAxis = new Vector3(0f, 1f, 0f);
            PlaceCamera();
            camGo.transform.position = _camBase;
            camGo.AddComponent<AudioListener>();
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;

            // 잉크 톤 유지 + 옅은 비네트(8차: 번짐(bloom)은 빼고 비네트도 약하게)
            var volume = camGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 20f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Bbang Kitchen Profile";
            volume.profile = profile;
            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(-100f);
            color.contrast.Override(12f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(.22f);
            vignette.smoothness.Override(.5f);
        }

        /// <summary>방 크기에 맞춰 카메라 중심과 기본 확대 정도를 정합니다.</summary>
        private void PlaceCamera() {
            _camBase = BbangIso.World((W - 1) * .5f, (D - 1) * .5f) + new Vector3(0f, 1.25f, -20f);
            _roomZoom = Mathf.Max(1f, (W + D) / 22f);
        }

        private float _roomZoom = 1f;

        // ── 매 프레임 ────────────────────────────────────────────────
        public bool CanControl {
            get {
                var game = Game;
                if (game == null || !game.IsGameStarted || game.IsGamePaused || game.IsTransitioning) return false;
                if (BbangMinigame.Active != null || ChefDown) return false;
                return game.Phase == DailyPhase.Preparation || game.Phase == DailyPhase.Service;
            }
        }

        private void Update() {
            float dt = Time.deltaTime;
#if UNITY_EDITOR
            // 편집기 전용 테스트: 0 = 아는 레시피 재료를 창고에 3개씩, P = 손님 인내심 4배
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.pKey.wasPressedThisFrame) { TestPatienceScale = TestPatienceScale > 1f ? 1f : 4f; Toast($"[테스트] 인내심 {TestPatienceScale:0}배", "clock"); }
            if (kb != null && kb.digit8Key.wasPressedThisFrame && Serving) {
                foreach (var guest in Guests.ToArray()) if (guest != null) Destroy(guest.gameObject);
                Guests.Clear();
                Orders.Clear();
                foreach (var table in Tables) table.Guest = null;
                ServiceElapsed = ServiceTotal;
                Toast("[테스트] 영업을 바로 마칩니다.", "moon");
            }
            if (kb != null && kb.digit7Key.wasPressedThisFrame && Serving) {
                _forceTrait = (GuestTrait)(((int)_forceTrait + 1) % 6);
                Toast($"[테스트] 다음 손님 성격: {(_forceTrait == GuestTrait.None ? "무작위" : GuestTraits.Label(_forceTrait))}", "person");
            }
            if (kb != null && (kb.f9Key.wasPressedThisFrame || kb.digit0Key.wasPressedThisFrame) && Game != null) {
                foreach (var menu in BbangRecipes.Known)
                    foreach (var pair in BbangRecipes.Ingredients(menu)) Game.Inventory.GiveBackIngredient(pair.Key, 3);
                Toast("[테스트] 재료를 채웠어요.", "bag");
            }
#endif
            UpdateAmbience(dt);
            UpdateMerchant(dt);
            UpdateRealtor(dt);
            if (_rebuildPending && !Serving && Game != null && Game.Phase == DailyPhase.Preparation) RebuildRoom();
            UpdateCamera(dt);
            UpdateShade();
            if (Serving) {
                ServiceElapsed += dt;
                UpdateSpawns();
                UpdateEnd();
            }
            UpdateTarget();
            UpdateBrawl();
        }

        // 8차: 식당 카메라는 가만히 있습니다(요리사를 따라 미끄러지거나 음식이 나올 때 확 당기는 연출을 뺌).
        // 방 전체가 한 화면에 들어오게 두고, 공사로 방이 바뀔 때만 새 자리로 옮겨 갑니다.
        private void UpdateCamera(float dt) {
            if (Camera == null) return;
            var t = Camera.transform;
            t.position = Vector3.Lerp(t.position, _camBase, 1f - Mathf.Exp(-dt * 4f));
            float aspect = Mathf.Max(.5f, Camera.aspect);
            float size = Mathf.Max(5.1f, 7.2f / aspect) * _roomZoom;
            Camera.orthographicSize = Mathf.Lerp(Camera.orthographicSize, size, 1f - Mathf.Exp(-dt * 6f));
        }

        public void Punch(float amount = 1f) { }

        // ── 영업 ─────────────────────────────────────────────────────
        public void BeginService() {
            if (Serving) return;
            // 정해진 인원 대신 영업 시간 동안 손님이 끊임없이 들어옵니다(초반 몸풀기 → 저녁 러시 → 마무리).
            int date = Game != null ? Game.Date : 1;
            ServiceTotal = ExpectedServiceSeconds(date);
            ServiceElapsed = 0f;
            GuestsTonight = 0;
            // 테이블을 들일수록(부동산) 한꺼번에 앉는 손님도 늘어납니다.
            MaxSeated = Mathf.Clamp(3 + (date - 1) / 3 + (BbangRecipes.Reputation >= 70 ? 1 : 0) + Mathf.Max(0, Tables.Count - BbangKitchenLayout.BaseTables),
                3, Tables.Count);
            GuestsArrived = Served = Lost = Revenue = Tips = RepDelta = 0;
            Troublemakers = Dashed = CaughtDashers = 0;
#if UNITY_EDITOR
            System.Array.Clear(DebugTraitCount, 0, DebugTraitCount.Length);
#endif
            ResetBrawl();
            StarSum = 0f;
            SoldOut = false;
            _servedCount.Clear();
            Orders.Clear();
            Serving = true;
            _lanternsOn = true;
            _endAt = -1f;
            _spawnAt = Time.time + 1.6f;
            BbangSfx.Play("bell", .8f);
            int portions = CountPortions();
            Toast(portions > 0 ? $"영업 시작! 오늘 재료로 약 {portions}접시를 만들 수 있어요." : "창고에 만들 수 있는 요리가 없어요…", portions > 0 ? "moon" : "warning", portions == 0);
        }

        public void StopService() {
            // 쉬어가기 창의 "오늘 영업 마치기"로 일찍 닫을 때도 알바 일당 · 오늘 결과를 남깁니다.
            if (Serving) {
                PayWages();
                LastNight = new NightSummary {
                    Revenue = Revenue, Tips = Tips, Served = Served, Lost = Lost, StarSum = StarSum, Guests = GuestsArrived,
                    BestDish = _servedCount.Count > 0 ? _servedCount.OrderByDescending(p => p.Value).First().Key.DisplayName : null,
                    Troublemakers = Troublemakers, Dashed = Dashed, Caught = CaughtDashers, Wages = WagesPaid,
                    BrawlLoss = BrawlLoss, Launched = BrawlersLaunched
                };
            }
            Serving = false;
            _lanternsOn = false;
            foreach (var guest in Guests.ToArray()) if (guest != null) Destroy(guest.gameObject);
            Guests.Clear();
            Orders.Clear();
            foreach (var table in Tables) table.Guest = null;
            Held = null;
            foreach (var station in Stations) station.ClearAll();
            DropHelpers();
        }

        public static float ExpectedServiceSeconds(int date) => 150f + Mathf.Min(90f, Mathf.Max(0, date - 1) * 10f);

        private GuestTrait _forceTrait;

        private GuestTrait PickTrait(int date) {
            if (_forceTrait != GuestTrait.None) return _forceTrait;
            if (RollBrawler(date)) return GuestTrait.Brawler;
            // 15차: 재촉 · 미식가 · 변덕 · 먹튀가 너무 흔했어요(일곱째 밤부터 손님 45%). 첫 밤 6% → 여덟째 밤부터 20%.
            float chance = Mathf.Min(.2f, .06f + (date - 1) * .02f);
            if (Random.value >= chance) return GuestTrait.None;
            float r = Random.value;
            return r < .34f ? GuestTrait.Impatient : r < .6f ? GuestTrait.Picky : r < .82f ? GuestTrait.Fickle : GuestTrait.Dasher;
        }

        private void UpdateSpawns() {
            if (Closing || Time.time < _spawnAt) return;
            int seated = Guests.Count(g => g.State != GuestState.Leaving);
            var free = Tables.Where(t => t.Guest == null).ToList();
            if (seated >= MaxSeated || free.Count == 0) { _spawnAt = Time.time + 1f; return; }
            var catalog = Settings != null ? Settings.customers : null;
            var def = catalog != null ? catalog.PickCustomer() : null;
            var menu = ChooseMenu(def);
            if (menu == null) {
                if (!SoldOut) {
                    SoldOut = true;
                    Toast("재료가 바닥났어요. 남은 손님까지만 받고 문을 닫아요.", "warning", true);
                }
                _spawnAt = Time.time + 3f;
                return;
            }
            SoldOut = false;
            var table = free[Random.Range(0, free.Count)];
            SpawnGuest(def, menu, table);
            GuestsArrived++;
            GuestsTonight = GuestsArrived;
            float t = ServiceElapsed / Mathf.Max(1f, ServiceTotal);
            float rush = t < .18f ? 1.2f : t < .75f ? .72f : .95f;
            float pace = Mathf.Lerp(1.2f, .78f, BbangRecipes.Reputation / 100f);
            float min = Settings != null ? Settings.arrivalMin : 4f, max = Settings != null ? Settings.arrivalMax : 8f;
            _spawnAt = Time.time + Random.Range(min, Mathf.Max(min, max)) * rush * pace;
        }

        private void UpdateEnd() {
            bool noMoreGuests = Closing || SoldOut;
            if (!noMoreGuests || Guests.Count > 0 || BbangMinigame.Active != null) { _endAt = -1f; return; }
            if (_endAt < 0f) _endAt = Time.time + 1.6f;
            if (Time.time >= _endAt) FinishService();
        }

        private void FinishService() {
            Serving = false;
            _lanternsOn = false;
            int leftovers = (Held != null ? 1 : 0) + Stations.Count(s => s.Dish != null) + Helpers.Count(h => h != null && h.Carrying != null);
            Held = null;
            foreach (var station in Stations) station.ClearAll();
            DropHelpers();
            PayWages();
            string best = _servedCount.Count > 0 ? _servedCount.OrderByDescending(p => p.Value).First().Key.DisplayName : null;
            RepDelta = Mathf.Clamp(RepDelta, -15, 15);
            BbangRecipes.AdjustReputation(RepDelta);
            LastNight = new NightSummary {
                Revenue = Revenue, Tips = Tips, Served = Served, Lost = Lost, Leftovers = leftovers, RepDelta = RepDelta,
                StarSum = StarSum, SoldOut = SoldOut && !Closing, BestDish = best, Guests = GuestsArrived,
                Troublemakers = Troublemakers, Dashed = Dashed, Caught = CaughtDashers, Wages = WagesPaid,
                BrawlLoss = BrawlLoss, Launched = BrawlersLaunched
            };
            BbangSfx.Play("bell", .6f, .8f);
            ServiceCompleted?.Invoke();
        }

        // ── 재료 · 주문 계산 ──────────────────────────────────────────
        private static int Stock(ItemSO item) {
            var inv = Game != null ? Game.Inventory : null;
            return inv != null ? inv.GetIngredientCount(item) : 0;
        }

        /// <summary>이 요리가 지금 만들어져 있거나 만들어지는 중인 접시 수.</summary>
        public int DishesOf(MenuSO menu) {
            if (menu == null) return 0;
            int n = (Held != null && Held.Menu == menu ? 1 : 0) + HelperDishes(menu);
            foreach (var s in Stations) {
                if (s.Dish != null && s.Dish.Menu == menu) n++;
                if (s.Cooking == menu) n++;
            }
            return n;
        }

        private int FinishedDishesOf(MenuSO menu) {
            int n = (Held != null && Held.Menu == menu ? 1 : 0) + HelperDishes(menu);
            foreach (var s in Stations) if (s.Dish != null && s.Dish.Menu == menu) n++;
            return n;
        }

        public int OrdersOf(MenuSO menu) => Orders.Count(o => o.Menu == menu);

        private int RankOf(BbangOrder order) {
            int rank = 0;
            foreach (var o in Orders) {
                if (o == order) break;
                if (o.Menu == order.Menu) rank++;
            }
            return rank;
        }

        public bool IsCovered(BbangOrder order) => order != null && RankOf(order) < DishesOf(order.Menu);

        /// <summary>0 = 아직, 1 = 조리 중, 2 = 완성된 접시가 있음.</summary>
        public int StatusOf(BbangOrder order) {
            int rank = RankOf(order);
            int done = FinishedDishesOf(order.Menu);
            if (rank < done) return 2;
            return rank < DishesOf(order.Menu) ? 1 : 0;
        }

        /// <summary>아직 만들어지지 않은 주문들이 앞으로 쓸 재료.</summary>
        private Dictionary<ItemSO, int> Demand() {
            var demand = new Dictionary<ItemSO, int>();
            foreach (var menu in Orders.Select(o => o.Menu).Distinct()) {
                int need = OrdersOf(menu) - DishesOf(menu);
                if (need <= 0) continue;
                foreach (var pair in BbangRecipes.Ingredients(menu)) {
                    demand.TryGetValue(pair.Key, out int n);
                    demand[pair.Key] = n + pair.Value * need;
                }
            }
            return demand;
        }

        private bool CanMakeAnother(MenuSO menu, Dictionary<ItemSO, int> demand) {
            var ingredients = BbangRecipes.Ingredients(menu);
            if (ingredients.Count == 0) return false;
            foreach (var pair in ingredients) {
                demand.TryGetValue(pair.Key, out int reserved);
                if (Stock(pair.Key) - reserved < pair.Value) return false;
            }
            return true;
        }

        /// <summary>손님이 고를 수 있는 요리: 해금했고, 남은 재료로 만들 수 있거나 이미 남는 접시가 있는 것.</summary>
        private MenuSO ChooseMenu(CustomerDefinitionSO def) {
            var demand = Demand();
            var picks = new List<(MenuSO menu, int weight)>();
            foreach (var menu in BbangRecipes.Known) {
                bool surplus = DishesOf(menu) > OrdersOf(menu);
                if (!surplus && !CanMakeAnother(menu, demand)) continue;
                // 14차: 비싼(고급) 요리일수록 훨씬 먼저 주문합니다. 고급 재료가 창고에 있으면 그것부터 팔려요.
                int weight = PriceWeight(menu);
                if (def != null && def.orders != null && def.orders.Any(o => o != null && o.menu == menu)) weight += 10;
                if (surplus) weight += 40;
                picks.Add((menu, weight));
            }
            if (picks.Count == 0) return null;
            int total = picks.Sum(p => p.weight);
            int roll = Random.Range(0, total);
            foreach (var (menu, weight) in picks) {
                roll -= weight;
                if (roll < 0) return menu;
            }
            return picks[0].menu;
        }

        /// <summary>주문 가중치: 값의 1.5제곱에 비례(350원 ≈ 32 · 1,300원 ≈ 190 · 2,800원 ≈ 600).</summary>
        public static int PriceWeight(MenuSO menu) =>
            6 + Mathf.RoundToInt(Mathf.Pow(Mathf.Max(100, menu != null ? menu.price : 100) / 100f, 1.5f) * 4f);

        /// <summary>창고 재료로 만들 수 있는 접시 수(대략, 욕심쟁이 계산).</summary>
        public static int CountPortions() {
            var stock = new Dictionary<ItemSO, int>();
            var known = BbangRecipes.Known.OrderBy(m => BbangRecipes.Ingredients(m).Values.Sum()).ToList();
            int count = 0;
            bool progress = true;
            while (progress && count < 60) {
                progress = false;
                foreach (var menu in known) {
                    var ingredients = BbangRecipes.Ingredients(menu);
                    if (ingredients.Count == 0) continue;
                    bool ok = true;
                    foreach (var pair in ingredients) {
                        stock.TryGetValue(pair.Key, out int used);
                        if (Stock(pair.Key) - used < pair.Value) { ok = false; break; }
                    }
                    if (!ok) continue;
                    foreach (var pair in ingredients) {
                        stock.TryGetValue(pair.Key, out int used);
                        stock[pair.Key] = used + pair.Value;
                    }
                    count++;
                    progress = true;
                }
            }
            return count;
        }

        // ── 손님 ─────────────────────────────────────────────────────
        /// <summary>10차: 손님은 숲 몬스터 20종(그림 순서대로). 이름은 로그 · 오브젝트 이름에만 쓰입니다.</summary>
        private static readonly string[] GuestNames = {
            "뿔룩이", "몽글이", "꼬리깨비", "가시해", "길쭉귀",
            "더듬이", "톱니공룡", "버섯돌이", "박쥐군", "등가시",
            "말랑뿔", "뿔유령", "삐죽턱", "고깔이", "밤송이",
            "외눈뿔", "달팽이", "눈알이", "세모등", "성게",
            // 15차: 검은 실루엣 손님 20종
            "꼬물이", "팔뚝이", "늑대냥", "망토귀신", "세모머리",
            "까만냥", "네모씨", "입술이", "외눈문어", "꼬마마녀",
            "세다리", "눈알거미", "고개숙이", "가시별", "왕눈물고기",
            "중절모씨", "울상이", "방긋이", "외눈콩", "삐죽눈"
        };

        private void SpawnGuest(CustomerDefinitionSO def, MenuSO menu, KitchenTable table) {
            int variant = PickVariant();
            var guest = new GameObject("Guest " + GuestNames[variant % GuestNames.Length]).AddComponent<BbangGuest>();
            guest.transform.SetParent(transform, false);
            var order = new BbangOrder { Id = ++_orderSeq, Menu = menu, Guest = guest };
            Orders.Add(order);
            table.Guest = guest;
            float speciesPatience = def == null ? 1f : def.species switch { CustomerSpecies.Piker => .82f, CustomerSpecies.Immuno => 1.3f, _ => 1f };
            float basePatience = Settings != null ? Settings.customerPatience : 40f;
            int date = Game != null ? Game.Date : 1;
            var trait = PickTrait(date);
            if (trait != GuestTrait.None) Troublemakers++;
            if (trait == GuestTrait.Brawler) _brawlersTonight++;
#if UNITY_EDITOR
            DebugTraitCount[(int)trait]++;
#endif
            float traitPatience = trait == GuestTrait.Impatient ? .55f : trait == GuestTrait.Picky ? 1.1f : trait == GuestTrait.Brawler ? .85f : 1f;
            // 고급 요리는 조리가 어려운 만큼 조금 더 기다려 줍니다.
            float patience = basePatience * speciesPatience * traitPatience + Mathf.Max(0, menu.tier - 1) * 7f;
            // 첫 밤 · 둘째 밤은 부엌이 손에 익을 때까지 조금 더 기다려 줍니다(셋째 밤부터 본 난이도).
            patience *= date <= 1 ? 1.45f : date == 2 ? 1.2f : 1f;
#if UNITY_EDITOR
            patience *= TestPatienceScale;
#endif
            var happy = _palette.guestsHappy != null && variant < _palette.guestsHappy.Length ? _palette.guestsHappy[variant] : null;
            guest.Init(this, _palette.guests[variant], happy, GuestNames[variant % GuestNames.Length], variant, def, table, order, patience,
                FindPath(DoorCell, table.Seat), trait);
            Guests.Add(guest);
            BbangSfx.Play("bell", .55f, 1f + Random.Range(-.05f, .05f));
            if (trait != GuestTrait.None) BbangSfx.Play("warn", .3f, 1.3f);
        }

#if UNITY_EDITOR
        /// <summary>편집기 시험용: 0 이상이면 손님 그림을 이 번호부터 차례로 씁니다(새 손님 그림 확인).</summary>
        public static int DebugVariantFrom = -1;
#endif

        private int PickVariant() {
            int count = Mathf.Max(1, _palette.guests.Length);
#if UNITY_EDITOR
            if (DebugVariantFrom >= 0) return DebugVariantFrom++ % count;
#endif
            var used = new HashSet<int>(Guests.Select(g => g.Variant));
            for (int i = 0; i < 12; i++) {
                int v = Random.Range(0, count);
                if (!used.Contains(v)) return v;
            }
            return Random.Range(0, count);
        }

        public void OnGuestOrdered(BbangGuest guest) {
            if (guest.Order != null) guest.Order.Visible = true;
            BbangSfx.Play("tick", .8f);
        }

        /// <summary>변덕쟁이: 지금 만들 수 있는 다른 요리로 주문을 바꿉니다.</summary>
        public bool TryChangeOrder(BbangGuest guest) {
            var order = guest.Order;
            if (order == null) return false;
            var old = order.Menu;
            // 바꿀 요리를 고를 때는 이 주문이 쓰려던 재료를 비워 두고 계산합니다.
            Orders.Remove(order);
            MenuSO next = null;
            for (int i = 0; i < 6 && next == null; i++) {
                var pick = ChooseMenu(guest.Definition);
                if (pick != null && pick != old) next = pick;
            }
            Orders.Add(order);
            Orders.Sort((a, b) => a.Id.CompareTo(b.Id));
            if (next == null) return false;
            order.Menu = next;
            order.Changed = true;
            string withRo = next.DisplayName + RoParticle(next.DisplayName);
            guest.ChangeOrderLine($"음… 역시 {withRo} 할래요!");
            Toast($"{guest.Table.Number}번 변덕쟁이 손님이 주문을 {withRo} 바꿨어요!", "warning", true);
            BbangSfx.Play("warn", .5f, 1.2f);
            return true;
        }

        /// <summary>'로/으로' — 받침이 없거나 ㄹ 받침이면 '로'.</summary>
        private static string RoParticle(string word) {
            if (string.IsNullOrEmpty(word)) return "로";
            char last = word[word.Length - 1];
            if (last < 0xAC00 || last > 0xD7A3) return "로";
            int jong = (last - 0xAC00) % 28;
            return jong == 0 || jong == 8 ? "로" : "으로";
        }

        public void OnGuestDash(BbangGuest guest) {
            Toast($"먹튀다! {guest.Table?.Number ?? 0}번 손님이 도망쳐요 · 쫓아가서 E로 붙잡기!", "warning", true);
            BbangSfx.Play("warn", .8f, 1.4f);
            Punch(.5f);
        }

        private void CatchDasher(BbangGuest g) {
            if (g == null || g.Caught || !g.Dashing) return;
            g.Catch();
            CaughtDashers++;
            int pay = g.PendingPay + Mathf.RoundToInt(g.PendingPay * .3f);
            g.PendingPay = 0;
            Game?.Inventory.AddMoney(pay);
            Revenue += pay;
            RepDelta += 1;
            BbangWorldFx.FloatText(g.transform.position + new Vector3(0f, 1.1f, 0f), $"잡았다! +{pay:N0}원", true);
            BbangSfx.Play("stamp", .8f);
            BbangSfx.Play("coin", .8f);
            Toast($"먹튀 손님을 붙잡았어요! 밥값에 사과금까지 {pay:N0}원을 받았어요.", "coin", true);
            Punch(.7f);
        }

        public void OnGuestGaveUp(BbangGuest guest) {
            Orders.Remove(guest.Order);
            Lost++;
            RepDelta -= guest.Species == CustomerSpecies.Piker ? 4 : 3;
            Toast($"{BbangKo.IGa(guest.DisplayName)} 기다리다 떠났어요.", "warning", true);
            BbangSfx.Play("fail", .7f);
        }

        /// <summary>재료가 떨어진 주문: 손님에게 사과하고 돌려보냅니다(기다리다 떠나는 것보다 평판을 덜 잃어요).</summary>
        private void Apologize(BbangGuest g) {
            Orders.Remove(g.Order);
            Lost++;
            RepDelta -= 1;
            Toast($"{g.DisplayName}에게 사과했어요. 재료가 떨어진 요리는 더 주문받지 않아요.", "person");
            BbangSfx.Play("page", .7f);
            g.SendAway("괜찮아요, 다음에 또 올게요.");
        }

        public void OnGuestLeft(BbangGuest guest) {
            if (guest.Table != null && guest.Table.Guest == guest) guest.Table.Guest = null;
            Guests.Remove(guest);
            if (guest.Dashing && !guest.Caught && guest.PendingPay > 0) {
                Dashed++;
                RepDelta -= 1;
                Toast($"먹튀 손님을 놓쳤어요… 밥값 {guest.PendingPay:N0}원을 못 받았어요.", "warning", true);
                BbangSfx.Play("fail", .7f);
            }
        }

        public List<Vector2> FindPath(Vector2Int from, Vector2Int to) {
            var prev = new Dictionary<Vector2Int, Vector2Int>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(from);
            prev[from] = from;
            var dirs = new[] {
                new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
                new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
            };
            bool Walk(Vector2Int c) => c == to || c == from || !IsBlocked(c.x, c.y);
            while (queue.Count > 0) {
                var c = queue.Dequeue();
                if (c == to) break;
                foreach (var d in dirs) {
                    var n = c + d;
                    if (n.x < 0 || n.y < 0 || n.x >= W || n.y >= D || prev.ContainsKey(n) || !Walk(n)) continue;
                    if (d.x != 0 && d.y != 0 && (!Walk(new Vector2Int(c.x + d.x, c.y)) || !Walk(new Vector2Int(c.x, c.y + d.y)))) continue;
                    prev[n] = c;
                    queue.Enqueue(n);
                }
            }
            var path = new List<Vector2>();
            if (!prev.ContainsKey(to)) { path.Add(to); return path; }
            for (var c = to; c != from; c = prev[c]) path.Add(c);
            path.Reverse();
            return path;
        }

        // ── 조작: 상호작용 대상 ───────────────────────────────────────
        private const float StationReach = .95f, GuestReach = 1.2f;

        private void UpdateTarget() {
            _target = null;
            HasPrompt = false;
            PromptMouse = false;
            if (Chef == null || !CanControl) return;
            Vector2 c = Chef.Grid;
            float best = float.MaxValue;
            foreach (var s in Stations) {
                if (s.Kind == StationKind.Fridge) continue;
                float d = Vector2.Distance(c, s.UseGrid);
                if (d > StationReach) continue;
                if (!StationActionable(s)) d += .35f;
                if (d < best) { best = d; _target = s; }
            }
            foreach (var g in Guests) {
                if (g.State != GuestState.Waiting && g.State != GuestState.Reading) continue;
                float d = Vector2.Distance(c, g.Table.Seat);
                if (d > GuestReach) continue;
                d -= .1f;
                if (Held != null && g.Order != null && Held.Menu == g.Order.Menu && g.State == GuestState.Waiting) d -= .7f;
                if (d < best) { best = d; _target = g; }
            }
            foreach (var g in Guests) {
                if (!g.Dashing || g.Caught) continue;
                float d = Vector2.Distance(c, g.Grid) - .8f;
                if (d <= GuestReach && d < best) { best = d; _target = g; }
            }
            // 14차: 난동꾼이 2.2칸 안에 오면 조리대 · 손님보다 배트(좌클릭) 안내가 먼저 뜹니다.
            float rage = 2.2f;
            foreach (var g in Guests) {
                if (g == null || !g.Rampaging) continue;
                float d = Vector2.Distance(c, g.Grid);
                if (d <= rage) { rage = d; _target = g; best = -1f; }
            }
            if (MerchantHere) {
                float d = Vector2.Distance(c, MerchantCell) - .2f;
                if (d <= GuestReach && d < best) { best = d; _target = MerchantTarget; }
            }
            if (RealtorHere) {
                float d = Vector2.Distance(c, RealtorCell) - .2f;
                if (d <= GuestReach && d < best) { best = d; _target = RealtorTarget; }
            }
            if (_target == null) return;
            HasPrompt = true;
            if (_target == MerchantTarget) {
                PromptText = "떠돌이 상인과 거래하기";
                PromptIcon = "bag";
                PromptActionable = true;
                PromptPoint = MerchantPosition + new Vector3(0f, 1.95f, 0f);
                return;
            }
            if (_target == RealtorTarget) {
                PromptText = RealtorPrompt;
                PromptIcon = "home";
                PromptActionable = true;
                PromptPoint = RealtorPosition + new Vector3(0f, 1.6f, 0f);
                return;
            }
            switch (_target) {
                case BbangStation s:
                    PromptText = StationLabel(s, out bool act);
                    PromptIcon = StationIcon(s);
                    PromptActionable = act;
                    PromptPoint = s.TopWorld + new Vector3(0f, .55f, 0f);
                    break;
                case BbangGuest g when g.Rampaging:
                    PromptText = "";
                    PromptIcon = "sword";
                    PromptActionable = false;
                    PromptMouse = true;
                    PromptPoint = g.transform.position + new Vector3(0f, g.HeadHeight + .77f, 0f);
                    break;
                case BbangGuest g when g.Dashing && !g.Caught:
                    PromptText = "먹튀 손님 붙잡기!";
                    PromptIcon = "hand";
                    PromptActionable = true;
                    PromptPoint = g.transform.position + new Vector3(0f, g.HeadHeight + .77f, 0f);
                    break;
                case BbangGuest g:
                    PromptText = GuestLabel(g, out bool gact);
                    PromptIcon = Held != null && g.Order != null && Held.Menu == g.Order.Menu ? "bowl" : IsStuck(g.Order) ? "warning" : "talk";
                    PromptActionable = gact;
                    PromptPoint = g.transform.position + new Vector3(0f, g.HeadHeight + .77f, 0f);
                    break;
            }
        }

        /// <summary>조리대 안내 그림: 지금 만들 주문의 요리 방식(없으면 조리대 종류).</summary>
        private string StationIcon(BbangStation s) {
            if (s.Kind == StationKind.Pass) return Held != null ? "bowl" : "hand";
            if (s.Kind == StationKind.Oven && (s.Oven == OvenPhase.Ready || s.Oven == OvenPhase.Burnt)) return "hand";
            var order = OldestUncovered(s.Kind);
            if (order != null) return BbangCooking.Icon(order.Menu);
            return s.Kind switch { StationKind.Board => "knife", StationKind.Stove => "flame", StationKind.Oven => "oven", StationKind.Drinks => "glass", _ => "pot" };
        }

        private bool StationActionable(BbangStation s) {
            StationLabel(s, out bool act);
            return act;
        }

        private string StationLabel(BbangStation s, out bool actionable) {
            actionable = false;
            bool serving = Game != null && Game.Phase == DailyPhase.Service;
            if (s.Kind == StationKind.Pass) {
                actionable = Held != null || s.Dish != null;
                if (Held != null) return s.Dish != null ? "접시 바꾸기" : "배식대에 내려놓기";
                return s.Dish != null ? $"{s.Dish.Menu.DisplayName} 들기" : $"배식대 {s.Number}";
            }
            if (!serving) return s.Label + " · 영업 중에 사용";
            if (s.Kind == StationKind.Oven) {
                switch (s.Oven) {
                    case OvenPhase.Baking: return $"굽는 중… {Mathf.CeilToInt(s.BakeRemaining)}초";
                    case OvenPhase.Ready:
                    case OvenPhase.Burnt:
                        actionable = Held == null;
                        return Held == null ? (s.Oven == OvenPhase.Burnt ? "탄 요리 꺼내기" : "꺼내기!") : "손이 가득 찼어요";
                }
            }
            if (s.Cooking != null) return s.Label + " 사용 중";
            if (Held != null) return "손이 가득 찼어요 · Q 버리기";
            var order = OldestUncovered(s.Kind);
            if (order == null) {
                var stuck = OldestStuck(s.Kind);
                return stuck != null ? $"{stuck.Menu.DisplayName} · {MissingIngredient(stuck.Menu)} 부족 (손님께 사과하기)" : s.Label + " · 만들 주문 없음";
            }
            actionable = true;
            return $"{order.Menu.DisplayName} {BbangCooking.Verb(order.Menu.Method)}";
        }

        private string GuestLabel(BbangGuest g, out bool actionable) {
            actionable = false;
            if (g.State == GuestState.Reading) return "메뉴를 고르는 중";
            if (Held == null && IsStuck(g.Order)) {
                actionable = true;
                return $"{BbangKo.IGa(MissingIngredient(g.Order.Menu))} 떨어졌어요 · 사과하고 보내기";
            }
            if (Held == null) return $"{g.Table.Number}번 · {g.Order.Menu.DisplayName} 주문";
            actionable = true;
            return Held.Menu == g.Order.Menu ? $"{Held.Menu.DisplayName} 서빙하기" : "주문한 요리가 아니에요";
        }

        public static string Verb(StationKind kind) => kind switch {
            StationKind.Board => "손질하기",
            StationKind.Stove => "요리하기",
            StationKind.Oven => "굽기",
            StationKind.Drinks => "따르기",
            _ => "만들기"
        };

        public static StationKind KindOf(MenuSO menu) => menu == null ? StationKind.Stove : menu.Station switch {
            KitchenStation.도마 => StationKind.Board,
            KitchenStation.오븐 => StationKind.Oven,
            KitchenStation.음료대 => StationKind.Drinks,
            _ => StationKind.Stove
        };

        /// <summary>
        /// 이 조리대에서 지금 바로 만들 수 있는 가장 오래된 주문. 재료가 떨어진 주문(예: 레몬을 다 쓴 레모네이드)은 건너뛰어
        /// 조리대가 그 손님이 떠날 때까지 막히지 않게 합니다.
        /// </summary>
        public BbangOrder OldestUncovered(StationKind kind) {
            foreach (var order in Orders) {
                if (!order.Visible || KindOf(order.Menu) != kind) continue;
                if (!IsCovered(order) && CanCookNow(order.Menu)) return order;
            }
            return null;
        }

        /// <summary>재료가 모자라 만들 수 없는(아직 접시도 없는) 주문.</summary>
        public BbangOrder OldestStuck(StationKind kind) {
            foreach (var order in Orders) {
                if (!order.Visible || KindOf(order.Menu) != kind) continue;
                if (!IsCovered(order) && !CanCookNow(order.Menu)) return order;
            }
            return null;
        }

        public bool IsStuck(BbangOrder order) => order != null && order.Visible && !IsCovered(order) && !CanCookNow(order.Menu);

        public static bool CanCookNow(MenuSO menu) {
            var ingredients = BbangRecipes.Ingredients(menu);
            if (ingredients.Count == 0) return false;
            foreach (var pair in ingredients) if (Stock(pair.Key) < pair.Value) return false;
            return true;
        }

        public static string MissingIngredient(MenuSO menu) {
            foreach (var pair in BbangRecipes.Ingredients(menu)) if (Stock(pair.Key) < pair.Value) return pair.Key.DisplayName;
            return null;
        }

        // ── 조작: 실행 ───────────────────────────────────────────────
        public void Interact() {
            if (!CanControl || _target == null) return;
            if (_target == MerchantTarget) { OpenMerchant(); return; }
            if (_target == RealtorTarget) { OpenRealtor(); return; }
            switch (_target) {
                case BbangStation s: UseStation(s); break;
                case BbangGuest g when g.Rampaging: break;
                case BbangGuest g when g.Dashing: CatchDasher(g); break;
                case BbangGuest g: ServeTo(g); break;
            }
        }

        public void DiscardHeld() {
            if (Held == null || !CanControl) return;
            Toast($"{BbangKo.EulReul(Held.Menu.DisplayName)} 버렸어요.", "cross");
            BbangWorldFx.Burst(Chef.transform.position + new Vector3(0f, .5f, 0f), 6, .16f);
            BbangSfx.Play("whoosh", .6f);
            Held = null;
        }

        private void UseStation(BbangStation s) {
            bool serving = Game != null && Game.Phase == DailyPhase.Service;
            if (s.Kind == StationKind.Pass) {
                if (Held != null) {
                    var previous = s.Dish;
                    s.SetDish(Held);
                    Held = previous;
                    BbangSfx.Play("serve", .6f, .9f);
                }
                else if (s.Dish != null) {
                    Held = s.Dish;
                    s.SetDish(null);
                    BbangSfx.Play("pop", .7f);
                }
                return;
            }
            if (!serving) { Toast("영업을 시작하면 조리대를 쓸 수 있어요.", "moon"); return; }
            if (s.Kind == StationKind.Oven && (s.Oven == OvenPhase.Ready || s.Oven == OvenPhase.Burnt)) {
                if (Held != null) { Toast("손이 가득 찼어요. 배식대에 내려놓거나 Q로 버리세요.", "warning"); return; }
                Held = s.TakeFromOven();
                BbangSfx.Play("pop");
                return;
            }
            if (s.Kind == StationKind.Oven && s.Oven == OvenPhase.Baking) return;
            if (s.Cooking != null) return;
            if (Held != null) { Toast("손을 비워야 조리할 수 있어요. 배식대에 내려놓거나 Q로 버리세요.", "warning"); return; }
            var order = OldestUncovered(s.Kind);
            if (order == null) {
                var stuck = OldestStuck(s.Kind);
                if (stuck != null) { Toast($"{BbangKo.IGa(MissingIngredient(stuck.Menu))} 떨어져 {BbangKo.EulReul(stuck.Menu.DisplayName)} 못 만들어요. 손님에게 가서 E로 사과하세요.", "warning", true); return; }
                bool waiting = Orders.Any(o => o.Visible && !IsCovered(o));
                Toast(waiting ? "다른 조리대의 주문이에요. 주문표의 조리대 아이콘을 보세요." : "지금 만들 주문이 없어요.", "pot");
                return;
            }
            StartCooking(s, order.Menu);
        }

        private bool TakeIngredients(MenuSO menu, out string missing) {
            missing = null;
            var inv = Game != null ? Game.Inventory : null;
            var ingredients = BbangRecipes.Ingredients(menu);
            if (inv == null || ingredients.Count == 0) { missing = "레시피"; return false; }
            foreach (var pair in ingredients)
                if (inv.GetIngredientCount(pair.Key) < pair.Value) { missing = pair.Key.DisplayName; return false; }
            foreach (var pair in ingredients) inv.TryTakeIngredient(pair.Key, pair.Value);
            return true;
        }

        private static void Refund(MenuSO menu) {
            var inv = Game != null ? Game.Inventory : null;
            if (inv == null) return;
            foreach (var pair in BbangRecipes.Ingredients(menu)) inv.GiveBackIngredient(pair.Key, pair.Value);
        }

        private void StartCooking(BbangStation s, MenuSO menu) {
            if (!TakeIngredients(menu, out string missing)) { Toast($"재료가 모자라요 · {missing}", "warning", true); return; }
            s.BeginCooking(menu);
            int level = BbangRecipes.Mastery(menu);
            bool mastered = level >= BbangRecipes.MaxMastery;
            BbangMinigame game = null;
            var setup = new MinigameSetup {
                Title = menu.DisplayName,
                Subtitle = $"{s.Label} · {BbangCooking.Name(menu)}" + (level > 0 ? $" · 숙련 {level}" : ""),
                Badge = $"숙련도 {Mathf.Clamp(level, 0, BbangRecipes.MaxMastery)}/{BbangRecipes.MaxMastery}",
                Icon = menu.sprite,
                Anchor = s.transform,
                // 고급 요리일수록 미니게임이 어려워지고(숙련도가 쌓이면 조금 풀림), 대신 시간은 조금 더 줍니다.
                Difficulty = CookDifficulty(menu, level),
                TimeLimit = BbangCooking.TimeLimit(menu),
            };
            setup.OnSuccess = () => FinishCooking(s, menu, game != null ? StarsFor(game.Mistakes) : 3, false);
            setup.OnFail = () => FinishCooking(s, menu, 1, true);
            setup.OnCancel = () => { s.CancelCooking(); Refund(menu); Toast("조리를 그만뒀어요. 재료는 창고로 돌아갔어요.", "pot"); };
            // 요리 방식(썰기 · 볶기 · 끓이기 · 젓기 · 반죽 · 담기 …)마다 다른 미니게임이 열립니다.
            game = BbangCooking.Open(menu, setup, level, mastered);
        }

        public static float CookDifficulty(MenuSO menu, int mastery) =>
            menu == null ? 0f : Mathf.Max(0f, (menu.tier - 1) * .35f - mastery * .06f);

        private static int StarsFor(int mistakes) => mistakes <= 0 ? 3 : mistakes <= 2 ? 2 : 1;

        private void FinishCooking(BbangStation s, MenuSO menu, int stars, bool sloppy) {
            BbangRecipes.RecordCooked(menu);
            if (s.Kind == StationKind.Oven) {
                float bake = Mathf.Max(5f, 10f - BbangRecipes.Mastery(menu) * .5f);
                s.StartBake(menu, stars, bake);
                Toast($"{BbangKo.EulReul(menu.DisplayName)} 오븐에 넣었어요. 타기 전에 꺼내세요!", "oven");
                return;
            }
            s.CancelCooking();
            Held = new BbangDish(menu, stars);
            Vector3 at = s.TopWorld + new Vector3(0f, .3f, 0f);
            BbangWorldFx.Burst(at, stars == 3 ? 12 : 7, .18f);
            // 9차: 미니게임 끝 말은 카드의 "성공!/실패!"뿐 — 여기선 별만(실패해도 "어설프게 완성…" 같은 말 없이 ★☆☆).
            BbangWorldFx.FloatText(at + new Vector3(0f, .2f, 0f), Held.StarText, stars == 3);
            if (stars == 3) Punch(.6f);
        }

        private void ServeTo(BbangGuest g) {
            if (g.State != GuestState.Waiting || g.Order == null) return;
            if (Held == null && IsStuck(g.Order)) { Apologize(g); return; }
            if (Held == null) {
                g.Speak(g.OrderLine, 2.2f);
                return;
            }
            if (Held.Menu != g.Order.Menu) {
                g.Speak(CustomerDefinitionSO.PickLine(g.Definition != null ? g.Definition.wrongOrderDialogue : null,
                    "주문한 음식이 아니에요. {menu} 주세요.", g.Order.Menu), 2.4f);
                g.Nudge();
                BbangSfx.Play("miss", .6f);
                return;
            }
            var dish = Held;
            Held = null;
            CompleteServe(g, dish);
        }

        /// <summary>손님이 요리를 받았을 때의 계산(요리사 · 서빙 알바 공용).</summary>
        private void CompleteServe(BbangGuest g, BbangDish dish, float tipScale = 1f, int bonusRep = 0) {
            Orders.Remove(g.Order);
            // 14차: 난동꾼은 요리를 받아도 계산 대신 난동(그 접시부터 던집니다). 배트로 쫓아내야 제값을 받아요.
            if (g.Trait == GuestTrait.Brawler) {
                BeginRampage(g, dish);
                return;
            }
            int price = BasePrice(g, dish.Menu);
            float patience = g.Patience01;
            float tipRate = dish.Stars == 3 ? .1f + .3f * patience : dish.Stars == 2 ? .08f * patience : 0f;
            float speciesTip = g.Species switch { CustomerSpecies.Piker => 1.5f, CustomerSpecies.Immuno => .7f, _ => 1f };
            int basePay = dish.Stars == 1 ? Mathf.RoundToInt(price * .7f) : price;
            int tip = Mathf.RoundToInt(price * tipRate * speciesTip) + (dish.Stars >= 2 && g.Definition != null ? g.Definition.tip : 0);
            if (g.Definition != null && g.Definition.bonusTipChance > 0f && dish.Stars == 3 && Random.value < g.Definition.bonusTipChance) tip += g.Definition.bonusTip;
            int rep = dish.Stars == 3 ? (patience > .5f ? 2 : 1) : dish.Stars == 2 ? (patience > .6f ? 1 : 0) : -1;
            if (g.Species == CustomerSpecies.Piker) rep = rep > 0 ? rep + 1 : rep - 1;
            string traitNote = null;
            switch (g.Trait) {
                case GuestTrait.Impatient when dish.Stars >= 2:
                    tip = Mathf.RoundToInt(tip * 1.5f) + Mathf.RoundToInt(price * .1f);
                    traitNote = "재촉쟁이도 만족!";
                    break;
                case GuestTrait.Picky when dish.Stars == 3:
                    tip = tip * 2 + Mathf.RoundToInt(price * .2f);
                    rep += 1;
                    traitNote = "미식가 감탄!";
                    break;
                case GuestTrait.Picky:
                    basePay = Mathf.RoundToInt(price * .5f);
                    tip = 0;
                    rep -= 2;
                    traitNote = "미식가 실망… 반값";
                    Toast($"까다로운 미식가가 별 {dish.Stars}개 요리에 실망해 반값만 냈어요.", "warning", true);
                    break;
            }
            tip = Mathf.RoundToInt(tip * tipScale);
            rep += bonusRep;
            int pay = basePay + tip;
            // 수상한 손님은 다 먹고 나서 계산하는 척 도망갈 수 있어요(붙잡으면 밥값 + 사과금).
            bool dash = g.Trait == GuestTrait.Dasher && Random.value < .75f;
            if (dash) { g.WillDash = true; g.PendingPay = pay; }
            else {
                Game?.Inventory.AddMoney(pay);
                Revenue += pay;
                Tips += tip;
            }
            Served++;
            StarSum += dish.Stars;
            _servedCount.TryGetValue(dish.Menu, out int n);
            _servedCount[dish.Menu] = n + 1;
            RepDelta += rep;
            g.ReceiveDish(dish);
            if (g.Trait == GuestTrait.Picky) g.Speak(dish.Stars == 3 ? "완벽해요. 이 집 인정!" : "음… 이 정도로는 안 되겠네요.", 2.4f);
            Vector3 at = g.transform.position + new Vector3(0f, 1.1f, 0f);
            if (dash) BbangWorldFx.FloatText(at, "계산은 이따가…?", false);
            else BbangWorldFx.FloatText(at, (traitNote != null ? traitNote + " " : "") + (tip > 0 ? $"+{pay:N0}원 (팁 {tip:N0})" : $"+{pay:N0}원"), tip > 0 || traitNote != null);
            BbangWorldFx.Burst(g.Table.Top.position, 8, .16f);
            BbangSfx.Play("serve");
            BbangSfx.Play("coin", .8f);
            Punch(.4f);
            // 맛있게 먹은 손님이 가끔 레시피 쪽지를 두고 갑니다.
            if (dish.Stars == 3 && Random.value < .07f) {
                BbangRecipes.NextSource = "guest";
                var learned = BbangRecipes.LearnFromNote(new System.Random(Environment.TickCount));
                BbangRecipes.NextSource = null;
                if (learned != null) Toast($"손님이 레시피 쪽지를 두고 갔어요! 「{learned.DisplayName}」{BbangKo.Particle(learned.DisplayName, "을", "를")} 배웠어요.", "scroll", true);
            }
        }

        // ── 알림 ─────────────────────────────────────────────────────
        public static void Toast(string text, string icon = "leaf", bool accent = false) {
            var hud = GameFlowHUD.Instance;
            if (hud != null) hud.Toast(text, icon, accent);
        }
    }
}
