using System;
using UnityEngine;

namespace Key._01.Scripts {
    [CreateAssetMenu(fileName = "RegionSpawn", menuName = "Key/SO/Region Spawn")]
    public class RegionSpawnSO : ScriptableObject {
        [Serializable]
        public class Entry {
            public GameObject prefab;
            [Min(0)] public int count = 1;
        }

        [Tooltip("현재 맵에 표시할 지역 이름입니다.")]
        public string regionName;
        [Header("채집 재료")]
        public Entry[] items = Array.Empty<Entry>();
        [Header("사냥 동물")]
        public Entry[] animals = Array.Empty<Entry>();
        [Header("위험 식물")]
        public Entry[] plants = Array.Empty<Entry>();
        [Header("일반 식물")]
        public Entry[] safePlants = Array.Empty<Entry>();
    }
}
