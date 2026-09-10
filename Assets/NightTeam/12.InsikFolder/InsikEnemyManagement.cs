using DG.Tweening;
using System;
using System.Collections.Generic;
using NightTeam._03_RealScripts.Enemy;
using UnityEngine;
using UnityEngine.InputSystem;

public class InsikEnemyManagement : MonoBehaviour
{
    public List<GameObject> Enemys = new List<GameObject>();
    [SerializeField] private Transform[] Target;
    [SerializeField] private Transform[] Waypoints;
    float _speed = 0.5f;

    public event Action OnEnemyGone;

    private void Awake()
    {
        SetPlace();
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
            
            seq.SetLink(Enemys[0].gameObject);
            
            Enemys[0].GetComponent<N_EnemyInteract>().BubbleChatDestroy();
            Enemys.RemoveAt(0);
            
            EnemyGone();
        }
    }

    private void EnemyGone()
    {
        OnEnemyGone?.Invoke();
        ResetPlace();
    }

    private void SetPlace()
    {
        Sequence seq = DOTween.Sequence();
        if (Enemys.Count == 0) return;
        
        for (int i = 0; i < Enemys.Count; i++)
        {
            seq.Append(Enemys[i].transform.DOMove(Target[i].position, _speed).SetEase(Ease.OutSine));
        }
    }
    
    public void ResetPlace()
    {
        Sequence seq = DOTween.Sequence();
        if (Enemys.Count == 0) return;
        
        for (int i = 0; i < Enemys.Count; i++)
        {
            seq.Join(Enemys[i].transform.DOMove(Target[i].position, _speed).SetEase(Ease.OutSine));
        }
    }
}
