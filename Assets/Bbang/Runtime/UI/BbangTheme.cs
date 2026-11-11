using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Bbang.UI {
    /// <summary>
    /// 이상한 손님들의 단일 디자인 시스템. 색 · 글자 크기 · 간격 · 절차 생성 스프라이트 · 픽셀 아이콘을 한 곳에서 관리합니다.
    /// 모든 UI는 이 값만 사용해야 크기와 글자 비율이 흐트러지지 않습니다.
    /// </summary>
    public static class BbangTheme {
        // ── 색 (7차: 스타듀밸리풍 나무 · 양피지) ───────────────────────────
        // UI 그림은 따뜻한 색으로 그리고, 화면에 나갈 때 BbangMonochrome이 흑백으로 바꿉니다.
        // 그래서 색 이름보다 "밝기"가 중요합니다: 종이(밝음) > 연필(중간) > 먹(어두움).
        public static readonly Color Paper = Hex(0xFFEAB9);
        public static readonly Color PaperShade = Hex(0xF3CF91);
        public static readonly Color PaperDeep = Hex(0xDDAE6C);
        public static readonly Color Ink = Hex(0x3A1E0E);
        public static readonly Color InkSoft = Hex(0x5A2D14);
        public static readonly Color Graphite = Hex(0x7B4D2C);
        public static readonly Color Pencil = Hex(0xA87B52);
        /// <summary>강조(도장 빨강). 흑백에서는 먹보다 조금 밝은 짙은 색입니다.</summary>
        public static readonly Color Stamp = Hex(0x9C2A1A);
        public static readonly Color StampDeep = Hex(0x6A1A10);
        public static readonly Color Leaf = Hex(0x4E8A2E);
        public static readonly Color Clear = new Color(0, 0, 0, 0);
        /// <summary>그림자는 반투명 짙은 갈색.</summary>
        public static readonly Color ShadowTint = new Color(.1f, .04f, .01f, .42f);

        // 픽셀 UI 전용 색(절차 생성 대체 그림에서만 씁니다)
        private static readonly Color PxOutline = Hex(0x2B1408);
        private static readonly Color PxWoodIn = Hex(0x4A230E);
        private static readonly Color PxParch = Hex(0xFBE3B0);
        private static readonly Color PxParchShade = Hex(0xF0CB8C);
        private static readonly Color PxDark = Hex(0x62301A);
        private static readonly Color PxDarkHi = Hex(0x9A5A2E);
        private static readonly Color PxDarkLo = Hex(0x2E150A);

        // ── 글자 크기 (1920x1080 기준, 이 값 외에는 쓰지 않습니다) ──────────
        public const float TextXS = 18f;
        public const float TextS = 22f;
        public const float TextM = 26f;
        public const float TextL = 32f;
        public const float TextXL = 44f;
        public const float TextXXL = 64f;
        public const float TextHero = 120f;

        // ── 간격 (8 단위 격자) ─────────────────────────────────────────────
        public const float S1 = 4f, S2 = 8f, S3 = 12f, S4 = 16f, S5 = 24f, S6 = 32f, S7 = 48f, S8 = 64f;
        public const float ControlHeight = 56f;
        public const float ControlHeightSmall = 44f;
        public const float ShadowOffset = 6f;

        public static Color Hex(int rgb, float a = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, a);

        public static Color WithAlpha(this Color c, float a) => new Color(c.r, c.g, c.b, a);

        // ── 폰트 ─────────────────────────────────────────────────────────
        private static TMP_FontAsset _body, _bold, _display, _legacy;
        private static bool _fontsTried;

        public static TMP_FontAsset Body { get { EnsureFonts(); return _body; } }
        public static TMP_FontAsset Bold { get { EnsureFonts(); return _bold; } }
        public static TMP_FontAsset Display { get { EnsureFonts(); return _display; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            _fontsTried = false;
            _body = _bold = _display = _legacy = null;
            Sprites.Clear();
            Icons.Clear();
            TiledSprites.Clear();
        }

        private static void EnsureFonts() {
            if (_fontsTried) return;
            _fontsTried = true;
            var settings = Resources.Load<GameFlowSettingsSO>("Bbang/GameFlowSettings");
            _legacy = settings != null && settings.font != null ? settings.font : TMP_Settings.defaultFontAsset;
            var galmuri = CreateFont("BbangFonts/Galmuri11") ?? _legacy;
            var galmuriBold = CreateFont("BbangFonts/Galmuri11-Bold") ?? galmuri;
            var galmuriDisplay = CreateFont("BbangFonts/Galmuri14") ?? galmuriBold;
            // 8차: 게임 글꼴을 온글잎 박다현체(손글씨)로. 굵은 글씨 · 제목은 같은 글꼴을 조금 두껍게 칠하고,
            // 이 글꼴에 없는 글자는 갈무리로 그립니다. 글꼴 파일이 없으면 예전 갈무리 그대로.
            _body = CreateHand(galmuri, .06f) ?? galmuri;
            _bold = CreateHand(galmuriBold, .2f) ?? galmuriBold;
            _display = CreateHand(galmuriDisplay, .2f) ?? galmuriDisplay;
        }

        /// <summary>
        /// 손글씨 글꼴은 글자 몸이 em 칸의 절반 정도로 작습니다(갈무리는 칸을 꽉 채움). 크기 숫자를 UI 곳곳에서 고치지 않도록
        /// 글꼴 자체를 1.45배로 키우고, 줄 높이 · 위아래 여백을 글자 몸에 맞춰 갈무리 때와 같은 줄 간격이 되게 합니다.
        /// </summary>
        private static TMP_FontAsset CreateHand(TMP_FontAsset fallback, float dilate) {
            var asset = CreateFont(HandFont);
            if (asset == null) return null;
            try {
                var face = asset.faceInfo;
                float em = face.pointSize;
                face.scale = HandScale;
                face.ascentLine = em * .74f;
                face.descentLine = em * -.18f;
                face.lineHeight = em * .92f;
                asset.faceInfo = face;
                if (asset.material != null) asset.material.SetFloat(ShaderUtilities.ID_FaceDilate, dilate);
                if (fallback != null && fallback != asset) {
                    asset.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
                    asset.fallbackFontAssetTable.Insert(0, fallback);
                }
            }
            catch (Exception error) { Debug.LogWarning("[Bbang] 손글씨 글꼴 설정 실패: " + error.Message); }
            return asset;
        }

        private const string HandFont = "BbangFonts/OnglipParkDahyun";
        private const float HandScale = 1.45f;

        private static TMP_FontAsset CreateFont(string resource) {
            try {
                var font = Resources.Load<Font>(resource);
                if (font == null) return null;
                var asset = TMP_FontAsset.CreateFontAsset(font, 44, 6, GlyphRenderMode.SDFAA, 2048, 2048,
                    AtlasPopulationMode.Dynamic, true);
                if (asset == null) return null;
                asset.name = font.name + " (Bbang Dynamic)";
                // 빌드에 포함된 기존 TMP 셰이더를 그대로 사용해 분홍색 글자를 방지합니다.
                if (_legacy != null && _legacy.material != null && asset.material != null)
                    asset.material.shader = _legacy.material.shader;
                if (_legacy != null && _legacy != asset) {
                    asset.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
                    asset.fallbackFontAssetTable.Add(_legacy);
                }
                return asset;
            }
            catch (Exception error) {
                Debug.LogWarning("[Bbang] 폰트를 만들지 못했습니다: " + resource + " / " + error.Message);
                return null;
            }
        }

        // ── 절차 생성 스프라이트 ──────────────────────────────────────────
        private static readonly Dictionary<string, Sprite> Sprites = new();

        // 픽셀 한 칸 = 화면(1920x1080 기준) 4칸. 스타듀밸리처럼 굵은 픽셀 나무 테두리를 씁니다.
        private const float Px4 = 25f, Px3 = 100f / 3f, Px2 = 50f;

        // 7차: 손으로 찍은 픽셀 그림(Resources/Bbang/UI, ClaudeTools/ui7.py가 만듦). 한 칸 = 화면 3픽셀.
        // 나무결 · 종이결이 늘어나 보이지 않도록 가장자리와 가운데는 늘이지 않고 반복(Tiled)합니다.
        // 그림 파일이 없으면 예전처럼 코드로 그린 대체 그림을 씁니다.
        /// <summary>큰 창: 먹선 · 나무 띠(결) · 모서리 못 · 양피지.</summary>
        public static Sprite Card => Skin("frame", 10, true, FrameSprite);
        /// <summary>모서리 못이 없는 틀(미니맵처럼 안에 그림을 끼우는 액자).</summary>
        public static Sprite FramePlain => Skin("frame_plain", 10, true, FrameSprite);
        /// <summary>짙은 나무 명판. HUD 이름표 · 제목판 · 알림처럼 게임 화면 위에 바로 뜨는 것에 씁니다.</summary>
        public static Sprite Chip => Skin("plate", 5, true, () => PlaqueSprite(PxDark, PxDarkHi, PxDarkLo));
        /// <summary>창 안의 밝은 칸(목록 한 줄 · 초상화 틀).</summary>
        public static Sprite Panel => Skin("panel", 4, true, () => InsetSprite(Hex(0xB8803F), Hex(0xDCA866), Hex(0xFFF4DA), Hex(0xFFEBC4)));
        /// <summary>가방 · 재료 칸(오목한 홈).</summary>
        public static Sprite Slot => Skin("slot", 4, false, () => InsetSprite(Hex(0xB8803F), Hex(0xDCA866), Hex(0xFFF4DA), Hex(0xF7D9A2)));
        /// <summary>큰 홈(가방 선반처럼 칸 여러 개를 담는 판).</summary>
        public static Sprite Inset => Skin("inset", 4, true, () => InsetSprite(Hex(0xDCA866), Hex(0xF0CB8C), Hex(0xFFF4DA), Hex(0xFBE3B0)));
        /// <summary>쪽지(가장자리가 조금 찢긴 종이). 주문서 · 말풍선 · 도움말.</summary>
        public static Sprite Note => Skin("note", 6, true, () => InsetSprite(PxOutline, Hex(0xD6D6D4), Hex(0xFFFFFF), PxParch, Px3));
        /// <summary>쪽지를 꽂는 빨간 압정(9조각 아님).</summary>
        public static Sprite Pin => Skin("pin", 0, false, () => PixelDisc(8, 0));
        /// <summary>지역 이름 두루마리: 양 끝 말린 종이 + 가운데 띠(가로로만 늘어남).</summary>
        public static Sprite Scroll => SkinBorder("scroll", new Vector4(11, 0, 11, 0), true, FrameSprite);
        /// <summary>시계 원판(나무 테 · 진행 고리 홈 · 종이 얼굴).</summary>
        public static Sprite Dial => Skin("dial", 0, false, () => PixelDisc(38, 0));
        /// <summary>시계 진행 고리(9시 → 6시 → 3시로 밝음 → 어둠). Filled Radial로 씁니다.</summary>
        public static Sprite DialRing => Skin("dial_ring", 0, false, () => PixelDisc(38, 5));
        /// <summary>게이지 틀(먹선 · 나무 · 홈).</summary>
        public static Sprite BarFrame => Skin("bar_frame", 3, false, () => Tintable(9, 9, 2, 0, 3, Px3));
        /// <summary>게이지 채움(흰색 위 밝은 줄 · 아래 그늘). 색을 입혀 씁니다.</summary>
        public static Sprite BarFill => SkinBorder("bar_fill", new Vector4(0, 1, 0, 1), true, () => Solid(4, Color.white));
        /// <summary>돈 계수기 숫자 칸.</summary>
        public static Sprite Digit => Skin("digit", 0, false, () => Solid(4, Hex(0x3A1B0B)));
        /// <summary>새긴 선(양 끝 마름모 장식).</summary>
        public static Sprite DividerLine => SkinBorder("divider", new Vector4(6, 0, 6, 0), true, Engraved);
        /// <summary>색을 입혀 쓰는 칩(회색 테 · 위 밝게 · 아래 그늘). Image.color를 곱하면 입체감이 남습니다.</summary>
        public static Sprite Shape => Skin("shape", 3, false, () => Tintable(9, 9, 2, 0, 3, Px3));
        public static Sprite ShapeSmall => Skin("shape_small", 2, false, () => Tintable(6, 6, 1, 0, 2, Px2));
        /// <summary>테 없는 단색 모양(색 판 · 막대처럼 테가 거슬리는 곳).</summary>
        public static Sprite Flat => Cached("flat", () => Tintable(9, 9, 2, 0, 3, Px3));
        /// <summary>얇은 테두리만 있는 모양(흰색).</summary>
        public static Sprite Outline => Cached("outline", () => Tintable(9, 9, 2, 1, 3, Px3));
        public static Sprite Pill => Cached("pill", () => Tintable(12, 12, 3, 0, 5, Px3));
        public static Sprite KeyCap => SkinBorder("keycap", new Vector4(3, 4, 3, 3), false, KeyCapSprite);
        public static Sprite Square => Cached("square", () => Solid(4, Color.white));
        public static Sprite Circle => Cached("circle", () => PixelDisc(38, 0));
        public static Sprite Ring => Cached("ring", () => PixelDisc(38, 5));
        public static Sprite RingThin => Cached("ringThin", () => PixelDisc(38, 2));
        public static Sprite SoftCircle => Cached("softCircle", SoftDisc);
        public static Sprite Iris => Cached("iris", IrisSprite);
        /// <summary>양피지에 새긴 선. 가로로 반복됩니다.</summary>
        public static Sprite DottedLine => DividerLine;
        public static Sprite Hatch => Cached("hatch", HatchSprite);
        /// <summary>말풍선 꼬리(아래를 가리키는 작은 삼각형). 말풍선 창 아래에 겹쳐 붙입니다.</summary>
        public static Sprite BubbleTail => Cached("bubbleTail", TailSprite);

        private static Sprite TailSprite() {
            string[] rows = {
                "##########",
                ".#wwwwww#.",
                "..#wwww#..",
                "...#ww#...",
                "....##....",
            };
            int w = rows[0].Length, h = rows.Length;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) {
                char c = rows[y][x];
                px[y * w + x] = c == '#' ? Hex(0xB8803F) : c == 'w' ? PxParch : Clear;
            }
            // 윗줄은 말풍선 테두리와 겹치는 자리라 종이로 칠해 이음새를 지웁니다.
            for (int x = 1; x < w - 1; x++) px[x] = PxParch;
            return PixelSprite(px, w, h, Px3, Vector4.zero);
        }

        // 버튼 면(나무판). 마우스를 올리면 한 단계 밝아집니다. 경계 = (왼, 아래, 오른, 위)
        private static readonly Vector4 ButtonBorder = new Vector4(5, 7, 5, 5);
        public static Sprite ButtonNormal => SkinBorder("btn_normal", ButtonBorder, true, () => ButtonSprite(Hex(0xF6C77E), Hex(0xFFE3A8), Hex(0xD9974A), Hex(0xA9571F)));
        public static Sprite ButtonNormalHover => SkinBorder("btn_normal_hover", ButtonBorder, true, () => ButtonSprite(Hex(0xFFD89A), Hex(0xFFF0CC), Hex(0xE3A759), Hex(0xA9571F)));
        public static Sprite ButtonPrimary => SkinBorder("btn_primary", ButtonBorder, true, () => ButtonSprite(Hex(0x8E4A1C), Hex(0xC0703A), Hex(0x5C2A0E), Hex(0x4A230E)));
        public static Sprite ButtonPrimaryHover => SkinBorder("btn_primary_hover", ButtonBorder, true, () => ButtonSprite(Hex(0xA3582A), Hex(0xD4844A), Hex(0x6A3212), Hex(0x4A230E)));
        public static Sprite ButtonDanger => SkinBorder("btn_danger", ButtonBorder, true, () => ButtonSprite(Hex(0x5A1E14), Hex(0x8A3A28), Hex(0x3A120A), Hex(0x2B1408)));
        public static Sprite ButtonDangerHover => SkinBorder("btn_danger_hover", ButtonBorder, true, () => ButtonSprite(Hex(0x6E281A), Hex(0x9E4A34), Hex(0x44160C), Hex(0x2B1408)));
        public static Sprite ButtonDark => SkinBorder("btn_dark", ButtonBorder, true, () => ButtonSprite(Hex(0xC98A4E), Hex(0xE8B06E), Hex(0x9C5E2A), Hex(0x7B3A14)));
        public static Sprite ButtonDarkHover => SkinBorder("btn_dark_hover", ButtonBorder, true, () => ButtonSprite(Hex(0xD99A5C), Hex(0xF2C080), Hex(0xA86A34), Hex(0x7B3A14)));

        // 월드(스프라이트 렌더러)용: 같은 그림을 작은 픽셀로. 장소 이름판 · 말풍선.
        public static Sprite WorldPlate => Cached("worldPlate", () => PlaqueSprite(PxDark, PxDarkHi, PxDarkLo, 64f));
        public static Sprite WorldNote => Cached("worldNote", () => InsetSprite(PxOutline, Hex(0xF0CB8C), Hex(0xFFF4DA), PxParch, 64f));

        // ── 그림 파일 불러오기 ───────────────────────────────────────────
        private static readonly HashSet<Sprite> TiledSprites = new();

        /// <summary>9조각 그림을 늘일지(Sliced) 반복할지(Tiled). 경계가 없으면 Simple.</summary>
        public static UnityEngine.UI.Image.Type TypeFor(Sprite sprite) =>
            sprite == null || sprite.border == Vector4.zero ? UnityEngine.UI.Image.Type.Simple
            : TiledSprites.Contains(sprite) ? UnityEngine.UI.Image.Type.Tiled : UnityEngine.UI.Image.Type.Sliced;

        private static Sprite Skin(string file, int border, bool tiled, Func<Sprite> fallback) =>
            SkinBorder(file, new Vector4(border, border, border, border), tiled, fallback);

        private static Sprite SkinBorder(string file, Vector4 border, bool tiled, Func<Sprite> fallback) =>
            Cached("7/" + file, () => {
                var tex = Resources.Load<Texture2D>("Bbang/UI/" + file);
                if (tex == null) return fallback();
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), Px3, 0,
                    SpriteMeshType.FullRect, border);
                if (tiled && border != Vector4.zero) TiledSprites.Add(sprite);
                return sprite;
            });

        private static Texture2D _grain;
        public static Texture2D Grain => _grain != null ? _grain : (_grain = GrainTexture());

        private static Sprite Cached(string key, Func<Sprite> make) {
            if (Sprites.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            sprite = make();
            sprite.name = "Bbang " + key;
            Sprites[key] = sprite;
            return sprite;
        }

        private static Texture2D NewTexture(int w, int h, FilterMode filter, TextureWrapMode wrap = TextureWrapMode.Clamp) {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) {
                filterMode = filter, wrapMode = wrap, hideFlags = HideFlags.DontSave
            };
            return tex;
        }

        private static bool Inside(float px, float py, float w, float h, float r) {
            if (w <= 0 || h <= 0) return false;
            if (px < 0 || py < 0 || px > w || py > h) return false;
            float qx = Mathf.Max(Mathf.Abs(px - w * .5f) - (w * .5f - r), 0f);
            float qy = Mathf.Max(Mathf.Abs(py - h * .5f) - (h * .5f - r), 0f);
            return qx * qx + qy * qy <= r * r + .01f;
        }

        // ── 픽셀 틀 생성기 ───────────────────────────────────────────────
        // 둥근 모서리 마스크를 4방향으로 한 겹씩 깎아 가며 "몇 번째 테두리인지"를 셉니다(0 = 가장 바깥).
        private static bool[] RoundedMask(int w, int h, int r) {
            var m = new bool[w * h];
            for (int i = 0; i < m.Length; i++) m[i] = true;
            int[,] cut = r switch {
                1 => new[,] { { 0, 0 } },
                2 => new[,] { { 0, 0 }, { 1, 0 }, { 0, 1 } },
                3 => new[,] { { 0, 0 }, { 1, 0 }, { 2, 0 }, { 0, 1 }, { 0, 2 }, { 1, 1 } },
                _ => new int[0, 2]
            };
            for (int k = 0; k < cut.GetLength(0); k++) {
                int cx = cut[k, 0], cy = cut[k, 1];
                m[cy * w + cx] = false;
                m[cy * w + (w - 1 - cx)] = false;
                m[(h - 1 - cy) * w + cx] = false;
                m[(h - 1 - cy) * w + (w - 1 - cx)] = false;
            }
            return m;
        }

        private static int[] Depths(bool[] mask, int w, int h) {
            var depth = new int[w * h];
            for (int i = 0; i < depth.Length; i++) depth[i] = -1;
            var cur = (bool[])mask.Clone();
            for (int d = 0; d < 64; d++) {
                bool any = false;
                var next = new bool[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) {
                    int i = y * w + x;
                    if (!cur[i]) continue;
                    any = true;
                    bool inner = x > 0 && x < w - 1 && y > 0 && y < h - 1 &&
                                 cur[i - 1] && cur[i + 1] && cur[i - w] && cur[i + w];
                    if (inner) next[i] = true;
                    else depth[i] = d;
                }
                if (!any) break;
                cur = next;
            }
            return depth;
        }

        /// <summary>(x, y)는 위쪽이 0인 좌표. 가장 가까운 가장자리가 위나 왼쪽이면 true(밝은 쪽).</summary>
        private static bool TopLeft(int x, int y, int w, int h) {
            int top = y, left = x, bottom = h - 1 - y, right = w - 1 - x;
            int min = Mathf.Min(Mathf.Min(top, left), Mathf.Min(bottom, right));
            return top == min || left == min;
        }

        /// <summary>위쪽이 0인 픽셀 배열을 텍스처(아래쪽이 0)로 옮겨 9조각 스프라이트를 만듭니다.</summary>
        private static Sprite PixelSprite(Color[] topDown, int w, int h, float ppu, Vector4 border, FilterMode filter = FilterMode.Point) {
            var tex = NewTexture(w, h, filter);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) px[(h - 1 - y) * w + x] = topDown[y * w + x];
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), ppu, 0, SpriteMeshType.FullRect, border);
        }

        private static Sprite FrameSprite() {
            const int w = 16, h = 16;
            var depth = Depths(RoundedMask(w, h, 2), w, h);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) {
                int d = depth[y * w + x];
                bool tl = TopLeft(x, y, w, h);
                // 흰 종이 + 굵은 먹선(2px) + 안쪽 가는 회색 선: 말풍선 같은 깔끔한 창
                px[y * w + x] = d switch {
                    < 0 => Clear,
                    0 => PxOutline,
                    1 => PxOutline,
                    2 => PxParch,
                    3 => PxWoodIn,
                    4 => tl ? PxParchShade : PxParch,
                    _ => PxParch
                };
            }
            // 3배 픽셀: 테두리 두께 약 12px(작은 HUD 카드의 안쪽 여백과도 겹치지 않게)
            return PixelSprite(px, w, h, Px3, new Vector4(5, 5, 5, 5));
        }

        private static Sprite PlaqueSprite(Color face, Color hi, Color lo, float ppu = Px4) {
            const int w = 12, h = 12;
            var depth = Depths(RoundedMask(w, h, 2), w, h);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) {
                int d = depth[y * w + x];
                px[y * w + x] = d < 0 ? Clear : d == 0 ? PxOutline : d == 1 ? (TopLeft(x, y, w, h) ? hi : lo) : face;
            }
            return PixelSprite(px, w, h, ppu, new Vector4(3, 3, 3, 3));
        }

        private static Sprite InsetSprite(Color line, Color shade, Color light, Color fill, float ppu = Px4) {
            const int w = 10, h = 10;
            var depth = Depths(RoundedMask(w, h, 1), w, h);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) {
                int d = depth[y * w + x];
                // 홈: 위 · 왼쪽 안쪽이 그늘지고 아래 · 오른쪽이 밝게 들뜬 모양
                px[y * w + x] = d < 0 ? Clear : d == 0 ? line : d == 1 ? (TopLeft(x, y, w, h) ? shade : light) : fill;
            }
            return PixelSprite(px, w, h, ppu, new Vector4(3, 3, 3, 3));
        }

        private static Sprite ButtonSprite(Color face, Color hi, Color lo, Color bevel) {
            const int w = 12, h = 14;
            var depth = Depths(RoundedMask(w, h, 2), w, h);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) {
                int d = depth[y * w + x];
                Color c;
                if (d < 0) c = Clear;
                else if (d == 0) c = PxOutline;
                else if (y >= h - 3) c = bevel;                 // 아래 두 줄은 나무판의 옆면
                else if (d == 1) c = TopLeft(x, y, w, h - 2) ? hi : lo;
                else c = face;
                px[y * w + x] = c;
            }
            // Vector4 border = (왼쪽, 아래, 오른쪽, 위)
            return PixelSprite(px, w, h, Px4, new Vector4(4, 5, 4, 4));
        }

        private static Sprite KeyCapSprite() {
            const int w = 10, h = 11;
            var depth = Depths(RoundedMask(w, h, 1), w, h);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) {
                int d = depth[y * w + x];
                px[y * w + x] = d < 0 ? Clear : d == 0 ? PxOutline : y >= h - 3 ? Hex(0xA8A8A6) : Hex(0xFFFFFF);
            }
            return PixelSprite(px, w, h, Px3, new Vector4(3, 4, 3, 3));
        }

        /// <summary>색을 입혀 쓰는 흰 모양. line>0이면 테두리만.</summary>
        private static Sprite Tintable(int w, int h, int radius, int line, int slice, float ppu) {
            var depth = Depths(RoundedMask(w, h, radius), w, h);
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++)
                px[i] = depth[i] < 0 ? Clear : line > 0 && depth[i] >= line ? Clear : Color.white;
            return PixelSprite(px, w, h, ppu, new Vector4(slice, slice, slice, slice));
        }

        /// <summary>픽셀 원(계단 모서리). ring>0이면 그 두께의 고리.</summary>
        private static Sprite PixelDisc(int size, int ring) {
            var px = new Color[size * size];
            float c = size * .5f, r = size * .5f - .5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) {
                float d = Mathf.Sqrt((x + .5f - c) * (x + .5f - c) + (y + .5f - c) * (y + .5f - c));
                bool on = d <= r && (ring <= 0 || d >= r - ring);
                px[y * size + x] = on ? Color.white : Clear;
            }
            return PixelSprite(px, size, size, 100f, Vector4.zero);
        }

        private static Sprite Solid(int size, Color color) {
            var tex = NewTexture(size, size, FilterMode.Point);
            var px = new Color[size * size];
            for (int i = 0; i < px.Length; i++) px[i] = color;
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(1, 1, 1, 1));
        }

        private static Sprite SoftDisc() {
            const int size = 64;
            var tex = NewTexture(size, size, FilterMode.Bilinear);
            var px = new Color[size * size];
            float c = size * .5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) {
                float d = Mathf.Sqrt((x + .5f - c) * (x + .5f - c) + (y + .5f - c) * (y + .5f - c)) / c;
                float a = Mathf.Clamp01(1f - d);
                px[y * size + x] = new Color(1, 1, 1, a * a * (3f - 2f * a));
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f);
        }

        private static Sprite IrisSprite() {
            const int size = 256;
            var tex = NewTexture(size, size, FilterMode.Bilinear);
            var px = new Color[size * size];
            float c = size * .5f, r = size * .5f - 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) {
                float d = Mathf.Sqrt((x + .5f - c) * (x + .5f - c) + (y + .5f - c) * (y + .5f - c));
                px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(d - r + .5f));
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f);
        }

        private static Sprite Engraved() {
            var tex = NewTexture(4, 2, FilterMode.Point, TextureWrapMode.Repeat);
            var px = new Color[8];
            for (int x = 0; x < 4; x++) { px[x] = Hex(0xFFFFFF); px[4 + x] = Hex(0xA6A6A4); } // 아래(0행)가 밝은 줄, 위가 어두운 줄
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, 4, 2), new Vector2(.5f, .5f), Px4, 0, SpriteMeshType.FullRect);
        }

        private static Sprite HatchSprite() {
            const int size = 16;
            var tex = NewTexture(size, size, FilterMode.Point, TextureWrapMode.Repeat);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) px[y * size + x] = (x + y) % 8 < 2 ? Color.white : Clear;
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
        }

        private static Texture2D GrainTexture() {
            const int size = 128;
            var tex = NewTexture(size, size, FilterMode.Point, TextureWrapMode.Repeat);
            var px = new Color[size * size];
            var random = new System.Random(4127);
            for (int i = 0; i < px.Length; i++) {
                float v = (float)random.NextDouble();
                px[i] = new Color(v, v, v, 1f);
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        // ── 픽셀 아이콘 (단색 마스크, Image.color로 칠합니다) ────────────────
        private static readonly Dictionary<string, Sprite> Icons = new();

        public static Sprite Icon(string name) {
            if (Icons.TryGetValue(name, out var s) && s != null) return s;
            var canvas = new IconCanvas(16);
            switch (name) {
                case "coin":
                    canvas.Ring(8, 8, 7, 1.6f); canvas.Ring(8, 8, 4.2f, 1.2f); canvas.Rect(7.4f, 5.5f, 8.6f, 10.5f); break;
                case "clock":
                    canvas.Ring(8, 8, 7, 1.6f); canvas.Line(8, 8, 8, 12.5f, 1.4f); canvas.Line(8, 8, 11, 8, 1.4f); break;
                case "sun":
                    canvas.Disc(8, 8, 3.6f);
                    for (int i = 0; i < 8; i++) {
                        float a = i * Mathf.PI / 4f;
                        canvas.Line(8 + Mathf.Cos(a) * 5.2f, 8 + Mathf.Sin(a) * 5.2f, 8 + Mathf.Cos(a) * 7.4f, 8 + Mathf.Sin(a) * 7.4f, 1.4f);
                    }
                    break;
                case "lantern":
                    canvas.Rect(6.5f, 13f, 9.5f, 14.5f); canvas.Ring(8, 14.6f, 1.6f, 1f);
                    canvas.RoundRect(4f, 3f, 12f, 12.5f, 2f); canvas.RoundRect(5.6f, 4.6f, 10.4f, 10.9f, 1.4f, false);
                    canvas.Disc(8, 7.5f, 1.7f); canvas.Rect(3f, 1.5f, 13f, 3f); break;
                case "run":
                    canvas.Disc(10.5f, 13f, 1.9f);
                    canvas.Line(9.5f, 10.5f, 7.5f, 6.5f, 2f); canvas.Line(7.5f, 6.5f, 10.5f, 3.5f, 1.8f); canvas.Line(10.5f, 3.5f, 10.5f, 1.2f, 1.8f);
                    canvas.Line(7.5f, 6.5f, 4.5f, 4f, 1.8f); canvas.Line(9f, 9.5f, 12.5f, 8f, 1.6f); canvas.Line(9f, 9.5f, 5.5f, 10.5f, 1.6f);
                    canvas.Line(1f, 8f, 3.5f, 8f, 1.2f); canvas.Line(1.5f, 5.5f, 3.2f, 5.5f, 1.2f); break;
                case "flame":
                    canvas.Poly(new[] { new Vector2(8, 15f), new Vector2(3.5f, 7f), new Vector2(12.5f, 7f) });
                    canvas.Disc(8, 6f, 4.6f); canvas.Disc(8, 5.2f, 2.2f, false); canvas.Rect(2f, .5f, 14f, 1.8f); break;
                case "knife":
                    canvas.Poly(new[] { new Vector2(2f, 3.5f), new Vector2(11.5f, 13f), new Vector2(13.5f, 12f), new Vector2(5f, 2f) });
                    canvas.Line(2.2f, 2.2f, .8f, .8f, 2.4f); canvas.Rect(1f, 13f, 5f, 14.5f); canvas.Rect(7f, 14f, 15f, 15.2f); break;
                case "oven":
                    canvas.RoundRect(1.5f, 1.5f, 14.5f, 14f, 1.5f); canvas.Rect(3.5f, 3.5f, 12.5f, 10f, false);
                    canvas.Rect(5f, 8.2f, 11f, 9.2f); canvas.Disc(4.5f, 12f, .9f, false); canvas.Disc(7.5f, 12f, .9f, false); break;
                case "cup":
                    canvas.Poly(new[] { new Vector2(3f, 13f), new Vector2(13f, 13f), new Vector2(11f, 2f), new Vector2(5f, 2f) });
                    canvas.Rect(4.4f, 9.5f, 11.6f, 11.8f, false); canvas.Line(10f, 13f, 12.5f, 15.5f, 1.2f); break;
                case "shade":
                    canvas.Disc(8, 9.5f, 6f); canvas.Rect(2f, 2f, 14f, 9.5f);
                    canvas.Disc(3.5f, 2f, 1.5f, false); canvas.Disc(8f, 2f, 1.5f, false); canvas.Disc(12.5f, 2f, 1.5f, false);
                    canvas.Disc(5.8f, 9.5f, 1.4f, false); canvas.Disc(10.2f, 9.5f, 1.4f, false); break;
                case "lock":
                    canvas.Ring(8, 10.5f, 3.4f, 1.6f); canvas.RoundRect(3f, 1.5f, 13f, 9.5f, 1.5f); canvas.Rect(7.3f, 3.5f, 8.7f, 6.5f, false); break;
                case "moon":
                    canvas.Disc(8, 8, 6.6f); canvas.Disc(11, 10.5f, 5.6f, false); break;
                case "bag":
                    canvas.RoundRect(2.5f, 1.5f, 13.5f, 11f, 2.5f); canvas.Ring(8, 11.5f, 3.2f, 1.4f); canvas.Rect(5, 5.5f, 11, 6.7f, false); break;
                case "heart":
                    canvas.Disc(5.4f, 10, 3.4f); canvas.Disc(10.6f, 10, 3.4f);
                    canvas.Poly(new[] { new Vector2(2.1f, 9.3f), new Vector2(13.9f, 9.3f), new Vector2(8, 2.2f) }); break;
                case "house":
                    canvas.Poly(new[] { new Vector2(1.5f, 8.5f), new Vector2(8, 14.5f), new Vector2(14.5f, 8.5f) });
                    canvas.Rect(3.5f, 1.5f, 12.5f, 9f); canvas.Rect(6.8f, 1.5f, 9.2f, 6f, false); break;
                case "star":
                    canvas.Star(8, 8, 7.3f, 3.1f); break;
                case "check":
                    canvas.Line(2.5f, 8, 6.2f, 4, 2.2f); canvas.Line(6.2f, 4, 13.5f, 12.5f, 2.2f); break;
                case "cross":
                    canvas.Line(3, 3, 13, 13, 2.2f); canvas.Line(3, 13, 13, 3, 2.2f); break;
                case "pin":
                    canvas.Disc(8, 10, 5f); canvas.Poly(new[] { new Vector2(3.6f, 8.5f), new Vector2(12.4f, 8.5f), new Vector2(8, 1f) });
                    canvas.Disc(8, 10, 2f, false); break;
                case "chest":
                    canvas.RoundRect(1.5f, 2f, 14.5f, 12.5f, 2f); canvas.Rect(1.5f, 8f, 14.5f, 9.2f, false);
                    canvas.Rect(6.8f, 6f, 9.2f, 10.5f, false); canvas.Rect(7.4f, 6.6f, 8.6f, 9.9f); break;
                case "paw":
                    canvas.Disc(8, 5.5f, 3.6f); canvas.Disc(3.6f, 9.5f, 1.8f); canvas.Disc(6.5f, 12.5f, 1.8f);
                    canvas.Disc(9.5f, 12.5f, 1.8f); canvas.Disc(12.4f, 9.5f, 1.8f); break;
                case "leaf":
                    canvas.Ellipse(8, 8, 6.8f, 3.6f, 45f); canvas.Line(3.5f, 3.5f, 12, 12, 1f, false); break;
                case "map":
                    canvas.Poly(new[] { new Vector2(1.5f, 3f), new Vector2(5.5f, 1.5f), new Vector2(5.5f, 13f), new Vector2(1.5f, 14.5f) });
                    canvas.Poly(new[] { new Vector2(6.5f, 1.5f), new Vector2(9.5f, 3f), new Vector2(9.5f, 14.5f), new Vector2(6.5f, 13f) });
                    canvas.Poly(new[] { new Vector2(10.5f, 3f), new Vector2(14.5f, 1.5f), new Vector2(14.5f, 13f), new Vector2(10.5f, 14.5f) }); break;
                case "book":
                    canvas.RoundRect(2.5f, 1.5f, 13.5f, 14.5f, 1.5f); canvas.Rect(4.5f, 1.5f, 5.6f, 14.5f, false);
                    canvas.Rect(7.5f, 10f, 11.5f, 11.2f, false); canvas.Rect(7.5f, 7.5f, 11.5f, 8.7f, false); break;
                case "taxi":
                    canvas.RoundRect(1.5f, 4f, 14.5f, 9.5f, 2f); canvas.RoundRect(4f, 8f, 12f, 12.5f, 2f);
                    canvas.Disc(4.5f, 4f, 2f, false); canvas.Disc(11.5f, 4f, 2f, false); canvas.Disc(4.5f, 4f, 1.2f); canvas.Disc(11.5f, 4f, 1.2f); break;
                case "warning":
                    canvas.Poly(new[] { new Vector2(8, 15f), new Vector2(15.2f, 1.5f), new Vector2(0.8f, 1.5f) });
                    canvas.Rect(7.2f, 6f, 8.8f, 11f, false); canvas.Rect(7.2f, 3.2f, 8.8f, 4.8f, false); break;
                case "pot":
                    canvas.RoundRect(2.5f, 2f, 13.5f, 10f, 3f); canvas.Rect(1f, 8.6f, 15f, 10.4f); canvas.Rect(6.5f, 10.4f, 9.5f, 12f);
                    canvas.Line(5.5f, 12.8f, 5.5f, 15f, 1f); canvas.Line(10.5f, 12.8f, 10.5f, 15f, 1f); break;
                case "person":
                    canvas.Disc(8, 11.5f, 3.2f); canvas.RoundRect(3f, 1.5f, 13f, 7.5f, 3f); break;
                case "wrench":
                    canvas.Line(4, 4, 11, 11, 2.4f); canvas.Ring(11.5f, 11.5f, 3.2f, 1.8f); canvas.Rect(12f, 12f, 16f, 16f, false); break;
                case "scroll":
                    canvas.RoundRect(3f, 2f, 13f, 14f, 1.5f); canvas.Rect(5f, 10.5f, 11f, 11.7f, false);
                    canvas.Rect(5f, 8f, 11f, 9.2f, false); canvas.Rect(5f, 5.5f, 9f, 6.7f, false); break;
                case "up": canvas.Poly(new[] { new Vector2(8, 14f), new Vector2(14f, 5f), new Vector2(2f, 5f) }); break;
                case "down": canvas.Poly(new[] { new Vector2(8, 2f), new Vector2(2f, 11f), new Vector2(14f, 11f) }); break;
                case "left": canvas.Poly(new[] { new Vector2(2f, 8f), new Vector2(11f, 14f), new Vector2(11f, 2f) }); break;
                case "right": canvas.Poly(new[] { new Vector2(14f, 8f), new Vector2(5f, 2f), new Vector2(5f, 14f) }); break;
                case "dot": canvas.Disc(8, 8, 3.5f); break;
                case "arrow":
                    canvas.Poly(new[] { new Vector2(8, 15f), new Vector2(14f, 2f), new Vector2(8f, 5.5f), new Vector2(2f, 2f) }); break;
                case "tree":
                    canvas.Poly(new[] { new Vector2(8, 15f), new Vector2(14f, 5f), new Vector2(2f, 5f) }); canvas.Rect(6.8f, 1f, 9.2f, 5.5f); break;
                case "water":
                    for (int i = 0; i < 3; i++) canvas.Wave(3.5f + i * 4.2f, 1.2f); break;
                case "hourglass":
                    canvas.Poly(new[] { new Vector2(3, 14.5f), new Vector2(13, 14.5f), new Vector2(8, 8) });
                    canvas.Poly(new[] { new Vector2(3, 1.5f), new Vector2(13, 1.5f), new Vector2(8, 8) }); break;
                // ── 6차 피드백: 아이콘 중심 UI에 쓰는 그림 ──
                case "gear":
                    canvas.Ring(8, 8, 5.4f, 2.4f);
                    for (int i = 0; i < 8; i++) {
                        float a = i * Mathf.PI / 4f;
                        canvas.Line(8 + Mathf.Cos(a) * 4.8f, 8 + Mathf.Sin(a) * 4.8f, 8 + Mathf.Cos(a) * 7.2f, 8 + Mathf.Sin(a) * 7.2f, 2.2f);
                    }
                    break;
                case "eye":
                    canvas.Ellipse(8, 8, 7.2f, 4.4f, 0f); canvas.Ellipse(8, 8, 5.6f, 3f, 0f, false); canvas.Disc(8, 8, 2.4f); break;
                case "hand":
                    canvas.RoundRect(3.5f, 1.5f, 12f, 9.5f, 2.5f);
                    canvas.Rect(4f, 8f, 5.8f, 13.5f); canvas.Rect(6.4f, 8f, 8.2f, 15f); canvas.Rect(8.8f, 8f, 10.6f, 14.2f);
                    canvas.Line(11.5f, 6f, 14.5f, 9.5f, 2f); break;
                case "sword":
                    canvas.Poly(new[] { new Vector2(14.8f, 15f), new Vector2(15f, 12.2f), new Vector2(6.2f, 3.6f), new Vector2(4.4f, 5.4f) });
                    canvas.Line(2.6f, 7.4f, 7.6f, 2.4f, 1.8f); canvas.Line(1.2f, 1.2f, 4.2f, 4.2f, 2.2f); break;
                case "slash":
                    for (int i = 0; i < 3; i++) canvas.Line(2f + i * 2.4f, 14f - i * 1.2f, 12.5f + i * .8f, 1.8f + i * 2.2f, 1.3f);
                    break;
                case "bolt":
                    canvas.Poly(new[] { new Vector2(10f, 15.5f), new Vector2(3f, 7f), new Vector2(7.5f, 7f), new Vector2(5.5f, .5f),
                        new Vector2(13f, 9.5f), new Vector2(8.6f, 9.5f) }); break;
                case "volcano":
                    canvas.Poly(new[] { new Vector2(.5f, 1f), new Vector2(15.5f, 1f), new Vector2(10.5f, 9.5f), new Vector2(5.5f, 9.5f) });
                    canvas.Rect(6.6f, 7.4f, 9.4f, 9.5f, false);
                    canvas.Disc(6.5f, 12f, 1.6f); canvas.Disc(9.2f, 13.4f, 2f); canvas.Disc(11.8f, 14.6f, 1.3f); break;
                case "palm":
                    canvas.Line(7f, 1f, 8.6f, 9f, 1.8f);
                    canvas.Ellipse(4.6f, 10.2f, 4.2f, 1.5f, 25f); canvas.Ellipse(11.8f, 10.4f, 4.2f, 1.5f, -25f);
                    canvas.Ellipse(6.4f, 12.8f, 3.6f, 1.4f, -35f); canvas.Ellipse(10.8f, 13f, 3.6f, 1.4f, 35f); canvas.Disc(8.6f, 9.8f, 1.6f); break;
                case "snow":
                    for (int i = 0; i < 3; i++) {
                        float a = i * Mathf.PI / 3f;
                        canvas.Line(8 - Mathf.Cos(a) * 6.8f, 8 - Mathf.Sin(a) * 6.8f, 8 + Mathf.Cos(a) * 6.8f, 8 + Mathf.Sin(a) * 6.8f, 1.5f);
                    }
                    canvas.Disc(8, 8, 1.8f, false); break;
                case "crystal":
                    canvas.Poly(new[] { new Vector2(8f, 15.5f), new Vector2(11.6f, 10.5f), new Vector2(10.6f, 1f), new Vector2(5.4f, 1f), new Vector2(4.4f, 10.5f) });
                    canvas.Poly(new[] { new Vector2(2.4f, 9.6f), new Vector2(4.6f, 7.2f), new Vector2(4.6f, 1f), new Vector2(.6f, 1f), new Vector2(.6f, 7.2f) });
                    canvas.Poly(new[] { new Vector2(13.6f, 9f), new Vector2(15.4f, 6.8f), new Vector2(15.4f, 1f), new Vector2(11.4f, 1f), new Vector2(11.4f, 6.8f) });
                    canvas.Line(8f, 13.4f, 8f, 3f, 1f, false); break;
                case "mountain":
                    canvas.Poly(new[] { new Vector2(.5f, 1.5f), new Vector2(6.5f, 12.5f), new Vector2(11f, 4.5f), new Vector2(12f, 1.5f) });
                    canvas.Poly(new[] { new Vector2(6f, 1.5f), new Vector2(11f, 9f), new Vector2(15.5f, 1.5f) }); break;
                case "fish":
                    canvas.Ellipse(7f, 8f, 5.6f, 3.6f, 0f); canvas.Poly(new[] { new Vector2(11f, 8f), new Vector2(15.5f, 12f), new Vector2(15.5f, 4f) });
                    canvas.Disc(4.2f, 8.8f, .9f, false); break;
                case "meat":
                    canvas.Disc(6.2f, 9.6f, 5f); canvas.Line(9f, 6.6f, 13.2f, 2.6f, 2f); canvas.Disc(13.8f, 3.4f, 1.4f); canvas.Disc(12.6f, 1.8f, 1.4f);
                    canvas.Disc(4.6f, 11f, 1.3f, false); break;
                case "apple":
                    canvas.Disc(5.6f, 7f, 4.6f); canvas.Disc(10.4f, 7f, 4.6f); canvas.Rect(7.4f, 10.5f, 8.6f, 14f); canvas.Ellipse(11f, 13.2f, 2.6f, 1.2f, 25f); break;
                case "mushroom":
                    canvas.Poly(new[] { new Vector2(1f, 8f), new Vector2(15f, 8f), new Vector2(12f, 13f), new Vector2(8f, 14.6f), new Vector2(4f, 13f) });
                    canvas.RoundRect(5.5f, 1f, 10.5f, 8.5f, 1.8f); canvas.Disc(5.4f, 11f, 1.2f, false); canvas.Disc(10f, 12f, 1.1f, false); break;
                case "sprout":
                    canvas.Line(8f, 1f, 8f, 10f, 1.8f); canvas.Ellipse(4.2f, 9.2f, 3.8f, 2.2f, 30f); canvas.Ellipse(11.8f, 12.2f, 3.8f, 2.2f, 30f); canvas.Rect(0f, 0f, 16f, 1.6f); break;
                case "chair":
                    canvas.Rect(3.5f, 7f, 12.5f, 8.8f); canvas.Rect(10.8f, 8f, 12.5f, 15f); canvas.Rect(3.5f, 1f, 5.2f, 7f); canvas.Rect(10.8f, 1f, 12.5f, 7f); break;
                case "table":
                    canvas.Rect(1f, 9f, 15f, 11.2f); canvas.Rect(2.6f, 1f, 4.4f, 9f); canvas.Rect(11.6f, 1f, 13.4f, 9f); break;
                case "hammer":
                    canvas.RoundRect(2f, 10f, 12.5f, 14.5f, 1f); canvas.Rect(6.4f, 1f, 8.6f, 10f); break;
                case "volume":
                    canvas.Ring(8.5f, 8f, 4.4f, 1.3f); canvas.Ring(8.5f, 8f, 7f, 1.3f);
                    canvas.Rect(0f, 0f, 9.6f, 16f, false);
                    canvas.Poly(new[] { new Vector2(1.5f, 5.5f), new Vector2(4.5f, 5.5f), new Vector2(8.5f, 1.5f), new Vector2(8.5f, 14.5f), new Vector2(4.5f, 10.5f), new Vector2(1.5f, 10.5f) });
                    break;
                case "screen":
                    canvas.RoundRect(1f, 4f, 15f, 14.5f, 1.2f); canvas.Rect(2.6f, 5.6f, 13.4f, 12.9f, false); canvas.Rect(6f, 1f, 10f, 4f); canvas.Rect(4f, 1f, 12f, 2f); break;
                case "question":
                    canvas.Ring(8f, 10.6f, 4.4f, 1.9f); canvas.Rect(3f, 6f, 8f, 10.6f, false); canvas.Rect(7.1f, 5f, 8.9f, 7.6f); canvas.Disc(8f, 2.4f, 1.2f); break;
                case "pencil":
                    canvas.Line(3.6f, 3.6f, 12.6f, 12.6f, 3.4f); canvas.Poly(new[] { new Vector2(.6f, .6f), new Vector2(4.8f, 1.8f), new Vector2(1.8f, 4.8f) });
                    canvas.Line(11f, 14f, 14f, 11f, 1f, false); break;
                case "basket":
                    canvas.Poly(new[] { new Vector2(1.5f, 8f), new Vector2(14.5f, 8f), new Vector2(12.5f, 1.5f), new Vector2(3.5f, 1.5f) });
                    canvas.Ring(8f, 8f, 5f, 1.3f); canvas.Rect(2f, 2.5f, 14f, 7.9f, true); canvas.Line(5f, 3f, 5.6f, 7f, .8f, false); canvas.Line(8f, 3f, 8f, 7f, .8f, false);
                    canvas.Line(11f, 3f, 10.4f, 7f, .8f, false); break;
                case "shovel":
                    canvas.Line(11f, 11f, 14.5f, 14.5f, 1.8f); canvas.Line(6f, 6f, 11.5f, 11.5f, 1.4f); canvas.Ellipse(4.2f, 4.2f, 3.6f, 2.6f, 45f); break;
                case "glass":
                    canvas.Poly(new[] { new Vector2(3.5f, 15f), new Vector2(12.5f, 15f), new Vector2(11f, 1f), new Vector2(5f, 1f) });
                    canvas.Poly(new[] { new Vector2(5.2f, 13.4f), new Vector2(10.8f, 13.4f), new Vector2(10.2f, 8f), new Vector2(5.8f, 8f) }, false); break;
                case "bowl":
                    canvas.Poly(new[] { new Vector2(1f, 9f), new Vector2(15f, 9f), new Vector2(12f, 3f), new Vector2(4f, 3f) }); canvas.Rect(5.5f, 1f, 10.5f, 3f);
                    canvas.Disc(6f, 11f, 1.6f); canvas.Disc(9.4f, 11.6f, 1.8f); break;
                case "plus": canvas.Rect(7f, 2f, 9f, 14f); canvas.Rect(2f, 7f, 14f, 9f); break;
                case "dice": // 16차 노름판: 눈 다섯 개 주사위
                    canvas.RoundRect(1.5f, 1.5f, 14.5f, 14.5f, 3f);
                    canvas.Disc(4.8f, 4.8f, 1.35f, false); canvas.Disc(11.2f, 4.8f, 1.35f, false); canvas.Disc(8f, 8f, 1.35f, false);
                    canvas.Disc(4.8f, 11.2f, 1.35f, false); canvas.Disc(11.2f, 11.2f, 1.35f, false); break;
                case "minus": canvas.Rect(2f, 7f, 14f, 9f); break;
                case "people":
                    canvas.Disc(5.2f, 11.6f, 2.4f); canvas.RoundRect(1.4f, 1.5f, 9f, 8f, 2.4f); canvas.Disc(11.2f, 11f, 2.2f); canvas.RoundRect(8.2f, 1.5f, 14.8f, 7.6f, 2.2f); break;
                case "expand":
                    canvas.Poly(new[] { new Vector2(1f, 15f), new Vector2(6f, 15f), new Vector2(1f, 10f) }); canvas.Poly(new[] { new Vector2(15f, 15f), new Vector2(10f, 15f), new Vector2(15f, 10f) });
                    canvas.Poly(new[] { new Vector2(1f, 1f), new Vector2(6f, 1f), new Vector2(1f, 6f) }); canvas.Poly(new[] { new Vector2(15f, 1f), new Vector2(10f, 1f), new Vector2(15f, 6f) });
                    canvas.Rect(5f, 5f, 11f, 11f); break;
                case "gem":
                    canvas.Poly(new[] { new Vector2(8f, 1f), new Vector2(15f, 9.5f), new Vector2(12f, 14f), new Vector2(4f, 14f), new Vector2(1f, 9.5f) });
                    canvas.Line(1.5f, 9.5f, 14.5f, 9.5f, .9f, false); break;
                case "tag":
                    canvas.Poly(new[] { new Vector2(1f, 9f), new Vector2(7f, 15f), new Vector2(15f, 7f), new Vector2(9f, 1f) }); canvas.Disc(6.4f, 10.6f, 1.3f, false); break;
                case "stir":
                    canvas.Ring(8f, 7f, 5.8f, 1.5f); canvas.Poly(new[] { new Vector2(13.8f, 9.6f), new Vector2(15.6f, 5.8f), new Vector2(11.4f, 6.6f) });
                    canvas.Line(9f, 8f, 14f, 15f, 1.6f); canvas.Ellipse(8.4f, 7f, 1.8f, 1.2f, 45f); break;
                case "egg": canvas.Ellipse(8f, 7.6f, 5f, 6.6f, 0f); canvas.Disc(6f, 10f, 1.1f, false); break;
                case "swamp":
                    canvas.Wave(3f, 1.2f); canvas.Wave(6.2f, 1.2f); canvas.Line(4f, 7f, 4f, 14.5f, 1.2f); canvas.Line(8f, 7f, 8.6f, 15f, 1.2f);
                    canvas.Ellipse(8.7f, 13.4f, .9f, 2f, 0f); canvas.Line(12f, 7f, 11.4f, 13f, 1.2f); break;
                case "mouse":
                    canvas.RoundRect(3.5f, 1f, 12.5f, 15f, 4f); canvas.Rect(4.8f, 8.8f, 7.4f, 13.8f, false); canvas.Rect(8.2f, 8.8f, 8.9f, 14.5f, false);
                    canvas.Rect(9.6f, 8.8f, 11.2f, 13.8f, false); canvas.Rect(4.8f, 2.4f, 11.2f, 7.8f, false); canvas.Rect(4.8f, 8.8f, 7.4f, 13.8f); break;
                case "lasso":
                    canvas.Ring(9.4f, 10f, 5.4f, 1.4f); canvas.Line(5f, 6.4f, 1.6f, 1f, 1.4f); break;
                case "home":
                    canvas.Poly(new[] { new Vector2(1f, 8f), new Vector2(8f, 15f), new Vector2(15f, 8f) }); canvas.Rect(3f, 1f, 13f, 8.5f);
                    canvas.Rect(6.6f, 1f, 9.4f, 5.6f, false); canvas.Rect(10.6f, 10f, 12.2f, 14f); break;
                case "scroll2":
                    canvas.Rect(3f, 3f, 13f, 13f); canvas.Rect(4.6f, 4.6f, 11.4f, 11.4f, false); canvas.Rect(5.6f, 9f, 10.4f, 10f); canvas.Rect(5.6f, 6.2f, 10.4f, 7.2f); break;
                case "menu":
                    canvas.Rect(2f, 11.5f, 14f, 13.5f); canvas.Rect(2f, 7f, 14f, 9f); canvas.Rect(2f, 2.5f, 14f, 4.5f); break;
                case "talk":
                    canvas.RoundRect(1f, 5f, 15f, 15f, 3f); canvas.Poly(new[] { new Vector2(3.5f, 6f), new Vector2(3f, 1f), new Vector2(8f, 6f) });
                    canvas.Disc(5f, 10f, 1.1f, false); canvas.Disc(8f, 10f, 1.1f, false); canvas.Disc(11f, 10f, 1.1f, false); break;
                case "move":
                    canvas.Poly(new[] { new Vector2(8f, 15.5f), new Vector2(5.2f, 12.2f), new Vector2(10.8f, 12.2f) });
                    canvas.Poly(new[] { new Vector2(8f, .5f), new Vector2(5.2f, 3.8f), new Vector2(10.8f, 3.8f) });
                    canvas.Poly(new[] { new Vector2(.5f, 8f), new Vector2(3.8f, 5.2f), new Vector2(3.8f, 10.8f) });
                    canvas.Poly(new[] { new Vector2(15.5f, 8f), new Vector2(12.2f, 5.2f), new Vector2(12.2f, 10.8f) });
                    canvas.Line(8f, 3.5f, 8f, 12.5f, 1.6f); canvas.Line(3.5f, 8f, 12.5f, 8f, 1.6f); break;
                case "pan":
                    canvas.Disc(6.5f, 7.5f, 5.6f); canvas.Ring(6.5f, 7.5f, 3.8f, .9f, false); canvas.Line(11f, 9.5f, 15.5f, 13f, 2.2f); break;
                case "spark":
                    canvas.Poly(new[] { new Vector2(8f, 15.5f), new Vector2(6.4f, 9.6f), new Vector2(9.6f, 9.6f) });
                    canvas.Poly(new[] { new Vector2(8f, .5f), new Vector2(6.4f, 6.4f), new Vector2(9.6f, 6.4f) });
                    canvas.Poly(new[] { new Vector2(.5f, 8f), new Vector2(6.4f, 6.4f), new Vector2(6.4f, 9.6f) });
                    canvas.Poly(new[] { new Vector2(15.5f, 8f), new Vector2(9.6f, 6.4f), new Vector2(9.6f, 9.6f) });
                    canvas.Disc(8f, 8f, 2.2f); break;
                case "wave":
                    for (int i = 0; i < 3; i++) {
                        float y = 3.5f + i * 4.2f;
                        canvas.Line(1.5f, y, 4.5f, y + 1.6f, 1.4f); canvas.Line(4.5f, y + 1.6f, 7.5f, y, 1.4f);
                        canvas.Line(7.5f, y, 10.5f, y + 1.6f, 1.4f); canvas.Line(10.5f, y + 1.6f, 14.5f, y, 1.4f);
                    }
                    break;
                case "dough":
                    canvas.Ellipse(8f, 4.5f, 7f, 3.6f, 0f); canvas.Rect(2.5f, 10.5f, 13.5f, 13.5f); canvas.Rect(.5f, 11.3f, 2.5f, 12.7f); canvas.Rect(13.5f, 11.3f, 15.5f, 12.7f); break;
                default:
                    canvas.Disc(8, 8, 5f); break;
            }
            s = canvas.ToSprite(name);
            Icons[name] = s;
            return s;
        }

        /// <summary>아주 작은 래스터라이저. 4x4 샘플 후 반 이상 덮이면 칠해서 선명한 픽셀 아이콘을 만듭니다.</summary>
        private sealed class IconCanvas {
            private readonly int _size;
            private readonly float[] _cover;
            private readonly bool[] _on;

            public IconCanvas(int size) {
                _size = size;
                _cover = new float[size * size];
                _on = new bool[size * size];
            }

            private void Paint(Func<float, float, bool> inside, bool add) {
                for (int y = 0; y < _size; y++)
                for (int x = 0; x < _size; x++) {
                    int hits = 0;
                    for (int sy = 0; sy < 4; sy++)
                    for (int sx = 0; sx < 4; sx++)
                        if (inside(x + (sx + .5f) / 4f, y + (sy + .5f) / 4f)) hits++;
                    if (hits >= 7) _on[y * _size + x] = add;
                }
            }

            public void Disc(float cx, float cy, float r, bool add = true) =>
                Paint((x, y) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r, add);

            public void Ring(float cx, float cy, float r, float t, bool add = true) =>
                Paint((x, y) => {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    return d <= r && d >= r - t;
                }, add);

            public void Ellipse(float cx, float cy, float rx, float ry, float degrees, bool add = true) {
                float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                Paint((x, y) => {
                    float dx = x - cx, dy = y - cy;
                    float u = dx * c + dy * s, v = -dx * s + dy * c;
                    return u * u / (rx * rx) + v * v / (ry * ry) <= 1f;
                }, add);
            }

            public void Rect(float x0, float y0, float x1, float y1, bool add = true) =>
                Paint((x, y) => x >= x0 && x <= x1 && y >= y0 && y <= y1, add);

            public void RoundRect(float x0, float y0, float x1, float y1, float r, bool add = true) =>
                Paint((x, y) => Inside(x - x0, y - y0, x1 - x0, y1 - y0, r), add);

            public void Line(float x0, float y0, float x1, float y1, float thickness, bool add = true) {
                Vector2 a = new Vector2(x0, y0), b = new Vector2(x1, y1);
                Paint((x, y) => {
                    Vector2 p = new Vector2(x, y), ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(.0001f, ab.sqrMagnitude));
                    return (a + ab * t - p).magnitude <= thickness * .5f;
                }, add);
            }

            public void Poly(Vector2[] pts, bool add = true) =>
                Paint((x, y) => {
                    bool inside = false;
                    for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++) {
                        if ((pts[i].y > y) != (pts[j].y > y) &&
                            x < (pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x) inside = !inside;
                    }
                    return inside;
                }, add);

            public void Star(float cx, float cy, float outer, float inner) {
                var pts = new Vector2[10];
                for (int i = 0; i < 10; i++) {
                    float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                    float r = i % 2 == 0 ? outer : inner;
                    pts[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
                }
                Poly(pts);
            }

            public void Wave(float y0, float thickness) =>
                Paint((x, y) => Mathf.Abs(y - (y0 + Mathf.Sin(x * .9f) * 1.1f)) <= thickness * .5f, true);

            public Sprite ToSprite(string name) {
                var tex = NewTexture(_size, _size, FilterMode.Point);
                var px = new Color[_size * _size];
                for (int i = 0; i < px.Length; i++) px[i] = _on[i] ? Color.white : Clear;
                tex.SetPixels(px);
                tex.Apply(false, true);
                var sprite = Sprite.Create(tex, new Rect(0, 0, _size, _size), new Vector2(.5f, .5f), 100f);
                sprite.name = "Bbang icon " + name;
                return sprite;
            }
        }
    }
}
