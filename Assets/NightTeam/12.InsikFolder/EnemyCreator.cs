using System.Collections;
using NightTeam._03_RealScripts.Enemy;
using Unity.VisualScripting.FullSerializer;
using UnityEngine;

namespace NightTeam._12.InsikFolder
{
    [RequireComponent(typeof(InsikEnemyManagement))]
    public class EnemyCreator : MonoBehaviour
    {
        [SerializeField] private int CustomerLimit = 1;
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private Transform spawnPoint;
        
        private InsikEnemyManagement _management;
        private N_CustomerManager _customerManager;
        
        private float _creatTime = 0;

        private void Awake()
        {
            _management = GetComponent<InsikEnemyManagement>();
            _customerManager = GetComponent<N_CustomerManager>();
        }

        private void OnEnable()
        {
            if (_management == null) return;

            _management.OnEnemyGone += Ins;
        }

        private void Ins()
        {
            --CustomerLimit;
            if (CustomerLimit > 0)
            {
                StartCoroutine(InstanceWait());
            }
            else
            {
                Debug.Log("손놈의 위압이 사라졌다.");
            }
            
        }

        private void OnDisable()
        {
            _management.OnEnemyGone -= Ins;
        }

        IEnumerator InstanceWait()
        {
            _creatTime = Random.Range(1f, 10f);
            yield return new WaitForSeconds(_creatTime);
            GameObject newEnemy = Instantiate(enemyPrefab, spawnPoint.position, Quaternion.identity);
            _customerManager.RegisterCustomer(newEnemy.GetComponent<N_CustomerInteract>());
            _management.Enemys.Add(newEnemy);
            _management.ResetPlace();
            _creatTime = 0;
        }
    }
}
