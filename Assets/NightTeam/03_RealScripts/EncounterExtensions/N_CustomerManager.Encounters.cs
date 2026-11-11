using NightTeam._03_RealScripts.Player;
using NightTeam._03_RealScripts.Player.Module;
using UnityEngine;

namespace NightTeam._03_RealScripts.Enemy
{
    // 기존 관리자의 확장 부분입니다. 씬에 별도 컴포넌트를 붙일 필요가 없습니다.
    public partial class N_CustomerManager
    {
        [Header("야바위 진상")]
        [Tooltip("비워 두면 현재 씬의 Table 식탁을 자동으로 찾습니다.")]
        [SerializeField] private BoxCollider shellGameTable;
        [SerializeField] private N_ShellGameTroublemaker.Settings shellGameSettings = new();

        [Header("전투형 진상 체력 (망치 / 배트)")]
        [SerializeField, Min(1f)] private float baseTroublemakerHealth = 100f;
        [Tooltip("2배 체력 확률. 2배와 3배의 합이 100%를 넘으면 비율로 나눕니다.")]
        [SerializeField, Range(0f, 1f)] private float doubleHealthChance = 0.3f;
        [SerializeField, Range(0f, 1f)] private float tripleHealthChance = 0.1f;

        private void InitializeEncounterEquipment()
        {
            // 평소에는 조리와 서빙을 할 수 있도록 빈손으로 시작합니다.
            if (_player != null) _player.GetComponent<N_Player>()?.GetModule<N_AttackHoldModule>()?.SelectEmptyHands();
        }

        private void ConfigureTroublemaker(N_CustomerInteract customer)
        {
            var player = _player != null ? _player.GetComponent<N_Player>() : null;
            var equipment = customer.GetComponent<N_EncounterAutoWeapon>();
            if (equipment == null) equipment = customer.gameObject.AddComponent<N_EncounterAutoWeapon>();
            equipment.Configure(customer, player);

            var style = NextTroublemakerStyle();
            if (style == TroublemakerStyle.Refund)
                customer.ConfigureRefund(player, coinManager, refundSettings);
            else if (style == TroublemakerStyle.ShellGame)
                customer.ConfigureShellGame(player, shellGameTable, shellGameSettings);
            else
                customer.ConfigureCombat(_navigation, _player,
                    style == TroublemakerStyle.Bat ? TroublemakerKind.Bat : TroublemakerKind.Hammer,
                    RollTroublemakerHealth());
        }

        private float RollTroublemakerHealth()
        {
            float doubleChance = Mathf.Clamp01(doubleHealthChance);
            float tripleChance = Mathf.Clamp01(tripleHealthChance);
            float roll = Random.value * Mathf.Max(1f, doubleChance + tripleChance);
            float multiplier = roll < tripleChance ? 3f : roll < tripleChance + doubleChance ? 2f : 1f;
            return Mathf.Max(1f, baseTroublemakerHealth) * multiplier;
        }
    }
}
