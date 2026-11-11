using System;
using UnityEngine;

public partial class GameManager {
    public int RestaurantCondition { get; private set; }
    public int TodayRepairCost { get; private set; }
    public int MaxRestaurantCondition => Settings != null ? Mathf.Max(1, Settings.maxRestaurantCondition) : 100;
    public int FullRepairCost => (int)Math.Min(int.MaxValue,
        (long)Mathf.Max(0, MaxRestaurantCondition - RestaurantCondition) * Mathf.Max(0, Settings.repairCostPerPoint));

    public bool SkipServiceForRepairs() {
        if (!IsGameStarted || IsTransitioning || Phase != DailyPhase.Preparation || RestaurantCondition > 0) return false;
        ReturnHeldIngredients();
        TodayRevenue = TodayServed = TodayLost = 0;
        Phase = DailyPhase.Results;
        StartNextDay();
        return true;
    }

    public void DamageRestaurant(int amount) {
        if (!IsGameStarted || IsGamePaused || IsTransitioning || Phase != DailyPhase.Service || Date < Settings.repairStartDay || amount <= 0) return;
        RestaurantCondition = Mathf.Max(0, RestaurantCondition - amount);
        if (RestaurantCondition == 0) {
            EndService();
            Notify("식당이 크게 손상되어 오늘 영업을 마쳤습니다. 수리 후 다시 영업할 수 있습니다.");
        } else Notify($"진상 때문에 식당이 손상됐습니다. 상태 {RestaurantCondition}/{MaxRestaurantCondition} · 진행 메뉴에서 수리할 수 있습니다.");
    }

    // Partial repairs let the player recover without spending beyond the shared wallet.
    public bool RepairRestaurant() {
        if (!IsGameStarted || IsTransitioning || (Phase != DailyPhase.Preparation && Phase != DailyPhase.Service && Phase != DailyPhase.Results)) return false;
        int missing = Mathf.Max(0, MaxRestaurantCondition - RestaurantCondition);
        if (missing == 0) return false;
        int unitCost = Mathf.Max(0, Settings.repairCostPerPoint);
        int points = unitCost == 0 ? missing : Mathf.Min(missing, Inventory.CurrentMoney / unitCost);
        if (points == 0) { Notify("수리할 돈이 부족합니다. 낮 채집으로 비용을 마련하세요."); return false; }
        int cost = points * unitCost;
        if (!Inventory.TrySpendMoney(cost)) return false;
        RestaurantCondition += points;
        TodayRepairCost = (int)Math.Min(int.MaxValue, (long)TodayRepairCost + cost);
        Notify($"식당을 {points}만큼 수리했습니다. 비용 {cost:N0}원 · 상태 {RestaurantCondition}/{MaxRestaurantCondition}");
        SaveCampaign();
        return true;
    }
}
