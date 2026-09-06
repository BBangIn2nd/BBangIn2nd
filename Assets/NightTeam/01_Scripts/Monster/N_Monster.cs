using System;
using NightTeam._01_Scripts.Monster.Module;
using NightTeam._01_Scripts.Object;
using UnityEngine;

namespace NightTeam._01_Scripts.Monster
{
    public class N_Monster : N_AbstractInteractObject
    {
        [Header("Components")]
        [SerializeField] private N_MonsterSO monsterSO;
        [SerializeField] private N_MonsterController monsterController;
        [SerializeField] private N_SpeechBubble speechBubble;

        private void Start()
        {
            speechBubble.gameObject.SetActive(false);
        }


        protected override void Interacting()
        {
            speechBubble.SetText(monsterSO.script);
            speechBubble.gameObject.SetActive(true);
            
            monsterController.Move();
        }
    }
}
