using System;
using System.Collections.Generic;
using DG.Tweening;
using NightTeam._03_RealScripts.Enemy;
using UnityEngine;

public class InsikEnemyManagement : MonoBehaviour
{
    public List<GameObject> Enemys = new();
    [SerializeField] private Transform[] Target;
    [SerializeField] private Transform[] Waypoints;
    private readonly float _speed = 0.5f;

    private void Awake()
    {
        SetPlace();
    }

    private void Update()
    {
        if (Enemys.Count == 0) return;
    }

    public event Action OnEnemyGone;

    public void SetEnemy()
    {
        var seq = DOTween.Sequence();

        for (var i = 0; i < Waypoints.Length; i++)
            seq.Append(Enemys[0].transform.DOMove(Waypoints[i].position, _speed).SetEase(Ease.Linear));

        seq.SetLink(Enemys[0].gameObject);

        Enemys[0].GetComponent<N_CustomerInteract>().BubbleChatDestroy();
        Enemys.RemoveAt(0);

        EnemyGone();
    }

    private void EnemyGone()
    {
        OnEnemyGone?.Invoke();
        ResetPlace();
    }

    private void SetPlace()
    {
        var seq = DOTween.Sequence();
        if (Enemys.Count == 0) return;

        for (var i = 0; i < Enemys.Count; i++)
            seq.Append(Enemys[i].transform.DOMove(Target[i].position, _speed).SetEase(Ease.OutSine));
    }

    public void ResetPlace()
    {
        var seq = DOTween.Sequence();
        if (Enemys.Count == 0) return;

        for (var i = 0; i < Enemys.Count; i++)
            seq.Join(Enemys[i].transform.DOMove(Target[i].position, _speed).SetEase(Ease.OutSine));
    }
}