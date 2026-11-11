using System;
using Key._01.Scripts.Item;
using GameContent.Customers;
using TMPro;
using UnityEngine;

public enum DailyPhase { Exploration, Preparation, Service, Results, Ending }

[CreateAssetMenu(menuName = "이상한 손님들/게임 진행 설정", fileName = "GameFlowSettings")]
public class GameFlowSettingsSO : ScriptableObject {
    [Serializable] public class PreparationTarget {
        public ItemSO ingredient;
        [Min(1)] public int count = 1;
    }
    [Header("진행 / 밸런스 (초기 값은 플레이테스트용)")]
    [Min(1)] public int debtAmount = 500000;
    [Min(1)] public int customersPerNight = 12;
    [Min(0)] public int startingMoney = 1000;
    [Header("식당 손상 / 수리 (조정용 초기 값)")]
    [Min(1)] public int maxRestaurantCondition = 100;
    [Min(1)] public int repairStartDay = 3;
    [Min(1f)] public float incidentDamageInterval = 15f;
    [Min(0)] public int incidentDamageAmount = 10;
    [Min(0)] public int repairCostPerPoint = 5;
    [Header("낮 시간 흐름 (이상한 손님들)")]
    [Range(0, 23), Tooltip("하루가 시작되는 시각")] public int dayStartHour = 8;
    [Range(1, 23), Tooltip("해질녘 경고가 시작되는 시각")] public int duskHour = 17;
    [Range(1, 23), Tooltip("밤(그림자 괴물 등장)이 시작되는 시각")] public int nightHour = 18;
    [Range(1, 23), Tooltip("깊은 밤(괴물 증가)")] public int deepNightHour = 20;
    [Range(1, 24), Tooltip("자정의 추격자가 나오는 시각")] public int midnightHour = 21;
    [Min(30f), Tooltip("하루 시작부터 밤이 될 때까지 걸리는 실제 초")] public float dayRealSeconds = 240f;
    [Header("밤 식당 (이상한 손님들)")]
    [Min(10f), Tooltip("손님이 기다려 주는 기본 초")] public float customerPatience = 40f;
    [Min(1f), Tooltip("손님 도착 간격(초) 최소")] public float arrivalMin = 4f;
    [Min(1f), Tooltip("손님 도착 간격(초) 최대")] public float arrivalMax = 8f;
    public string dayScene = "KeyTestScene";
    public string restaurantScene = "NightScene";
    public CustomerCatalogSO customers;
    public ItemSO[] items = Array.Empty<ItemSO>();
    public MenuSO[] menus = Array.Empty<MenuSO>();
    public Key._01.Scripts.Player.HuntingWeaponSO[] huntingWeapons = Array.Empty<Key._01.Scripts.Player.HuntingWeaponSO>();
    public TMP_FontAsset font;
    [Header("낮 탐험 / 추천 준비 목록")]
    [TextArea(2, 4)] public string explorationRouteHint = "서쪽 과수원: 사과·레몬 / 남쪽 채소밭: 호박·수박·토마토 / 동쪽 사냥터: 칼을 챙겨 돼지 사냥 / 숲 가장자리: 귀가 택시";
    public PreparationTarget[] preparationTargets = Array.Empty<PreparationTarget>();
    [Header("시작 계약 / 안내")]
    [TextArea(3, 8)] public string contractText = "춘팔 귀하\n숲속 마을의 식당을 당신에게 맡깁니다.\n낮에는 재료를 구하고, 밤에는 손님을 맞이하세요.";
    [TextArea(2, 5)] public string warningClause = "※ 식당 인수와 함께 계약서에 적힌 채무가 양도됩니다.\n모든 빚을 갚으면 식당은 온전히 당신의 것이 됩니다.";
    [TextArea(2, 5)] public string neighborGreeting = "피퍼 타커: 어서 와요, 춘팔 씨. 재료는 밖에서 구할 수 있어요. 도감을 챙기고, 어두워지기 전에 돌아오세요.";
}
