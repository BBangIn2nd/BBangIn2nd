using System;
using UnityEngine;

public class CoinManager : MonoBehaviour
{
    public int AllCoin { get; private set; }//코인을 전체코인을 담당하는 변수

    public static  CoinManager instance;

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
        {
            Destroy(gameObject);
        }
        DontDestroyOnLoad(gameObject);
    }
    
    
    
    public void GetCoin(int plusCoin)//이 함수로 코인을 추가
    {
        AllCoin += plusCoin;
    }
    
    public void LoseCoin(int minusCoin)//이 함수로 코인을 뻄
    {
        AllCoin -= minusCoin;
    }
}
