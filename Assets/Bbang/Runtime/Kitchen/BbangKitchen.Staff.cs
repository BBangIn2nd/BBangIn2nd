using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Bbang.Kitchen {
    /// <summary>8차: 알바(BbangStaff) — 식당 안의 알바를 고용 인원에 맞춰 세우고, 알바가 할 일을 찾아 줍니다.</summary>
    public sealed partial class BbangKitchen {
        public readonly List<BbangHelper> Helpers = new();
        /// <summary>오늘 영업을 마치며 낸 알바 일당.</summary>
        public int WagesPaid { get; private set; }

        private void InitStaff() {
            BbangStaff.Changed -= SyncHelpers;
            BbangStaff.Changed += SyncHelpers;
            SyncHelpers();
        }

        private void DisposeStaff() => BbangStaff.Changed -= SyncHelpers;

        /// <summary>
        /// 알바 목록(BbangStaff.Crew)대로 식당 안의 알바를 세웁니다. 10차: 사람마다 능력치가 달라 한 명씩 맞춰요
        /// (새로 온 사람은 들어오고, 그만둔 사람 · 자리를 바꾼 사람은 다시 세움).
        /// </summary>
        private void SyncHelpers() {
            if (this == null || _palette == null) return;
            Helpers.RemoveAll(h => h == null);
            foreach (var h in Helpers.ToList()) {
                if (h.Member != null && BbangStaff.Crew.Contains(h.Member) && h.Member.Role == h.Role) continue;
                Helpers.Remove(h);
                h.Drop();
                Destroy(h.gameObject);
            }
            foreach (var m in BbangStaff.Crew) {
                if (Helpers.Any(h => h.Member == m)) continue;
                int index = Helpers.Count(h => h.Role == m.Role);
                var helper = new GameObject($"{BbangStaff.RoleName(m.Role)} 알바 {m.name}").AddComponent<BbangHelper>();
                helper.transform.SetParent(transform, false);
                var sprite = m.Role == StaffRole.Cook ? (_palette.helperCook != null ? _palette.helperCook : _palette.chef)
                    : (_palette.helperServer != null ? _palette.helperServer : _palette.chef);
                helper.Init(this, m, sprite, HelperHome(m.Role, index));
                Helpers.Add(helper);
            }
        }

        /// <summary>방을 새로 지었을 때 알바를 제자리로.</summary>
        private void ResetHelpers() {
            Helpers.RemoveAll(h => h == null);
            foreach (StaffRole role in new[] { StaffRole.Server, StaffRole.Cook }) {
                int i = 0;
                foreach (var h in Helpers.Where(h => h.Role == role)) h.ResetTo(HelperHome(role, i++));
            }
        }

        private void DropHelpers() {
            foreach (var h in Helpers) if (h != null) h.Drop();
        }

        /// <summary>서빙 알바는 배식대 앞 홀 쪽에, 주방 알바는 조리대 앞 줄에 서 있습니다.</summary>
        public Vector2 HelperHome(StaffRole role, int index) => role == StaffRole.Server
            ? new Vector2(W - 5.2f - index * .8f, D - 2.3f - index * .35f)
            : index switch {
                0 => new Vector2(W - 3f, D - 5.2f),
                1 => new Vector2(W - 3.4f, D - 4.3f),
                _ => new Vector2(W - 3f, D - 2.4f)
            };

        /// <summary>격자 지점에서 가장 가까운 막히지 않은 칸.</summary>
        public Vector2Int NearestFreeCell(Vector2 p) {
            var c = new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
            if (!IsBlocked(c.x, c.y)) return c;
            var best = c;
            float bestD = float.MaxValue;
            for (int dx = -2; dx <= 2; dx++)
                for (int dy = -2; dy <= 2; dy++) {
                    var n = new Vector2Int(c.x + dx, c.y + dy);
                    if (IsBlocked(n.x, n.y)) continue;
                    float d = (n - p).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = n; }
                }
            return best;
        }

        private int HelperDishes(MenuSO menu) {
            int n = 0;
            foreach (var h in Helpers) if (h != null && h.Carrying != null && h.Carrying.Menu == menu) n++;
            return n;
        }

        private bool TakenByOtherHelper(BbangHelper self, BbangStation s) => Helpers.Any(h => h != null && h != self && h.Station == s);
        private bool GuestTakenByOtherHelper(BbangHelper self, BbangGuest g) => Helpers.Any(h => h != null && h != self && h.Guest == g);

        /// <summary>주방 알바: 비어 있는 조리대 + 그 조리대에서 만들 가장 오래된 주문. 요리사가 바로 앞에 선 조리대는 양보합니다.</summary>
        public (BbangStation station, BbangOrder order) FindCookJob(BbangHelper self) {
            BbangStation bestStation = null;
            BbangOrder bestOrder = null;
            int bestRank = int.MaxValue;
            foreach (var s in Stations) {
                if (s == null || s.Kind == StationKind.Pass || s.Kind == StationKind.Fridge) continue;
                if (s.Cooking != null || s.Dish != null || (s.Kind == StationKind.Oven && s.Oven != OvenPhase.Idle)) continue;
                if (TakenByOtherHelper(self, s)) continue;
                if (Chef != null && Vector2.Distance(Chef.Grid, s.UseGrid) < StationReach + .2f) continue;
                var order = OldestUncovered(s.Kind);
                if (order == null) continue;
                int rank = Orders.IndexOf(order);
                if (rank < bestRank) { bestRank = rank; bestStation = s; bestOrder = order; }
            }
            return (bestStation, bestOrder);
        }

        public bool TakeForHelper(MenuSO menu) => TakeIngredients(menu, out _);

        /// <summary>비어 있고 다른 알바가 가고 있지 않은 배식대.</summary>
        public BbangStation FreePass(BbangHelper self) {
            BbangStation best = null;
            float bestD = float.MaxValue;
            foreach (var s in Stations) {
                if (s == null || s.Kind != StationKind.Pass || s.Dish != null || TakenByOtherHelper(self, s)) continue;
                float d = Vector2.Distance(self.Grid, s.UseGrid);
                if (d < bestD) { bestD = d; best = s; }
            }
            return best;
        }

        /// <summary>이 요리를 기다리는 손님(인내심이 가장 적게 남은 손님부터, 다른 알바가 맡은 손님은 빼고).</summary>
        public BbangGuest GuestFor(MenuSO menu, BbangHelper self) {
            BbangGuest best = null;
            float bestP = float.MaxValue;
            foreach (var g in Guests) {
                if (g == null || g.State != GuestState.Waiting || g.Order == null || !g.Order.Visible || g.Order.Menu != menu) continue;
                if (GuestTakenByOtherHelper(self, g)) continue;
                if (g.Patience01 < bestP) { bestP = g.Patience01; best = g; }
            }
            return best;
        }

        /// <summary>서빙 알바: 배식대(또는 다 구워진 오븐)의 요리 + 그 요리를 기다리는 손님.</summary>
        public (BbangStation source, BbangGuest guest) FindDeliveryJob(BbangHelper self) {
            BbangStation bestSource = null;
            BbangGuest bestGuest = null;
            float bestScore = float.MaxValue;
            foreach (var s in Stations) {
                if (s == null || s.Dish == null || TakenByOtherHelper(self, s)) continue;
                bool ready = s.Kind == StationKind.Pass || (s.Kind == StationKind.Oven && (s.Oven == OvenPhase.Ready || s.Oven == OvenPhase.Burnt));
                if (!ready) continue;
                var guest = GuestFor(s.Dish.Menu, self);
                if (guest == null) continue;
                float score = guest.Patience01 * 10f + Vector2.Distance(self.Grid, s.UseGrid) * .3f;
                if (score < bestScore) { bestScore = score; bestSource = s; bestGuest = guest; }
            }
            return (bestSource, bestGuest);
        }

        /// <summary>알바가 손님에게 요리를 내줍니다(요리사가 서빙할 때와 같은 계산).</summary>
        public bool ServeByHelper(BbangGuest guest, BbangDish dish, BbangHelper helper = null) {
            if (guest == null || dish == null || guest.State != GuestState.Waiting || guest.Order == null || guest.Order.Menu != dish.Menu) return false;
            // 10차: 싹싹한 알바가 내주면 팁이 늘어요(싹싹함 3 = 그대로). 싹싹함 5는 별 둘 이상이면 평판도 조금 더.
            var m = helper != null ? helper.Member : null;
            CompleteServe(guest, dish, m != null ? m.Tip : 1f, m != null && m.charm >= 5 && dish.Stars >= 2 ? 1 : 0);
            return true;
        }

        /// <summary>영업을 마칠 때 알바 일당을 냅니다(지갑에 있는 만큼).</summary>
        private void PayWages() {
            WagesPaid = 0;
            int wages = BbangStaff.DailyWages;
            var inv = Game != null ? Game.Inventory : null;
            if (wages <= 0 || inv == null) return;
            WagesPaid = Mathf.Min(wages, inv.CurrentMoney);
            inv.CurrentMoney -= WagesPaid;
        }
    }
}
