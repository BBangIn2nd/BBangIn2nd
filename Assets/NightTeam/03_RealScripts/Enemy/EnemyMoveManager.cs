using DG.Tweening;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

public class EnemyMoveManager : MonoBehaviour
{
    public List<GameObject> Enemys = new List<GameObject>();
    [SerializeField] private Transform[] Target;
    float _speed = 0.5f;


    private void Start()
    {

        Sequence seq = DOTween.Sequence();

        if (Enemys.Count == 0) return;


        for (int i = 0; i < Enemys.Count; i++)
        {
            seq.Append(Enemys[i].transform.DOMove(Target[i].position, _speed));
        }
    }

    private void Update()
    {
        if (Enemys.Count == 0) return;

        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            Destroy(Enemys[0]);
            Enemys.RemoveAt(0);
            ResetingPlace();
        }
    }

    private void ResetingPlace()
    {
        Sequence seq = DOTween.Sequence();

        for (int i = 0; i < Enemys.Count; i++)
        {
            seq.Append(Enemys[i].transform.DOMove(Target[i].position, _speed * Random.Range(1f, 2f)));
        }
    }
}