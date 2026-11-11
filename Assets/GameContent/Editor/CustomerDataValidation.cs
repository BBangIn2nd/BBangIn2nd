using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GameContent.Customers;
using NightTeam._03_RealScripts.Enemy;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CustomerDataValidation
{
    private static int _checks;

    [MenuItem("이상한 손님들/검증/손님 데이터와 영업")]
    public static void Run()
    {
        _checks = 0;
        var temporary = new List<Object>();
        try
        {
            var menu = ScriptableObject.CreateInstance<MenuSO>();
            temporary.Add(menu);
            menu.menuName = "검증 음식";
            menu.price = 30;
            var wrongMenu = ScriptableObject.CreateInstance<MenuSO>();
            temporary.Add(wrongMenu);
            var definition = ScriptableObject.CreateInstance<CustomerDefinitionSO>();
            temporary.Add(definition);
            definition.tip = 5;
            var order = new CustomerOrder { menu = menu };
            definition.orders = new[] { (CustomerOrder)null, new CustomerOrder(), order };
            Check(definition.PickOrder() == order, "빈 주문 항목을 건너뛰어 실제 음식만 선택");
            Check(definition.GetPayment(order, menu) == 35, "기본 음식 가격과 팁 합산");
            definition.overridePayment = true;
            definition.payment = 50;
            Check(definition.GetPayment(order, menu) == 55, "손님 지불 금액 우선");
            order.overridePayment = true;
            order.payment = 80;
            Check(definition.GetPayment(order, menu) == 85, "개별 주문 지불 금액 최우선");
            order.payment = -10;
            Check(definition.GetPayment(order, menu) == 5, "잘못된 음수 가격 차단");
            order.payment = 80;
            Check(CustomerDefinitionSO.PickLine(new[] { "{menu} 주세요." }, "", menu) == "검증 음식 주세요.", "음식 이름 치환");
            Check(CustomerDefinitionSO.PickLine(new[] { "", null }, "{menu}", menu) == "검증 음식", "빈 대사 안전 대체");
            Check(Enum.GetValues(typeof(CustomerSpecies)).Length == 3, "손님 종족은 3종만 존재");

            // Unity의 Start/NavMesh 생성과 실제 씬 이동은 실행하지 않습니다.
            // Inspector 연결과 주문 완료 상태만 구성하고 서빙/지급은 실제 public API를 호출합니다.
            var servingObject = new GameObject("Customer serving validation");
            temporary.Add(servingObject);
            var serving = servingObject.AddComponent<N_CustomerInteract>();
            serving.ConfigureDefinition(definition, menu);
            Field(serving, "_customerState", CustomerState.Check);
            Field(serving, "<CanInteract>k__BackingField", true);
            int completions = 0;
            serving.OnChecked += _ => completions++;
            Check(!serving.TryServe(wrongMenu), "다른 음식 거절");
            Check(!serving.WasServed && serving.PaymentEarned == 0 && completions == 0, "오답에는 지급과 완료 없음");
            Check(!serving.TryServe(null), "빈손 서빙 거절");
            Check(serving.TryServe(menu), "정확한 음식 수락");
            Check(serving.WasServed && serving.PaymentEarned == 85 && completions == 1, "지정 금액을 한 번만 확정");
            Check(!serving.TryServe(menu) && serving.PaymentEarned == 85 && completions == 1, "연속 상호작용 중복 지급 방지");

            var texture = new Texture2D(8, 16);
            temporary.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 8, 16), Vector2.one * 0.5f, 1f);
            temporary.Add(sprite);
            var visualDefinition = ScriptableObject.CreateInstance<CustomerDefinitionSO>();
            temporary.Add(visualDefinition);
            visualDefinition.sprite = sprite;
            visualDefinition.spriteHeight = 3f;
            var visualObject = new GameObject("Scaled customer root validation");
            temporary.Add(visualObject);
            visualObject.transform.localScale = new Vector3(2.94f, 4.6f, 2.94f);
            var originalRenderer = visualObject.AddComponent<SpriteRenderer>();
            originalRenderer.sprite = sprite;
            var body = visualObject.AddComponent<BoxCollider>();
            body.size = new Vector3(1f, 1f, 0.2f);
            var visualCustomer = visualObject.AddComponent<N_CustomerInteract>();
            visualCustomer.ConfigureDefinition(visualDefinition, menu);
            Check(!originalRenderer.enabled, "물리 루트의 기존 거대 스프라이트 숨김");
            Check(visualObject.transform.localScale == new Vector3(2.94f, 4.6f, 2.94f) && body.size == new Vector3(1f, 1f, 0.2f),
                "시각 정규화는 기존 물리 루트와 콜라이더 크기를 바꾸지 않음");
            var normalized = visualObject.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(r => r.enabled && r != originalRenderer);
            Check(normalized != null && normalized.transform != visualObject.transform, "새로 입장한 루트 스프라이트 손님도 별도 시각 자식 사용");
            Check(Mathf.Abs(normalized.transform.lossyScale.y * sprite.bounds.size.y - visualDefinition.spriteHeight) < 0.01f,
                "원본 이미지 크기와 관계없이 SO의 표시 높이 적용");

            var catalog = ScriptableObject.CreateInstance<CustomerCatalogSO>();
            temporary.Add(catalog);
            catalog.customers = new[] { (CustomerCatalogEntry)null, new CustomerCatalogEntry(),
                new CustomerCatalogEntry { customer = definition } };
            Check(catalog.PickCustomer() == definition, "비어 있는 카탈로그 항목 건너뛰기");
            definition.overrideTroublemakerChance = true;
            definition.troublemakerChance = 0f;

            var managerObject = new GameObject("Customer service validation");
            temporary.Add(managerObject);
            var queue = managerObject.AddComponent<InsikEnemyManagement>();
            var manager = managerObject.AddComponent<N_CustomerManager>();
            var wallet = managerObject.AddComponent<CoinManager>();
            Field(manager, "enemyManagement", queue);
            Field(manager, "coinManager", wallet);
            Field(manager, "_initialized", true);
            var firstObject = new GameObject("Initial customer validation");
            temporary.Add(firstObject);
            var first = firstObject.AddComponent<N_CustomerInteract>();
            queue.Enemys.Add(firstObject);
            manager.ConfigureService(catalog, 2);
            Check(!manager.IsServiceRunning && !manager.TryReserveArrival(), "준비 중 입장 차단");
            manager.BeginService();
            Check(manager.IsServiceRunning && manager.ActiveCustomerCount == 1, "기존 줄의 초기 손님 등록");
            Check(manager.TryReserveArrival(), "남은 1명 입장 예약");
            Check(!manager.TryReserveArrival(), "예약을 포함한 최대 입장 인원 제한");
            manager.CancelReservedArrival();
            Check(manager.TryReserveArrival(), "취소한 예약 자리 재사용");
            var secondObject = new GameObject("Spawned customer validation");
            temporary.Add(secondObject);
            var second = secondObject.AddComponent<N_CustomerInteract>();
            queue.Enemys.Add(secondObject);
            manager.RegisterSpawnedCustomer(second);
            Check(manager.ActiveCustomerCount == 2 && !manager.TryReserveArrival(), "새 손님도 같은 등록과 정원 적용");
            manager.RegisterCustomer(second);
            Check(manager.ActiveCustomerCount == 2, "중복 손님 등록 차단");
            ValidateIncidentDamage(manager, queue, first, second, temporary);
            manager.StopService();
            Check(!manager.IsServiceRunning && !firstObject.activeSelf && !secondObject.activeSelf, "영업 종료 후 손님과 전투 비활성");
            Check(!manager.TryReserveArrival(), "영업 종료 후 입장 금지");
            int balanceBefore = wallet.AllCoin;
            Field(first, "_customerState", CustomerState.Dead);
            first.CompleteDefeat();
            Check(manager.Revenue == 0 && wallet.AllCoin == balanceBefore, "종료 후 뒤늦게 도착한 완료에는 수익 없음");

            var savedCatalog = AssetDatabase.LoadAssetAtPath<CustomerCatalogSO>(
                "Assets/GameContent/Customers/Resources/GameContent/CustomerCatalog.asset");
            Check(savedCatalog != null && savedCatalog.customers.Length == 3, "기본 카탈로그 연결");
            var species = new HashSet<CustomerSpecies>();
            foreach (var entry in savedCatalog.customers)
            {
                Check(entry != null && entry.customer != null, "샘플 손님 참조 유효");
                var sample = entry.customer;
                species.Add(sample.species);
                Check(sample.patienceSeconds == 0f && !sample.enableMoodChanges, "사용자가 선택한 기본 주문 행동 유지");
                Check(sample.orders != null && sample.orders.Length > 0, "샘플 요구 음식 존재");
                foreach (var sampleOrder in sample.orders)
                    Check(sampleOrder != null && sampleOrder.menu != null, "기존 MenuSO 참조 유효");
            }
            Check(species.Count == 3, "카탈로그에 세 종족 포함");
            Debug.Log($"CUSTOMER_VALIDATION: {_checks} checks passed.");
        }
        finally
        {
            // 관리자를 먼저 지워 구독이 해제된 다음 테스트 손님을 정리합니다.
            foreach (var item in temporary)
                if (item is GameObject go && go.GetComponent<N_CustomerManager>() != null) Object.DestroyImmediate(go);
            for (int i = temporary.Count - 1; i >= 0; i--)
                if (temporary[i] != null) Object.DestroyImmediate(temporary[i]);
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("CUSTOMER_VALIDATION failed: " + message);
        _checks++;
    }

    private static void ValidateIncidentDamage(N_CustomerManager manager, InsikEnemyManagement queue,
        N_CustomerInteract first, N_CustomerInteract second, List<Object> temporary)
    {
        var instanceField = typeof(GameManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
        var originalInstance = instanceField.GetValue(null);
        var campaignObject = new GameObject("Incident damage validation");
        campaignObject.SetActive(false); // Avoid normal scene binding, persistence and campaign startup.
        temporary.Add(campaignObject);
        var campaign = campaignObject.AddComponent<GameManager>();
        var settings = ScriptableObject.CreateInstance<GameFlowSettingsSO>();
        temporary.Add(settings);
        settings.repairStartDay = 1;
        settings.incidentDamageInterval = 15f;
        settings.incidentDamageAmount = 10;
        settings.maxRestaurantCondition = 100;
        Field(campaign, "<Settings>k__BackingField", settings);
        Field(campaign, "<IsGameStarted>k__BackingField", true);
        Field(campaign, "<Phase>k__BackingField", DailyPhase.Service);
        Field(campaign, "<Date>k__BackingField", 1);
        Field(campaign, "<RestaurantCondition>k__BackingField", 100);
        var tick = typeof(N_CustomerManager).GetMethod("UpdateDisruption", BindingFlags.Instance | BindingFlags.NonPublic);
        void Advance(float seconds) => tick.Invoke(manager, new object[] { seconds });
        try
        {
            instanceField.SetValue(null, campaign);
            Advance(60f);
            Check(campaign.RestaurantCondition == 100, "일반 손님은 식당을 손상시키지 않음");
            Field(first, "_customerState", CustomerState.Chase);
            settings.repairStartDay = 3;
            Field(campaign, "<Date>k__BackingField", 2);
            Advance(60f);
            Check(campaign.RestaurantCondition == 100, "설정한 시작일 이전에는 진상 손상 없음");
            Field(campaign, "<Date>k__BackingField", 3);
            Advance(14f);
            Check(campaign.RestaurantCondition == 100, "손상 주기 도달 전에는 손상 없음");
            Advance(1f);
            Check(campaign.RestaurantCondition == 90, "첫 주기에 설정한 손상량 한 번 적용");
            Field(campaign, "<IsGamePaused>k__BackingField", true);
            Advance(60f);
            Check(campaign.RestaurantCondition == 90, "일시정지 중 진상 손상과 타이머 누적 금지");
            Field(campaign, "<IsGamePaused>k__BackingField", false);
            Advance(15f);
            Check(campaign.RestaurantCondition == 80, "재개 후 정상 주기에서만 손상 재발");
            Field(first, "_customerState", CustomerState.Check);
            Advance(60f);
            Check(campaign.RestaurantCondition == 80, "진상이 끝난 뒤에는 손상 없음");
            Field(first, "_customerState", CustomerState.Chase);
            Advance(14f);
            Field(second, "_customerState", CustomerState.Chase);
            queue.Enemys[0] = second.gameObject;
            queue.Enemys[1] = first.gameObject;
            Advance(1f);
            Check(campaign.RestaurantCondition == 80, "다른 진상으로 바뀌면 이전 손상 타이머 초기화");
            Advance(14f);
            Check(campaign.RestaurantCondition == 70, "새 진상의 첫 손상 주기를 독립 계산");
            second.gameObject.SetActive(false);
            Advance(60f);
            Check(campaign.RestaurantCondition == 70, "비활성 진상은 손상 발생 금지");
            second.gameObject.SetActive(true);
            Advance(15f);
            Check(campaign.RestaurantCondition == 60, "다시 활성화한 진상의 타이머도 새로 시작");
            Field(campaign, "<Phase>k__BackingField", DailyPhase.Preparation);
            Advance(60f);
            Check(campaign.RestaurantCondition == 60, "영업 단계 밖에서는 손상 없음");
            Field(campaign, "<Phase>k__BackingField", DailyPhase.Service);
            Field(campaign, "<IsTransitioning>k__BackingField", true);
            Advance(60f);
            Check(campaign.RestaurantCondition == 60, "씬 전환 중에는 손상과 타이머 누적 금지");
            Field(campaign, "<IsTransitioning>k__BackingField", false);
            manager.StopService();
            Advance(60f);
            Check(campaign.RestaurantCondition == 60, "영업 중단 직후 추가 손상 금지");
        }
        finally
        {
            instanceField.SetValue(null, originalInstance);
            queue.Enemys[0] = first.gameObject;
            queue.Enemys[1] = second.gameObject;
        }
    }

    private static void Field(object target, string field, object value)
    {
        var info = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
        if (info == null) throw new MissingFieldException(target.GetType().Name, field);
        info.SetValue(target, value);
    }
}
