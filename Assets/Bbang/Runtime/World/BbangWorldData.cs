using System.Collections.Generic;
using UnityEngine;

namespace Bbang.World {
    public enum Biome : byte {
        Plaza, Meadow, Flowers, Orchard, Farm, FarmPath, Forest, Water, Road, Border,
        // 6차: 바깥 판타지 지역
        Ash, Lava, Basalt, Jungle, Swamp, Bog, Snow, Ice, Crystal
    }

    public enum LandmarkKind { TaxiStop, OldTree, Cairn, Well, Scarecrow, Camp, Ruins, Pond }

    public sealed class Landmark {
        public int Id;
        public string Name;
        public LandmarkKind Kind;
        public Vector2Int Cell;
        public int Reward;
    }

    public enum Decor : byte { None, Tree, FruitTree, DeadTree, Rock, Tuft, Flower, Prop, Fence, Palm, SnowPine, Charred, Crystal, Fern, Vent, IceRock }

    /// <summary>
    /// 캠페인 시드로 결정되는 낮 지도. 씬/Unity 오브젝트와 무관한 순수 데이터라서
    /// 같은 시드면 언제나 같은 지도가 나옵니다(안개 저장과 호환).
    /// </summary>
    public sealed class BbangWorldData {
        public readonly int Seed, Half, Size;
        public readonly Vector2Int Center;
        public readonly Biome[] Biomes;
        public readonly byte[] Variant;
        /// <summary>타일 변주용 저주파 값(0~255). 이웃 셀끼리 비슷해 덩어리로 묶입니다.</summary>
        public readonly byte[] Patch;
        public readonly Decor[] Decors;
        /// <summary>칸마다 속한 큰 지역(WorldRegion).</summary>
        public readonly byte[] Regions;
        /// <summary>칸마다 바닥 재질(꼭짓점 섞기의 재료).</summary>
        public readonly GroundKind[] Kinds;
        /// <summary>장식별 추가 정보: 나무 = 수종(0 침엽 · 1 활엽), 소품 = PropNames 번호, 울타리 = 1이면 ↖ 방향.</summary>
        public readonly byte[] Style;
        /// <summary>바닥 타일(Forest Isometric Pack 슬라이스 번호). 풀 · 흙 경계는 모서리 자동 타일로 부드럽게 이어집니다.</summary>
        public readonly byte[] Ground;
        /// <summary>1:1 마름모 바닥 타일 번호(BbangWorldPalette.GroundNames 순서).</summary>
        public readonly byte[] Flat;
        public readonly List<Landmark> Landmarks = new();

        /// <summary>손으로 그린 소품(Assets/Bbang/Art/World/Props). 번호가 Style에 저장됩니다.</summary>
        public static readonly string[] PropNames = {
            "stump", "log", "fence", "haystack", "cart", "bench", "mushrooms", "flowers", "flowers2", "reeds",
            "lamppost", "signpost", "barrel", "crate", "campfire", "well", "tent", "scarecrow", "woodpile"
        };
        public static byte PropId(string name) => (byte)System.Array.IndexOf(PropNames, name);
        /// <summary>밟고 지나갈 수 있는 작은 소품(꽃 · 버섯 · 갈대).</summary>
        public static bool IsSoftProp(byte id) => id == PropId("flowers") || id == PropId("flowers2") || id == PropId("mushrooms") || id == PropId("reeds");
        public readonly List<Vector2Int> RoadNodes = new();

        public BbangWorldData(int seed, int half, Vector2Int center) {
            Seed = seed;
            Half = half;
            Size = half * 2;
            Center = center;
            Biomes = new Biome[Size * Size];
            Variant = new byte[Size * Size];
            Patch = new byte[Size * Size];
            Decors = new Decor[Size * Size];
            Regions = new byte[Size * Size];
            Kinds = new GroundKind[Size * Size];
            Style = new byte[Size * Size];
            Ground = new byte[Size * Size];
            Flat = new byte[Size * Size];
            Generate();
        }

        public int Index(int x, int y) => (y - Center.y + Half) * Size + (x - Center.x + Half);
        public bool Contains(int x, int y) => x - Center.x >= -Half && x - Center.x < Half && y - Center.y >= -Half && y - Center.y < Half;
        public bool Contains(Vector2Int c) => Contains(c.x, c.y);
        public Biome At(int x, int y) => Contains(x, y) ? Biomes[Index(x, y)] : Biome.Border;
        public Biome At(Vector2Int c) => At(c.x, c.y);
        public WorldRegion RegionAt(int x, int y) => Contains(x, y) ? (WorldRegion)Regions[Index(x, y)] : WorldRegion.Village;
        public WorldRegion RegionAt(Vector2Int c) => RegionAt(c.x, c.y);
        public GroundKind KindAt(int x, int y) {
            if (Contains(x, y)) return Kinds[Index(x, y)];
            int cx = Mathf.Clamp(x, Center.x - Half, Center.x + Half - 1), cy = Mathf.Clamp(y, Center.y - Half, Center.y + Half - 1);
            return Kinds[Index(cx, cy)];
        }
        public static bool Blocks(Biome b) => b == Biome.Water || b == Biome.Border || b == Biome.Lava || b == Biome.Bog;
        public Decor DecorAt(int x, int y) => Contains(x, y) ? Decors[Index(x, y)] : Decor.Tree;
        public byte VariantAt(int x, int y) => Contains(x, y) ? Variant[Index(x, y)] : (byte)0;

        /// <summary>플레이어가 걸어갈 수 있고 물건을 둘 수 있는 셀.</summary>
        public bool IsOpen(int x, int y) {
            var b = At(x, y);
            if (Blocks(b)) return false;
            var d = DecorAt(x, y);
            return d == Decor.None || d == Decor.Tuft || d == Decor.Flower || d == Decor.Fern || d == Decor.Vent
                   || d == Decor.Prop && IsSoftProp(Style[Index(x, y)]);
        }

        public int EdgeDistance(int x, int y) => Half - Mathf.Max(Mathf.Abs(x - Center.x), Mathf.Abs(y - Center.y));

        private float Noise(float x, float y, float scale, int salt, int octaves = 3) {
            float ox = (Seed % 9973) * .173f + salt * 31.7f, oy = (Seed % 7919) * .219f + salt * 17.3f;
            float sum = 0f, amp = 1f, norm = 0f, freq = scale;
            for (int i = 0; i < octaves; i++) {
                sum += Mathf.PerlinNoise(x * freq + ox, y * freq + oy) * amp;
                norm += amp;
                amp *= .5f;
                freq *= 2.03f;
            }
            return sum / norm;
        }

        private float Rand(int x, int y, int salt) => BbangRunState.Hash(Seed + salt * 7919, x, y) / (float)int.MaxValue;

        /// <summary>마을 숲(안쪽)의 반지름. 이 바깥은 네 방향의 판타지 지역입니다.</summary>
        public float InnerRadius => Mathf.Min(Half * .5f, 96f);

        private void Generate() {
            int n = Size * Size;
            var feature = new float[n];
            var moisture = new float[n];
            var detail = new float[n];
            var distance = new float[n];
            var edges = new int[n];
            var depth = new float[n];   // 지역 경계에서 안쪽으로 얼마나 들어왔는지(칸)
            float spin = (Seed % 360) * Mathf.Deg2Rad;
            for (int ly = 0; ly < Size; ly++)
            for (int lx = 0; lx < Size; lx++) {
                int x = lx - Half + Center.x, y = ly - Half + Center.y;
                int dx = x - Center.x, dy = y - Center.y;
                int i = ly * Size + lx;
                distance[i] = Mathf.Sqrt(dx * dx + dy * dy);
                edges[i] = Half - Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                feature[i] = Noise(x, y, .028f, 1);
                moisture[i] = Noise(x, y, .022f, 2);
                detail[i] = Noise(x, y, .09f, 3, 2);
                Variant[i] = (byte)(BbangRunState.Hash(Seed, x, y) & 0xFF);
                // 지역: 마을 숲(안쪽 원) + 바깥 네 부채꼴. 경계는 잡음으로 구불구불하게.
                float ring = InnerRadius + (Noise(x, y, .02f, 21) - .5f) * 34f;
                if (distance[i] < ring) { Regions[i] = (byte)WorldRegion.Village; depth[i] = ring - distance[i]; }
                else {
                    float angle = Mathf.Atan2(dy, dx) + spin + (Noise(x, y, .012f, 22) - .5f) * 1.1f;
                    int sector = Mathf.FloorToInt(Mathf.Repeat(angle, Mathf.PI * 2f) / (Mathf.PI * .5f)) & 3;
                    Regions[i] = (byte)BbangRegions.Outer[sector];
                    depth[i] = distance[i] - ring;
                }
            }
            // 부채꼴 사이 경계에서의 깊이도 반영합니다(이웃 지역과 너무 가까운 곳엔 위험 지형을 두지 않게).
            foreach (var outer in BbangRegions.Outer) {
                byte code = (byte)outer;
                var same = BoxAverage(i => Regions[i] == code ? 1f : 0f, 4);
                for (int i = 0; i < n; i++)
                    if (Regions[i] == code) depth[i] = Mathf.Min(depth[i], Mathf.Max(0f, same[i] - .5f) * 24f);
            }
            // 마을 숲: 노이즈 분포와 상관없이 지형 비율이 일정하도록 분위수로 경계를 정합니다(마을 칸만으로).
            var village = new List<int>(n / 3);
            for (int i = 0; i < n; i++) if (Regions[i] == (byte)WorldRegion.Village) village.Add(i);
            float fMin = float.MaxValue, fMax = float.MinValue;
            foreach (int i in village) { fMin = Mathf.Min(fMin, feature[i]); fMax = Mathf.Max(fMax, feature[i]); }
            float range = Mathf.Max(.0001f, fMax - fMin);
            var vf = new float[village.Count];
            var vm = new float[village.Count];
            var vd = new float[village.Count];
            for (int k = 0; k < village.Count; k++) {
                int i = village[k];
                float wild = Mathf.Clamp01((distance[i] - 14f) / 40f);
                // 마을 가장자리(지역 경계)는 숲이 둘러쌉니다.
                float rim = Mathf.Clamp01((12f - depth[i]) / 12f);
                feature[i] = (feature[i] - fMin) / range + rim * .5f - (1f - wild) * .3f;
                vf[k] = feature[i]; vm[k] = moisture[i]; vd[k] = detail[i];
            }
            float waterT = Quantile(vm, .91f);
            float forestT = Quantile(vf, .76f);
            float farmF = Quantile(vf, .2f);
            float farmM = Quantile(vm, .6f);
            float orchardT = Quantile(vm, .72f);
            float flowerT = Quantile(vd, .86f);
            // 바깥 지역은 지역마다 자기 분위수를 씁니다.
            float Q(WorldRegion region, float[] values, float p) {
                var list = new List<float>();
                for (int i = 0; i < n; i += 3) if (Regions[i] == (byte)region) list.Add(values[i]);
                return list.Count == 0 ? 1f : Quantile(list.ToArray(), p);
            }
            float lavaT = Q(WorldRegion.Volcano, moisture, .86f), basaltT = Q(WorldRegion.Volcano, feature, .62f);
            float swampT = Q(WorldRegion.Jungle, moisture, .58f), bogT = Q(WorldRegion.Jungle, moisture, .84f);
            float iceT = Q(WorldRegion.Frost, moisture, .82f), frostWoodT = Q(WorldRegion.Frost, feature, .7f);
            float pondT = Q(WorldRegion.Crystal, moisture, .9f), shardT = Q(WorldRegion.Crystal, feature, .7f);
            for (int ly = 0; ly < Size; ly++)
            for (int lx = 0; lx < Size; lx++) {
                int x = lx - Half + Center.x, y = ly - Half + Center.y;
                int i = ly * Size + lx;
                float dist = distance[i];
                var region = (WorldRegion)Regions[i];
                Biome biome;
                bool deep = depth[i] > 9f;   // 지역 경계 가까이엔 막힌 지형(용암 · 늪 · 물)을 두지 않습니다.
                if (edges[i] < 5) biome = Biome.Border;
                else if (region == WorldRegion.Village) {
                    if (dist < 7.5f) biome = Biome.Plaza;
                    else if (moisture[i] > waterT && dist > 18f && deep) biome = Biome.Water;
                    else if (feature[i] > forestT) biome = Biome.Forest;
                    else if (feature[i] < farmF && moisture[i] < farmM && dist > 10f) biome = Biome.Farm;
                    else if (moisture[i] > orchardT) biome = Biome.Orchard;
                    else if (detail[i] > flowerT) biome = Biome.Flowers;
                    else biome = Biome.Meadow;
                }
                else if (region == WorldRegion.Volcano)
                    biome = moisture[i] > lavaT && deep ? Biome.Lava : feature[i] > basaltT ? Biome.Basalt : Biome.Ash;
                else if (region == WorldRegion.Jungle)
                    biome = moisture[i] > bogT && deep ? Biome.Bog : moisture[i] > swampT ? Biome.Swamp : Biome.Jungle;
                else if (region == WorldRegion.Frost)
                    biome = moisture[i] > iceT ? Biome.Ice : Biome.Snow;
                else
                    biome = moisture[i] > pondT && deep ? Biome.Water : Biome.Crystal;
                Biomes[i] = biome;
                // 타일 변주는 셀마다 제각각이 아니라 큰 덩어리로 묶이도록 저주파 노이즈를 씁니다.
                Patch[i] = (byte)(Mathf.Clamp01(Noise(x, y, .11f, 4, 2) * 1.35f - .18f) * 255f);
            }
            _frostWood = frostWoodT;
            _shard = shardT;
            _feature = feature;
            SmoothBiomes(2);
            // 밭은 반듯한 고랑(격자)으로 나눕니다.
            for (int ly = 0; ly < Size; ly++)
            for (int lx = 0; lx < Size; lx++) {
                int i = ly * Size + lx;
                int x = lx - Half + Center.x, y = ly - Half + Center.y;
                if (Biomes[i] == Biome.Farm && (Mod(x, 7) == 0 || Mod(y, 6) == 0)) Biomes[i] = Biome.FarmPath;
            }
            PlaceLandmarks();
            CarveRoads();
            ComputeKinds();
            PlaceDecor();
            _feature = null;
        }

        private float _frostWood, _shard;
        private float[] _feature;

        /// <summary>외딴 한두 칸짜리 지형을 이웃 다수결로 정리해 경계를 매끈하게 만듭니다.</summary>
        private void SmoothBiomes(int passes) {
            var next = new Biome[Biomes.Length];
            var counts = new int[32];
            for (int pass = 0; pass < passes; pass++) {
                System.Array.Copy(Biomes, next, Biomes.Length);
                for (int ly = 1; ly < Size - 1; ly++)
                for (int lx = 1; lx < Size - 1; lx++) {
                    int i = ly * Size + lx;
                    var self = Biomes[i];
                    if (self == Biome.Border || self == Biome.Plaza) continue;
                    System.Array.Clear(counts, 0, counts.Length);
                    for (int oy = -1; oy <= 1; oy++)
                    for (int ox = -1; ox <= 1; ox++) {
                        int j = i + oy * Size + ox;
                        var b = Biomes[j];
                        // 다른 지역의 지형으로는 번지지 않습니다.
                        if (b == Biome.Border || b == Biome.Plaza || Regions[j] != Regions[i]) continue;
                        counts[(int)b]++;
                    }
                    int best = (int)self;
                    for (int b = 0; b < counts.Length; b++) if (counts[b] > counts[best]) best = b;
                    if (counts[(int)self] <= 3 && counts[best] >= 5) next[i] = (Biome)best;
                }
                System.Array.Copy(next, Biomes, Biomes.Length);
            }
        }

        private static float Quantile(float[] values, float p) {
            var copy = (float[])values.Clone();
            System.Array.Sort(copy);
            return copy[Mathf.Clamp((int)(p * (copy.Length - 1)), 0, copy.Length - 1)];
        }

        private static int Mod(int v, int m) => ((v % m) + m) % m;

        private static readonly string[] Adjectives = { "속삭이는", "잊혀진", "기울어진", "오래된", "졸린", "수상한", "쓸쓸한", "하얀", "검은", "작은", "커다란", "조용한" };
        private static readonly string[] VolcanoWords = { "그을린", "뜨거운", "잿빛", "불씨의", "타오르는" };
        private static readonly string[] JungleWords = { "이끼 낀", "우거진", "축축한", "덩굴 감긴", "안개 속" };
        private static readonly string[] FrostWords = { "얼어붙은", "하얀", "서리 앉은", "고요한", "눈 덮인" };
        private static readonly string[] CrystalWords = { "빛나는", "노래하는", "투명한", "반짝이는", "깨진" };

        /// <summary>지역마다 바탕이 되는 지형(장소 주변 비우기 등에 씁니다).</summary>
        public static Biome BaseBiome(WorldRegion region) => region switch {
            WorldRegion.Volcano => Biome.Ash,
            WorldRegion.Jungle => Biome.Jungle,
            WorldRegion.Frost => Biome.Snow,
            WorldRegion.Crystal => Biome.Crystal,
            _ => Biome.Meadow
        };

        private void PlaceLandmarks() {
            var rng = new System.Random(Seed * 13 + 5);
            int attempts = 0;
            // 넓어진 지도: 약 36칸 간격으로 장소를 흩어 둡니다(바깥 지역에도 고루).
            int wanted = Mathf.RoundToInt(13f * (Half * Half) / (132f * 132f));
            while (Landmarks.Count < wanted && attempts++ < 12000) {
                int x = Center.x + rng.Next(-Half + 14, Half - 14);
                int y = Center.y + rng.Next(-Half + 14, Half - 14);
                var cell = new Vector2Int(x, y);
                if ((cell - Center).magnitude < 26f) continue;
                var biome = At(x, y);
                if (Blocks(biome)) continue;
                bool crowded = false;
                foreach (var other in Landmarks)
                    if ((other.Cell - cell).magnitude < 36f) { crowded = true; break; }
                if (crowded) continue;
                Landmarks.Add(new Landmark { Id = Landmarks.Count, Cell = cell });
            }
            // 가장 먼 곳부터 택시 정류장(귀가 지름길) 3개를 둡니다.
            Landmarks.Sort((a, b) => (b.Cell - Center).sqrMagnitude.CompareTo((a.Cell - Center).sqrMagnitude));
            for (int i = 0; i < Landmarks.Count; i++) {
                var mark = Landmarks[i];
                mark.Id = i;
                var biome = At(mark.Cell);
                var region = RegionAt(mark.Cell);
                if (i % 4 == 0 && i < 24) mark.Kind = LandmarkKind.TaxiStop;
                else if (region != WorldRegion.Village) mark.Kind = region switch {
                    WorldRegion.Volcano => i % 2 == 0 ? LandmarkKind.Cairn : LandmarkKind.Ruins,
                    WorldRegion.Jungle => i % 3 == 0 ? LandmarkKind.OldTree : i % 3 == 1 ? LandmarkKind.Ruins : LandmarkKind.Camp,
                    WorldRegion.Frost => i % 2 == 0 ? LandmarkKind.Camp : LandmarkKind.Well,
                    _ => i % 2 == 0 ? LandmarkKind.Ruins : LandmarkKind.Cairn
                };
                else mark.Kind = biome switch {
                    Biome.Forest => i % 2 == 0 ? LandmarkKind.OldTree : LandmarkKind.Ruins,
                    Biome.Farm or Biome.FarmPath => LandmarkKind.Scarecrow,
                    Biome.Orchard => i % 2 == 0 ? LandmarkKind.Well : LandmarkKind.Camp,
                    _ => i % 3 == 0 ? LandmarkKind.Cairn : i % 3 == 1 ? LandmarkKind.Camp : LandmarkKind.Well
                };
                string noun = mark.Kind switch {
                    LandmarkKind.TaxiStop => "정류장",
                    LandmarkKind.OldTree => "고목",
                    LandmarkKind.Cairn => "돌무덤",
                    LandmarkKind.Well => "우물",
                    LandmarkKind.Scarecrow => "허수아비",
                    LandmarkKind.Camp => "야영지",
                    LandmarkKind.Ruins => "폐허",
                    _ => "연못"
                };
                var words = region switch {
                    WorldRegion.Volcano => VolcanoWords, WorldRegion.Jungle => JungleWords,
                    WorldRegion.Frost => FrostWords, WorldRegion.Crystal => CrystalWords, _ => Adjectives
                };
                mark.Name = words[(Seed + i * 5) % words.Length] + " " + noun;
                mark.Reward = 30 + (int)((mark.Cell - Center).magnitude * .8f);
                // 랜드마크 주변은 조금 비워 둡니다.
                for (int oy = -3; oy <= 3; oy++)
                for (int ox = -3; ox <= 3; ox++) {
                    int cx = mark.Cell.x + ox, cy = mark.Cell.y + oy;
                    if (!Contains(cx, cy) || ox * ox + oy * oy > 10) continue;
                    int idx = Index(cx, cy);
                    if (Biomes[idx] != Biome.Border) Biomes[idx] = BaseBiome((WorldRegion)Regions[idx]);
                }
            }
        }

        private void CarveRoads() {
            var nodes = new List<Vector2Int> { Center };
            foreach (var mark in Landmarks) nodes.Add(mark.Cell);
            RoadNodes.AddRange(nodes);
            // 식당에서 각 랜드마크로, 그리고 각 랜드마크에서 가장 가까운 이웃으로 길을 냅니다.
            var edges = new HashSet<(int, int)>();
            for (int i = 1; i < nodes.Count; i++) {
                int nearest = 0;
                float best = (nodes[i] - Center).sqrMagnitude * .55f;
                for (int j = 1; j < nodes.Count; j++) {
                    if (j == i) continue;
                    float d = (nodes[i] - nodes[j]).sqrMagnitude;
                    if (d < best && (nodes[j] - Center).sqrMagnitude < (nodes[i] - Center).sqrMagnitude) { best = d; nearest = j; }
                }
                edges.Add((Mathf.Min(i, nearest), Mathf.Max(i, nearest)));
            }
            foreach (var (a, b) in edges) Carve(nodes[a], nodes[b], a * 31 + b);
        }

        private void Carve(Vector2Int from, Vector2Int to, int salt) {
            Vector2 a = from, b = to;
            Vector2 dir = b - a;
            float length = dir.magnitude;
            if (length < 1f) return;
            Vector2 normal = new Vector2(-dir.y, dir.x) / length;
            int steps = Mathf.CeilToInt(length * 1.5f);
            float amp = Mathf.Min(10f, length * .12f);
            for (int s = 0; s <= steps; s++) {
                float t = s / (float)steps;
                float wobble = (Noise(t * 6f, salt * .37f, 1f, 7 + salt % 5, 2) - .5f) * 2f * amp * Mathf.Sin(Mathf.PI * t);
                Vector2 p = Vector2.Lerp(a, b, t) + normal * wobble;
                int px = Mathf.RoundToInt(p.x), py = Mathf.RoundToInt(p.y);
                for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++) {
                    if (Mathf.Abs(ox) + Mathf.Abs(oy) > 1) continue;
                    int cx = px + ox, cy = py + oy;
                    if (!Contains(cx, cy)) continue;
                    int idx = Index(cx, cy);
                    if (Biomes[idx] == Biome.Border || Biomes[idx] == Biome.Plaza) continue;
                    Biomes[idx] = Biome.Road;
                }
            }
        }

        // ── 바닥 재질: 칸마다 하나. 경계는 BbangGroundTiles가 꼭짓점끼리 섞어 자연스럽게 그립니다. ───────────
        public static GroundKind KindOf(Biome biome, WorldRegion region) => biome switch {
            Biome.Plaza => GroundKind.Plaza,
            Biome.Meadow => GroundKind.Meadow,
            Biome.Flowers => GroundKind.Flowers,
            Biome.Orchard => GroundKind.Orchard,
            Biome.Farm => GroundKind.Farm,
            Biome.FarmPath or Biome.Road => GroundKind.Dirt,
            Biome.Forest => GroundKind.Forest,
            Biome.Water => GroundKind.Water,
            Biome.Ash => GroundKind.Ash,
            Biome.Lava => GroundKind.Lava,
            Biome.Basalt => GroundKind.Basalt,
            Biome.Jungle => GroundKind.Jungle,
            Biome.Swamp => GroundKind.Swamp,
            Biome.Bog => GroundKind.Bog,
            Biome.Snow => GroundKind.Snow,
            Biome.Ice => GroundKind.Ice,
            Biome.Crystal => GroundKind.Crystal,
            _ => region switch {
                WorldRegion.Volcano => GroundKind.Basalt,
                WorldRegion.Jungle => GroundKind.Jungle,
                WorldRegion.Frost => GroundKind.Snow,
                WorldRegion.Crystal => GroundKind.Crystal,
                _ => GroundKind.Forest
            }
        };

        private void ComputeKinds() {
            for (int i = 0; i < Kinds.Length; i++) Kinds[i] = KindOf(Biomes[i], (WorldRegion)Regions[i]);
        }

        // ── 장식: 숲 밀도장 · 수종 무리 · 빈터 · 가장자리 덤불 · 손으로 만든 조각 ─────────────
        private float[] _forestness;
        private bool[] _treeAt;

        private void PlaceDecor() {
            int n = Size * Size;
            // 숲 밀도(7x7 평균) — 숲 한가운데일수록 1
            _forestness = BoxAverage(i => Biomes[i] == Biome.Forest ? 1f : 0f, 3);
            _treeAt = new bool[n];
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            var rng = new System.Random(Seed * 7 + 3);
            for (int i = n - 1; i > 0; i--) { int k = rng.Next(i + 1); (order[i], order[k]) = (order[k], order[i]); }

            // 1) 나무: 숲 밀도 × 숲 무리 노이즈. 가까이 붙지 않게 최소 간격(빽빽한 곳일수록 좁게).
            foreach (int i in order) {
                int lx = i % Size, ly = i / Size;
                int x = lx - Half + Center.x, y = ly - Half + Center.y;
                var b = Biomes[i];
                if (Regions[i] != (byte)WorldRegion.Village) { PlaceRegionTree(i, lx, ly, x, y); continue; }
                if (b == Biome.Water || b == Biome.Road || b == Biome.Farm || b == Biome.FarmPath || b == Biome.Plaza || b == Biome.Orchard) continue;
                if (NearBiome(lx, ly, Biome.Road, 1) || NearBiome(lx, ly, Biome.Plaza, 2)) continue;
                float f = _forestness[i];
                float grove = Noise(x, y, .07f, 12);
                float density;
                if (b == Biome.Border) density = .9f;
                else if (b == Biome.Forest) {
                    density = f * (.35f + .65f * grove);
                    if (Noise(x, y, .09f, 14) > .72f) density *= .12f;   // 숲속 빈터
                }
                else density = grove > .82f ? .35f : 0f;                   // 들판의 외딴 나무 무리
                if (density <= .02f || Rand(x, y, 21) > density) continue;
                float minDist = 1.6f + (1f - Mathf.Min(1f, density)) * 2.4f;
                if (TreeNear(lx, ly, minDist)) continue;
                float species = Noise(x, y, .035f, 13);
                bool pine = species < .46f || species <= .56f && Rand(x, y, 22) < .5f;
                bool dead = b == Biome.Forest && f < .45f && Rand(x, y, 26) < .05f || NearBiome(lx, ly, Biome.Water, 2) && Rand(x, y, 27) < .12f;
                Decors[i] = dead ? Decor.DeadTree : Decor.Tree;
                // 수종(0 침엽 · 1 활엽) + 크기(숲 한가운데일수록 큼, 0~15)
                int size = Mathf.Clamp(Mathf.RoundToInt((f * .6f + Rand(x, y, 23) * .4f) * 15f), 0, 15);
                Style[i] = (byte)((pine ? 0 : 1) | size << 4);
                _treeAt[i] = true;
            }
            // 2) 과수원: 줄 맞춘 과일나무(조금씩 빠진 자리도)
            for (int ly = 0; ly < Size; ly++)
            for (int lx = 0; lx < Size; lx++) {
                int i = ly * Size + lx;
                int x = lx - Half + Center.x, y = ly - Half + Center.y;
                if (Biomes[i] != Biome.Orchard || Mod(x, 4) != 1 || Mod(y, 4) != 1 || Rand(x, y, 24) > .88f) continue;
                if (NearBiome(lx, ly, Biome.Road, 1)) continue;
                Decors[i] = Decor.FruitTree;
                _treeAt[i] = true;
            }
            // 3) 바위 무리 · 풀덤불(나무 밑과 숲 가장자리에 모여서) · 꽃
            for (int ly = 0; ly < Size; ly++)
            for (int lx = 0; lx < Size; lx++) {
                int i = ly * Size + lx;
                if (Decors[i] != Decor.None) continue;
                int x = lx - Half + Center.x, y = ly - Half + Center.y;
                var b = Biomes[i];
                if (Regions[i] != (byte)WorldRegion.Village) { PlaceRegionSmall(i, lx, ly, x, y); continue; }
                if (b == Biome.Water || b == Biome.Road || b == Biome.Plaza || b == Biome.Farm || b == Biome.FarmPath) continue;
                if (b == Biome.Border) { Decors[i] = Rand(x, y, 28) < .3f ? Decor.Rock : Decor.Tuft; continue; }
                float f = _forestness[i];
                float edge = f * (1f - f) * 4f;
                float detail = Noise(x, y, .09f, 3, 2);
                if (Noise(x, y, .12f, 15) > .8f && Rand(x, y, 30) < .35f) { Decors[i] = Decor.Rock; continue; }
                float p = .03f + edge * .22f + (TreeNear(lx, ly, 1.6f) ? .28f : 0f) + (detail - .5f) * .25f;
                if (b == Biome.Flowers) {
                    if (detail > .58f && Rand(x, y, 40) < .4f) { Decors[i] = Decor.Prop; Style[i] = PropId(Rand(x, y, 41) < .5f ? "flowers" : "flowers2"); }
                    continue;
                }
                if (Rand(x, y, 32) < p) Decors[i] = Decor.Tuft;
                else if ((b == Biome.Meadow || b == Biome.Orchard) && NearBiome(lx, ly, Biome.Road, 1) && Rand(x, y, 42) < .1f) {
                    Decors[i] = Decor.Prop; Style[i] = PropId("flowers");
                }
                else if (b == Biome.Forest && f > .6f && Rand(x, y, 43) < .015f) { Decors[i] = Decor.Prop; Style[i] = PropId("mushrooms"); }
            }
            // 4) 물가 갈대 · 밭 둘레 울타리(드나들 틈을 남김)
            for (int ly = 1; ly < Size - 1; ly++)
            for (int lx = 1; lx < Size - 1; lx++) {
                int i = ly * Size + lx;
                var b = Biomes[i];
                if (Regions[i] != (byte)WorldRegion.Village || Decors[i] != Decor.None) continue;
                if (b == Biome.Water || b == Biome.Road || b == Biome.Farm || b == Biome.FarmPath || b == Biome.Plaza || b == Biome.Border) continue;
                if (_treeAt[i]) continue;
                int x = lx - Half + Center.x, y = ly - Half + Center.y;
                bool water = Biomes[i - 1] == Biome.Water || Biomes[i + 1] == Biome.Water || Biomes[i - Size] == Biome.Water || Biomes[i + Size] == Biome.Water;
                bool farmSE = Biomes[i - Size] == Biome.Farm || Biomes[i - Size] == Biome.FarmPath;
                bool farmSW = Biomes[i - 1] == Biome.Farm || Biomes[i - 1] == Biome.FarmPath;
                if (water && Rand(x, y, 50) < .45f) { Decors[i] = Decor.Prop; Style[i] = PropId("reeds"); }
                else if (farmSE && Rand(x, y, 51) < .78f) { Decors[i] = Decor.Fence; Style[i] = 0; }
                else if (farmSW && Rand(x, y, 52) < .78f) { Decors[i] = Decor.Fence; Style[i] = 1; }
            }
            // 5) 손으로 만든 조각(마을 숲)
            PlaceStamps();
            // 랜드마크 · 식당 주변은 비웁니다.
            foreach (var mark in Landmarks) ClearDecor(mark.Cell, 3);
            ClearDecor(Center, 6);
            _forestness = null;
            _treeAt = null;
        }

        // ── 바깥 지역 장식 ───────────────────────────────────────────
        /// <summary>바깥 지역의 큰 장식: 화산 = 그을린 나무 · 바위, 정글 = 야자 · 큰 나무, 설원 = 눈 덮인 전나무, 수정 = 수정 기둥.</summary>
        private void PlaceRegionTree(int i, int lx, int ly, int x, int y) {
            var b = Biomes[i];
            if (Blocks(b) || b == Biome.Road || b == Biome.Plaza || b == Biome.Ice) return;
            if (NearBiome(lx, ly, Biome.Road, 1)) return;
            var region = (WorldRegion)Regions[i];
            float grove = Noise(x, y, .06f, 31 + (int)region);
            float density;
            Decor kind;
            switch (region) {
                case WorldRegion.Volcano:
                    density = b == Biome.Basalt ? .22f : grove > .62f ? .16f : .03f;
                    kind = Rand(x, y, 71) < .55f ? Decor.Charred : Decor.Rock;
                    break;
                case WorldRegion.Jungle:
                    density = b == Biome.Swamp ? .12f : .25f + grove * .45f;
                    kind = Rand(x, y, 72) < .55f ? Decor.Palm : Decor.Tree;
                    break;
                case WorldRegion.Frost:
                    density = _feature != null && _feature[i] > _frostWood ? .55f : grove > .7f ? .2f : .02f;
                    kind = Rand(x, y, 73) < .85f ? Decor.SnowPine : Decor.IceRock;
                    break;
                default:
                    density = _feature != null && _feature[i] > _shard ? .38f : .05f;
                    kind = Rand(x, y, 74) < .7f ? Decor.Crystal : Decor.Rock;
                    break;
            }
            if (b == Biome.Border) density = .85f;
            if (Rand(x, y, 21) > density) return;
            float minDist = kind == Decor.Rock || kind == Decor.IceRock ? 1.2f : 1.7f + (1f - density) * 1.8f;
            if (TreeNear(lx, ly, minDist)) return;
            Decors[i] = kind;
            int size = Mathf.Clamp(Mathf.RoundToInt(Rand(x, y, 23) * 15f), 0, 15);
            Style[i] = (byte)(size << 4 | (Rand(x, y, 24) < .5f ? 1 : 0));
            _treeAt[i] = true;
        }

        /// <summary>바깥 지역의 작은 장식: 풀 대신 고사리 · 김 오르는 틈 · 눈 덤불 · 수정 조각.</summary>
        private void PlaceRegionSmall(int i, int lx, int ly, int x, int y) {
            var b = Biomes[i];
            if (Blocks(b) || b == Biome.Road || b == Biome.Plaza) return;
            var region = (WorldRegion)Regions[i];
            float r = Rand(x, y, 32);
            switch (region) {
                case WorldRegion.Volcano:
                    if (NearBiome(lx, ly, Biome.Lava, 2) && r < .06f) Decors[i] = Decor.Vent;
                    else if (r < .05f) Decors[i] = Decor.Tuft;
                    break;
                case WorldRegion.Jungle:
                    if (r < (b == Biome.Swamp ? .1f : .2f)) Decors[i] = Decor.Fern;
                    else if (b == Biome.Swamp && r < .16f) { Decors[i] = Decor.Prop; Style[i] = PropId("reeds"); }
                    break;
                case WorldRegion.Frost:
                    if (b == Biome.Snow && r < .07f) Decors[i] = Decor.Tuft;
                    break;
                default:
                    if (r < .06f) Decors[i] = Decor.Tuft;
                    break;
            }
        }

        // ── 손으로 만든 조각(스탬프): 쉼터 · 벌목터 · 건초 마당 · 요정 버섯 고리 · 모닥불 자리 ─────────────
        private static readonly (string name, (int dx, int dy, string prop)[] parts)[] Stamps = {
            ("rest", new[] { (0, 0, "bench"), (1, 1, "lamppost"), (-1, 1, "flowers"), (1, -1, "flowers2"), (-1, -1, "stump") }),
            ("logging", new[] { (0, 0, "log"), (2, 1, "stump"), (1, 2, "stump"), (-1, 1, "woodpile"), (2, -1, "barrel") }),
            ("farmyard", new[] { (0, 0, "haystack"), (2, 0, "haystack"), (1, 2, "cart"), (-1, 1, "crate"), (3, 2, "barrel") }),
            ("fairy", new[] { (0, 0, "stump"), (2, 0, "mushrooms"), (1, 1, "mushrooms"), (0, 2, "mushrooms"), (-1, 1, "mushrooms"),
                (-2, 0, "mushrooms"), (-1, -1, "mushrooms"), (0, -2, "mushrooms"), (1, -1, "mushrooms") }),
            ("firepit", new[] { (0, 0, "campfire"), (1, 1, "log"), (-1, 1, "stump"), (1, -1, "stump") }),
        };

        private void PlaceStamps() {
            var rng = new System.Random(Seed * 31 + 17);
            void Try(string name, System.Func<int, int, bool> accept, int count) {
                var parts = System.Array.Find(Stamps, st => st.name == name).parts;
                int placed = 0;
                for (int attempt = 0; attempt < 3000 && placed < count; attempt++) {
                    int lx = rng.Next(8, Size - 8), ly = rng.Next(8, Size - 8);
                    int x = lx - Half + Center.x, y = ly - Half + Center.y;
                    if ((new Vector2(x - Center.x, y - Center.y)).magnitude < 12f) continue;
                    if (!accept(lx, ly) || NearLandmark(x, y, 6)) continue;
                    ClearLocal(lx, ly, 3);
                    foreach (var (dx, dy, prop) in parts) {
                        int px = lx + dx, py = ly + dy;
                        if (px < 0 || py < 0 || px >= Size || py >= Size) continue;
                        var b = Biomes[py * Size + px];
                        if (b == Biome.Water || b == Biome.Road || b == Biome.Border) continue;
                        Decors[py * Size + px] = Decor.Prop;
                        Style[py * Size + px] = PropId(prop);
                    }
                    placed++;
                }
            }
            Try("rest", (lx, ly) => (Biomes[ly * Size + lx] == Biome.Meadow || Biomes[ly * Size + lx] == Biome.Flowers)
                                     && NearBiome(lx, ly, Biome.Road, 2) && !NearBiome(lx, ly, Biome.Road, 1) && !NearBiome(lx, ly, Biome.Water, 3), 7);
            Try("logging", (lx, ly) => Biomes[ly * Size + lx] != Biome.Road && _forestness[ly * Size + lx] > .25f && _forestness[ly * Size + lx] < .6f
                                        && !NearBiome(lx, ly, Biome.Water, 2), 6);
            Try("farmyard", (lx, ly) => Biomes[ly * Size + lx] == Biome.Meadow && NearBiome(lx, ly, Biome.Farm, 3) && !NearBiome(lx, ly, Biome.Road, 1), 6);
            Try("fairy", (lx, ly) => Biomes[ly * Size + lx] == Biome.Forest && _forestness[ly * Size + lx] > .7f, 4);
            Try("firepit", (lx, ly) => Biomes[ly * Size + lx] == Biome.Meadow && !NearBiome(lx, ly, Biome.Road, 2) && !NearBiome(lx, ly, Biome.Water, 2), 4);
        }

        private bool NearLandmark(int x, int y, int r) {
            foreach (var mark in Landmarks) if ((mark.Cell - new Vector2Int(x, y)).sqrMagnitude < r * r) return true;
            return false;
        }

        private void ClearLocal(int lx, int ly, int r) {
            for (int oy = -r; oy <= r; oy++)
            for (int ox = -r; ox <= r; ox++) {
                int px = lx + ox, py = ly + oy;
                if (px < 0 || py < 0 || px >= Size || py >= Size) continue;
                int i = py * Size + px;
                if (Biomes[i] == Biome.Border) continue;
                Decors[i] = Decor.None;
                Style[i] = 0;
            }
        }

        private bool NearBiome(int lx, int ly, Biome biome, int r) {
            for (int oy = -r; oy <= r; oy++)
            for (int ox = -r; ox <= r; ox++) {
                int px = lx + ox, py = ly + oy;
                if (px < 0 || py < 0 || px >= Size || py >= Size) continue;
                if (Biomes[py * Size + px] == biome) return true;
            }
            return false;
        }

        private bool TreeNear(int lx, int ly, float radius) {
            int r = Mathf.CeilToInt(radius);
            float r2 = radius * radius;
            for (int oy = -r; oy <= r; oy++)
            for (int ox = -r; ox <= r; ox++) {
                if (ox * ox + oy * oy >= r2) continue;
                int px = lx + ox, py = ly + oy;
                if (px < 0 || py < 0 || px >= Size || py >= Size) continue;
                if (_treeAt[py * Size + px]) return true;
            }
            return false;
        }

        /// <summary>(2r+1)² 상자 평균(누적합).</summary>
        private float[] BoxAverage(System.Func<int, float> value, int r) {
            int w = Size + 1;
            var sum = new float[w * w];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                sum[(y + 1) * w + x + 1] = value(y * Size + x) + sum[y * w + x + 1] + sum[(y + 1) * w + x] - sum[y * w + x];
            var result = new float[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++) {
                int x0 = Mathf.Max(0, x - r), y0 = Mathf.Max(0, y - r), x1 = Mathf.Min(Size, x + r + 1), y1 = Mathf.Min(Size, y + r + 1);
                float s = sum[y1 * w + x1] - sum[y0 * w + x1] - sum[y1 * w + x0] + sum[y0 * w + x0];
                result[y * Size + x] = s / ((x1 - x0) * (y1 - y0));
            }
            return result;
        }

        public static bool IsSolid(Decor decor) => decor == Decor.Tree || decor == Decor.FruitTree || decor == Decor.DeadTree || decor == Decor.Rock
                                                   || decor == Decor.Fence || decor == Decor.Palm || decor == Decor.SnowPine || decor == Decor.Charred
                                                   || decor == Decor.Crystal || decor == Decor.IceRock;

        private void ClearDecor(Vector2Int c, int radius) {
            for (int oy = -radius; oy <= radius; oy++)
            for (int ox = -radius; ox <= radius; ox++) {
                int x = c.x + ox, y = c.y + oy;
                if (!Contains(x, y) || ox * ox + oy * oy > radius * radius) continue;
                int i = Index(x, y);
                if (Biomes[i] != Biome.Border) { Decors[i] = Decor.None; Style[i] = 0; }
            }
        }

        public string BiomeName(Biome biome) => biome switch {
            Biome.Plaza => "식당 앞마당",
            Biome.Meadow => "바람 들판",
            Biome.Flowers => "꽃 언덕",
            Biome.Orchard => "과수원",
            Biome.Farm or Biome.FarmPath => "버려진 밭",
            Biome.Forest => "검은 숲",
            Biome.Water => "고요한 호수",
            Biome.Road => "흙길",
            Biome.Ash => "잿빛 비탈",
            Biome.Lava => "용암 강",
            Biome.Basalt => "검은 현무암 지대",
            Biome.Jungle => "안개 정글",
            Biome.Swamp => "정글 늪",
            Biome.Bog => "깊은 늪",
            Biome.Snow => "서리 설원",
            Biome.Ice => "얼음 호수",
            Biome.Crystal => "수정 협곡",
            _ => "숲의 끝"
        };

        public Landmark NearestLandmark(Vector2Int cell, float maxDistance) {
            Landmark best = null;
            float bestSqr = maxDistance * maxDistance;
            foreach (var mark in Landmarks) {
                float d = (mark.Cell - cell).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = mark; }
            }
            return best;
        }

        public bool FindOpenCell(System.Random rng, System.Func<Biome, bool> accept, float minDistFromCenter, out Vector2Int cell, int tries = 400) {
            for (int i = 0; i < tries; i++) {
                int x = Center.x + rng.Next(-Half + 6, Half - 6);
                int y = Center.y + rng.Next(-Half + 6, Half - 6);
                if ((new Vector2(x - Center.x, y - Center.y)).magnitude < minDistFromCenter) continue;
                if (!IsOpen(x, y) || !accept(At(x, y))) continue;
                cell = new Vector2Int(x, y);
                return true;
            }
            cell = Center;
            return false;
        }
    }
}
