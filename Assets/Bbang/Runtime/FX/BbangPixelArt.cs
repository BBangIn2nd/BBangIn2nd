using System.Collections.Generic;
using UnityEngine;

namespace Bbang.FX {
    /// <summary>에셋에 없는 소품(상자 · 허수아비 · 천막 · 표지판 · 반짝이 · 그림자)을 픽셀 문자열로 그립니다.</summary>
    public static class BbangPixelArt {
        private static readonly Dictionary<string, Sprite> Cache = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Cache.Clear();

        private static Color Gray(float v, float a = 1f) => new Color(v, v * .98f, v * .95f, a);

        private static readonly Dictionary<char, Color> Palette = new() {
            ['#'] = Gray(.11f), ['d'] = Gray(.3f), ['m'] = Gray(.52f), ['o'] = Gray(.74f), ['w'] = Gray(.92f),
            ['r'] = new Color(.76f, .23f, .18f), ['y'] = new Color(.86f, .74f, .36f), ['.'] = new Color(0, 0, 0, 0)
        };

        public static Sprite Crate => Get("crate", 32f, new Vector2(.5f, .05f), new[] {
            ".##############.",
            "#oooooooooooooo#",
            "#mmmmmmmmmmmmmm#",
            "################",
            "#o#oooooooooo#o#",
            "#m#mmmmmmmmmm#m#",
            "#o#oo#oooo#oo#o#",
            "#m#mm#mmmm#mm#m#",
            "#o#oooooooooo#o#",
            "#m#mmmmmmmmmm#m#",
            "################",
            "#dddddddddddddd#",
            ".##############.",
        });

        public static Sprite Scarecrow => Get("scarecrow", 32f, new Vector2(.5f, .02f), new[] {
            "......####......",
            ".....#dddd#.....",
            "....#dddddd#....",
            "..############..",
            "......#oo#......",
            "......#o#o#.....",
            "......#oo#......",
            ".##############.",
            "#mmmmmmmmmmmmmm#",
            ".######mm######.",
            "......#mm#......",
            ".....#mmmm#.....",
            ".....#m##m#.....",
            ".....#m##m#.....",
            ".......##.......",
            ".......##.......",
            ".......##.......",
            ".......##.......",
            "......####......",
        });

        public static Sprite Tent => Get("tent", 32f, new Vector2(.5f, .02f), new[] {
            "..........##..........",
            ".........#oo#.........",
            "........#oo#m#........",
            ".......#oo#.#m#.......",
            "......#oo#...#m#......",
            ".....#oo#.....#m#.....",
            "....#oo#.......#m#....",
            "...#oo#..#####..#m#...",
            "..#oo#..#ddddd#..#m#..",
            ".#oo#..#ddddddd#..#m#.",
            "######################",
        });

        public static Sprite Sign => Get("sign", 32f, new Vector2(.5f, .02f), new[] {
            "##############",
            "#oooooooooooo#",
            "#o##o###o##oo#",
            "#oooooooooooo#",
            "#oo###o##o#oo#",
            "#oooooooooooo#",
            "##############",
            ".....#mm#.....",
            ".....#mm#.....",
            ".....#mm#.....",
            ".....#mm#.....",
            "....######....",
        });

        public static Sprite Sparkle => Get("sparkle", 32f, new Vector2(.5f, .5f), new[] {
            "...w...",
            "...w...",
            "..www..",
            "wwwwwww",
            "..www..",
            "...w...",
            "...w...",
        });

        public static Sprite Well => Get("well", 32f, new Vector2(.5f, .05f), new[] {
            "..############..",
            ".#mmmmmmmmmmmm#.",
            ".##############.",
            "..#m#......#m#..",
            "..#m#......#m#..",
            "..#m#......#m#..",
            ".##############.",
            "#oo#oo#oo#oo#oo#",
            "#dddddddddddddd#",
            "#mm#mm#mm#mm#mm#",
            "#oo#oo#oo#oo#oo#",
            ".##############.",
        });

        private static Sprite Get(string key, float ppu, Vector2 pivot, string[] rows) {
            if (Cache.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            int h = rows.Length, w = 0;
            foreach (var row in rows) w = Mathf.Max(w, row.Length);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) {
                string row = rows[h - 1 - y];
                for (int x = 0; x < w; x++) {
                    char c = x < row.Length ? row[x] : '.';
                    px[y * w + x] = Palette.TryGetValue(c, out var color) ? color : Palette['.'];
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            sprite = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, ppu);
            sprite.name = "Bbang " + key;
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>발밑 그림자(부드러운 타원).</summary>
        public static Sprite Shadow {
            get {
                if (Cache.TryGetValue("shadow", out var s) && s != null) return s;
                const int w = 64, h = 32;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var px = new Color[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) {
                    float dx = (x + .5f - w * .5f) / (w * .5f), dy = (y + .5f - h * .5f) / (h * .5f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    px[y * w + x] = new Color(0, 0, 0, Mathf.SmoothStep(0f, 1f, a * 1.6f) * .45f);
                }
                tex.SetPixels(px);
                tex.Apply(false, true);
                s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 64f);
                s.name = "Bbang shadow";
                Cache["shadow"] = s;
                return s;
            }
        }

        /// <summary>발 기준 피벗으로 다시 자른 스프라이트. 아이소메트릭 깊이 정렬에 사용합니다.</summary>
        public static Sprite FootPivot(Sprite source, float footFromBottom = .04f) {
            if (source == null) return null;
            string key = "foot:" + source.GetInstanceID();
            if (Cache.TryGetValue(key, out var s) && s != null) return s;
            var rect = source.packed ? source.textureRect : source.rect;
            s = Sprite.Create(source.texture, rect, new Vector2(.5f, footFromBottom), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            s.name = source.name + " (foot)";
            Cache[key] = s;
            return s;
        }

        /// <summary>
        /// 흰 종이 배경이 그대로 남은 임시 그림(예: 돼지 스케치)의 바깥 흰 영역만 투명하게 오려 냅니다.
        /// 가장자리에서 이어진 밝은 픽셀만 지우므로 몸 안쪽의 흰 칠은 그대로 남습니다.
        /// 모서리가 이미 투명하면 원본을 그대로 돌려줍니다.
        /// </summary>
        public static Sprite CutoutPaper(Sprite source) {
            if (source == null) return null;
            string key = "cut:" + source.GetInstanceID();
            if (Cache.TryGetValue(key, out var cached)) return cached != null ? cached : source;
            Sprite result = source;
            try { result = BuildCutout(source) ?? source; }
            catch (System.Exception error) { Debug.LogWarning("[Bbang] 배경 오리기 실패: " + error.Message); }
            Cache[key] = result;
            return result;
        }

        private static Sprite BuildCutout(Sprite source) {
            var tex = source.texture;
            var rect = source.packed ? source.textureRect : source.rect;
            int w = Mathf.RoundToInt(rect.width), h = Mathf.RoundToInt(rect.height);
            if (w < 4 || h < 4 || w * h > 1024 * 1024) return null;
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            var copy = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = source.name + " (cutout)" };
            copy.ReadPixels(new Rect(rect.x, rect.y, w, h), 0, 0, false);
            copy.Apply(false, false);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);

            var px = copy.GetPixels32();
            bool Light(Color32 c) => c.a > 200 && c.r > 214 && c.g > 214 && c.b > 214;
            // 네 모서리 중 셋 이상이 불투명한 흰색일 때만 종이 배경으로 봅니다.
            int lightCorners = (Light(px[0]) ? 1 : 0) + (Light(px[w - 1]) ? 1 : 0) + (Light(px[(h - 1) * w]) ? 1 : 0) + (Light(px[h * w - 1]) ? 1 : 0);
            if (lightCorners < 3) { Object.Destroy(copy); return null; }

            var visited = new bool[px.Length];
            var stack = new Stack<int>(w * 2 + h * 2);
            for (int x = 0; x < w; x++) { stack.Push(x); stack.Push((h - 1) * w + x); }
            for (int y = 0; y < h; y++) { stack.Push(y * w); stack.Push(y * w + w - 1); }
            while (stack.Count > 0) {
                int i = stack.Pop();
                if (visited[i]) continue;
                visited[i] = true;
                if (!Light(px[i])) continue;
                px[i].a = 0;
                int x = i % w, y = i / w;
                if (x > 0) stack.Push(i - 1);
                if (x < w - 1) stack.Push(i + 1);
                if (y > 0) stack.Push(i - w);
                if (y < h - 1) stack.Push(i + w);
            }
            // 오려 낸 경계의 밝은 테두리 픽셀은 반투명으로 눌러 흰 테두리가 남지 않게 합니다.
            for (int y = 1; y < h - 1; y++)
            for (int x = 1; x < w - 1; x++) {
                int i = y * w + x;
                var c = px[i];
                if (c.a == 0 || c.r < 200) continue;
                if (px[i - 1].a == 0 || px[i + 1].a == 0 || px[i - w].a == 0 || px[i + w].a == 0)
                    px[i].a = (byte)(c.a * .35f);
            }
            copy.SetPixels32(px);
            copy.filterMode = tex.filterMode;
            copy.wrapMode = TextureWrapMode.Clamp;
            copy.Apply(false, true);
            var pivot = new Vector2(source.pivot.x / source.rect.width, source.pivot.y / source.rect.height);
            var sprite = Sprite.Create(copy, new Rect(0, 0, w, h), pivot, source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = source.name + " (cutout)";
            return sprite;
        }

        // ── 낮 채집 덤불 (모든 재료가 같은 잎 덤불에서 나옵니다) ─────────────────
        /// <summary>넓적한 잎 여러 장이 모인 덤불. rich면 잎 끝에 반짝이는 열매가 달립니다.</summary>
        public static Sprite Bush(bool rich) => Bush(rich, Bbang.World.WorldRegion.Village);

        /// <summary>지역마다 잎 색이 다른 덤불(화산 = 그을린 잿빛 · 정글 = 짙은 청록 · 설원 = 서리 앉은 잎 · 수정 = 보랏빛 결정).</summary>
        public static Sprite Bush(bool rich, Bbang.World.WorldRegion region) {
            string key = (rich ? "bush-rich" : "bush") + (region == Bbang.World.WorldRegion.Village ? "" : "-" + region);
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            const int w = 28, h = 24;
            var baseP = new Vector2(w * .5f, 1.5f);
            // (각도, 길이, 폭, 휨) — 뒤쪽 잎부터 칠합니다.
            var leaves = new[] {
                new Vector4(-72f, 10f, 3.0f, -1f), new Vector4(70f, 10f, 3.0f, 1f),
                new Vector4(-44f, 13f, 3.6f, -1f), new Vector4(42f, 13f, 3.6f, 1f),
                new Vector4(-14f, 15f, 3.8f, -.5f), new Vector4(16f, 14.5f, 3.7f, .5f)
            };
            var shade = new float[w * h];
            for (int i = 0; i < shade.Length; i++) shade[i] = -1f;
            foreach (var leaf in leaves) {
                float a = leaf.x * Mathf.Deg2Rad, len = leaf.y, width = leaf.z, bend = leaf.w * .3f;
                float dx = Mathf.Sin(a), dy = Mathf.Cos(a);
                var mask = new bool[w * h];
                var u01 = new float[w * h];
                var side = new float[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) {
                    float px = x + .5f - baseP.x, py = y + .5f - baseP.y;
                    float t = px * dx + py * dy, s = -px * dy + py * dx;
                    if (t < 0f || t > len) continue;
                    float u = t / len;
                    s -= bend * u * u * len * .35f;
                    float half = width * Mathf.Pow(Mathf.Sin(Mathf.PI * u), .7f);
                    if (u > .6f) half *= 1f - (u - .6f) * .5f;
                    if (Mathf.Abs(s) > half) continue;
                    int i = y * w + x;
                    mask[i] = true;
                    u01[i] = u;
                    side[i] = half > 0f ? s / half : 0f;
                }
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) {
                    int i = y * w + x;
                    if (!mask[i]) continue;
                    bool edge = x == 0 || y == 0 || x == w - 1 || y == h - 1 ||
                                !mask[i - 1] || !mask[i + 1] || !mask[i - w] || !mask[i + w];
                    float v = edge ? .1f : .38f + .42f * u01[i] + (side[i] > 0f ? .14f : 0f);
                    if (!edge && Mathf.Abs(side[i]) < .22f && u01[i] > .15f && u01[i] < .85f) v -= .22f;
                    shade[i] = v;
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px32 = new Color32[w * h];
            for (int i = 0; i < px32.Length; i++) {
                float v = shade[i];
                if (v < 0f) { px32[i] = new Color32(0, 0, 0, 0); continue; }
                byte g = (byte)(Mathf.Clamp01(v) * 255f);
                px32[i] = region switch {
                    Bbang.World.WorldRegion.Volcano => new Color32((byte)(g * .62f), (byte)(g * .55f), (byte)(g * .5f), 255),
                    Bbang.World.WorldRegion.Jungle => new Color32((byte)(g * .28f), (byte)(g * .86f), (byte)(g * .55f), 255),
                    Bbang.World.WorldRegion.Frost => new Color32((byte)(60 + g * .72f), (byte)(70 + g * .72f), (byte)(80 + g * .68f), 255),
                    Bbang.World.WorldRegion.Crystal => new Color32((byte)(g * .78f), (byte)(g * .62f), g, 255),
                    _ => new Color32((byte)(g * .5f), g, (byte)(g * .4f), 255)
                };
            }
            var berry = region switch {
                Bbang.World.WorldRegion.Volcano => new Color32(246, 128, 42, 255),
                Bbang.World.WorldRegion.Jungle => new Color32(240, 196, 52, 255),
                Bbang.World.WorldRegion.Crystal => new Color32(120, 236, 244, 255),
                _ => new Color32(214, 64, 52, 255)
            };
            if (rich) {
                // 잎 사이 반짝이는 열매 세 알
                void Berry(int bx, int by) {
                    for (int oy = -1; oy <= 1; oy++)
                    for (int ox = -1; ox <= 1; ox++) {
                        int x = bx + ox, y = by + oy;
                        if (x < 0 || y < 0 || x >= w || y >= h) continue;
                        bool rim = Mathf.Abs(ox) + Mathf.Abs(oy) == 2;
                        if (rim) continue;
                        px32[y * w + x] = ox == -1 && oy == 1 ? new Color32(255, 250, 235, 255) : berry;
                    }
                }
                Berry(9, 12); Berry(18, 14); Berry(14, 7);
            }
            tex.SetPixels32(px32);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .04f), 32f);
            sprite.name = "Bbang " + key;
            Cache[key] = sprite;
            return sprite;
        }

        // ── 밤의 그림자 괴물 ─────────────────────────────────────────
        public static Sprite ShadeBody => Get("shade-body", 32f, new Vector2(.5f, .08f), new[] {
            "......######......",
            "....##########....",
            "...############...",
            "..##############..",
            "..##############..",
            ".################.",
            ".################.",
            ".################.",
            "##################",
            "##################",
            "##################",
            "#d################",
            "#d###############.",
            "##################",
            "###.#####.#####.##",
            "##...###...###..#.",
            "#.....#.....#.....",
        });

        public static Sprite ShadeEyes => Get("shade-eyes", 32f, new Vector2(.5f, .08f), new[] {
            "..................",
            "..................",
            "..................",
            "..................",
            "..................",
            "..................",
            "....ww......ww....",
            "...www.....www....",
            "...wwr.....wwr....",
            "....w.......w.....",
            "..................",
            "..................",
            "..................",
            "..................",
            "..................",
            "..................",
            "..................",
        });

        /// <summary>등불 빛 번짐(가운데가 밝은 부드러운 원).</summary>
        public static Sprite Glow {
            get {
                if (Cache.TryGetValue("glow", out var s) && s != null) return s;
                const int size = 64;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var px = new Color[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) {
                    float dx = (x + .5f) / size * 2f - 1f, dy = (y + .5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * size + x] = new Color(1f, .96f, .85f, Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f));
                }
                tex.SetPixels(px);
                tex.Apply(false, true);
                s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
                s.name = "Bbang glow";
                Cache["glow"] = s;
                return s;
            }
        }
    }
}
