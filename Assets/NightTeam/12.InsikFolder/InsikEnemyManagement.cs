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
        var customer = Enemys[0] != null ? Enemys[0].GetComponent<N_CustomerInteract>() : null;
        if (customer != null) RemoveCustomer(customer);
    }

    public void RemoveCustomer(N_CustomerInteract customer)
    {
        if (customer == null || !Enemys.Remove(customer.gameObject)) return;
        _lineMovement?.Kill();
        GameObject departingCustomer = customer.gameObject;
        var seq = DOTween.Sequence();

        if (Waypoints != null)
            for (var i = 0; i < Waypoints.Length; i++)
                if (Waypoints[i] != null)
                    seq.Append(departingCustomer.transform.DOMove(Waypoints[i].position, _speed).SetEase(Ease.Linear));

        seq.SetLink(departingCustomer);
        seq.OnComplete(() => Destroy(departingCustomer));
        if (Waypoints == null || Waypoints.Length == 0) Destroy(departingCustomer);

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
        var manager = GetComponent<N_CustomerManager>();
        if (manager != null && !manager.IsServiceRunning) return;
        if (Enemys.Count == 0 || Target == null || Target.Length == 0) return;
        _lineMovement = DOTween.Sequence().SetLink(gameObject);

        for (var i = 0; i < Mathf.Min(Enemys.Count, Target.Length); i++)
        {
            GameObject customer = Enemys[i];
            if (customer == null || Target[i] == null) continue;
            var interaction = customer.GetComponent<N_CustomerInteract>();
            if (interaction == null || interaction.IsHostile || interaction.IsDead) continue;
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

    public void StopLine() => _lineMovement?.Kill();

    private void OnDestroy() => StopLine();
}
