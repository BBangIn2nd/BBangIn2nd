using System.Collections;
using NightTeam._03_RealScripts.Enemy;
using UnityEngine;

namespace NightTeam._12.InsikFolder
{
    [RequireComponent(typeof(InsikEnemyManagement))]
    public class EnemyCreator : MonoBehaviour
    {
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private Transform spawnPoint;
        
        private InsikEnemyManagement _management;
        private N_CustomerManager _customerManager;
        
        private int _pendingArrivals;
        public bool CanCreateCustomers => enemyPrefab != null && spawnPoint != null &&
            enemyPrefab.GetComponent<N_CustomerInteract>() != null;

        private void Awake()
        {
            _management = GetComponent<InsikEnemyManagement>();
            _customerManager = GetComponent<N_CustomerManager>();
        }

        private void OnEnable()
        {
            if (_management == null) return;

            _management.OnEnemyGone += OnCustomerGone;
        }

        private void OnCustomerGone() => RequestArrival();

        public bool RequestArrival()
        {
            if (!isActiveAndEnabled || !CanCreateCustomers || _customerManager == null ||
                !_customerManager.TryReserveArrival()) return false;
            _pendingArrivals++;
            StartCoroutine(InstanceWait());
            return true;
        }

        private void OnDisable()
        {
            if (_management != null) _management.OnEnemyGone -= OnCustomerGone;
            CancelArrivals();
        }

        public void CancelArrivals()
        {
            StopAllCoroutines();
            while (_pendingArrivals > 0)
            {
                _pendingArrivals--;
                if (_customerManager != null) _customerManager.CancelReservedArrival();
            }
        }

        IEnumerator InstanceWait()
        {
            yield return new WaitForSeconds(Random.Range(1f, 10f));
            while (_customerManager.IsServiceRunning && _customerManager.HasActiveIncident) yield return null;
            _pendingArrivals = Mathf.Max(0, _pendingArrivals - 1);
            if (!_customerManager.IsServiceRunning) { _customerManager.CancelReservedArrival(); yield break; }
            GameObject newEnemy = Instantiate(enemyPrefab, spawnPoint.position, Quaternion.identity);
            var customer = newEnemy.GetComponent<N_CustomerInteract>();
            if (customer == null)
            {
                Debug.LogError("손님 프리팹에 N_CustomerInteract가 없습니다.", enemyPrefab);
                Destroy(newEnemy);
                _customerManager.CancelReservedArrival();
                yield break;
            }
            _customerManager.RegisterSpawnedCustomer(customer);
            _management.Enemys.Add(newEnemy);
            _management.ResetPlace();
        }
    }
}
