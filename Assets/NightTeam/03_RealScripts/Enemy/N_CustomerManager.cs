using System;
using System.Collections.Generic;
using GameContent.Customers;
using NightTeam._03_RealScripts.Player;
using NightTeam._03_RealScripts.Weapon;
using NightTeam._12.InsikFolder;
using UnityEngine;
using Random = UnityEngine.Random;

namespace NightTeam._03_RealScripts.Enemy
{
    public partial class N_CustomerManager : MonoBehaviour
    {
        public enum TroublemakerStyle { Refund, Chaser, Bat, Mixed, ShellGame }
        [SerializeField] private InsikEnemyManagement enemyManagement;
        [SerializeField] private MakeFood makeFood;
        private readonly List<MenuSO> _menuList = new();

        [Header("손님 데이터")]
        [SerializeField] private CustomerCatalogSO customerCatalog;
        [Tooltip("0이면 기존처럼 제한 없이 손님을 받습니다. 통합 게임에서는 일일 설정을 사용합니다.")]
        [SerializeField, Min(0)] private int maxCustomers;

        [Header("진상 손님")]
        [SerializeField, Range(0f, 1f)] private float troublemakerChance = 0.25f;
        [Tooltip("평소에는 끄세요. 켰을 때만 아래 종류로 고정합니다. 이전 troublemakerStyle 값은 사용하지 않습니다.")]
        [SerializeField] private bool forceSingleTroublemakerType;
        [SerializeField] private TroublemakerStyle singleTroublemakerStyle = TroublemakerStyle.Chaser;
        [SerializeField] private N_RefundTroublemaker.Settings refundSettings = new();
        [SerializeField] private CoinManager coinManager;
        [SerializeField, Min(0.01f)] private float impactDuration = 0.4f;
        [SerializeField, Min(0f)] private float impactStrength = 0.65f;
        [SerializeField, Range(0f, 1f)] private float impactVolume = 0.35f;
        [Tooltip("비워 두면 기본 쿵 소리를 사용합니다.")]
        [SerializeField] private AudioClip impactSound;

        private readonly HashSet<N_CustomerInteract> _customers = new();
        private readonly List<TroublemakerStyle> _typeBag = new();
        private TroublemakerStyle _lastStyle = TroublemakerStyle.Mixed;
        private N_CustomerNavigation _navigation;
        private N_ImpactFeedback _impact;
        private Transform _player;
        private EnemyCreator _creator;
        private bool _initialized;
        private bool _controlledService;
        private bool _pendingBegin;
        private int _admittedCustomers;
        private int _reservedArrivals;
        private float _disruptionSeconds;
        private float _incidentDamageSeconds;
        private N_CustomerInteract _lastDisruptor;
        private bool _queueFled;

        public event Action OnServiceCompleted;
        public event Action<int> OnRevenueEarned;
        public bool IsServiceRunning { get; private set; }
        public int MaxCustomers => maxCustomers;
        public int ActiveCustomerCount => _customers.Count;
        public int CompletedCustomerCount { get; private set; }
        public int ServedCount { get; private set; }
        public int LostCustomerCount { get; private set; }
        public int Revenue { get; private set; }
        public bool HasActiveIncident => CurrentCustomer != null && CurrentCustomer.IsHostile;
        public N_CustomerInteract CurrentCustomer => enemyManagement != null && enemyManagement.Enemys.Count > 0 &&
            enemyManagement.Enemys[0] != null ? enemyManagement.Enemys[0].GetComponent<N_CustomerInteract>() : null;

        private void Start()
        {
            if (enemyManagement == null) enemyManagement = GetComponent<InsikEnemyManagement>();
            if (makeFood == null) makeFood = FindFirstObjectByType<MakeFood>();
            if (makeFood != null && makeFood.allMenus != null)
                foreach (var menu in makeFood.allMenus)
                    if (menu != null) _menuList.Add(menu);
            if (customerCatalog == null) customerCatalog = Resources.Load<CustomerCatalogSO>("GameContent/CustomerCatalog");
            _creator = GetComponent<EnemyCreator>();
            var player = FindFirstObjectByType<N_Player>();
            _player = player != null ? player.transform : null;
            InitializeEncounterEquipment();
            if (coinManager == null) coinManager = FindFirstObjectByType<CoinManager>();
            if (coinManager == null) coinManager = gameObject.AddComponent<CoinManager>();
            _navigation = GetComponent<N_CustomerNavigation>();
            if (_navigation == null) _navigation = gameObject.AddComponent<N_CustomerNavigation>();
            _navigation.Build();
            _impact = GetComponent<N_ImpactFeedback>();
            if (_impact == null) _impact = gameObject.AddComponent<N_ImpactFeedback>();
            _initialized = true;
            if (_pendingBegin || !_controlledService) BeginService();
        }

        private void Update() => UpdateDisruption(Time.deltaTime);

        private void UpdateDisruption(float elapsedSeconds)
        {
            var current = CurrentCustomer;
            if (!IsServiceRunning || current == null || !current.isActiveAndEnabled || !current.IsHostile)
            {
                _disruptionSeconds = 0f;
                _incidentDamageSeconds = 0f;
                _lastDisruptor = null;
                _queueFled = false;
                return;
            }
            if (_lastDisruptor != current)
            {
                _lastDisruptor = current;
                _disruptionSeconds = 0f;
                _incidentDamageSeconds = 0f;
                _queueFled = false;
            }
            var game = GameManager.Instance;
            if (game != null && (!game.IsGameStarted || game.IsGamePaused || game.IsTransitioning)) return;
            if (elapsedSeconds <= 0f || float.IsNaN(elapsedSeconds) || float.IsInfinity(elapsedSeconds)) return;
            UpdateRestaurantDamage(game, elapsedSeconds);
            // DamageRestaurant can end service immediately when the restaurant reaches zero condition.
            if (!IsServiceRunning || game != null && game.Phase != DailyPhase.Service) return;
            if (_queueFled || customerCatalog == null || customerCatalog.disruptionToleranceSeconds <= 0f) return;
            _disruptionSeconds += elapsedSeconds;
            if (_disruptionSeconds < customerCatalog.disruptionToleranceSeconds) return;
            _queueFled = true;
            foreach (var waiting in new List<N_CustomerInteract>(_customers))
                if (waiting != null && waiting != current) waiting.LeaveWithoutService();
        }

        private void UpdateRestaurantDamage(GameManager game, float elapsedSeconds)
        {
            var settings = game != null ? game.Settings : null;
            if (settings == null || game.Phase != DailyPhase.Service || game.Date < Mathf.Max(1, settings.repairStartDay) ||
                settings.incidentDamageInterval <= 0f || settings.incidentDamageAmount <= 0)
            {
                _incidentDamageSeconds = 0f;
                return;
            }
            _incidentDamageSeconds += elapsedSeconds;
            while (_incidentDamageSeconds >= settings.incidentDamageInterval && IsServiceRunning &&
                   game.Phase == DailyPhase.Service && !game.IsGamePaused)
            {
                _incidentDamageSeconds -= settings.incidentDamageInterval;
                game.DamageRestaurant(settings.incidentDamageAmount);
            }
        }

        public void ConfigureService(CustomerCatalogSO catalog, int customerCount)
        {
            _controlledService = true;
            if (catalog != null) customerCatalog = catalog;
            maxCustomers = Mathf.Max(0, customerCount);
        }

        public void BeginService()
        {
            if (!_initialized) { _pendingBegin = true; return; }
            if (IsServiceRunning) return;
            _pendingBegin = false;
            IsServiceRunning = true;
            if (enemyManagement == null)
            {
                Debug.LogError("손님 대기열 InsikEnemyManagement가 없습니다.", this);
                CompleteService();
                return;
            }
            enemyManagement.Enemys.RemoveAll(customer => customer == null);
            var initialCustomers = enemyManagement.Enemys.ToArray();
            foreach (var customerObject in initialCustomers)
            {
                var customer = customerObject.GetComponent<N_CustomerInteract>();
                if (customer == null || maxCustomers > 0 && _admittedCustomers >= maxCustomers)
                {
                    enemyManagement.Enemys.Remove(customerObject);
                    customerObject.SetActive(false);
                    Destroy(customerObject);
                    continue;
                }
                RegisterCustomer(customer);
            }
            enemyManagement.ResetPlace();
            if (_customers.Count == 0)
            {
                if (_creator == null || !_creator.RequestArrival()) CompleteService();
            }
        }

        public void StopService()
        {
            _pendingBegin = false;
            IsServiceRunning = false;
            _incidentDamageSeconds = 0f;
            _disruptionSeconds = 0f;
            _lastDisruptor = null;
            _queueFled = false;
            if (_creator != null) _creator.CancelArrivals();
            _reservedArrivals = 0;
            if (enemyManagement != null) enemyManagement.StopLine();
            foreach (var customer in _customers)
                if (customer != null)
                {
                    customer.BubbleChatDestroy();
                    customer.gameObject.SetActive(false);
                }
        }

        public bool TryReserveArrival()
        {
            if (!IsServiceRunning || maxCustomers > 0 && _admittedCustomers + _reservedArrivals >= maxCustomers) return false;
            _reservedArrivals++;
            return true;
        }

        public void RegisterSpawnedCustomer(N_CustomerInteract customer)
        {
            _reservedArrivals = Mathf.Max(0, _reservedArrivals - 1);
            RegisterCustomer(customer);
        }

        public void CancelReservedArrival()
        {
            _reservedArrivals = Mathf.Max(0, _reservedArrivals - 1);
            TryCompleteService();
        }

        public void RegisterCustomer(N_CustomerInteract customer)
        {
            if (customer == null || !IsServiceRunning || !_customers.Add(customer)) return;
            _admittedCustomers++;
            var definition = customer.Definition != null ? customer.Definition : customerCatalog != null ? customerCatalog.PickCustomer() : null;
            customer.ConfigureDefinition(definition, GetMenu());
            float chance = definition != null && definition.overrideTroublemakerChance ? definition.troublemakerChance : troublemakerChance;
            customer.SetTroublemaker(Random.value < Mathf.Clamp01(chance));
            if (customer.IsTroublemaker)
                ConfigureTroublemaker(customer);
            customer.OnChecked += OnHandleCheck;
            customer.OnTroublemakerImpact += PlayImpact;
        }

        private TroublemakerStyle NextTroublemakerStyle()
        {
            if (forceSingleTroublemakerType && singleTroublemakerStyle != TroublemakerStyle.Mixed)
                return singleTroublemakerStyle;
            if (_typeBag.Count == 0)
            {
                _typeBag.AddRange(new[] { TroublemakerStyle.Chaser, TroublemakerStyle.Bat,
                    TroublemakerStyle.Refund, TroublemakerStyle.ShellGame });
                for (int i = _typeBag.Count - 1; i > 0; i--)
                {
                    int other = Random.Range(0, i + 1);
                    (_typeBag[i], _typeBag[other]) = (_typeBag[other], _typeBag[i]);
                }
                // 네 진상마다 각 종류가 한 번씩 나오고, 묶음 사이에서도 같은 종류가 연속되지 않습니다.
                int last = _typeBag.Count - 1;
                if (_typeBag[last] == _lastStyle)
                {
                    int other = Random.Range(0, last);
                    (_typeBag[last], _typeBag[other]) = (_typeBag[other], _typeBag[last]);
                }
            }
            int index = _typeBag.Count - 1;
            _lastStyle = _typeBag[index];
            _typeBag.RemoveAt(index);
            return _lastStyle;
        }

        private void OnHandleCheck(N_CustomerInteract customer)
        {
            if (!IsServiceRunning || !_customers.Remove(customer)) return;
            customer.OnChecked -= OnHandleCheck;
            customer.OnTroublemakerImpact -= PlayImpact;
            CompletedCustomerCount++;
            if (customer.WasServed)
            {
                ServedCount++;
                int payment = Mathf.Max(0, customer.PaymentEarned);
                Revenue += payment;
                coinManager.GetCoin(payment);
                OnRevenueEarned?.Invoke(payment);
            }
            else LostCustomerCount++;
            if (customer.IsDead) enemyManagement.RemoveDefeated(customer);
            else enemyManagement.RemoveCustomer(customer);
            TryCompleteService();
        }

        private void TryCompleteService()
        {
            if (IsServiceRunning && _customers.Count == 0 && _reservedArrivals == 0 &&
                (maxCustomers > 0 && _admittedCustomers >= maxCustomers || _creator == null || !_creator.CanCreateCustomers)) CompleteService();
        }

        private void CompleteService()
        {
            if (!IsServiceRunning) return;
            StopService();
            OnServiceCompleted?.Invoke();
        }

        private void PlayImpact()
        {
            if (enemyManagement == null || enemyManagement.Enemys.Count == 0 || enemyManagement.Enemys[0] == null) return;
            var customer = enemyManagement.Enemys[0].GetComponent<N_CustomerInteract>();
            if (customer == null || _impact == null) return;
            _impact.PlayReveal(customer.Kind, customer.transform.position, impactStrength, impactDuration, impactVolume, impactSound);
        }

        private void OnDestroy()
        {
            foreach (N_CustomerInteract customer in _customers)
            {
                if (customer == null) continue;
                customer.OnChecked -= OnHandleCheck;
                customer.OnTroublemakerImpact -= PlayImpact;
            }
        }

        public MenuSO GetMenu() => _menuList.Count > 0 ? _menuList[Random.Range(0, _menuList.Count)] : null;
    }
}
