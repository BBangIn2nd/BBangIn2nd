using System.Collections.Generic;
using System.Linq;
using Key._01.Scripts.Item;
using UnityEngine;

namespace Bbang.World {
    /// <summary>
    /// 7차: 지역 특산품 구역. 지도를 30여 칸 크기의 구역(큰 지역 안에서 나눈 보로노이)으로 나누고,
    /// 구역마다 재료를 딱 두 가지(주 특산품 65% · 부 특산품 35%)만 나오게 합니다.
    /// 식당에 가까운 구역일수록 흔한 재료, 먼 구역일수록 귀한 재료가 특산품이 됩니다.
    /// 월드 시드로 정해져 날마다 바뀌지 않아서, "사과는 북쪽 사과 과수원"처럼 외워 두고 찾아갈 수 있어요.
    /// </summary>
    public sealed class BbangZones {
        public sealed class Zone {
            public int Id;
            public WorldRegion Region;
            public Vector2Int Seed;
            public Vector2 Centroid;
            public int Cells;
            /// <summary>같은 큰 지역 안에서 식당으로부터의 거리 순위(0 = 가장 가까움, 1 = 가장 멂).</summary>
            public float Distance01;
            public ItemSO Main, Second;
            /// <summary>구역 안에서 가장 넓은 서식지.</summary>
            public ForageHabitat Habitat;
            public string Name;
            /// <summary>식당에서 본 방향(북 · 북동 …).</summary>
            public string Direction;
            internal readonly float[] Share = new float[Bits];
            /// <summary>열린 땅이 없는 자투리 구역이면 대신 쓰는 이웃 구역.</summary>
            internal Zone Host;

            public bool Has(ItemSO item) => item != null && (Main == item || Second == item);
        }

        private const int Bits = 11;
        /// <summary>구역 크기(칸). 마을은 재료 종류가 많아 조금 촘촘하게, 바깥 지역은 넓게.</summary>
        private const int VillageSpacing = 28, OuterSpacing = 38;

        /// <summary>마지막으로 만든 구역표(밤 도감에서도 씁니다).</summary>
        public static BbangZones Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public readonly List<Zone> Zones = new();
        public readonly int WorldSeed;
        private readonly BbangWorldData _data;
        private readonly short[] _zoneOf;
        private readonly Grid _village, _outer;

        /// <summary>씨앗 격자(구역 중심 후보). 칸 → 가까운 씨앗을 찾을 때 주변 격자만 봅니다.</summary>
        private sealed class Grid {
            public int Spacing, Size;
            public int[] Zone;
        }

        public static BbangZones Build(BbangWorldData data, IEnumerable<ItemSO> items, System.Func<Vector2Int, Vector2> toScreen) {
            // 같은 지도(시드 · 크기)면 다시 계산하지 않습니다.
            if (Current != null && Current.WorldSeed == data.Seed && Current._data.Size == data.Size) return Current;
            Current = new BbangZones(data, items, toScreen);
            return Current;
        }

        private BbangZones(BbangWorldData data, IEnumerable<ItemSO> items, System.Func<Vector2Int, Vector2> toScreen) {
            _data = data;
            WorldSeed = data.Seed;
            _zoneOf = new short[data.Size * data.Size];
            _village = PlaceSeeds(VillageSpacing, true, 5101);
            _outer = PlaceSeeds(OuterSpacing, false, 5102);
            AssignCells();
            Survey();
            var pool = (items ?? Enumerable.Empty<ItemSO>()).Where(i => i != null && i.habitat != ForageHabitat.None && i.forageWeight > 0).Distinct().ToList();
            foreach (var region in new[] { WorldRegion.Village }.Concat(BbangRegions.Outer)) AssignItems(region, pool);
            Name(toScreen);
        }

        // ── 구역 나누기 ─────────────────────────────────────────────
        private Grid PlaceSeeds(int spacing, bool village, int salt) {
            var grid = new Grid { Spacing = spacing, Size = Mathf.CeilToInt(_data.Size / (float)spacing) };
            grid.Zone = new int[grid.Size * grid.Size];
            int origin = -_data.Half;
            for (int gy = 0; gy < grid.Size; gy++)
            for (int gx = 0; gx < grid.Size; gx++) {
                grid.Zone[gy * grid.Size + gx] = -1;
                int h = BbangRunState.Hash(_data.Seed + salt, gx, gy);
                float jx = ((h & 1023) / 1023f - .5f) * spacing * .6f;
                float jy = (((h >> 10) & 1023) / 1023f - .5f) * spacing * .6f;
                var cell = new Vector2Int(_data.Center.x + origin + Mathf.RoundToInt(gx * spacing + spacing * .5f + jx),
                                          _data.Center.y + origin + Mathf.RoundToInt(gy * spacing + spacing * .5f + jy));
                if (!_data.Contains(cell)) continue;
                var region = _data.RegionAt(cell);
                if ((region == WorldRegion.Village) != village) continue;
                var zone = new Zone { Id = Zones.Count, Seed = cell, Region = region };
                grid.Zone[gy * grid.Size + gx] = zone.Id;
                Zones.Add(zone);
            }
            return grid;
        }

        private int Nearest(int x, int y, WorldRegion region) {
            var grid = region == WorldRegion.Village ? _village : _outer;
            int gx = (x - _data.Center.x + _data.Half) / grid.Spacing, gy = (y - _data.Center.y + _data.Half) / grid.Spacing;
            int best = -1;
            float bestSqr = float.MaxValue;
            for (int oy = -2; oy <= 2; oy++)
            for (int ox = -2; ox <= 2; ox++) {
                int nx = gx + ox, ny = gy + oy;
                if (nx < 0 || ny < 0 || nx >= grid.Size || ny >= grid.Size) continue;
                int id = grid.Zone[ny * grid.Size + nx];
                if (id < 0 || Zones[id].Region != region) continue;
                float d = (Zones[id].Seed - new Vector2Int(x, y)).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = id; }
            }
            if (best >= 0) return best;
            // 좁은 자투리 땅: 같은 지역 구역 전체에서 가장 가까운 곳.
            foreach (var z in Zones) {
                if (z.Region != region) continue;
                float d = (z.Seed - new Vector2Int(x, y)).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = z.Id; }
            }
            return best;
        }

        private void AssignCells() {
            // 이 지역에 씨앗이 하나도 없으면(아주 작은 지역) 가운데에 하나 둡니다.
            foreach (WorldRegion region in System.Enum.GetValues(typeof(WorldRegion))) {
                if (Zones.Any(z => z.Region == region)) continue;
                long sx = 0, sy = 0; int n = 0;
                for (int i = 0; i < _data.Regions.Length; i += 7)
                    if ((WorldRegion)_data.Regions[i] == region) { sx += i % _data.Size; sy += i / _data.Size; n++; }
                if (n == 0) continue;
                var cell = new Vector2Int(_data.Center.x - _data.Half + (int)(sx / n), _data.Center.y - _data.Half + (int)(sy / n));
                Zones.Add(new Zone { Id = Zones.Count, Seed = cell, Region = region });
            }
            for (int y = 0; y < _data.Size; y++)
            for (int x = 0; x < _data.Size; x++) {
                int wx = _data.Center.x - _data.Half + x, wy = _data.Center.y - _data.Half + y;
                int id = Nearest(wx, wy, (WorldRegion)_data.Regions[y * _data.Size + x]);
                _zoneOf[y * _data.Size + x] = (short)Mathf.Max(0, id);
            }
        }

        private static int BitIndex(ForageHabitat h) {
            int v = (int)h;
            for (int i = 0; i < Bits; i++) if ((v & (1 << i)) != 0) return i;
            return 0;
        }

        /// <summary>한 칸의 서식지(과수원 · 밭 · 물가 …). 덤불의 겉모습 · 채집법에 씁니다.</summary>
        public static ForageHabitat HabitatAt(BbangWorldData data, Vector2Int c) {
            switch (data.RegionAt(c)) {
                case WorldRegion.Volcano: return ForageHabitat.화산;
                case WorldRegion.Jungle: return Near(data, c, b => b == Biome.Bog || b == Biome.Swamp) ? ForageHabitat.늪 : ForageHabitat.정글;
                case WorldRegion.Frost: return ForageHabitat.설원;
                case WorldRegion.Crystal: return ForageHabitat.수정;
            }
            if (Near(data, c, b => b == Biome.Water)) return ForageHabitat.물가;
            return data.At(c) switch {
                Biome.Orchard => ForageHabitat.과수원,
                Biome.Farm or Biome.FarmPath => ForageHabitat.밭,
                Biome.Flowers => ForageHabitat.꽃밭,
                Biome.Forest => ForageHabitat.숲,
                _ => ForageHabitat.들판
            };
        }

        private static bool Near(BbangWorldData data, Vector2Int c, System.Func<Biome, bool> match) {
            for (int oy = -2; oy <= 2; oy++)
            for (int ox = -2; ox <= 2; ox++)
                if (match(data.At(c.x + ox, c.y + oy))) return true;
            return false;
        }

        /// <summary>구역마다 서식지 비율 · 무게중심을 잽니다(두 칸 간격 표본).</summary>
        private void Survey() {
            var sums = new Vector2[Zones.Count];
            for (int y = 0; y < _data.Size; y += 2)
            for (int x = 0; x < _data.Size; x += 2) {
                int wx = _data.Center.x - _data.Half + x, wy = _data.Center.y - _data.Half + y;
                if (!_data.IsOpen(wx, wy)) continue;
                var zone = Zones[_zoneOf[y * _data.Size + x]];
                zone.Cells++;
                sums[zone.Id] += new Vector2(wx, wy);
                zone.Share[BitIndex(HabitatAt(_data, new Vector2Int(wx, wy)))]++;
            }
            foreach (var z in Zones) {
                z.Centroid = z.Cells > 0 ? sums[z.Id] / z.Cells : (Vector2)z.Seed;
                if (z.Cells > 0) for (int i = 0; i < Bits; i++) z.Share[i] /= z.Cells;
                int top = 0;
                for (int i = 1; i < Bits; i++) if (z.Share[i] > z.Share[top]) top = i;
                z.Habitat = z.Cells > 0 ? (ForageHabitat)(1 << top) : FirstHabitat(BbangRegions.Habitats(z.Region));
            }
        }

        /// <summary>밭에서 캐는 게 아니라 손질해서 얻는 식료품(밀가루 123 · 치즈 124).</summary>
        private static bool Processed(ItemSO item) => item.itemID == 123 || item.itemID == 124;

        private static ForageHabitat FirstHabitat(ForageHabitat mask) => (ForageHabitat)(1 << BitIndex(mask));

        /// <summary>이 재료가 이 구역에서 자랄 만한 정도(0 ~ 1): 재료 서식지가 구역 땅에서 차지하는 비율.</summary>
        private static float Fit(ItemSO item, Zone z) {
            float best = 0f;
            for (int i = 0; i < Bits; i++)
                if (((int)item.habitat & (1 << i)) != 0) best = Mathf.Max(best, z.Share[i]);
            return best;
        }

        // ── 특산품 정하기 ───────────────────────────────────────────
        private void AssignItems(WorldRegion region, List<ItemSO> allItems) {
            var mask = BbangRegions.Habitats(region);
            var pool = allItems.Where(i => (i.habitat & mask) != 0)
                .OrderBy(BbangForage.Rarity01).ThenByDescending(i => i.forageWeight).ThenBy(i => i.itemID).ToList();
            // 쓸 만한 땅(열린 칸)이 있는 구역만, 식당에서 가까운 순서로.
            var zones = Zones.Where(z => z.Region == region && z.Cells > 0)
                .OrderBy(z => (z.Centroid - (Vector2)_data.Center).sqrMagnitude).ToList();
            if (pool.Count == 0 || zones.Count == 0) return;
            for (int i = 0; i < zones.Count; i++) zones[i].Distance01 = zones.Count > 1 ? i / (zones.Count - 1f) : 0f;
            var rank = new Dictionary<ItemSO, float>();
            for (int i = 0; i < pool.Count; i++) rank[pool[i]] = pool.Count > 1 ? i / (pool.Count - 1f) : 0f;
            var uses = pool.ToDictionary(i => i, _ => 0);
            float Score(ItemSO item, Zone z) {
                float fit = Fit(item, z);
                return Mathf.Abs(rank[item] - z.Distance01) * 2f + uses[item] * .9f - fit * 1.6f + (fit < .04f ? 1.2f : 0f);
            }
            // 밀가루 · 치즈 같은 손질한 식료품은 구역 이름(주 특산품)이 되지 않고 부 특산품으로만 나옵니다.
            var mains = pool.Where(i => !Processed(i)).ToList();
            if (mains.Count == 0) mains = pool;
            foreach (var z in zones) {
                z.Main = mains.OrderBy(i => Score(i, z)).ThenBy(i => i.itemID).First();
                uses[z.Main]++;
                if (pool.Count > 1) {
                    z.Second = pool.Where(i => i != z.Main).OrderBy(i => Score(i, z) - Fit(i, z) * .8f).ThenBy(i => i.itemID).First();
                    uses[z.Second]++;
                }
            }
            // 한 번도 자리를 못 받은 재료: 가장 잘 맞는 구역의 부 특산품을 대신 맡습니다(그 부 특산품이 다른 데서도 나올 때만).
            foreach (var item in pool.Where(i => uses[i] == 0).ToList()) {
                var host = zones.Where(z => z.Second != null && uses[z.Second] > 1)
                    .OrderBy(z => Mathf.Abs(rank[item] - z.Distance01) - Fit(item, z) * 4f + (Fit(item, z) < .04f ? 3f : 0f)).FirstOrDefault();
                if (host == null) continue;
                uses[host.Second]--;
                host.Second = item;
                uses[item]++;
            }
            // 열린 땅이 거의 없는 자투리 구역은 가장 가까운 구역의 특산품을 이어받습니다.
            foreach (var z in Zones.Where(z => z.Region == region && z.Main == null))
                z.Host = zones.OrderBy(o => (o.Centroid - (Vector2)z.Seed).sqrMagnitude).First();
        }

        // ── 이름 ────────────────────────────────────────────────────
        private static string[] Nouns(ForageHabitat habitat) => habitat switch {
            ForageHabitat.들판 => new[] { "들판", "풀밭", "벌판" },
            ForageHabitat.꽃밭 => new[] { "꽃밭", "언덕", "꽃길" },
            ForageHabitat.과수원 => new[] { "과수원", "나무숲", "과원" },
            ForageHabitat.밭 => new[] { "밭", "텃밭", "이랑" },
            ForageHabitat.숲 => new[] { "숲", "덤불숲", "숲길" },
            ForageHabitat.물가 => new[] { "물가", "개울", "호숫가" },
            ForageHabitat.화산 => new[] { "비탈", "잿더미", "분화구" },
            ForageHabitat.정글 => new[] { "밀림", "수풀", "덩굴숲" },
            ForageHabitat.늪 => new[] { "늪", "수렁", "진흙탕" },
            ForageHabitat.설원 => new[] { "눈밭", "빙원", "눈언덕" },
            ForageHabitat.수정 => new[] { "골짜기", "동굴", "협곡" },
            _ => new[] { "들판" }
        };

        private static readonly string[] Compass = { "동", "북동", "북", "북서", "서", "남서", "남", "남동" };

        /// <summary>주 특산품이 이 구역에서 자라는 서식지(재료 서식지 중 구역 땅을 가장 많이 차지하는 것).</summary>
        public static ForageHabitat HabitatFor(ItemSO item, Zone z) {
            if (item == null) return z.Habitat;
            int best = -1;
            for (int i = 0; i < Bits; i++)
                if (((int)item.habitat & (1 << i)) != 0 && ((int)BbangRegions.Habitats(z.Region) & (1 << i)) != 0
                    && (best < 0 || z.Share[i] > z.Share[best])) best = i;
            return best >= 0 ? (ForageHabitat)(1 << best) : z.Habitat;
        }

        private void Name(System.Func<Vector2Int, Vector2> toScreen) {
            var used = new HashSet<string>();
            Vector2 home = toScreen != null ? toScreen(_data.Center) : (Vector2)_data.Center;
            foreach (var z in Zones.Where(z => z.Host == null).OrderBy(z => z.Region).ThenBy(z => z.Distance01)) {
                var at = new Vector2Int(Mathf.RoundToInt(z.Centroid.x), Mathf.RoundToInt(z.Centroid.y));
                Vector2 d = (toScreen != null ? toScreen(at) : (Vector2)at) - home;
                int octant = Mathf.RoundToInt(Mathf.Atan2(d.y, d.x) / (Mathf.PI / 4f));
                z.Direction = Compass[((octant % 8) + 8) % 8];
                if (z.Main == null) { z.Name = BbangRegions.Title(z.Region); continue; }
                string item = z.Main.DisplayName;
                var nouns = Nouns(HabitatFor(z.Main, z))
                    .Where(n => !item.Contains(n) && !(n.StartsWith("꽃") && item.Contains("꽃")) && !(n.StartsWith("눈") && item.StartsWith("눈"))).ToList();
                if (nouns.Count == 0) nouns.Add("터");
                // 같은 재료 구역이 여럿이면 이름을 바꿔 가며 붙입니다(사과 과수원 → 사과 나무숲 → 북쪽 사과 과수원 …). 숫자는 붙이지 않아요.
                string name = null;
                foreach (var candidate in nouns.Select(n => item + " " + n).Concat(nouns.Select(n => z.Direction + "쪽 " + item + " " + n)))
                    if (used.Add(candidate)) { name = candidate; break; }
                name ??= z.Direction + "쪽 " + item + " " + nouns[0];
                z.Name = name;
            }
        }

        // ── 조회 ────────────────────────────────────────────────────
        public Zone At(Vector2Int cell) {
            if (!_data.Contains(cell) || Zones.Count == 0) return null;
            int x = cell.x - _data.Center.x + _data.Half, y = cell.y - _data.Center.y + _data.Half;
            var z = Zones[_zoneOf[y * _data.Size + x]];
            return z.Host ?? z;
        }

        /// <summary>이 칸의 구역 특산품 중 하나(주 65% · 부 35%, 탐스러운 덤불은 반반).</summary>
        public ItemSO Roll(Vector2Int cell, System.Random rng, bool rich = false, ForageHabitat prefer = ForageHabitat.None) {
            var z = At(cell);
            if (z == null || z.Main == null) return null;
            if (z.Second == null) return z.Main;
            // 장소가 원하는 서식지(고목 → 열매)가 있으면 그쪽 특산품을 먼저.
            if (prefer != ForageHabitat.None) {
                bool m = (z.Main.habitat & prefer) != 0, s = (z.Second.habitat & prefer) != 0;
                if (m != s) return m ? z.Main : z.Second;
            }
            return rng.NextDouble() < (rich ? .5 : .65) ? z.Main : z.Second;
        }

        /// <summary>이 재료가 특산품인 구역(가까운 순).</summary>
        public IEnumerable<Zone> ZonesWith(ItemSO item) =>
            Zones.Where(z => z.Host == null && z.Has(item)).OrderBy(z => z.Region).ThenBy(z => z.Distance01).ThenBy(z => z.Main == item ? 0 : 1);

        public IEnumerable<ItemSO> Specialties(System.Func<Zone, bool> filter) =>
            Zones.Where(z => z.Host == null && (filter == null || filter(z))).SelectMany(z => new[] { z.Main, z.Second }).Where(i => i != null).Distinct();
    }
}
