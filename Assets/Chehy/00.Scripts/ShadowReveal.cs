using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class ShadowReveal : MonoBehaviour
{
   [System.Serializable]
   public class ProgressEntry {
      public string key;
      public List<Vector3Int> cells = new();
   }
   [SerializeField] private Tilemap shadowTilemap; //제거할 타일
   
   [SerializeField, Tooltip("이걸 조절하면 더 그림자 지워지는 범위가 커짐")] 
   private int revealRadius = 2; 

   private static readonly Dictionary<string, HashSet<Vector3Int>> SavedCells = new();
   private HashSet<Vector3Int> revealedCells = new(); //이미 제거한 셀인지 확인 (중복 저장x)
   
   private Vector3Int previousCell;
   private bool hasPreviousCell;

   private void Start() {
      if (shadowTilemap == null) return;
      string key = gameObject.scene.path + "/" + shadowTilemap.name;
      if (!SavedCells.TryGetValue(key, out revealedCells)) {
         revealedCells = new HashSet<Vector3Int>();
         SavedCells[key] = revealedCells;
      }
      foreach (Vector3Int cell in revealedCells) shadowTilemap.SetTile(cell, null);
   }

   public void ResetTrail() => hasPreviousCell = false;

   [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
   public static void ResetProgress() => SavedCells.Clear();

   public static List<ProgressEntry> GetProgress() {
      List<ProgressEntry> progress = new();
      foreach (var entry in SavedCells)
         progress.Add(new ProgressEntry { key = entry.Key, cells = new List<Vector3Int>(entry.Value) });
      return progress;
   }

   public static void RestoreProgress(IEnumerable<ProgressEntry> progress) {
      SavedCells.Clear();
      if (progress == null) return;
      foreach (ProgressEntry entry in progress) {
         if (entry == null || string.IsNullOrEmpty(entry.key)) continue;
         SavedCells[entry.key] = entry.cells != null ? new HashSet<Vector3Int>(entry.cells) : new HashSet<Vector3Int>();
      }
   }
   private void Update()
   {
      if (shadowTilemap == null)
      {
         return;
      }
      
      Vector3Int currentCell =
         shadowTilemap.WorldToCell(transform.position);

    
      if (!hasPreviousCell)
      {
         previousCell = currentCell;
         hasPreviousCell = true;
      }

     
      RevealBetween(previousCell, currentCell);

   
      previousCell = currentCell;

   }

   private void RevealTilesAround(Vector3Int centerCell)
   {
      //플레이어 주변 검수
      for (int x = -revealRadius; x <= revealRadius; x++)
      {
         for (int y = -revealRadius; y <= revealRadius; y++)
         {
            //원형 범위 밖의 타일 찾기
            int distanceSqr = x * x + y * y;
            int radiusSqr = revealRadius * revealRadius;

            if (distanceSqr > radiusSqr)
            {
               continue;
            }

            Vector3Int targetCell = centerCell + new Vector3Int(x, y, 0);
            
            DeleteTile(targetCell);
         }
      }
   }
   
   private void DeleteTile(Vector3Int cell)
   {
      if (!shadowTilemap.HasTile(cell)) return;

      if (!revealedCells.Add(cell)) return;
      shadowTilemap.SetTile(cell, null);
   }
   
   private void RevealBetween(
      Vector3Int startCell,
      Vector3Int endCell)
   {
      int differenceX = Mathf.Abs(endCell.x - startCell.x);
      int differenceY = Mathf.Abs(endCell.y - startCell.y);

      int steps = Mathf.Max(differenceX, differenceY);

      
      if (steps == 0)
      {
         RevealTilesAround(startCell);
         return;
      }

      // 이전 셀과 현재 셀 사이를 일정한 간격으로 검사
      for (int step = 0; step <= steps; step++)
      {
         float progress = step / (float)steps;

         int x = Mathf.RoundToInt(
            Mathf.Lerp(startCell.x, endCell.x, progress));

         int y = Mathf.RoundToInt(
            Mathf.Lerp(startCell.y, endCell.y, progress));

         Vector3Int pathCell = new Vector3Int(
            x,
            y,
            startCell.z);

         RevealTilesAround(pathCell);
      }
   }
}
