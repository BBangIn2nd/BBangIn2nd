using System;
using System.Collections.Generic;
using System.Linq;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using UnityEngine;

namespace Bbang.World {
    /// <summary>하루의 숲 분위기. 매일 바뀌어 같은 지도라도 다른 판이 됩니다.</summary>
    public sealed class DayModifier {
        public string Id, Title, Description, Icon;
        public float FruitMultiplier = 1f, FarmMultiplier = 1f, AnimalMultiplier = 1f, RichMultiplier = 1f;
        public float RevealMultiplier = 1f, StartleMultiplier = 1f;
        public int ExtraCaches;
    }

    /// <summary>오늘의 주문서(의뢰). 지정한 재료를 가방에 담아 귀가하면 보너스를 받습니다.</summary>
    public sealed class Bounty {
        public ItemSO Item;
        public int Count;
        public int Reward;
        public bool Claimed;
    }

    /// <summary>씬을 넘어 유지되는 캠페인 탐험 상태. GameManager 저장 파일에 함께 기록됩니다.</summary>
    public static class BbangRunState {
        public const int WorldHalf = 200; // 400 x 400 셀: 마을 숲(반지름 약 96) + 바깥 네 판타지 지역
        /// <summary>지도 규칙이 바뀌면 올립니다. 옛 저장의 안개 · 발견한 장소는 새 지도와 맞지 않아 새로 시작합니다.</summary>
        public const int WorldVersion = 2;
        public static int WorldSeed;
        public static byte[] FogBits;
        public static readonly HashSet<int> DiscoveredLandmarks = new();
        public static readonly List<Bounty> TodayBounties = new();
        public static int TodayBountyDate = -1;
        public static int LastBountyReward;
        public static string LastBountySummary = "";
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            WorldSeed = 0;
            FogBits = null;
            DiscoveredLandmarks.Clear();
            TodayBounties.Clear();
            TodayBountyDate = -1;
            LastBountyReward = 0;
            LastBountySummary = "";
            UsedLandmarks.Clear();
            _usedLandmarksDate = -1;
            _luckyBushes = 0;
            StoryProgress.Clear();
            TutorialFlags = 0;
            Changed = null;
        }

        public static void NewCampaign() {
            WorldSeed = UnityEngine.Random.Range(1000, int.MaxValue / 4);
            FogBits = null;
            DiscoveredLandmarks.Clear();
            TodayBounties.Clear();
            TodayBountyDate = -1;
            LastBountyReward = 0;
            LastBountySummary = "";
            StoryProgress.Clear();
            TutorialFlags = 0;
            Changed?.Invoke();
        }

        public static void EnsureSeed() {
            if (WorldSeed == 0) WorldSeed = UnityEngine.Random.Range(1000, int.MaxValue / 4);
        }

        public static void NotifyChanged() => Changed?.Invoke();

        // ── 장소 상호작용(하루 한 번) · 돌무덤 행운 ────────────────────────
        public static readonly HashSet<int> UsedLandmarks = new();
        private static int _usedLandmarksDate = -1;
        private static int _luckyBushes;

        private static void SyncDaily(int date) {
            if (_usedLandmarksDate == date) return;
            _usedLandmarksDate = date;
            UsedLandmarks.Clear();
            _luckyBushes = 0;
        }

        public static bool LandmarkUsedToday(int id, int date) { SyncDaily(date); return UsedLandmarks.Contains(id); }
        public static void UseLandmark(int id, int date) { SyncDaily(date); UsedLandmarks.Add(id); Changed?.Invoke(); }
        public static int LuckyBushes(int date) { SyncDaily(date); return _luckyBushes; }
        public static void GrantLuck(int date, int bushes) { SyncDaily(date); _luckyBushes = Math.Max(_luckyBushes, bushes); Changed?.Invoke(); }
        /// <summary>행운이 남아 있으면 하나 쓰고 true.</summary>
        public static bool ConsumeLuck(int date) {
            SyncDaily(date);
            if (_luckyBushes <= 0) return false;
            _luckyBushes--;
            return true;
        }

        // ── 장소 이야기 · 튜토리얼 진행 ────────────────────────────────
        public static readonly Dictionary<int, int> StoryProgress = new();
        /// <summary>튜토리얼 단계별 완료 비트(BbangTutorial 참고).</summary>
        public static int TutorialFlags;

        public static int StoryRead(int key) => StoryProgress.TryGetValue(key, out int n) ? n : 0;
        public static void MarkStoryRead(int key, int count) {
            StoryProgress[key] = Math.Max(StoryRead(key), count);
            Changed?.Invoke();
        }
        public static int StoriesReadTotal() => StoryProgress.Values.Sum();

        /// <summary>저장용: (열쇠, 읽은 수) 쌍을 펼친 배열.</summary>
        public static int[] SaveStories() {
            var list = new List<int>(StoryProgress.Count * 2);
            foreach (var pair in StoryProgress) { list.Add(pair.Key); list.Add(pair.Value); }
            return list.ToArray();
        }
        public static void RestoreStories(int[] data) {
            StoryProgress.Clear();
            if (data == null) return;
            for (int i = 0; i + 1 < data.Length; i += 2) if (data[i + 1] > 0) StoryProgress[data[i]] = data[i + 1];
        }

        public static bool TutorialDone(int flag) => (TutorialFlags & flag) != 0;
        public static void MarkTutorial(int flag) { TutorialFlags |= flag; }

        // ── 오늘의 숲 ────────────────────────────────────────────────
        private static readonly DayModifier[] Modifiers = {
            new DayModifier { Id = "clear", Title = "맑은 날", Icon = "sun", Description = "평범한 하루. 숲을 넓게 둘러보기 좋다." },
            new DayModifier { Id = "harvest", Title = "풍작의 날", Icon = "leaf", Description = "과일과 채소가 평소보다 훨씬 많이 열렸다.",
                FruitMultiplier = 1.6f, FarmMultiplier = 1.6f },
            new DayModifier { Id = "fog", Title = "짙은 안개", Icon = "water", Description = "시야가 좁다. 대신 안개 속에 보급 상자가 더 숨어 있다.",
                RevealMultiplier = .65f, ExtraCaches = 3 },
            new DayModifier { Id = "boar", Title = "짐승의 날", Icon = "paw", Description = "들짐승이 두 배로 늘었다. 예민하니 뛰지 말고 다가가자.",
                AnimalMultiplier = 2f, StartleMultiplier = 1.35f },
            new DayModifier { Id = "golden", Title = "황금빛 오후", Icon = "star", Description = "탐스러운 재료(두 개씩 나오는 채집물)가 세 배로 늘었다.",
                RichMultiplier = 3f },
            new DayModifier { Id = "wind", Title = "바람 부는 날", Icon = "map", Description = "바람에 실려 온 보급 상자가 곳곳에 떨어졌다.",
                ExtraCaches = 4, FruitMultiplier = .85f },
            new DayModifier { Id = "rain", Title = "비 온 뒤", Icon = "water", Description = "밭이 촉촉하다. 채소는 두 배, 과일은 조금 줄었다.",
                FarmMultiplier = 2f, FruitMultiplier = .7f },
        };

        public static DayModifier ModifierFor(int date) {
            if (date <= 1) return Modifiers[0];
            int hash = Hash(WorldSeed, date, 71);
            return Modifiers[(int)((uint)hash % (uint)Modifiers.Length)];
        }

        // ── 주문서 ───────────────────────────────────────────────────
        public static void PrepareBounties(int date, IList<ItemSO> candidates) {
            if (TodayBountyDate == date && TodayBounties.Count > 0) return;
            TodayBounties.Clear();
            TodayBountyDate = date;
            var pool = candidates.Where(i => i != null).Distinct().ToList();
            if (pool.Count == 0) return;
            var rng = new System.Random(Hash(WorldSeed, date, 913));
            int wanted = Mathf.Clamp(2 + (date >= 3 ? 1 : 0), 1, pool.Count);
            for (int i = 0; i < wanted && pool.Count > 0; i++) {
                int pick = rng.Next(pool.Count);
                var item = pool[pick];
                pool.RemoveAt(pick);
                int count = Mathf.Clamp(2 + rng.Next(0, 3) + (date >= 4 ? 1 : 0), 2, 6);
                int unit = Mathf.Max(30, item.purchasePrice > 0 ? item.purchasePrice : 40);
                TodayBounties.Add(new Bounty { Item = item, Count = count, Reward = count * unit + 40 + rng.Next(0, 4) * 10 });
            }
            Changed?.Invoke();
        }

        /// <summary>귀가 직전, 가방 내용으로 주문서를 정산합니다. 재료는 그대로 창고로 갑니다.</summary>
        public static int ClaimBounties(PlayerInventory inventory) {
            LastBountyReward = 0;
            LastBountySummary = "";
            if (inventory == null) return 0;
            var done = new List<string>();
            foreach (var bounty in TodayBounties) {
                if (bounty.Claimed || bounty.Item == null) continue;
                if (inventory.GetCount(bounty.Item) < bounty.Count) continue;
                bounty.Claimed = true;
                LastBountyReward += bounty.Reward;
                done.Add($"{bounty.Item.DisplayName} {bounty.Count}개");
            }
            if (LastBountyReward > 0) {
                inventory.AddMoney(LastBountyReward);
                LastBountySummary = string.Join(" · ", done);
            }
            Changed?.Invoke();
            return LastBountyReward;
        }

        public static int BountyProgress(Bounty bounty, PlayerInventory inventory) =>
            bounty == null || bounty.Item == null || inventory == null ? 0 : Mathf.Min(bounty.Count, inventory.GetCount(bounty.Item));

        // ── 안개 (셀당 1비트) ─────────────────────────────────────────
        public static int FogCellCount => (WorldHalf * 2) * (WorldHalf * 2);

        public static byte[] EnsureFog() {
            int bytes = (FogCellCount + 7) / 8;
            if (FogBits == null || FogBits.Length != bytes) FogBits = new byte[bytes];
            return FogBits;
        }

        public static string FogToString() {
            if (FogBits == null) return "";
            // 연속된 0/255 바이트가 많아 간단한 RLE 후 Base64로 줄입니다.
            var output = new List<byte>(FogBits.Length / 4);
            int i = 0;
            while (i < FogBits.Length) {
                byte value = FogBits[i];
                int run = 1;
                while (i + run < FogBits.Length && FogBits[i + run] == value && run < 255) run++;
                output.Add((byte)run);
                output.Add(value);
                i += run;
            }
            return Convert.ToBase64String(output.ToArray());
        }

        public static void FogFromString(string encoded) {
            var fog = new byte[(FogCellCount + 7) / 8];
            FogBits = fog;
            if (string.IsNullOrEmpty(encoded)) return;
            try {
                var data = Convert.FromBase64String(encoded);
                int o = 0;
                for (int i = 0; i + 1 < data.Length && o < fog.Length; i += 2) {
                    int run = data[i];
                    byte value = data[i + 1];
                    for (int k = 0; k < run && o < fog.Length; k++) fog[o++] = value;
                }
            }
            catch (FormatException) {
                Debug.LogWarning("[Bbang] 안개 저장 데이터를 읽지 못해 새로 시작합니다.");
            }
        }

        public static int RevealedPercent() {
            if (FogBits == null) return 0;
            int count = 0;
            foreach (byte b in FogBits) {
                int v = b;
                while (v != 0) { count += v & 1; v >>= 1; }
            }
            return Mathf.RoundToInt(100f * count / FogCellCount);
        }

        public static int Hash(int a, int b, int c) {
            unchecked {
                uint h = 2166136261u;
                h = (h ^ (uint)a) * 16777619u;
                h = (h ^ (uint)b) * 16777619u;
                h = (h ^ (uint)c) * 16777619u;
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return (int)(h & 0x7FFFFFFF);
            }
        }
    }
}
