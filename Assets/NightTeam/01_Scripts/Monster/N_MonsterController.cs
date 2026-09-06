using System;
using NightTeam._01_Scripts.Agent;
using UnityEngine;

public class N_MonsterController : MonoBehaviour
{
    [SerializeField] private N_AgentMovement agentMovement;

    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform endPoint;

    private void Update()
    {
        if (transform.position == endPoint.position)
            agentMovement.StopMove();
    }

    public void Move()
    {
        agentMovement.SetMoveDir(endPoint.position - startPoint.position);
    }
}
