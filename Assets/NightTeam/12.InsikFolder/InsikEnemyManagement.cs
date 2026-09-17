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
    private Sequence _lineMovement;

    private void Start()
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
        if (Enemys.Count == 0) return;
        _lineMovement?.Kill();
        GameObject departingCustomer = Enemys[0];
        var seq = DOTween.Sequence();

        for (var i = 0; i < Waypoints.Length; i++)
            seq.Append(departingCustomer.transform.DOMove(Waypoints[i].position, _speed).SetEase(Ease.Linear));

        seq.SetLink(departingCustomer);
        seq.OnComplete(() => Destroy(departingCustomer));
        if (Waypoints.Length == 0) Destroy(departingCustomer);

        departingCustomer.GetComponent<N_CustomerInteract>().BubbleChatDestroy();
        Enemys.RemoveAt(0);

        EnemyGone();
    }

    private void EnemyGone()
    {
        OnEnemyGone?.Invoke();
        ResetPlace();
    }

    public void RemoveDefeated(N_CustomerInteract customer)
    {
        if (customer == null || !Enemys.Remove(customer.gameObject)) return;
        EnemyGone();
    }

    private void SetPlace()
    {
        MoveLine(false);
    }

    private void MoveLine(bool moveTogether)
    {
        _lineMovement?.Kill();
        if (Enemys.Count == 0 || Target.Length == 0) return;
        _lineMovement = DOTween.Sequence().SetLink(gameObject);

        for (var i = 0; i < Mathf.Min(Enemys.Count, Target.Length); i++)
        {
            GameObject customer = Enemys[i];
            if (customer == null) continue;
            var interaction = customer.GetComponent<N_CustomerInteract>();
            if (interaction.IsHostile || interaction.IsDead) continue;
            var move = customer.transform.DOMove(Target[i].position, _speed).SetEase(Ease.OutSine);
            if (i == 0)
            {
                move.OnComplete(() =>
                {
                    if (customer != null && Enemys.Count > 0 && Enemys[0] == customer)
                        customer.GetComponent<N_CustomerInteract>().ArriveAtCounter();
                });
            }
            if (moveTogether) _lineMovement.Join(move);
            else _lineMovement.Append(move);
        }
    }

    public void ResetPlace()
    {
        MoveLine(true);
    }
}
