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

        private void Awake()
        {
            _management = GetComponent<InsikEnemyManagement>();
        }

        private void OnEnable()
        {
            if (_management == null) return;

            _management.OnEnemyGone += Ins;
        }

        public void Ins()
        {
            GameObject newEnemy = Instantiate(enemyPrefab, spawnPoint.position, Quaternion.identity);
            _management.Enemys.Add(newEnemy);
        }

        private void OnDisable()
        {
            _management.OnEnemyGone -= Ins;
        }
    }
}
