using System.Collections.Generic;
using Bbang.Minigames;
using UnityEngine;

namespace Bbang.Kitchen {
    /// <summary>
    /// 요리 방식(썰기 · 손질 · 볶기 · 굽기 · 끓이기 · 젓기 · 반죽 · 붓기 · 담기 · 으깨기)과
    /// 음료 잔(긴잔 · 머그 · 와인잔 · 찻잔 · 병 · 칵테일잔 · 사발)의 이름 · 그림 · 미니게임을 한곳에서 정합니다.
    /// </summary>
    public static class BbangCooking {
        public static string Name(CookMethod method) => method switch {
            CookMethod.썰기 => "썰기",
            CookMethod.손질 => "손질",
            CookMethod.볶기 => "볶기",
            CookMethod.굽기 => "굽기",
            CookMethod.끓이기 => "끓이기",
            CookMethod.젓기 => "젓기",
            CookMethod.반죽 => "반죽",
            CookMethod.붓기 => "따르기",
            CookMethod.담기 => "담기",
            CookMethod.으깨기 => "으깨기",
            _ => "요리"
        };

        public static string Icon(CookMethod method) => method switch {
            CookMethod.썰기 => "knife",
            CookMethod.손질 => "hand",
            CookMethod.볶기 => "pan",
            CookMethod.굽기 => "flame",
            CookMethod.끓이기 => "pot",
            CookMethod.젓기 => "stir",
            CookMethod.반죽 => "dough",
            CookMethod.붓기 => "glass",
            CookMethod.담기 => "bowl",
            CookMethod.으깨기 => "hammer",
            _ => "pot"
        };

        /// <summary>조리대에 서서 보이는 동사("썰기", "끓이기" …).</summary>
        public static string Verb(CookMethod method) => method switch {
            CookMethod.붓기 => "따르기",
            CookMethod.손질 => "손질하기",
            CookMethod.반죽 => "반죽하기",
            _ => Name(method)
        };

        public static string Name(MenuSO menu) {
            if (menu == null) return "";
            string method = Name(menu.Method);
            if (menu.Method == CookMethod.붓기) return method + " · " + GlassName(menu.Glass);
            return method;
        }

        public static string Icon(MenuSO menu) => menu == null ? "pot" : Icon(menu.Method);

        public static string GlassName(DrinkGlass glass) => glass switch {
            DrinkGlass.머그 => "머그잔",
            DrinkGlass.와인잔 => "와인잔",
            DrinkGlass.찻잔 => "찻잔",
            DrinkGlass.병 => "유리병",
            DrinkGlass.칵테일잔 => "칵테일잔",
            DrinkGlass.사발 => "사발",
            _ => "긴 유리잔"
        };

        /// <summary>요리 방식에 맞는 미니게임을 엽니다.</summary>
        public static BbangMinigame Open(MenuSO menu, MinigameSetup setup, int level, bool mastered) {
            switch (menu != null ? menu.Method : CookMethod.굽기) {
                case CookMethod.썰기: return BbangMinigame.Open<ChopMinigame>(setup, level, mastered);
                case CookMethod.손질: return BbangMinigame.Open<SequenceMinigame>(setup, level, mastered);
                case CookMethod.볶기: return BbangMinigame.Open<TossMinigame>(setup, level, mastered);
                case CookMethod.끓이기: return BbangMinigame.Open<SimmerMinigame>(setup, level, mastered);
                case CookMethod.젓기: return BbangMinigame.Open<StirMinigame>(setup, level, mastered);
                case CookMethod.반죽: return BbangMinigame.Open<KneadMinigame>(setup, level, mastered);
                case CookMethod.붓기: {
                    PourMinigame.NextGlass = menu != null ? menu.Glass : DrinkGlass.긴잔;
                    return BbangMinigame.Open<PourMinigame>(setup, level, mastered);
                }
                case CookMethod.담기: return BbangMinigame.Open<PlateMinigame>(setup, level, mastered);
                case CookMethod.으깨기: return BbangMinigame.Open<MashMinigame>(setup, level, mastered);
                default: return BbangMinigame.Open<TimingMinigame>(setup, level, mastered);
            }
        }

        /// <summary>미니게임 제한 시간(초). 방식마다 손이 가는 정도가 달라요.</summary>
        public static float TimeLimit(MenuSO menu) {
            float t = (menu != null ? menu.Method : CookMethod.굽기) switch {
                CookMethod.썰기 => 8f,
                CookMethod.손질 => 7.5f,
                CookMethod.볶기 => 9f,
                CookMethod.굽기 => 9f,
                CookMethod.끓이기 => 10f,
                CookMethod.젓기 => 8f,
                CookMethod.반죽 => 7f,
                CookMethod.붓기 => 8f,
                CookMethod.담기 => 9f,
                _ => 6f
            };
            return t + (menu != null ? Mathf.Max(0, menu.tier - 2) * .8f : 0f);
        }

        // ── 잔 모양 ──────────────────────────────────────────────────
        /// <summary>잔 한 종류의 그림: 테두리(먹선) · 안쪽(액체가 차는 곳) · 가득 찬 잔(들고 다니는 그림).</summary>
        public sealed class GlassArt {
            public Sprite Outline, Interior, Full;
            /// <summary>그림 전체 대비 안쪽 영역(0~1).</summary>
            public Rect InteriorRect;
            public int Width, Height, MinY, MaxY;
            public DrinkGlass Kind;

            /// <summary>액체 높이 level(0~1)에서 안쪽 반폭(그림 px).</summary>
            public float HalfWidthAt(float level01) =>
                Mathf.Max(1f, InteriorHalf(Kind, Mathf.Lerp(MinY + .5f, MaxY + .5f, Mathf.Clamp01(level01))));
        }

        private static readonly Dictionary<DrinkGlass, GlassArt> Glasses = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Glasses.Clear();

        private const int GW = 80, GH = 104;

        /// <summary>안쪽 반폭(px). y는 아래에서 위로. 안쪽이 아니면 -1.</summary>
        private static float InteriorHalf(DrinkGlass glass, float y) {
            switch (glass) {
                case DrinkGlass.머그:
                    return y >= 10 && y <= 66 ? 21f : -1f;
                case DrinkGlass.와인잔: {
                    if (y < 52 || y > 98) return -1f;
                    float t = (y - 52f) / 46f;           // 0 = 바닥, 1 = 입구
                    return 5f + Mathf.Sin(Mathf.Min(1f, t * 1.25f) * Mathf.PI * .5f) * 20f - Mathf.Max(0f, t - .8f) * 12f;
                }
                case DrinkGlass.찻잔: {
                    if (y < 18 || y > 50) return -1f;
                    float t = (y - 18f) / 32f;
                    return 17f + t * 11f;
                }
                case DrinkGlass.병: {
                    if (y < 8 || y > 96) return -1f;
                    if (y <= 62) return 17f;
                    if (y <= 74) return Mathf.Lerp(17f, 6f, (y - 62f) / 12f);
                    return 6f;
                }
                case DrinkGlass.칵테일잔: {
                    if (y < 60 || y > 98) return -1f;
                    return 2f + (y - 60f) / 38f * 30f;
                }
                case DrinkGlass.사발: {
                    if (y < 10 || y > 42) return -1f;
                    float t = (y - 10f) / 32f;
                    return 20f + Mathf.Sqrt(t) * 16f;
                }
                default: {
                    if (y < 8 || y > 96) return -1f;
                    return 15f + (y - 8f) / 88f * 5f;
                }
            }
        }

        /// <summary>잔 받침 · 손잡이 · 다리 같은 덧붙은 부분(먹색으로 채움).</summary>
        private static bool Extra(DrinkGlass glass, float x, float y) {
            float cx = GW * .5f;
            float dx = x - cx;
            switch (glass) {
                case DrinkGlass.머그: {
                    // 오른쪽 손잡이(고리)
                    float hx = x - (cx + 25f), hy = y - 40f;
                    float r = Mathf.Sqrt(hx * hx + hy * hy * 1.3f);
                    return r >= 8f && r <= 13f && x > cx + 22f;
                }
                case DrinkGlass.와인잔:
                case DrinkGlass.칵테일잔: {
                    float top = glass == DrinkGlass.와인잔 ? 52f : 60f;
                    if (y >= 10f && y <= top && Mathf.Abs(dx) <= 2.5f) return true;              // 다리
                    return y >= 4f && y <= 10f && Mathf.Abs(dx) <= 18f - (10f - y) * .6f;         // 받침
                }
                case DrinkGlass.찻잔: {
                    if (y >= 6f && y <= 14f && Mathf.Abs(dx) <= 34f - Mathf.Abs(y - 10f) * 1.5f) return true;  // 받침 접시
                    float hx = x - (cx + 31f), hy = y - 36f;
                    float r = Mathf.Sqrt(hx * hx + hy * hy);
                    return r >= 5f && r <= 9f && x > cx + 28f;
                }
                case DrinkGlass.병:
                    return y >= 96f && y <= 101f && Mathf.Abs(dx) <= 8f;   // 병뚜껑
                case DrinkGlass.사발:
                    return y >= 4f && y <= 10f && Mathf.Abs(dx) <= 14f;     // 굽
                default:
                    return false;
            }
        }

        public static GlassArt Glass(DrinkGlass glass) {
            if (glass == DrinkGlass.Auto) glass = DrinkGlass.긴잔;
            if (Glasses.TryGetValue(glass, out var art) && art != null && art.Outline != null) return art;
            var inside = new bool[GW * GH];
            var wall = new bool[GW * GH];
            int minY = GH, maxY = 0, minX = GW, maxX = 0;
            float cx = GW * .5f;
            for (int y = 0; y < GH; y++) {
                float half = InteriorHalf(glass, y + .5f);
                for (int x = 0; x < GW; x++) {
                    float dx = Mathf.Abs(x + .5f - cx);
                    bool inner = half > 0f && dx <= half;
                    inside[y * GW + x] = inner;
                    if (inner) { minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); }
                }
            }
            // 벽 = 안쪽을 3px 부풀린 곳(입구 쪽 위는 열어 둠) + 덧붙은 부분
            for (int y = 0; y < GH; y++)
            for (int x = 0; x < GW; x++) {
                int i = y * GW + x;
                if (inside[i]) continue;
                // 입구(가장 위 안쪽 줄보다 위)는 열어 둡니다.
                if (y > maxY) { wall[i] = Extra(glass, x + .5f, y + .5f); continue; }
                bool near = false;
                for (int oy = -3; oy <= 3 && !near; oy++)
                for (int ox = -3; ox <= 3 && !near; ox++) {
                    if (ox * ox + oy * oy > 10) continue;
                    int nx = x + ox, ny = y + oy;
                    if (nx < 0 || ny < 0 || nx >= GW || ny >= GH) continue;
                    if (inside[ny * GW + nx]) near = true;
                }
                wall[i] = near || Extra(glass, x + .5f, y + .5f);
            }
            var outline = new Color32[GW * GH];
            var full = new Color32[GW * GH];
            var ink = new Color32(24, 24, 24, 255);
            var glassTint = new Color32(236, 238, 240, 150);
            var liquid = new Color32(96, 96, 96, 255);
            var shine = new Color32(255, 255, 255, 200);
            int fillTop = minY + Mathf.RoundToInt((maxY - minY) * .82f);
            for (int y = 0; y < GH; y++)
            for (int x = 0; x < GW; x++) {
                int i = y * GW + x;
                if (wall[i]) { outline[i] = ink; full[i] = ink; continue; }
                if (!inside[i]) continue;
                outline[i] = glassTint;
                full[i] = y <= fillTop ? liquid : glassTint;
                // 유리 반짝임(왼쪽 위 짧은 선)
                float half = InteriorHalf(glass, y + .5f);
                if (x + .5f - cx < -half + 5f && x + .5f - cx > -half + 2f && y > minY + (maxY - minY) * .45f && y < maxY - 4) {
                    outline[i] = shine;
                    full[i] = shine;
                }
            }
            int iw = Mathf.Max(1, maxX - minX + 1), ih = Mathf.Max(1, maxY - minY + 1);
            var interior = new Color32[iw * ih];
            for (int y = 0; y < ih; y++)
            for (int x = 0; x < iw; x++)
                interior[y * iw + x] = inside[(y + minY) * GW + x + minX] ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            art = new GlassArt {
                Outline = MakeSprite(outline, GW, GH, glass + " outline", new Vector2(.5f, 0f)),
                Full = MakeSprite(full, GW, GH, glass + " full", new Vector2(.5f, 0f)),
                Interior = MakeSprite(interior, iw, ih, glass + " interior", new Vector2(.5f, 0f)),
                InteriorRect = new Rect(minX / (float)GW, minY / (float)GH, iw / (float)GW, ih / (float)GH),
                Width = GW,
                Height = GH,
                MinY = minY,
                MaxY = maxY,
                Kind = glass
            };
            Glasses[glass] = art;
            return art;
        }

        private static Sprite MakeSprite(Color32[] pixels, int w, int h, string name, Vector2 pivot) {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name, hideFlags = HideFlags.DontSave
            };
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, 200f, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
