using System.Collections.Generic;
using NightTeam._03_RealScripts.Player;
using NightTeam._03_RealScripts.Weapon;
using UnityEngine;
using Random = UnityEngine.Random;

namespace NightTeam._03_RealScripts.Enemy
{
    public class N_CustomerManager : MonoBehaviour
    {
        public enum TroublemakerStyle { Refund, Chaser, Bat, Mixed }
        [SerializeField] private InsikEnemyManagement enemyManagement;
        [SerializeField] private MakeFood makeFood;
        private readonly List<MenuSO> _menuList = new();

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

        private void Start()
        {
            _menuList.AddRange(makeFood.allMenus);
            var player = FindFirstObjectByType<N_Player>();
            _player = player != null ? player.transform : null;
            if (coinManager == null) coinManager = FindFirstObjectByType<CoinManager>();
            if (coinManager == null) coinManager = gameObject.AddComponent<CoinManager>();
            _navigation = GetComponent<N_CustomerNavigation>();
            if (_navigation == null) _navigation = gameObject.AddComponent<N_CustomerNavigation>();
            _navigation.Build();
            _impact = GetComponent<N_ImpactFeedback>();
            if (_impact == null) _impact = gameObject.AddComponent<N_ImpactFeedback>();
            foreach (GameObject customer in enemyManagement.Enemys)
                if (customer != null) RegisterCustomer(customer.GetComponent<N_CustomerInteract>());
        }

        public void RegisterCustomer(N_CustomerInteract customer)
        {
            if (customer == null || !_customers.Add(customer)) return;
            customer.SetMenu(GetMenu());
            customer.SetTroublemaker(Random.value < troublemakerChance);
            if (customer.IsTroublemaker)
            {
                var style = NextTroublemakerStyle();
                if (style == TroublemakerStyle.Refund)
                    customer.ConfigureRefund(_player != null ? _player.GetComponent<N_Player>() : null, coinManager, refundSettings);
                else
                    customer.ConfigureCombat(_navigation, _player,
                        style == TroublemakerStyle.Bat ? TroublemakerKind.Bat : TroublemakerKind.Hammer);
            }
            customer.OnChecked += OnHandleCheck;
            customer.OnTroublemakerImpact += PlayImpact;
        }

        private TroublemakerStyle NextTroublemakerStyle()
        {
            if (forceSingleTroublemakerType && singleTroublemakerStyle != TroublemakerStyle.Mixed)
                return singleTroublemakerStyle;
            if (_typeBag.Count == 0)
            {
                _typeBag.AddRange(new[] { TroublemakerStyle.Chaser, TroublemakerStyle.Bat, TroublemakerStyle.Refund });
                for (int i = _typeBag.Count - 1; i > 0; i--)
                {
                    int other = Random.Range(0, i + 1);
                    (_typeBag[i], _typeBag[other]) = (_typeBag[other], _typeBag[i]);
                }
                // 세 진상마다 각 종류가 한 번씩 나오고, 묶음 사이에서도 같은 종류가 연속되지 않습니다.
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
            customer.OnChecked -= OnHandleCheck;
            customer.OnTroublemakerImpact -= PlayImpact;
            _customers.Remove(customer);
            if (customer.IsDead) enemyManagement.RemoveDefeated(customer);
            else enemyManagement.SetEnemy();
        }

        private void PlayImpact()
        {
            if (enemyManagement.Enemys.Count == 0) return;
            var customer = enemyManagement.Enemys[0].GetComponent<N_CustomerInteract>();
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

        public MenuSO GetMenu() => _menuList[Random.Range(0, _menuList.Count)];
    }
}
