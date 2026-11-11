using System;
using UnityEngine;

namespace GameContent.Customers
{
    public enum CustomerSpecies { Pixel, Piker, Immuno }

    [Serializable]
    public sealed class CustomerOrder
    {
        public MenuSO menu;
        [Min(1)] public int weight = 1;
        [Tooltip("비우면 손님 공통 주문 대사, 이어서 음식의 기존 대사를 사용합니다. {menu}는 음식 이름입니다.")]
        [TextArea] public string[] dialogue;
        public bool overridePayment;
        [Min(0)] public int payment;
    }

    [CreateAssetMenu(fileName = "Customer", menuName = "SO/손님/손님 정보")]
    public sealed class CustomerDefinitionSO : ScriptableObject
    {
        [Header("손님")]
        public string displayName;
        public CustomerSpecies species;
        public Sprite sprite;
        [Tooltip("현재 몸 크기에 맞춰 스프라이트를 표시합니다.")]
        [Min(0.1f)] public float spriteHeight = 3f;
        public Vector3 spriteOffset;

        [Header("요구 음식과 대사")]
        public CustomerOrder[] orders = Array.Empty<CustomerOrder>();
        [TextArea] public string[] orderDialogue = { "{menu} 주세요." };
        [TextArea] public string[] wrongOrderDialogue = { "주문한 음식이 아니에요. {menu} 주세요." };
        [TextArea] public string[] satisfiedDialogue = { "잘 먹었습니다!" };
        [TextArea] public string[] leavingDialogue = { "다음에 다시 올게요." };
        [TextArea] public string[] complaints = { "음식이 너무 짜요" };

        [Header("지불 금액")]
        [Tooltip("끄면 MenuSO 가격을 사용합니다. 개별 주문의 금액 설정이 가장 우선입니다.")]
        public bool overridePayment;
        [Min(0)] public int payment;
        [Min(0)] public int tip;

        [Header("성격 — 0 또는 비활성은 해당 행동을 사용하지 않음")]
        [Tooltip("카운터에서 주문을 말한 뒤 기다릴 시간. 0이면 시간 제한이 없습니다.")]
        [Min(0f)] public float patienceSeconds;
        [Tooltip("이뮤노의 변덕 행동을 사용할 때만 켜세요. 수치 확정 전에는 꺼둡니다.")]
        public bool enableMoodChanges;
        [Min(1f)] public float moodCheckInterval = 30f;
        [Range(0f, 1f)] public float cancellationChance;
        [Range(0f, 1f)] public float bonusTipChance;
        [Min(0)] public int bonusTip;

        [Header("진상 — 종족 성격과 별도로 설정")]
        public bool overrideTroublemakerChance;
        [Range(0f, 1f)] public float troublemakerChance;

        public CustomerOrder PickOrder()
        {
            int total = 0;
            if (orders == null) return null;
            foreach (var order in orders)
                if (order != null && order.menu != null) total += Mathf.Max(1, order.weight);
            if (total == 0) return null;
            int roll = UnityEngine.Random.Range(0, total);
            foreach (var order in orders)
            {
                if (order == null || order.menu == null) continue;
                roll -= Mathf.Max(1, order.weight);
                if (roll < 0) return order;
            }
            return null;
        }

        public int GetPayment(CustomerOrder order, MenuSO menu)
        {
            int price = order != null && order.overridePayment ? order.payment :
                overridePayment ? payment : menu != null ? menu.price : 0;
            return Mathf.Max(0, price) + Mathf.Max(0, tip);
        }

        public static string PickLine(string[] lines, string fallback, MenuSO menu = null)
        {
            string line = fallback;
            if (lines != null && lines.Length > 0)
            {
                int start = UnityEngine.Random.Range(0, lines.Length);
                for (int i = 0; i < lines.Length; i++)
                {
                    string candidate = lines[(start + i) % lines.Length];
                    if (string.IsNullOrWhiteSpace(candidate)) continue;
                    line = candidate;
                    break;
                }
            }
            string menuName = menu != null ? menu.menuName : "음식";
            return (line ?? string.Empty).Replace("{menu}", menuName);
        }
    }
}
