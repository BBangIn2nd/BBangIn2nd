using System;
using System.Collections.Generic;
using System.Linq;
using Key._01.Scripts.Item;
using UnityEngine;

namespace Bbang.Kitchen {
    /// <summary>
    /// 재료가 퍼지는 순서. 초반에는 기본 요리 재료만 나오고, 날이 갈수록 고급 재료가 숲과 상인에게 풀립니다.
    /// 어떤 레시피를 먼저 익히면 그 레시피의 재료는 날짜와 상관없이 바로 나오기 시작합니다.
    /// </summary>
    public static class BbangProgress {
        public static int Today => GameManager.Instance != null ? GameManager.Instance.Date : 1;

        private static GameFlowSettingsSO Settings => GameManager.Instance != null ? GameManager.Instance.Settings
            : Resources.Load<GameFlowSettingsSO>("Bbang/GameFlowSettings");

        public static bool IsAvailable(ItemSO item) => IsAvailable(item, Today);

        public static bool IsAvailable(ItemSO item, int date) {
            if (item == null) return false;
            if (date >= Mathf.Max(1, item.appearsFromDay)) return true;
            foreach (var menu in BbangRecipes.Known)
                if (BbangRecipes.Ingredients(menu).ContainsKey(item)) return true;
            return false;
        }

        /// <summary>오늘 처음 풀리는 재료(아침 알림용).</summary>
        public static List<ItemSO> NewOn(int date) {
            var s = Settings;
            if (s == null || s.items == null || date <= 1) return new List<ItemSO>();
            return s.items.Where(i => i != null && i.appearsFromDay == date && !IsAvailable(i, date - 1)).ToList();
        }

        /// <summary>상인의 오늘 특가 재료(날마다 바뀜).</summary>
        public static ItemSO TodaySpecial(IList<ItemSO> goods, int date) {
            if (goods == null || goods.Count == 0) return null;
            var rng = new System.Random(unchecked(Bbang.World.BbangRunState.WorldSeed * 31 + date * 977));
            return goods[rng.Next(goods.Count)];
        }

        public static int SpecialPrice(ItemSO item) => item == null ? 0 : Mathf.Max(1, Mathf.RoundToInt(item.purchasePrice * .65f));

        /// <summary>다음에 풀릴 재료가 나오는 날(없으면 0).</summary>
        public static int NextUnlockDay(int date) {
            var s = Settings;
            if (s == null || s.items == null) return 0;
            var later = s.items.Where(i => i != null && i.appearsFromDay > date).Select(i => i.appearsFromDay).ToList();
            return later.Count > 0 ? later.Min() : 0;
        }
    }

    /// <summary>
    /// 16차: 두 번째 칸은 예전 "기름 등불"(등불 충전 · 빛 범위)이었는데 "느림보 시계"(낮이 천천히 흐름)로 바꿨어요.
    /// 저장은 칸 순서로 남아서 예전 등불 단계는 그대로 시계 단계가 돼요(등불에 쓴 돈이 시계로 옮겨 감).
    /// </summary>
    public enum UpgradeKind { Bag, Clock, Boots, Blade, Room, Seats }

    /// <summary>누가 파는지: 떠돌이 상인(도구) · 비둘기 부동산(식당 넓히기 · 좌석).</summary>
    public enum UpgradeVendor { Merchant, Realtor }

    public sealed class UpgradeInfo {
        public UpgradeKind Kind;
        public UpgradeVendor Vendor;
        public string Name, Icon;
        public int[] Prices;
        public string[] Effects;
        public int MaxLevel => Prices.Length;
    }

    /// <summary>
    /// 캠페인 업그레이드. 떠돌이 상인은 도구(가방 · 시계 · 장화 · 칼)만 팔고, 식당 크기와 좌석은 비둘기 부동산 구구 씨가 맡습니다.
    /// 단계는 캠페인 저장 파일에 함께 남습니다(예전 저장은 앞 세 칸만 있어도 그대로 읽힙니다).
    /// </summary>
    public static class BbangUpgrades {
        // 9차: 채집물이 많아 기본 가방을 1.5배(6 → 9칸), 단계마다 +2 → +3칸(최대 21칸).
        public const int BaseBagSlots = 9;
        public const int BagSlotsPerLevel = 3;
        public static event Action Changed;
        /// <summary>물건을 샀을 때(종류, 새 단계). 보상 카드 연출용.</summary>
        public static event Action<UpgradeKind, int> Bought;

        // 가방만 사면 다른 물건을 안 사게 되어, 한 단계 올릴 때마다 다른 물건도 그 단계까지 올려야 하고(단계 잠금)
        // 가방 값은 단계마다 크게 뜁니다. 후반에는 충분히 살 수 있는 값입니다.
        public static readonly UpgradeInfo[] All = {
            new UpgradeInfo { Kind = UpgradeKind.Bag, Vendor = UpgradeVendor.Merchant, Name = "튼튼한 가방", Icon = "bag", Prices = new[] { 300, 1500, 6000, 20000 },
                Effects = new[] { "가방 9칸 → 12칸", "가방 12칸 → 15칸", "가방 15칸 → 18칸", "가방 18칸 → 21칸" } },
            new UpgradeInfo { Kind = UpgradeKind.Clock, Vendor = UpgradeVendor.Merchant, Name = "느림보 시계", Icon = "clock", Prices = new[] { 450, 1600, 5500 },
                Effects = new[] { "낮 4분 → 4분 40초", "낮 4분 40초 → 5분 20초", "낮 5분 20초 → 6분" } },
            new UpgradeInfo { Kind = UpgradeKind.Boots, Vendor = UpgradeVendor.Merchant, Name = "가벼운 장화", Icon = "run", Prices = new[] { 350, 1400, 5000 },
                Effects = new[] { "달리기 기력 +40%", "달리기 기력 +80%", "달리기 기력 +120%" } },
            new UpgradeInfo { Kind = UpgradeKind.Blade, Vendor = UpgradeVendor.Merchant, Name = "잘 드는 칼", Icon = "sword", Prices = new[] { 400, 1700, 5600 },
                Effects = new[] { "공격력 1 → 2, 조금 더 멀리", "공격력 2 → 3, 더 멀리", "공격력 3 → 4, 한 번에 셋까지 베기" } },
            new UpgradeInfo { Kind = UpgradeKind.Room, Vendor = UpgradeVendor.Realtor, Name = "식당 넓히기", Icon = "expand", Prices = new[] { 2500, 8000, 22000 },
                Effects = new[] { "12×10 → 14×11 · 조리대 한 자리", "14×11 → 16×12 · 조리대 한 자리", "16×12 → 18×13 · 조리대 한 자리" } },
            new UpgradeInfo { Kind = UpgradeKind.Seats, Vendor = UpgradeVendor.Realtor, Name = "테이블 들이기", Icon = "table", Prices = new[] { 900, 1800, 3000, 4600, 6600, 9000, 12000 },
                Effects = new[] { "테이블 5 → 6개", "테이블 6 → 7개", "테이블 7 → 8개", "테이블 8 → 9개", "테이블 9 → 10개", "테이블 10 → 11개", "테이블 11 → 12개" } },
        };

        private static readonly int[] Levels = new int[All.Length];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            Array.Clear(Levels, 0, Levels.Length);
            Array.Copy(DefaultExtra, Extra, Extra.Length);
            Changed = null;
            Bought = null;
        }

        /// <summary>
        /// 15차: 식당을 넓힐 때마다 주방에 조리대를 한 자리씩 더 놓을 수 있어요(최대 3자리). 자리마다 무엇을 놓을지는
        /// 부동산 창에서 골라요(처음엔 화덕 · 음료대 · 화덕 — 요리가 가장 많이 몰리는 곳부터). 저장은 단계 배열 뒤에 붙여요.
        /// </summary>
        private static readonly StationKind[] DefaultExtra = { StationKind.Stove, StationKind.Drinks, StationKind.Stove };
        private static readonly StationKind[] Extra = (StationKind[])DefaultExtra.Clone();
        public static readonly StationKind[] ExtraChoices = { StationKind.Board, StationKind.Stove, StationKind.Oven, StationKind.Drinks };
        /// <summary>지금 놓을 수 있는 조리대 자리 수(= 식당 넓히기 단계).</summary>
        public static int ExtraStationSlots => BbangKitchenLayout.ExtraStationSlots(Level(UpgradeKind.Room));
        public static StationKind ExtraStation(int slot) => Extra[Mathf.Clamp(slot, 0, Extra.Length - 1)];
        /// <summary>방을 다시 지어야 하는지 가리는 열쇠(놓인 조리대 종류).</summary>
        public static string ExtraKey {
            get {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < ExtraStationSlots; i++) sb.Append((int)Extra[i]);
                return sb.ToString();
            }
        }

        public static void SetExtraStation(int slot, StationKind kind) {
            if (slot < 0 || slot >= Extra.Length || Array.IndexOf(ExtraChoices, kind) < 0 || Extra[slot] == kind) return;
            Extra[slot] = kind;
            Changed?.Invoke();
        }

        public static int Level(UpgradeKind kind) => Levels[(int)kind];
        public static UpgradeInfo Info(UpgradeKind kind) => All[(int)kind];
        public static bool IsMaxed(UpgradeKind kind) => Level(kind) >= Info(kind).MaxLevel;
        public static int NextPrice(UpgradeKind kind) => IsMaxed(kind) ? 0 : Info(kind).Prices[Level(kind)];
        public static IEnumerable<UpgradeInfo> ForVendor(UpgradeVendor vendor) => All.Where(i => i.Vendor == vendor);

        public static int BagSlots => BaseBagSlots + Level(UpgradeKind.Bag) * BagSlotsPerLevel;
        public static float StaminaMultiplier => 1f + Level(UpgradeKind.Boots) * .4f;
        /// <summary>16차: 등불 업그레이드를 빼서 등불은 한 가지로 고정(예전 1단계 값: 충전 9초 · 빛 6.5칸).</summary>
        public const float LanternCooldown = 9f, LanternRadius = 6.5f, LanternFlashBoost = 4.5f;
        /// <summary>16차 느림보 시계: 낮(아침 ~ 밤이 되기 전)이 이만큼 길어져요. 1 · 1.17 · 1.33 · 1.5배(4분 → 6분).</summary>
        public static float DayLengthScale => 1f + Level(UpgradeKind.Clock) / 6f;
        public static int BladeDamage => 1 + Level(UpgradeKind.Blade);
        public static float BladeReach => .95f + Level(UpgradeKind.Blade) * .15f;
        /// <summary>식당 테이블 수(식당 크기가 허락하는 만큼).</summary>
        public static int Tables => BbangKitchenLayout.TableCount(Level(UpgradeKind.Room), Level(UpgradeKind.Seats));

        /// <summary>
        /// 단계 잠금(상인 도구만): 어떤 물건을 n단계에서 n+1단계로 올리려면 다른 도구가 모두 n단계(그 물건의 최고 단계가 더 낮으면 최고 단계) 이상이어야 합니다.
        /// 부동산: 테이블은 식당 크기가 허락하는 만큼만 들일 수 있습니다.
        /// 올릴 수 있으면 null, 아니면 이유를 돌려줍니다.
        /// </summary>
        public static string LockReason(UpgradeKind kind) {
            if (IsMaxed(kind)) return null;
            var info = Info(kind);
            if (info.Vendor == UpgradeVendor.Realtor) {
                if (kind != UpgradeKind.Seats) return null;
                int capacity = BbangKitchenLayout.Capacity(Level(UpgradeKind.Room));
                return Tables >= capacity ? "지금 식당엔 자리가 없어요 · 먼저 식당을 넓혀야 해요" : null;
            }
            int need = Level(kind);
            var missing = new List<string>();
            foreach (var other in All) {
                if (other.Kind == kind || other.Vendor != UpgradeVendor.Merchant) continue;
                int required = Mathf.Min(need, other.MaxLevel);
                if (Level(other.Kind) < required) missing.Add(other.Name);
            }
            if (missing.Count == 0) return null;
            return $"먼저 {Bbang.UI.BbangKo.EulReul(string.Join(" · ", missing))} {need}단계로 올려야 해요";
        }

        public static bool TryBuy(UpgradeKind kind) {
            var game = GameManager.Instance;
            if (game == null || IsMaxed(kind) || LockReason(kind) != null) return false;
            if (!game.Inventory.TrySpendMoney(NextPrice(kind))) return false;
            Levels[(int)kind]++;
            Apply();
            Changed?.Invoke();
            Bought?.Invoke(kind, Levels[(int)kind]);
            return true;
        }

        public static void NewCampaign() {
            Array.Clear(Levels, 0, Levels.Length);
            Array.Copy(DefaultExtra, Extra, Extra.Length);
            Apply();
            Changed?.Invoke();
        }

        /// <summary>단계들 + (15차) 넓힌 주방 조리대 종류 3개를 한 배열로(예전 저장은 단계만 있어도 그대로 읽혀요).</summary>
        public static int[] Save() {
            var data = new int[Levels.Length + Extra.Length];
            Array.Copy(Levels, data, Levels.Length);
            for (int i = 0; i < Extra.Length; i++) data[Levels.Length + i] = (int)Extra[i];
            return data;
        }

        public static void Restore(int[] saved) {
            Array.Clear(Levels, 0, Levels.Length);
            Array.Copy(DefaultExtra, Extra, Extra.Length);
            if (saved != null) {
                for (int i = 0; i < Levels.Length && i < saved.Length; i++) Levels[i] = Mathf.Clamp(saved[i], 0, All[i].MaxLevel);
                for (int i = 0; i < Extra.Length && Levels.Length + i < saved.Length; i++) {
                    var kind = (StationKind)saved[Levels.Length + i];
                    if (Array.IndexOf(ExtraChoices, kind) >= 0) Extra[i] = kind;
                }
            }
            Apply();
            Changed?.Invoke();
        }

        /// <summary>현재 단계를 가방 칸 수 등에 반영합니다.</summary>
        public static void Apply() {
            var game = GameManager.Instance;
            if (game != null && game.Inventory != null) game.Inventory.SetCapacity(BagSlots);
        }
    }

    /// <summary>
    /// 식당 크기와 테이블 자리. 부동산 단계(0~3)마다 방이 넓어지고, 테이블은 앞에서부터 차례로 채웁니다.
    /// 주방(오른쪽 뒤 4×6칸) · 배식대 · 문 위치는 방 크기에 맞춰 함께 옮겨집니다.
    /// </summary>
    public static class BbangKitchenLayout {
        public const int MaxRoomLevel = 3;
        public const int BaseTables = 5;
        public const int KitchenWidth = 4, KitchenDepth = 6;

        public static Vector2Int RoomSize(int level) => Mathf.Clamp(level, 0, MaxRoomLevel) switch {
            0 => new Vector2Int(12, 10),
            1 => new Vector2Int(14, 11),
            2 => new Vector2Int(16, 12),
            _ => new Vector2Int(18, 13)
        };

        public static bool IsKitchenCell(Vector2Int size, int gx, int gy) => gx >= size.x - KitchenWidth && gy >= size.y - KitchenDepth;

        /// <summary>15차: 넓힌 단계만큼 주방 조리대 줄(오른쪽 벽)이 아래로 한 칸씩 늘어나요.</summary>
        public static int ExtraStationSlots(int roomLevel) => Mathf.Clamp(roomLevel, 0, MaxRoomLevel);

        /// <summary>i번째 더 놓는 조리대 칸(오른쪽 벽, 기본 주방 바로 아래부터).</summary>
        public static Vector2Int ExtraStationCell(Vector2Int size, int i) => new(size.x - 1, size.y - KitchenDepth - 1 - i);

        /// <summary>더 놓은 조리대와 그 앞 통로(오른쪽 두 줄). 식탁 · 의자를 두지 않고 주방 바닥으로 깔아요.</summary>
        public static bool IsStationAisle(int roomLevel, int gx, int gy) {
            var size = RoomSize(roomLevel);
            int n = ExtraStationSlots(roomLevel);
            return n > 0 && gx >= size.x - 2 && gy < size.y - KitchenDepth && gy >= size.y - KitchenDepth - n;
        }

        /// <summary>(식탁 칸, 의자 칸) 목록. 뒷줄부터, 줄마다 왼쪽부터. 의자는 줄마다 아래 · 왼쪽을 번갈아 둡니다.</summary>
        public static List<(Vector2Int table, Vector2Int seat)> Slots(int roomLevel) {
            var size = RoomSize(roomLevel);
            int w = size.x, d = size.y;
            var list = new List<(Vector2Int, Vector2Int)>();
            int row = 0;
            for (int ty = d - 4; ty >= 1; ty -= 3, row++) {
                bool kitchenRow = ty >= d - KitchenDepth || ty - 1 >= d - KitchenDepth;
                int maxX = kitchenRow ? w - KitchenWidth - 2 : w - 2;
                for (int tx = 2; tx <= maxX; tx += 3) {
                    var seat = row % 2 == 0 ? new Vector2Int(tx, ty - 1) : new Vector2Int(tx - 1, ty);
                    // 15차: 넓힌 주방 조리대 앞 통로에 걸리는 자리는 뺍니다(16×12에서 한 자리).
                    if (IsStationAisle(roomLevel, tx, ty) || IsStationAisle(roomLevel, seat.x, seat.y)) continue;
                    list.Add((new Vector2Int(tx, ty), seat));
                }
            }
            return list;
        }

        public static int Capacity(int roomLevel) => Slots(roomLevel).Count;

        public static int TableCount(int roomLevel, int seatLevel) => Mathf.Min(BaseTables + Mathf.Max(0, seatLevel), Capacity(roomLevel));

        public static List<Vector2Int> Tables(int roomLevel, int seatLevel) =>
            Slots(roomLevel).Take(TableCount(roomLevel, seatLevel)).Select(s => s.table).ToList();
    }
}
