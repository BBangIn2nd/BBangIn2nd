using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bbang.World {
    /// <summary>바닥 재질. 칸(지형)과 달리 꼭짓점마다 정해지고, 칸 안에서 네 꼭짓점 재질이 자연스럽게 섞입니다.</summary>
    public enum GroundKind : byte {
        Meadow, Forest, Flowers, Orchard, Dirt, Plaza, Farm, Water,
        Ash, Lava, Basalt, Jungle, Swamp, Bog, Snow, Ice, Crystal
    }

    /// <summary>
    /// 6차 피드백: "물과 땅 경계가 직각으로 끊기는 현상" 수정.
    /// 칸마다 통째로 한 가지 그림을 까는 대신, 네 꼭짓점의 재질을 이중 선형으로 섞은 값 + 재질별 잡음으로
    /// 픽셀마다 이기는 재질을 고릅니다(마름모 1칸 = 32px). 잡음은 칸 좌표에 대해 주기 1이라 이웃 칸과 이음새 없이 이어집니다.
    /// 물 · 늪 · 용암 가장자리에는 먹선 윤곽과 밝은 물거품 띠를 그려 손으로 그린 지도처럼 보이게 합니다.
    /// 쓰이는 조합만 실행 중에 만들어 한 장의 아틀라스로 모읍니다(애셋 없이 동작).
    /// </summary>
    public sealed class BbangGroundTiles {
        public const int N = 32;
        private const int Cell = N + 2;              // 아틀라스 한 칸(가장자리 1px 여유)
        private const int TerrainCount = 17;
        private const int Variants = 3;
        private const float NoiseAmp = .19f;

        public Texture2D Atlas { get; private set; }
        private readonly Dictionary<int, Sprite> _sprites = new();

        // 픽셀별로 미리 구해 둔 값
        private static bool[] _inside;
        private static float[] _u, _v, _wS, _wE, _wW, _wN;
        private static float[][] _noise;              // [재질][픽셀] 경계 잡음
        private static Color32[][][] _fill;           // [재질][변주][픽셀]

        public static bool IsLiquid(GroundKind t) => t == GroundKind.Water || t == GroundKind.Bog || t == GroundKind.Lava;
        private static bool IsGreen(GroundKind t) => t == GroundKind.Meadow || t == GroundKind.Forest || t == GroundKind.Flowers || t == GroundKind.Orchard || t == GroundKind.Jungle;

        /// <summary>같은 수로 비겼을 때 이기는 순서(물이 조금 넓게, 길이 끊기지 않게).</summary>
        private static int Priority(GroundKind t) => t switch {
            GroundKind.Water => 9, GroundKind.Lava => 9, GroundKind.Bog => 8,
            GroundKind.Dirt => 6, GroundKind.Plaza => 6, GroundKind.Ice => 5, GroundKind.Farm => 5,
            GroundKind.Swamp => 4, GroundKind.Basalt => 4, GroundKind.Snow => 3, GroundKind.Ash => 3, GroundKind.Crystal => 3,
            GroundKind.Forest => 2, GroundKind.Jungle => 2, GroundKind.Orchard => 1, GroundKind.Flowers => 1, _ => 0
        };

        public static int Key(GroundKind s, GroundKind e, GroundKind w, GroundKind n, int variant) =>
            (int)s | (int)e << 5 | (int)w << 10 | (int)n << 15 | variant << 20;

        /// <summary>꼭짓점 재질: 그 꼭짓점을 둘러싼 네 칸 중 가장 많은 재질(비기면 우선순위).</summary>
        public static GroundKind VertexTerrain(GroundKind a, GroundKind b, GroundKind c, GroundKind d) {
            Span<GroundKind> list = stackalloc GroundKind[4] { a, b, c, d };
            GroundKind best = a;
            int bestScore = -1;
            for (int i = 0; i < 4; i++) {
                int count = 0;
                for (int j = 0; j < 4; j++) if (list[j] == list[i]) count++;
                int score = count * 16 + Priority(list[i]);
                if (score > bestScore) { bestScore = score; best = list[i]; }
            }
            return best;
        }

        // ── 준비 ─────────────────────────────────────────────────────
        private static void EnsureTables() {
            if (_inside != null) return;
            int n = N * N;
            _inside = new bool[n];
            _u = new float[n]; _v = new float[n];
            _wS = new float[n]; _wE = new float[n]; _wW = new float[n]; _wN = new float[n];
            for (int ty = 0; ty < N; ty++)
            for (int tx = 0; tx < N; tx++) {
                int i = ty * N + tx;
                float X = (tx + .5f - N * .5f) / (N * .5f);
                float Y = (ty + .5f) / (N * .5f);
                float u = (X + Y) * .5f, v = (Y - X) * .5f;
                _inside[i] = Mathf.Abs(tx + .5f - N * .5f) + Mathf.Abs(ty + .5f - N * .5f) <= N * .5f + .5f;
                _u[i] = u; _v[i] = v;
                float cu = Mathf.Clamp01(u), cv = Mathf.Clamp01(v);
                _wS[i] = (1 - cu) * (1 - cv);
                _wE[i] = cu * (1 - cv);
                _wW[i] = (1 - cu) * cv;
                _wN[i] = cu * cv;
            }
            _noise = new float[TerrainCount][];
            _fill = new Color32[TerrainCount][][];
            for (int t = 0; t < TerrainCount; t++) {
                _noise[t] = new float[n];
                for (int i = 0; i < n; i++) _noise[t][i] = PNoise(_u[i], _v[i], 900 + t * 37);
                _fill[t] = new Color32[Variants][];
                for (int k = 0; k < Variants; k++) {
                    _fill[t][k] = new Color32[n];
                    for (int i = 0; i < n; i++) if (_inside[i]) _fill[t][k][i] = Fill((GroundKind)t, _u[i], _v[i], 11 + k * 17 + t * 101);
                }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _inside = null; _noise = null; _fill = null; }

        /// <summary>칸별 열쇠 목록에서 쓰이는 조합의 그림을 만들어 아틀라스로 모읍니다.</summary>
        public void Build(IEnumerable<int> keys) {
            EnsureTables();
            var unique = new List<int>(new HashSet<int>(keys));
            unique.Sort();
            int cols = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(unique.Count)));
            int rows = Mathf.CeilToInt(unique.Count / (float)cols);
            int w = Mathf.NextPowerOfTwo(cols * Cell), h = Mathf.NextPowerOfTwo(rows * Cell);
            Atlas = new Texture2D(w, h, TextureFormat.RGBA32, false) {
                name = "Bbang Ground Atlas", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[w * h];
            var tile = new Color32[N * N];
            for (int k = 0; k < unique.Count; k++) {
                int key = unique[k];
                Render(key, tile);
                int ox = (k % cols) * Cell + 1, oy = (k / cols) * Cell + 1;
                for (int y = -1; y <= N; y++)
                for (int x = -1; x <= N; x++) {
                    int sx = Mathf.Clamp(x, 0, N - 1), sy = Mathf.Clamp(y, 0, N - 1);
                    var c = tile[sy * N + sx];
                    // 여유 픽셀은 투명 부분이 아닌 가장 가까운 칠한 픽셀로(확대 시 틈이 비치지 않게)
                    pixels[(oy + y) * w + ox + x] = c;
                }
                var sprite = Sprite.Create(Atlas, new Rect(ox, oy, N, N), new Vector2(.5f, .5f), N, 0, SpriteMeshType.FullRect);
                sprite.name = "Ground " + key;
                sprite.hideFlags = HideFlags.DontSave;
                _sprites[key] = sprite;
            }
            Atlas.SetPixels32(pixels);
            Atlas.Apply(false, true);
        }

        public Sprite SpriteFor(int key) => _sprites.TryGetValue(key, out var s) ? s : null;
        public int Count => _sprites.Count;

        public void Dispose() {
            foreach (var s in _sprites.Values) if (s != null) UnityEngine.Object.Destroy(s);
            _sprites.Clear();
            if (Atlas != null) UnityEngine.Object.Destroy(Atlas);
        }

        // ── 한 칸 그리기 ─────────────────────────────────────────────
        private static void Render(int key, Color32[] output) {
            var s = (GroundKind)(key & 31);
            var e = (GroundKind)((key >> 5) & 31);
            var wv = (GroundKind)((key >> 10) & 31);
            var nv = (GroundKind)((key >> 15) & 31);
            int variant = (key >> 20) & 3;
            bool uniform = s == e && e == wv && wv == nv;
            Span<GroundKind> kinds = stackalloc GroundKind[4];
            int kindCount = 0;
            Span<GroundKind> corners = stackalloc GroundKind[4] { s, e, wv, nv };
            for (int c = 0; c < 4; c++) {
                bool seen = false;
                for (int i = 0; i < kindCount; i++) if (kinds[i] == corners[c]) seen = true;
                if (!seen) kinds[kindCount++] = corners[c];
            }
            Span<float> score = stackalloc float[4];
            for (int i = 0; i < N * N; i++) {
                if (!_inside[i]) { output[i] = new Color32(0, 0, 0, 0); continue; }
                if (uniform) { output[i] = _fill[(int)s][variant][i]; continue; }
                for (int k = 0; k < kindCount; k++) {
                    var t = kinds[k];
                    float sum = (s == t ? _wS[i] : 0f) + (e == t ? _wE[i] : 0f) + (wv == t ? _wW[i] : 0f) + (nv == t ? _wN[i] : 0f);
                    score[k] = sum + _noise[(int)t][i] * NoiseAmp;
                }
                int best = 0, second = -1;
                for (int k = 1; k < kindCount; k++) if (score[k] > score[best]) best = k;
                for (int k = 0; k < kindCount; k++) if (k != best && (second < 0 || score[k] > score[second])) second = k;
                var win = kinds[best];
                var c = _fill[(int)win][0][i];
                if (second >= 0) {
                    var other = kinds[second];
                    float gap = score[best] - score[second];
                    bool winLiquid = IsLiquid(win), otherLiquid = IsLiquid(other);
                    if (!winLiquid && otherLiquid) {
                        // 물가: 땅 쪽 가장자리에 먹선(용암은 식은 딱지)
                        if (gap < .055f) c = win == GroundKind.Snow || win == GroundKind.Ice ? new Color32(70, 78, 86, 255) : new Color32(22, 20, 18, 255);
                        else if (gap < .1f) c = Shade(c, .72f);
                    }
                    else if (winLiquid && !otherLiquid) {
                        // 물 쪽 가장자리: 밝은 물거품(용암은 더 뜨겁게 빛나는 띠)
                        if (gap < .06f) c = win == GroundKind.Lava ? new Color32(255, 240, 190, 255) : Lighten(c, .55f);
                        else if (gap < .11f) c = Lighten(c, .22f);
                    }
                    else if (IsGreen(win) && !IsGreen(other) && gap < .05f) c = Shade(c, .7f);      // 풀 덩어리 윤곽
                    else if (!IsGreen(win) && IsGreen(other) && gap < .07f) c = Shade(c, .78f);     // 풀 아래 그늘
                    else if (gap < .025f && win != other) c = Shade(c, .88f);
                }
                output[i] = c;
            }
        }

        private static Color32 Shade(Color32 c, float k) => new((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), c.a);
        private static Color32 Lighten(Color32 c, float k) =>
            new((byte)(c.r + (255 - c.r) * k), (byte)(c.g + (255 - c.g) * k), (byte)(c.b + (255 - c.b) * k), c.a);

        // ── 잡음(칸 좌표에 대해 주기 1) ────────────────────────────────
        private static readonly (int k, int l)[] Octaves = { (1, 1), (2, 1), (1, 2), (3, 2), (2, 3) };
        private static readonly Dictionary<int, float[]> Phases = new();

        private static float PNoise(float u, float v, int seed) {
            if (!Phases.TryGetValue(seed, out var ph)) {
                var rng = new System.Random(seed);
                ph = new float[Octaves.Length * 2];
                for (int i = 0; i < ph.Length; i++) ph[i] = (float)rng.NextDouble() * Mathf.PI * 2f;
                Phases[seed] = ph;
            }
            float sum = 0f, total = 0f;
            for (int o = 0; o < Octaves.Length; o++) {
                var (k, l) = Octaves[o];
                float a = 1f / (k + l);
                sum += a * Mathf.Sin(Mathf.PI * 2f * (k * u + l * v) + ph[o * 2]);
                sum += a * Mathf.Sin(Mathf.PI * 2f * (l * u - k * v) + ph[o * 2 + 1]);
                total += 2f * a;
            }
            return sum / total;
        }

        /// <summary>칸 좌표를 cells×cells 격자로 나눈 칸마다 붙는 난수(주기 1, 0~1).</summary>
        private static float Hash01(float u, float v, int seed, int cells = 16) {
            int iu = ((int)Mathf.Floor(Frac(u) * cells) % cells + cells) % cells;
            int iv = ((int)Mathf.Floor(Frac(v) * cells) % cells + cells) % cells;
            unchecked {
                uint h = (uint)seed * 2654435761u ^ (uint)iu * 2246822519u ^ (uint)iv * 3266489917u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        private static float Frac(float x) => x - Mathf.Floor(x);

        private static Color32 Hex(int rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private static Color32 Pick(int[] palette, float t) {
            t = Mathf.Clamp(t, 0f, .999f);
            return Hex(palette[(int)(t * palette.Length)]);
        }

        // 팔레트(월드는 볼륨이 흑백으로 바꾸므로 밝기 차이가 곧 모양입니다)
        private static readonly int[] G = { 0x1E4615, 0x32571D, 0x4B6C2E, 0x6D8740, 0x8AA355, 0xAABD68 };
        private static readonly int[] GF = { 0x163A12, 0x234A18, 0x32571D, 0x44662A, 0x5E7E38 };
        private static readonly int[] D = { 0x57483B, 0x855C22, 0x9E7A36, 0xBA9745, 0xCDAE5E, 0xDCC27A };
        private static readonly int[] F = { 0x67231B, 0x8A3C24, 0x9E5333, 0xBD6F42, 0xD48D57 };
        private static readonly int[] Wt = { 0x3F63A0, 0x5782BA, 0x709FCF, 0x8CBADE, 0xADD6E0 };
        private static readonly int[] AshP = { 0x2A2826, 0x3A3734, 0x4A4642, 0x5E5953, 0x77716A };
        private static readonly int[] BasaltP = { 0x16140F, 0x201D19, 0x2A2621, 0x36312B };
        private static readonly int[] LavaP = { 0xC8481C, 0xF07A2A, 0xFFB347, 0xFFD27A };
        private static readonly int[] JungleP = { 0x0C2810, 0x123516, 0x1A451C, 0x255A25, 0x357433 };
        private static readonly int[] SwampP = { 0x28241A, 0x332E22, 0x40392A, 0x4F4733, 0x5E553D };
        private static readonly int[] BogP = { 0x1A2620, 0x213228, 0x2A3F32, 0x364E3E };
        private static readonly int[] SnowP = { 0xC9D3DC, 0xD9E1E8, 0xE6ECF1, 0xF1F5F8, 0xFCFDFE };
        private static readonly int[] IceP = { 0x8DB6CC, 0xA3C8DA, 0xB9D8E6, 0xD2E8F1, 0xEAF6FA };
        private static readonly int[] CrystalP = { 0x3E3854, 0x4D4668, 0x5E567C, 0x726A93, 0x8C84AE };

        private static Color32 Fill(GroundKind t, float u, float v, int seed) {
            float n = PNoise(u, v, seed) * .5f + .5f;
            float fine = Hash01(u * 2f, v * 2f, seed + 7);
            switch (t) {
                case GroundKind.Meadow:
                case GroundKind.Forest:
                case GroundKind.Flowers:
                case GroundKind.Orchard: {
                    var pal = t == GroundKind.Forest ? GF : G;
                    var c = Pick(pal, .25f + n * .45f + (fine - .5f) * .3f);
                    if (Hash01(u * 2.5f, v * 2.5f, seed + 3) > .93f) c = Hex(pal[pal.Length - 1]);
                    if (t == GroundKind.Flowers && Hash01(u * 2f, v * 2f, seed + 11) > .955f) c = Hash01(u, v, seed + 12) > .5f ? Hex(0xF2E6C8) : Hex(0xE8C04A);
                    if (t == GroundKind.Orchard && Hash01(u * 2f, v * 2f, seed + 13) > .95f) c = Hash01(u, v, seed + 14) > .5f ? Hex(0xC9772E) : Hex(0xB2452C);
                    return c;
                }
                case GroundKind.Dirt:
                case GroundKind.Plaza: {
                    float m = PNoise(u, v, seed + 50) * .5f + .5f;
                    var c = m > .3f ? Hex(D[3]) : Hex(0xAE8B3F);
                    float speck = Hash01(u * 2f, v * 2f, seed + 52);
                    if (speck > .975f) c = Hex(D[1]);
                    else if (speck < .02f) c = Hex(D[4]);
                    if (t == GroundKind.Plaza && Hash01(u * 1.5f, v * 1.5f, seed + 53) > .93f) c = Hash01(u, v, seed + 54) > .5f ? Hex(D[5]) : Hex(D[0]);
                    return c;
                }
                case GroundKind.Farm: {
                    float row = Frac(v * 4f);
                    if (row < .28f) return n < .5f ? Hex(F[0]) : Hex(F[1]);
                    if (row < .4f) return Hex(F[4]);
                    return Pick(F, .45f + n * .3f);
                }
                case GroundKind.Water: {
                    var c = Pick(Wt, .3f + n * .45f);
                    float wave = Frac(u * 3f + v + PNoise(u, v, seed + 91) * .3f);
                    if (wave < .06f && Hash01(u * 3f, v * 3f, seed + 92) > .4f) c = Hex(Wt[4]);
                    return c;
                }
                case GroundKind.Ash: {
                    var c = Pick(AshP, .2f + n * .55f + (fine - .5f) * .25f);
                    float ember = Hash01(u * 2f, v * 2f, seed + 21);
                    if (ember > .985f) c = Hex(0xF08A3A);
                    else if (ember < .03f) c = Hex(AshP[4]);
                    return c;
                }
                case GroundKind.Basalt: {
                    var c = Pick(BasaltP, .2f + n * .6f);
                    // 갈라진 틈(주기 잡음의 등고선)으로 빛이 새어 나옵니다.
                    float crack = Mathf.Abs(PNoise(u * 1f, v * 1f, seed + 31));
                    if (crack < .035f) c = Hex(0xB8521E);
                    else if (crack < .07f) c = Hex(0x4A2A1A);
                    return c;
                }
                case GroundKind.Lava: {
                    float m = PNoise(u, v, seed + 41) * .5f + .5f;
                    var c = Pick(LavaP, .15f + n * .75f);
                    if (m < .22f) c = Hex(0x3A2A22);          // 식은 딱지 조각
                    else if (m < .27f) c = Hex(0x7A3418);
                    return c;
                }
                case GroundKind.Jungle: {
                    var c = Pick(JungleP, .2f + n * .55f + (fine - .5f) * .35f);
                    // 넓은 잎 잎맥
                    float vein = Frac((u - v) * 3f + PNoise(u, v, seed + 61) * .4f);
                    if (vein < .05f && n > .45f) c = Hex(JungleP[4]);
                    if (Hash01(u * 2f, v * 2f, seed + 62) > .965f) c = Hex(0x55913F);
                    return c;
                }
                case GroundKind.Swamp: {
                    var c = Pick(SwampP, .2f + n * .6f + (fine - .5f) * .2f);
                    float puddle = PNoise(u, v, seed + 71);
                    if (puddle > .55f) c = Hex(0x55605A);
                    else if (puddle > .5f) c = Hex(0x252A24);
                    return c;
                }
                case GroundKind.Bog: {
                    var c = Pick(BogP, .25f + n * .55f);
                    if (Hash01(u * 2f, v * 2f, seed + 81) > .95f) c = Hex(0x6B8A3A);   // 개구리밥
                    float ring = Frac(PNoise(u, v, seed + 82) * 3f);
                    if (ring < .04f) c = Hex(BogP[3]);
                    return c;
                }
                case GroundKind.Snow: {
                    var c = Pick(SnowP, .35f + n * .55f + (fine - .5f) * .2f);
                    if (Hash01(u * 2f, v * 2f, seed + 91) > .97f) c = Hex(0xB4C1CC);
                    return c;
                }
                case GroundKind.Ice: {
                    var c = Pick(IceP, .25f + n * .6f);
                    float crack = Mathf.Abs(PNoise(u, v, seed + 101));
                    if (crack < .03f) c = Hex(0xF8FCFE);
                    else if (Frac(u * 2f + v * 5f) < .04f && fine > .6f) c = Hex(0xFFFFFF);
                    return c;
                }
                case GroundKind.Crystal: {
                    var c = Pick(CrystalP, .2f + n * .6f + (fine - .5f) * .2f);
                    // 면이 깎인 결(각진 선) + 반짝임
                    float facet = Frac(u * 2f + Mathf.Floor(v * 4f) * .37f);
                    if (facet < .05f) c = Hex(0x9C94C4);
                    if (Hash01(u * 3f, v * 3f, seed + 111) > .975f) c = Hex(0xF4F0FF);
                    return c;
                }
            }
            return Hex(G[2]);
        }
    }
}
