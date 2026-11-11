#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using Key._01.Scripts;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using UnityEditor;
using UnityEngine;

public static class FoodDataValidation
{
    [MenuItem("이상한 손님들/검증/레시피 데이터 검증")]
    public static void ValidateRecipes() => Run();

    public static int Run()
    {
        var apple = ScriptableObject.CreateInstance<ItemSO>();
        var meat = ScriptableObject.CreateInstance<ItemSO>();
        var otherApple = ScriptableObject.CreateInstance<ItemSO>();
        var menu = ScriptableObject.CreateInstance<MenuSO>();
        var stationObject = new GameObject("RecipeValidation");
        var station = stationObject.AddComponent<MakeFood>();
        int checks = 0;
        void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("레시피 검증 실패: " + message);
            checks++;
        }

        try
        {
            apple.itemName = "사과";
            meat.itemName = "고기";
            apple.itemID = meat.itemID = otherApple.itemID = 1;
            menu.itemSOList = new[] { apple, apple, meat };
            Check(menu.MatchesIngredients(new[] { meat, apple, apple }), "기존 레시피 순서 무관");
            Check(!menu.MatchesIngredients(new[] { meat, apple }), "수량 부족 거절");
            Check(!menu.MatchesIngredients(new[] { meat, apple, apple, apple }), "수량 초과 거절");
            Check(!menu.MatchesIngredients(new[] { meat, otherApple, otherApple }), "같은 ID의 다른 SO 혼동 방지");
            Check(!menu.MatchesIngredients(new ItemSO[] { null, apple, apple }), "빈 재료 거절");
            Check(!menu.MatchesIngredients(null), "null 입력 거절");
            Check(!menu.MatchesIngredients(Array.Empty<ItemSO>()), "빈 손 거절");
            Check(menu.TryGetIngredients(out var legacy) && legacy[apple] == 2 && legacy[meat] == 1,
                "기존 배열 중복을 수량으로 변환");
            menu.recipe = new[] { new MenuSO.Ingredient { item = apple, count = 2 } };
            Check(menu.MatchesIngredients(new[] { apple, apple }), "수량형 레시피 우선 적용");
            Check(!menu.MatchesIngredients(new[] { apple, apple, meat }), "이전 레시피 동시 적용 방지");
            menu.recipe = new[] {
                new MenuSO.Ingredient { item = apple, count = 1 },
                new MenuSO.Ingredient { item = apple, count = 2 }
            };
            Check(menu.MatchesIngredients(new[] { apple, apple, apple }), "중복 수량 행 합산");
            Check(menu.RecipeDescription.Contains("사과") && menu.RecipeDescription.Contains("3"), "표시 이름과 총 수량");
            menu.recipe = new[] { new MenuSO.Ingredient { item = apple, count = 0 } };
            Check(!menu.TryGetIngredients(out _), "수량 0 잘못된 레시피 거절");
            menu.recipe = new[] { new MenuSO.Ingredient { item = null, count = 1 } };
            Check(!menu.TryGetIngredients(out _), "비어 있는 SO 거절");
            menu.recipe = Array.Empty<MenuSO.Ingredient>();
            menu.itemSOList = Array.Empty<ItemSO>();
            Check(!menu.TryGetIngredients(out _), "무료 빈 레시피 거절");
            menu.itemSOList = new[] { apple };
            station.allMenus = new MenuSO[] { null, menu };
            Check(station.FindMatchingMenu(new[] { apple }) == menu, "비어 있는 메뉴 항목 건너뛰기");
            Check(station.FindMatchingMenu(new[] { meat }) == null, "없는 조리법 거절");
            station.allMenus = null;
            Check(station.FindMatchingMenu(new[] { apple }) == null, "비어 있는 메뉴 목록 거절");
            checks += ValidateGatheringMoney();
            Debug.Log($"[이상한 손님들] 레시피·채집 보상 검증: {checks} checks passed, 0 errors.");
            return checks;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(stationObject);
            UnityEngine.Object.DestroyImmediate(menu);
            UnityEngine.Object.DestroyImmediate(apple);
            UnityEngine.Object.DestroyImmediate(meat);
            UnityEngine.Object.DestroyImmediate(otherApple);
        }
    }

    private static int ValidateGatheringMoney()
    {
        int checks = 0;
        var oldManager = GameManager.Instance;
        var oldDiscovery = ItemDiscovery.Instance;
        var oldPool = PoolManager.Instance;
        var objects = new List<UnityEngine.Object>();
        void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("채집 보상 검증 실패: " + message);
            checks++;
        }
        void SetProperty(Type type, string name, object target, object value) =>
            type.GetField("<" + name + ">k__BackingField", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(target, value);
        GameObject MakeObject(string name)
        {
            var value = new GameObject(name);
            value.SetActive(false);
            objects.Add(value);
            return value;
        }
        try
        {
            var item = ScriptableObject.CreateInstance<ItemSO>();
            objects.Add(item);
            item.itemID = 919801;
            item.itemName = "채집 보상 검증 재료";
            Check(item.GetGatheringMoneyReward(0f, 0f) == 0, "신규 SO 기본 보상 비활성");
            item.gatheringMoneyChance = .1f;
            item.gatheringMoneyMin = 20;
            item.gatheringMoneyMax = 50;
            Check(item.GetGatheringMoneyReward(0f, 0f) == 20, "최소 보상 포함");
            Check(item.GetGatheringMoneyReward(.099f, 1f) == 50, "확률 이내 성공 및 최대 보상 포함");
            Check(item.GetGatheringMoneyReward(.1f, .5f) == 0, "확률 경계는 실패");
            Check(item.GetGatheringMoneyReward(1f, .5f) == 0, "확률 범위 밖 실패");
            item.gatheringMoneyChance = 1f;
            Check(item.GetGatheringMoneyReward(1f, .5f) == 35, "확률 1은 끝값도 성공");
            item.gatheringMoneyChance = 0f;
            Check(item.GetGatheringMoneyReward(0f, .5f) == 0, "확률 0은 시작값도 실패");
            item.gatheringMoneyChance = 1f;
            Check(item.GetGatheringMoneyReward(float.NaN, .5f) == 0, "잘못된 확률 샘플 거절");
            Check(item.GetGatheringMoneyReward(.5f, float.PositiveInfinity) == 0, "잘못된 금액 샘플 거절");
            item.gatheringMoneyMin = int.MaxValue - 1;
            item.gatheringMoneyMax = int.MaxValue;
            Check(item.GetGatheringMoneyReward(0f, 1f) == int.MaxValue, "최댓값 금액 계산 오버플로 방지");
            item.gatheringMoneyMin = item.gatheringMoneyMax = 25;
            Check(item.GetGatheringMoneyReward(.5f, .75f) == 25, "고정 보상 금액");

            var managerObject = MakeObject("Gathering validation manager");
            var manager = managerObject.AddComponent<GameManager>();
            var inventory = managerObject.AddComponent<PlayerInventory>();
            SetProperty(typeof(GameManager), "Instance", null, manager);
            SetProperty(typeof(GameManager), "Inventory", manager, inventory);
            SetProperty(typeof(GameManager), "IsGameStarted", manager, true);
            SetProperty(typeof(GameManager), "Phase", manager, DailyPhase.Exploration);
            SetProperty(typeof(GameManager), "CurrentGameState", manager, GameState.Day);
            var discovery = MakeObject("Gathering validation discovery").AddComponent<ItemDiscovery>();
            SetProperty(typeof(ItemDiscovery), "Instance", null, discovery);
            SetProperty(typeof(PoolManager), "Instance", null, null);

            NormalItem NewNode()
            {
                var node = MakeObject("Gathering validation node").AddComponent<NormalItem>();
                typeof(AbstractInteractable).GetField("itemData", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(node, item);
                node.gameObject.SetActive(true);
                return node;
            }

            inventory.ResetInventory(100);
            SetProperty(typeof(PlayerInventory), "MaxInventorySize", inventory, 1);
            SetProperty(typeof(PlayerInventory), "MaxStackSize", inventory, 1);
            inventory.AddItem(item);
            var fullBagNode = NewNode();
            Check(!fullBagNode.Collect(inventory, 0f, 0f) && inventory.CurrentMoney == 100 && inventory.GetCount(item) == 1,
                "가방 가득 참은 보상 및 추가 재료 없음");
            Check(manager.Notice.Contains("가방이 가득") && fullBagNode.gameObject.activeSelf,
                "가방 부족은 실패 이유 안내 및 채집 대상 유지");
            inventory.ClearBag();
            Check(fullBagNode.Collect(inventory, 0f, 0f) && inventory.CurrentMoney == 125 && inventory.GetCount(item) == 1,
                "실패 후 재시도한 실제 채집은 한 번 지급");
            Check(manager.Notice.Contains("25"), "돈 발견 안내");
            Check(!fullBagNode.Collect(inventory, 0f, 0f) && inventory.CurrentMoney == 125 && inventory.GetCount(item) == 1,
                "같은 채집 대상 중복 지급 방지");

            inventory.ResetInventory(100);
            var wrongPhaseNode = NewNode();
            SetProperty(typeof(GameManager), "Phase", manager, DailyPhase.Preparation);
            Check(!wrongPhaseNode.Collect(inventory, 0f, 0f) && inventory.CurrentMoney == 100 && inventory.GetCount(item) == 0,
                "오후 준비에서 채집 보상 금지");
            SetProperty(typeof(GameManager), "Phase", manager, DailyPhase.Service);
            Check(!wrongPhaseNode.Collect(inventory, 0f, 0f) && inventory.CurrentMoney == 100, "밤 영업에서 채집 보상 금지");
            inventory.GiveBackIngredient(item);
            Check(inventory.TryTakeIngredient(item) && inventory.CurrentMoney == 100, "주방 재료 반환과 꺼내기에는 보상 없음");
            SetProperty(typeof(GameManager), "Phase", manager, DailyPhase.Exploration);
            SetProperty(typeof(GameManager), "CurrentGameState", manager, GameState.NightStage1);
            Check(!wrongPhaseNode.Collect(inventory, 0f, 0f) && inventory.CurrentMoney == 100, "야외 야간 채집 보상 금지");
            SetProperty(typeof(GameManager), "CurrentGameState", manager, GameState.Day);
            SetProperty(typeof(GameManager), "IsGameStarted", manager, false);
            Check(!wrongPhaseNode.Collect(inventory, 0f, 0f) && inventory.CurrentMoney == 100, "게임 시작 전 보상 금지");
            SetProperty(typeof(GameManager), "IsGameStarted", manager, true);

            inventory.ResetInventory(100);
            SetProperty(typeof(PlayerInventory), "MaxStackSize", inventory, 16);
            var reentryNode = NewNode();
            bool called = false, blocked = false;
            Action reenter = () => {
                if (called) return;
                called = true;
                blocked = !reentryNode.Collect(inventory, 0f, 0f);
            };
            inventory.Changed += reenter;
            try
            {
                Check(reentryNode.Collect(inventory, 0f, 0f) && called && blocked
                    && inventory.CurrentMoney == 125 && inventory.GetCount(item) == 1,
                    "재고 변경 이벤트의 재진입에도 한 번만 지급");
            }
            finally { inventory.Changed -= reenter; }
            reentryNode.gameObject.SetActive(true);
            typeof(AbstractInteractable).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(reentryNode, null);
            Check(reentryNode.Collect(inventory, 0f, 0f) && inventory.CurrentMoney == 150 && inventory.GetCount(item) == 2,
                "풀에서 새로 활성화된 다음 채집은 정상 지급");

            var missNode = NewNode();
            item.gatheringMoneyChance = .1f;
            Check(missNode.Collect(inventory, .1f, 0f) && inventory.GetCount(item) == 3 && inventory.CurrentMoney == 150,
                "돈 발견에 실패해도 재료 채집은 성공");
            Check(manager.Notice.Contains(item.DisplayName) && manager.Notice.Contains("채집했어요"),
                "돈 발견 없는 일반 채집도 재료 획득 안내");
            return checks;
        }
        finally
        {
            SetProperty(typeof(GameManager), "Instance", null, oldManager);
            SetProperty(typeof(ItemDiscovery), "Instance", null, oldDiscovery);
            SetProperty(typeof(PoolManager), "Instance", null, oldPool);
            for (int i = objects.Count - 1; i >= 0; i--)
                if (objects[i] != null) UnityEngine.Object.DestroyImmediate(objects[i]);
        }
    }
}
#endif
