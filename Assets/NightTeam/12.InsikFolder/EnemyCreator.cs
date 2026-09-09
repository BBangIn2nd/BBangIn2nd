using UnityEngine;

public class EnemyCreator : MonoBehaviour
{
    [SerializeField] private GameObject Enemy;
    [SerializeField] private InsikEnemyManagement management;

    private void Awake()
    {
       management = GetComponent<InsikEnemyManagement>();
    }

    private void OnEnable()
    {
        if (management == null) return;

        management.OnEnmyGone += Ins;
    }

    public void Ins()
    {
       GameObject newEnemy = Instantiate(Enemy, transform.position, Quaternion.identity);
        management.Enemys.Add(newEnemy);
    }

    private void OnDisable()
    {
        management.OnEnmyGone -= Ins;
    }
}
