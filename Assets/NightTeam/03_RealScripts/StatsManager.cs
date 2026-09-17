using UnityEngine;

namespace NightTeam._03_RealScripts
{
    public class StatsManager : MonoBehaviour
    {
        [Header("Stats/Morning")]
        public float MorningPlayerSpeed { get; set; }
        public float AttackDamage { get; set; }
        public float MorningPlayerHealth { get; set; }
        public float FogExpansionRange { get; set; }
        
        [Header("Stats/Night")]
        public float PotCount { get; set; }
        public float CookSpeed { get; set; }
        public float NightPlayerSpeed { get; set; }
        public float NightPlayerHealth { get; set; }
        
    }
}
