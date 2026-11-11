using System.Collections.Generic;
using Key._01.Scripts.Item;

namespace Bbang.World {
    /// <summary>도감에 적는 "어디서 나나요?" 정보. 발견하기 전에도 찾아갈 수 있게 알려 줍니다.</summary>
    public static class BbangDex {
        public readonly struct Source {
            public readonly string Icon, Label;
            public Source(string icon, string label) { Icon = icon; Label = label; }
        }

        public static IEnumerable<Source> Sources(ItemSO item) {
            if (item == null) yield break;
            // 16차: 밤에만 얻는 재료(그림자 먹물 · 칠흑 고기)
            if (item.itemID == BbangNightfall.ShadowInkId) { yield return new Source("moon", "밤 그림자"); yield break; }
            if (item.itemID == BbangNightfall.BeastMeatId) { yield return new Source("moon", "자정의 밤 짐승"); yield break; }
            bool any = false;
            // 7차: 특산품 구역이 있으면 구역 이름과 식당에서 본 방향을 알려 줍니다(가까운 곳부터).
            var zones = BbangZones.Current;
            if (zones != null) {
                var seen = new HashSet<string>();
                foreach (var z in zones.ZonesWith(item)) {
                    if (!seen.Add(z.Name)) continue;
                    any = true;
                    yield return new Source(BbangRegions.HabitatIcon(BbangZones.HabitatFor(item, z)),
                        z.Region == WorldRegion.Village ? $"{z.Name} · {z.Direction}쪽" : $"{z.Name} · {BbangRegions.Title(z.Region)}");
                }
            }
            else foreach (var habitat in BbangRegions.AllHabitats) {
                if ((item.habitat & habitat) == 0) continue;
                any = true;
                var region = BbangRegions.RegionOf(habitat);
                string label = region == WorldRegion.Village
                    ? BbangRegions.HabitatPlace(habitat) + " 덤불"
                    : BbangRegions.HabitatPlace(habitat) + " 덤불";
                yield return new Source(BbangRegions.HabitatIcon(habitat), label);
            }
            foreach (var species in BbangCreatures.All) {
                if (species.MeatId == item.itemID) {
                    any = true;
                    yield return new Source("paw", species.Name);
                }
                if (species.BonusId == item.itemID) {
                    any = true;
                    yield return new Source("paw", species.Name);
                }
            }
            if (!any || item.rarity >= ItemRarity.희귀 || item.habitat == ForageHabitat.None)
                yield return new Source("chest", "보급 상자");
        }
    }
}
