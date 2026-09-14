using System;
using System.Collections.Generic;
using NightTeam._11_WonYoung.Script.UpgradeScript;
using UnityEngine;

public class PlayerUpgradeSystem : MonoBehaviour
{
    public event Action<UpgradeType, int> OnUpgraded;//이벤트 생성

    [SerializeField] private CoinManager coinManager;//코인 매니져 가져옴

    private Dictionary<UpgradeType, int> levels = new();//딕셔너리에 업글 타입이랑 돈 가져와서 level에 넣음

    public int GetLevel(UpgradeType type) => levels.GetValueOrDefault(type);//GetLevel이라는 무명함수 제작
    //타입 받아와서 => 딕셔너리 값을 받아옴? 키를 받아옴? 아마 키 받아온다음 타입에 저장하는듯
    public bool TryUpgrade(UpgradeType type, UpgradeSO data)//아까 UIManager에서 쓰던거
    {
        int level = GetLevel(type);//레벨에 아까 만든 무명함수 사용하고
        if (level >= data.maxLevel)//만약 최대레벨보다 레벨이 높으면
        {
            Debug.Log($"{data.displayName} 이미 최대 레벨");//레벨업 실패
            return false;
        }

        int cost = Mathf.RoundToInt(data.basePay * Mathf.Pow(data.PayMultiplier, level));//가격을 높여주는거
        //소수를 정수로 바꿔주는거, 멀티플라이 값이랑 레벨을 제곱한 값을 또 베이스 페이랑 곱해서 정수로 바꾼후 사용
        if (coinManager.AllCoin < cost)//코인 부족 감지하는거
        {
            Debug.Log($"코인 부족: {cost} 필요, 보유 {coinManager.AllCoin}");
            return false;
        }

        coinManager.LoseCoin(cost);//위에거 넘어가면 여기서 코인 매니져에서 가격 까고
        levels[type] = level + 1;//레벨 타입에 레벨을 1 더함
        OnUpgraded?.Invoke(type, level + 1);//업그레이드 이벤트 실행
        return true;
    }
}