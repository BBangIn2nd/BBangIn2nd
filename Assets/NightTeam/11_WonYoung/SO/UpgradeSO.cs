using NightTeam._11_WonYoung.Script.UpgradeScript;
using UnityEngine;

[CreateAssetMenu(fileName = "UpgradeSO", menuName = "SO/UpgradeSO")]
public class UpgradeSO : ScriptableObject
{
    public UpgradeType type;//타입 받아오기
    public string displayName;//업글 이름
    public int basePay;//시작가격
    public float PayMultiplier;//늘어가는 가격
    public int maxLevel;//최대레벨
}
