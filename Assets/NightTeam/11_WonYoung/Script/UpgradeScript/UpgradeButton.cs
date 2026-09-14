using NightTeam._11_WonYoung.Script.UpgradeScript;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeButton : MonoBehaviour
{
    [SerializeField] private UpgradeType type;
    [SerializeField] private UpgradeSO data;
    [SerializeField] private Button button;
    //3가지 변수 지정해야함(인스펙터에서) 하나는 타입(6중1택) 하나는 데이터(SO에 있는거) 하나는 버튼
    private void Awake()//이벤트 시작하자마자 추가
    {
        button.onClick.AddListener(OnClick);
    }

    private void OnClick()//UI메니져에 있는 함수에 타입이랑 데이터 보냄
    {
        UIManager.Instance.RequestUpgrade(type, data);
    }
}
