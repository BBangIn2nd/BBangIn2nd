using System.Collections;
using Unity.VisualScripting.FullSerializer;
using UnityEngine;

namespace NightTeam._12.InsikFolder
{
    [RequireComponent(typeof(InsikEnemyManagement))]
    public class EnemyCreator : MonoBehaviour
    {
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private Transform spawnPoint;
        
        private InsikEnemyManagement _management;
        
        private float _creatTime = 0;

        private void Awake()
        {
            _management = GetComponent<InsikEnemyManagement>();
        }

        private void OnEnable()
        {
            if (_management == null) return;

            _management.OnEnemyGone += Ins;
        }

        private void Ins()
        {
            StartCoroutine(InstanceWait());
            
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
            _management.Enemys.Add(newEnemy);
            _management.ResetPlace();
            _creatTime = 0;
        }
    }
}
