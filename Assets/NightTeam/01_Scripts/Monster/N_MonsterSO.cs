using System;
using UnityEngine;

namespace NightTeam._01_Scripts.Monster
{
    public enum MonsterType
    {
        Pictoring,
        Picker,
        Imyuno
    }
    
    [CreateAssetMenu(fileName = "MonsterSO", menuName = "MonsterSO/Monster", order = 10)]
    public class N_MonsterSO : ScriptableObject
    {
        public MonsterType monsterType;

        [Header("Settings/Default")]
        public string monsterName;
        [TextArea] public string script;

        [Header("Settings/Extra")] 
        //public int needFoodType; 
        public int giveMoneyAmount;
        public bool isBlackConsumer;

        private void OnValidate()
        {
            monsterName = name;
        }
    }
}