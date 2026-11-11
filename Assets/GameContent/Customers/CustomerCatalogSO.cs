using System;
using UnityEngine;

namespace GameContent.Customers
{
    [Serializable]
    public sealed class CustomerCatalogEntry
    {
        public CustomerDefinitionSO customer;
        [Min(1)] public int weight = 1;
    }

    [CreateAssetMenu(fileName = "CustomerCatalog", menuName = "SO/손님/출현 목록")]
    public sealed class CustomerCatalogSO : ScriptableObject
    {
        public CustomerCatalogEntry[] customers = Array.Empty<CustomerCatalogEntry>();
        [Header("대기 손님의 반응")]
        [Tooltip("진상 행동을 이 시간 동안 해결하지 못하면 대기 손님이 떠납니다. 0이면 사용하지 않습니다.")]
        [Min(0f)] public float disruptionToleranceSeconds;

        public CustomerDefinitionSO PickCustomer()
        {
            int total = 0;
            if (customers == null) return null;
            foreach (var entry in customers)
                if (entry != null && entry.customer != null) total += Mathf.Max(1, entry.weight);
            if (total == 0) return null;
            int roll = UnityEngine.Random.Range(0, total);
            foreach (var entry in customers)
            {
                if (entry == null || entry.customer == null) continue;
                roll -= Mathf.Max(1, entry.weight);
                if (roll < 0) return entry.customer;
            }
            return null;
        }
    }
}
