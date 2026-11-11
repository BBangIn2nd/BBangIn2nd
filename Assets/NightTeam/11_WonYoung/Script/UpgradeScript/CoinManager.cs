using UnityEngine;

public class CoinManager : MonoBehaviour
{
    private int standaloneCoins;
    public int AllCoin => Key._01.Scripts.Player.PlayerInventory.Shared != null
        ? Key._01.Scripts.Player.PlayerInventory.Shared.CurrentMoney : standaloneCoins;

    public void GetCoin(int plusCoin)//이 함수로 코인을 추가
    {
        if (plusCoin <= 0) return;
        if (Key._01.Scripts.Player.PlayerInventory.Shared != null)
            Key._01.Scripts.Player.PlayerInventory.Shared.AddMoney(plusCoin);
        else standaloneCoins += plusCoin;
    }
    
    public void LoseCoin(int minusCoin)//이 함수로 코인을 뻄
    {
        if (minusCoin <= 0) return;
        if (Key._01.Scripts.Player.PlayerInventory.Shared != null)
            Key._01.Scripts.Player.PlayerInventory.Shared.CurrentMoney -= minusCoin;
        else standaloneCoins = Mathf.Max(0, standaloneCoins - minusCoin);
    }
}
