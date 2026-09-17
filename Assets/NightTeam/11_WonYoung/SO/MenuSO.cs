using System;
using Key._01.Scripts.Item;
using UnityEngine;

public enum Rank
{
    S,
    A,
    B,
    C,
    D,
    F
}

[CreateAssetMenu(fileName = "Menu", menuName = "SO/Menu")]
public class MenuSO : ScriptableObject
{
    public string menuName;  //메뉴명
    public int price; //가격
    public Rank rank; //랭크(사용 안할수도)
    public ItemSO[] itemSOList; //사용되는 재료
    //public Sprite Icon;//아이콘이다 이멍청이들아
    
    public GameObject prefab;
    [TextArea] public string[] enemyChat;

    private void OnValidate()
    {
        menuName = name;
    }
}
