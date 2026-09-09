using DG.Tweening;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class InsikEnemyManagement : MonoBehaviour
{
    public List<GameObject> Enemys = new List<GameObject>();
    [SerializeField] private Transform[] Target;
    [SerializeField] private Transform[] Waypoints;
    float _speed = 0.5f;

    public Action OnEnmyGone { get;  set; }

    private void Awake()
    {
        ResetingPlace();
    }

    private void Update()
    {
        if (Enemys.Count == 0) return;

        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            Sequence seq = DOTween.Sequence();

            for (int i = 0; i < Waypoints.Length; i++)
            {
                seq.Append(Enemys[0].transform.DOMove(Waypoints[i].position, _speed).SetEase(Ease.Linear));
            }
            Enemys.RemoveAt(0);
            EnemyGone();
            ResetingPlace();
        }
    }

    private void EnemyGone()
    {
        OnEnmyGone?.Invoke();
        ResetingPlace();
    }

    private void ResetingPlace()
    {
        Sequence seq = DOTween.Sequence();
        if (Enemys.Count == 0) return;

        for (int i = 0; i < Enemys.Count; i++)
        {
            seq.Append(Enemys[i].transform.DOMove(Target[i].position, _speed * UnityEngine.Random.Range(0.1f, 0.4f)).SetEase(Ease.OutSine));
        }
    }
}
