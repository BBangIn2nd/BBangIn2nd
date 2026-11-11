using System;
using System.Collections.Generic;
using System.Linq;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using UnityEngine;

namespace Bbang.Kitchen {
    /// <summary>
    /// 캠페인 동안 해금한 레시피와 식당 평판. 해금은 오후 준비의 "레시피 연구"(돈)나
    /// 낮에 찾는 레시피 쪽지로 이루어집니다. 저장 파일에 이름 목록으로 남습니다.
    /// </summary>
    public static class BbangRecipes {
        private static readonly HashSet<string> Unlocked = new();
        public static event Action Changed;
        /// <summary>새 레시피를 익혔을 때(menu, 어디서: "note" · "research" · "guest" · "landmark").</summary>
        public static event Action<MenuSO, string> Learned;
        /// <summary>다음 Unlock이 어디서 일어났는지 알려 주는 꼬리표(쪽지를 준 곳).</summary>
        public static string NextSource;
        /// <summary>0~100. 손님 만족도로 오르내리고, 밤 손님 수에 영향을 줍니다.</summary>
        public static int Reputation { get; private set; } = 50;
        /// <summary>오늘 낮에 새로 알게 된 레시피(오후 준비 화면에서 알려 줍니다).</summary>
        public static readonly List<MenuSO> LearnedToday = new();

        /// <summary>요리별로 만든 횟수. 많이 만들수록 조리 미니게임이 쉬워집니다(숙련도).</summary>
        private static readonly Dictionary<string, int> Cooked = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            Unlocked.Clear();
            LearnedToday.Clear();
            Cooked.Clear();
            Reputation = 50;
            Changed = null;
            Learned = null;
            NextSource = null;
        }

        public const int MaxMastery = 8;
        public static int TimesCooked(MenuSO menu) => menu != null && Cooked.TryGetValue(menu.name, out int n) ? n : 0;
        /// <summary>0~8. 두 번 만들 때마다 1씩 오릅니다.</summary>
        public static int Mastery(MenuSO menu) => Mathf.Min(MaxMastery, TimesCooked(menu) / 2);
        public static void RecordCooked(MenuSO menu) {
            if (menu == null) return;
            Cooked.TryGetValue(menu.name, out int n);
            Cooked[menu.name] = n + 1;
        }
        public static string[] SaveMastery() => Cooked.Where(p => p.Value > 0).OrderBy(p => p.Key).Select(p => p.Key + "=" + p.Value).ToArray();
        public static void RestoreMastery(string[] entries) {
            Cooked.Clear();
            if (entries == null) return;
            foreach (var entry in entries) {
                if (string.IsNullOrEmpty(entry)) continue;
                int split = entry.LastIndexOf('=');
                if (split <= 0 || !int.TryParse(entry.Substring(split + 1), out int n) || n <= 0) continue;
                Cooked[entry.Substring(0, split)] = n;
            }
        }

        private static GameFlowSettingsSO Settings => GameManager.Instance != null ? GameManager.Instance.Settings
            : Resources.Load<GameFlowSettingsSO>("Bbang/GameFlowSettings");

        public static IEnumerable<MenuSO> All {
            get {
                var s = Settings;
                return s != null && s.menus != null ? s.menus.Where(m => m != null) : Enumerable.Empty<MenuSO>();
            }
        }

        public static IEnumerable<MenuSO> Known => All.Where(IsUnlocked);
        public static IEnumerable<MenuSO> Locked => All.Where(m => !IsUnlocked(m));
        /// <summary>돈으로 연구할 수 있는(아직 모르는) 레시피. 먼 지역 재료 요리는 재료를 찾아야 떠오르므로 빠집니다.</summary>
        public static IEnumerable<MenuSO> Researchable => Locked.Where(m => m.unlockOnFind == null);

        /// <summary>
        /// 재료를 손에 넣었을 때: 그 재료가 열쇠인 요리를 떠올립니다(후반 채집물 → 요리법 순차 해금).
        /// 이미 아는 요리는 건너뜁니다. 새로 떠오른 요리 목록을 돌려줍니다.
        /// </summary>
        public static List<MenuSO> UnlockForFound(ItemSO item) {
            var learned = new List<MenuSO>();
            if (item == null) return learned;
            foreach (var menu in All) {
                if (menu.unlockOnFind != item || IsUnlocked(menu)) continue;
                NextSource = "find";
                if (Unlock(menu, true)) learned.Add(menu);
            }
            NextSource = null;
            return learned;
        }

        /// <summary>
        /// 14차: 이미 손에 넣어 본 재료가 열쇠인 요리를 한꺼번에 떠올립니다(나중에 추가된 고급 재료 요리 등).
        /// 카드를 여러 장 띄우지 않고 조용히 배우고, 오후 준비 창의 "오늘 떠오른 요리"에만 올립니다.
        /// </summary>
        public static List<MenuSO> CatchUpFound() {
            var learned = new List<MenuSO>();
            var discovery = ItemDiscovery.EnsureInstance();
            foreach (var menu in All) {
                if (menu.unlockOnFind == null || IsUnlocked(menu)) continue;
                if (!discovery.IsDiscovered(menu.unlockOnFind.itemID)) continue;
                Unlocked.Add(menu.name);
                if (!LearnedToday.Contains(menu)) LearnedToday.Add(menu);
                learned.Add(menu);
            }
            if (learned.Count > 0) Changed?.Invoke();
            return learned;
        }

        public static bool IsUnlocked(MenuSO menu) => menu != null && (menu.StartsUnlocked || Unlocked.Contains(menu.name));

        public static void NewCampaign() {
            Unlocked.Clear();
            LearnedToday.Clear();
            Cooked.Clear();
            Reputation = 50;
            Changed?.Invoke();
        }

        public static string[] Save() => Unlocked.OrderBy(n => n).ToArray();

        public static void Restore(string[] names, int reputation) {
            Unlocked.Clear();
            LearnedToday.Clear();
            if (names != null) foreach (var n in names) if (!string.IsNullOrEmpty(n)) Unlocked.Add(n);
            Reputation = reputation > 0 ? Mathf.Clamp(reputation, 0, 100) : 50;
            Changed?.Invoke();
        }

        public static bool Unlock(MenuSO menu, bool fromNote = false) {
            if (menu == null || IsUnlocked(menu)) return false;
            Unlocked.Add(menu.name);
            if (fromNote && !LearnedToday.Contains(menu)) LearnedToday.Add(menu);
            Changed?.Invoke();
            string source = NextSource ?? (fromNote ? "note" : "research");
            NextSource = null;
            Learned?.Invoke(menu, source);
            return true;
        }

        /// <summary>돈으로 연구해 해금합니다.</summary>
        public static bool TryResearch(MenuSO menu) {
            var game = GameManager.Instance;
            if (game == null || menu == null || IsUnlocked(menu)) return false;
            if (!game.Inventory.TrySpendMoney(Mathf.Max(0, menu.unlockPrice))) return false;
            Unlock(menu);
            return true;
        }

        /// <summary>
        /// 레시피 쪽지: 아직 모르는 레시피 가운데 낮은 단계 · 구하기 쉬운 것부터 뽑아 해금합니다.
        /// </summary>
        public static MenuSO LearnFromNote(System.Random rng) {
            // 쪽지는 곧 숲에 나올 재료(오늘 ~ 내일)로 만드는 요리만 알려 줍니다. 고급 재료 요리는 날이 지나야 나와요.
            int horizon = BbangProgress.Today + 1;
            var candidates = Locked.Where(m => m.findableNote && m.unlockOnFind == null && LatestIngredientDay(m) <= horizon).ToList();
            if (candidates.Count == 0) return null;
            int minTier = candidates.Min(m => m.tier);
            var pool = candidates.Where(m => m.tier <= minTier + 1).ToList();
            var pick = pool[rng.Next(pool.Count)];
            Unlock(pick, true);
            return pick;
        }

        /// <summary>이 요리의 재료가 모두 숲에 나오기 시작하는 날.</summary>
        public static int LatestIngredientDay(MenuSO menu) {
            int day = 1;
            foreach (var item in Ingredients(menu).Keys)
                if (item != null) day = Mathf.Max(day, item.appearsFromDay);
            return day;
        }

        public static void AdjustReputation(int delta) {
            int next = Mathf.Clamp(Reputation + delta, 0, 100);
            if (next == Reputation) return;
            Reputation = next;
            Changed?.Invoke();
        }

        public static string ReputationTitle => Reputation >= 85 ? "숲의 명소" : Reputation >= 65 ? "소문난 식당"
            : Reputation >= 40 ? "동네 식당" : Reputation >= 20 ? "한산한 식당" : "외면받는 식당";

        // ── 재료 계산 ─────────────────────────────────────────────────
        public static Dictionary<ItemSO, int> Ingredients(MenuSO menu) =>
            menu != null && menu.TryGetIngredients(out var ingredients) ? ingredients : new Dictionary<ItemSO, int>();

        /// <summary>stock(재료별 개수)으로 이 요리를 몇 번 만들 수 있는지.</summary>
        public static int CookableCount(MenuSO menu, Func<ItemSO, int> stock) {
            var ingredients = Ingredients(menu);
            if (ingredients.Count == 0) return 0;
            int best = int.MaxValue;
            foreach (var pair in ingredients) best = Mathf.Min(best, stock(pair.Key) / Mathf.Max(1, pair.Value));
            return best == int.MaxValue ? 0 : best;
        }

        public static int CookableFromStorage(MenuSO menu) {
            var inventory = PlayerInventory.Shared;
            return inventory == null ? 0 : CookableCount(menu, inventory.GetIngredientCount);
        }

        public static bool HasEveryIngredientDiscovered(MenuSO menu) {
            var discovery = ItemDiscovery.EnsureInstance();
            foreach (var pair in Ingredients(menu))
                if (!discovery.IsDiscovered(pair.Key.itemID)) return false;
            return true;
        }
    }
}
