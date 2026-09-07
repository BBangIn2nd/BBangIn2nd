using NightTeam._11_WonYoung.Script;
using UnityEngine;

public enum Rank
{
    A,
    B,
    C,
    D,
    F
}

[CreateAssetMenu(fileName = "Menu", menuName = "SO/Menu")]
public class Menu : ScriptableObject
{
    public string menuName;  //메뉴명
    public int price; //가격
    public Rank rank;
    public IMaterial[] matarials;
}
