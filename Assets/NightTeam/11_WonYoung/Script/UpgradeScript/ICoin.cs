namespace NightTeam._11_WonYoung.Script.UpgradeScript
{
    public interface ICoin
    {
        int CurrentCoin { get; }//입력받은 코인값을 보냄
        bool TrySpend(int amount);
    }
}