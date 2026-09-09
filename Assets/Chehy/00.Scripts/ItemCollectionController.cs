using System.Collections.Generic;
using Chehy._00.Scripts;
using Key._01.Scripts.Item;
using UnityEngine;


public class ItemCollectionController : MonoBehaviour
{
    [SerializeField] private ItemListSO itemList;
    [SerializeField] private ItemCollectionUI entryPrefab;
    [SerializeField] private Transform content;

    // 아이템 ID로 해당 UI 칸을 찾기 위한 기록
    private readonly Dictionary<int, ItemCollectionUI> views = new();

    private ItemDiscovery discovery;

    private void Start()
    {
        discovery = ItemDiscovery.Instance;

        if (discovery == null)
        {
            Debug.LogError("씬에 ItemDiscovery가 필요합니다.", this);
            return;
        }

        CreateEntries();

        discovery.OnDiscovered += HandleDiscovered;
        RefreshAll();
    }

    private void OnEnable()
    {
        // 최초 실행은 Start에서 처리
        if (discovery == null)
            return;

        discovery.OnDiscovered += HandleDiscovered;
        RefreshAll();
    }

    private void OnDisable()
    {
        if (discovery != null)
            discovery.OnDiscovered -= HandleDiscovered;
    }

    // 처음에 재료별 칸을 한 번만 생성
    private void CreateEntries()
    {
        foreach (ItemSO item in itemList.list)
        {
            if (item == null || views.ContainsKey(item.itemID))
                continue;

            ItemCollectionUI entry = Instantiate(entryPrefab, content);
            views.Add(item.itemID, entry);
        }
    }

    // 새로 발견한 재료의 칸만 갱신
    private void HandleDiscovered(int itemId)
    {
        foreach (ItemSO item in itemList.list)
        {
            if (item != null && item.itemID == itemId)
            {
                views[itemId].Refresh(item, true);
                return;
            }
        }
    }

    // 도감을 다시 열었을 때 전체 발견 상태 반영
    private void RefreshAll()
    {
        foreach (ItemSO item in itemList.list)
        {
            if (item == null)
                continue;

            bool discovered = discovery.IsDiscovered(item.itemID);
            views[item.itemID].Refresh(item, discovered);
        }
    }
}

   
