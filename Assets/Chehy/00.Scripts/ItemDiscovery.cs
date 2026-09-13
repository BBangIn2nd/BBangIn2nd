using System;
using System.Collections.Generic;
using UnityEngine;

public class ItemDiscovery : MonoBehaviour {
   public static ItemDiscovery Instance { get; private set; }

   private readonly HashSet<int> discoveredIds = new(); //HashSet로 있는 아이디인지 아닌지 구분


   public event Action<int> OnDiscovered; //나중에 ui 스크립트에서 구독받고 실행

   private void Awake() {
      if (Instance != null && Instance != this) {
         Destroy(gameObject);
         return;
      }

      Instance = this;
      DontDestroyOnLoad(gameObject);
   }

   //채집 성공했을때 id등록해야하므로 호출 itemData의 id를 같이 넘겨줘야함
   public void Discover(int itemId) {
      if (!discoveredIds.Add(itemId))
         return;

      OnDiscovered?.Invoke(itemId);
   }

   //이미 발견한 아이템이라면 true, 아니면 false
   public bool IsDiscovered(int itemId) {
      return discoveredIds.Contains(itemId);
   }


   private void OnDestroy() {
      if (Instance == this)
         Instance = null;
   }
}
