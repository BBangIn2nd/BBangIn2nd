using System;
using DG.Tweening;
using NightTeam._11_WonYoung.Script.UpgradeScript;
using UnityEngine;

public class UIManager : MonoBehaviour
{
   public static UIManager Instance { get; private set; }//UI매니져를 싱글톤으로

   [SerializeField] private PlayerUpgradeSystem upgradeSystem; // 플레이어 업글 시스템을 가져옴

   // TODO: GameManager의 GameState가 확정되면 실제 조건으로 교체
   // 예: () => GameManager.Instance.CurrentState == GameState.Afternoon

   private void Awake()
   {
      Instance = this;
   }

   public void RequestUpgrade(UpgradeType type, UpgradeSO data)//업글 버튼 에서 부르는 함수 여깄음
   {
      if (upgradeSystem.TryUpgrade(type, data))//TryUpgrade가 true일때
         PlayShopEffect();//구매 이펙트 실행
      else
         PlayNotEnoughCoinEffect();//업글 못하면 돈 없다고 뜸
   }

   private void PlayShopEffect()
   {
      Sequence seq = DOTween.Sequence();
      // 연출 채우기
      //깔롱한 연출 넣기
   }

   private void PlayNotEnoughCoinEffect()
   {
      // 코인 부족 연출
      //상점주가 돈 없다고 말하기
   }
}
