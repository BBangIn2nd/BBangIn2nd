# 7차 UI 스킨: 스타듀밸리풍 나무 틀 · 양피지 · 홈 · 버튼 · 두루마리 · 시계 원판을 픽셀 단위로 그립니다.
# 게임 안에서는 BbangMonochrome이 흑백으로 바꾸므로, 색보다 "밝기 차이"로 입체감을 냅니다.
# 출력: Assets/Resources/Bbang/UI/*.png (+ .meta, 점 필터 · 압축 없음). 9조각 경계는 BbangTheme.cs에서 정합니다.
# 좌표: y=0이 위쪽.
# 8차: "너무 완벽해서 AI 같다"는 피드백으로 장식을 덜어냈어요 — 나뭇결 줄무늬 · 모서리 못 · 종이 얼룩 · 찢긴 가장자리 ·
#      두루마리 소용돌이 · 시계 고리 디더링 · 구분선 마름모를 빼고, 먹선 + 빛/그늘 한 줄씩만 남긴 단순한 판으로.
import os, sys, math, random
from PIL import Image

W = "/home/claude/work"
OUT = W + "/Assets/Resources/Bbang/UI/"
sys.path.insert(0, "/home/claude")

def hx(v, a=255): return ((v >> 16) & 255, (v >> 8) & 255, v & 255, a)
CLEAR = (0, 0, 0, 0)

# ── 팔레트 (따뜻한 나무 · 양피지) ─────────────────────────────
OUTL = hx(0x2B1408)   # 가장 바깥 먹선
W0 = hx(0x4A230E)     # 가장 어두운 나무(안쪽 선)
W1 = hx(0x7B3A14)
W2 = hx(0xA9571F)
W3 = hx(0xCF7A33)
W4 = hx(0xEBA75A)     # 나무 윗면 빛
W5 = hx(0xF7CB85)     # 못 머리 반짝임
P0 = hx(0xFFF4DA)     # 종이 가장 밝은 곳
P1 = hx(0xFBE3B0)     # 종이
P2 = hx(0xF0CB8C)     # 종이 그늘
P3 = hx(0xDCA866)     # 종이 깊은 그늘
P4 = hx(0xB8803F)     # 종이 가장자리 선
D0 = hx(0x2E150A)     # 짙은 명판
D1 = hx(0x4F2610)
D2 = hx(0x62301A)
D3 = hx(0x7C4222)
D4 = hx(0x9A5A2E)

class Canvas:
    def __init__(s, w, h, fill=CLEAR):
        s.w, s.h = w, h
        s.px = [[fill] * w for _ in range(h)]
    def set(s, x, y, c):
        if 0 <= x < s.w and 0 <= y < s.h and c is not None: s.px[y][x] = c
    def get(s, x, y): return s.px[y][x] if 0 <= x < s.w and 0 <= y < s.h else CLEAR
    def rect(s, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): s.set(x, y, c)
    def image(s, scale=1):
        im = Image.new("RGBA", (s.w, s.h))
        im.putdata([p for row in s.px for p in row])
        if scale != 1: im = im.resize((s.w * scale, s.h * scale), Image.NEAREST)
        return im
    def save(s, name):
        os.makedirs(OUT, exist_ok=True)
        path = OUT + name + ".png"
        s.image().save(path)
        return path

def rounded(w, h, r):
    """둥근 모서리 마스크(r = 깎는 칸 수 1~4)."""
    cuts = {0: [], 1: [(0, 0)], 2: [(0, 0), (1, 0), (0, 1)],
            3: [(0, 0), (1, 0), (2, 0), (0, 1), (0, 2), (1, 1)],
            4: [(0, 0), (1, 0), (2, 0), (3, 0), (0, 1), (0, 2), (0, 3), (1, 1)]}[r]
    m = [[True] * w for _ in range(h)]
    for cx, cy in cuts:
        for x, y in ((cx, cy), (w - 1 - cx, cy), (cx, h - 1 - cy), (w - 1 - cx, h - 1 - cy)): m[y][x] = False
    return m

def depths(mask):
    h, w = len(mask), len(mask[0])
    d = [[-1] * w for _ in range(h)]
    cur = [r[:] for r in mask]
    k = 0
    while any(any(r) for r in cur):
        nxt = [[False] * w for _ in range(h)]
        for y in range(h):
            for x in range(w):
                if not cur[y][x]: continue
                inner = 0 < x < w - 1 and 0 < y < h - 1 and cur[y][x - 1] and cur[y][x + 1] and cur[y - 1][x] and cur[y + 1][x]
                if inner: nxt[y][x] = True
                else: d[y][x] = k
        cur = nxt; k += 1
    return d

def side(x, y, w, h):
    """가장 가까운 가장자리: 'T','L','B','R'."""
    t, l, b, r = y, x, h - 1 - y, w - 1 - x
    m = min(t, l, b, r)
    if t == m: return 'T'
    if l == m: return 'L'
    if b == m: return 'B'
    return 'R'

def lit(x, y, w, h): return side(x, y, w, h) in 'TL'

# 결(나뭇결): 16칸 주기로 반복되는 줄무늬. 가장자리가 타일로 반복돼도 이음새가 안 보이게.
GRAIN_A = "..##......#.....".replace('.', '0').replace('#', '1')
GRAIN_B = "......####....#.".replace('.', '0').replace('#', '1')
GRAIN_C = ".#.......##.....".replace('.', '0').replace('#', '1')

def paper_tile(c, x0, y0, w, h, base=P1, seed=7, flecks=True):
    rnd = random.Random(seed)
    c.rect(x0, y0, x0 + w - 1, y0 + h - 1, base)
    if not flecks: return
    # 종이 결: 드문 밝은 점 · 옅은 얼룩(타일 반복돼도 무늬가 안 튀게 아주 적게)
    for _ in range(w * h // 40):
        c.set(x0 + rnd.randrange(w), y0 + rnd.randrange(h), P0)
    for _ in range(w * h // 64):
        x, y = x0 + rnd.randrange(w), y0 + rnd.randrange(h)
        c.set(x, y, P2)

# ── 1. 큰 창 틀 (frame) ────────────────────────────────────────
# 바깥 먹선 → 나무 띠 5칸(빛 · 결 · 결 · 결 · 그늘) → 안쪽 먹선 → 종이 그늘 2칸 → 종이.
def frame(name="frame", B=10, C=16, caps=False, face=None):
    S = B * 2 + C
    c = Canvas(S, S)
    m = rounded(S, S, 3)
    d = depths(m)
    for y in range(S):
        for x in range(S):
            k = d[y][x]
            if k < 0: continue
            s_ = side(x, y, S, S)
            along = x if s_ in 'TB' else y
            g = lambda pat: pat[along % 16] == '1'
            L = s_ in 'TL'
            if k == 0: col = OUTL
            elif k == 1: col = W4 if L else W2
            elif k in (2, 3, 4): col = W3 if L else W2
            elif k == 5: col = W1 if L else W0
            elif k == 6: col = OUTL
            elif k == 7: col = P3 if L else P1
            elif k == 8: col = P2 if L else P1
            else: col = None
            c.set(x, y, col)
    paper_tile(c, 9, 9, S - 18, S - 18, P1 if face is None else face, seed=11, flecks=False)
    if caps:
        n = 9
        for cx, cy in ((0, 0), (S - n, 0), (0, S - n), (S - n, S - n)):
            cap(c, cx, cy, n)
    return c

def cap(c, x0, y0, n=9):
    """모서리 이음쇠: 둥근 나무 조각 + 가운데 못."""
    m = rounded(n, n, 2)
    d = depths(m)
    for y in range(n):
        for x in range(n):
            k = d[y][x]
            if k < 0: continue
            if k == 0: col = OUTL
            elif k == 1: col = W4 if lit(x, y, n, n) else W1
            elif k == 2: col = W3 if lit(x, y, n, n) else W2
            else: col = W2
            c.set(x0 + x, y0 + y, col)
    # 못: 가운데 3x3 둥근 머리(위왼쪽 반짝)
    mx, my = x0 + n // 2 - 1, y0 + n // 2 - 1
    for (x, y, col) in ((1, 0, OUTL), (0, 1, OUTL), (2, 1, OUTL), (1, 2, OUTL), (1, 1, W5), (0, 0, None), (2, 2, W0), (2, 0, W1), (0, 2, W1)):
        c.set(mx + x, my + y, col)

# ── 2. 짙은 나무 명판 (plate) ──────────────────────────────────
def plate(name="plate", B=5, C=12):
    S = B * 2 + C
    c = Canvas(S, S)
    d = depths(rounded(S, S, 2))
    for y in range(S):
        for x in range(S):
            k = d[y][x]
            if k < 0: continue
            L = lit(x, y, S, S)
            if k == 0: col = OUTL
            elif k == 1: col = D4 if L else D0
            else:
                col = D2
                if k == 2 and s_top(x, y, S): col = D3
            c.set(x, y, col)
    return c

def s_top(x, y, S): return side(x, y, S, S) == 'T'

# ── 3. 홈 (slot / inset) ──────────────────────────────────────
def slot(name, S=16, deep=True):
    c = Canvas(S, S)
    d = depths(rounded(S, S, 1))
    for y in range(S):
        for x in range(S):
            k = d[y][x]
            if k < 0: continue
            L = lit(x, y, S, S)
            if k == 0: col = P4 if deep else P3
            elif k == 1: col = (P3 if deep else P2) if L else P0
            elif k == 2: col = P2 if L else P1
            else: col = hx(0xF7D9A2) if deep else P1
            c.set(x, y, col)
    return c

def panel(S=16):
    """창 안의 밝은 칸(목록 한 줄 · 카드): 살짝 도드라진 종이."""
    c = Canvas(S, S)
    d = depths(rounded(S, S, 1))
    for y in range(S):
        for x in range(S):
            k = d[y][x]
            if k < 0: continue
            L = lit(x, y, S, S)
            if k == 0: col = P4
            elif k == 1: col = P0 if L else P3
            elif k == 2 and not L: col = P2
            else: col = hx(0xFFEBC4)
            c.set(x, y, col)
    return c

def shape(S=12, r=2, B=None):
    """색을 입혀 쓰는 칩: 회색 테 · 위 밝게 · 아래 그늘(색을 곱하면 입체감이 남습니다)."""
    c = Canvas(S, S)
    d = depths(rounded(S, S, r))
    for y in range(S):
        for x in range(S):
            k = d[y][x]
            if k < 0: continue
            L = lit(x, y, S, S)
            if k == 0: v = 150
            elif k == 1: v = 255 if L else 205
            else: v = 238
            c.set(x, y, (v, v, v, 255))
    return c

# ── 4. 버튼 ────────────────────────────────────────────────────
def button(face, hi, lo, side_, W_=16, H=18, grain=None):
    c = Canvas(W_, H)
    d = depths(rounded(W_, H, 2))
    body = H - 3  # 아래 3줄은 나무판 옆면
    for y in range(H):
        for x in range(W_):
            k = d[y][x]
            if k < 0: continue
            if k == 0: col = OUTL
            elif y >= body: col = side_ if y < H - 2 else OUTL if False else side_
            elif k == 1: col = hi if lit(x, y, W_, body) else lo
            else:
                col = face
            c.set(x, y, col)
    # 옆면과 윗면 사이 한 줄 먹선 느낌(아래 가장자리 윗줄을 어둡게)
    for x in range(1, W_ - 1):
        if d[body - 1][x] >= 1: c.set(x, body - 1, lo)
    for x in range(2, W_ - 2):
        c.set(x, H - 1, OUTL)
    return c

# ── 5. 키 딱지 ────────────────────────────────────────────────
def keycap():
    w, h = 10, 11
    c = Canvas(w, h)
    d = depths(rounded(w, h, 1))
    for y in range(h):
        for x in range(w):
            k = d[y][x]
            if k < 0: continue
            if k == 0: col = OUTL
            elif y >= h - 3: col = P3
            elif k == 1 and lit(x, y, w, h - 2): col = P0
            else: col = P1
            c.set(x, y, col)
    return c

# ── 6. 쪽지 (note) · 압정 ─────────────────────────────────────
def note(S=24):
    c = Canvas(S, S)
    d = depths(rounded(S, S, 1))
    rnd = random.Random(3)
    for y in range(S):
        for x in range(S):
            k = d[y][x]
            if k < 0: continue
            if k == 0: col = P4
            elif k == 1: col = P0 if lit(x, y, S, S) else P2
            else: col = P1
            c.set(x, y, col)
    return c

def pin():
    rows = [
        "..###..",
        ".#abb#.",
        "#abbbc#",
        "#bbbcc#",
        ".#ccc#.",
        "..###..",
        "...#...",
        "...d...",
        "...d...",
    ]
    pal = {'#': OUTL, 'a': hx(0xFF9A7A), 'b': hx(0xD8432C), 'c': hx(0x8E2416), 'd': hx(0x6E6A66)}
    c = Canvas(7, 9)
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch in pal: c.set(x, y, pal[ch])
    return c

# ── 7. 두루마리 (지역 이름) ────────────────────────────────────
def scroll(H=46, E=11, C=16):
    Wd = E * 2 + C
    c = Canvas(Wd, H)
    top, bot = 4, H - 5           # 종이 띠 위 · 아래
    # 종이 띠
    for x in range(E - 2, Wd - E + 2):
        c.set(x, top, OUTL); c.set(x, bot, OUTL)
        c.set(x, top + 1, P0); c.set(x, top + 2, P1)
        c.set(x, bot - 1, P3); c.set(x, bot - 2, P2)
    paper_tile(c, E - 2, top + 3, Wd - 2 * E + 4, bot - top - 5, P1, seed=21, flecks=False)
    # 말린 끝(원통): 가로로 명암 띠
    shades = [OUTL, P4, P3, P2, P1, P0, P0, P1, P2, P3, OUTL]
    def roll(x0, flip):
        for i in range(E):
            col = shades[i]
            xx = x0 + (E - 1 - i if flip else i)
            for y in range(1, H - 1):
                c.set(xx, y, col)
            # 원통 위 · 아래 둥근 끝
        for i in range(E):
            xx = x0 + i
            c.set(xx, 0, OUTL if 1 <= i <= E - 2 else CLEAR)
            c.set(xx, H - 1, OUTL if 1 <= i <= E - 2 else CLEAR)
            if i in (0, E - 1):
                c.set(xx, 1, CLEAR); c.set(xx, H - 2, CLEAR)
                c.set(xx, 2, OUTL); c.set(xx, H - 3, OUTL)
        # 띠와 이어지는 쪽 그늘
    roll(0, False)
    roll(Wd - E, True)
    # 원통 윗면 끝 타원
    for x0 in (0, Wd - E):
        for i in range(2, E - 2):
            c.set(x0 + i, 1, P2)
            c.set(x0 + i, H - 2, P3)
    return c

# ── 8. 시계 원판 (dial) · 진행 고리 ───────────────────────────
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]

DIAL_R = 66
TRACK = (6.2, 11.2)   # 진행 고리 홈(바깥에서 몇 칸)

def dial(R=DIAL_R):
    S = R * 2 + 4
    c = Canvas(S, S)
    cx = cy = S / 2
    for y in range(S):
        for x in range(S):
            dx, dy = x + .5 - cx, y + .5 - cy
            r = math.hypot(dx, dy)
            if r > R + .5: continue
            k = R - r
            lightness = (-(dx + dy) / max(r, .001)) * .5 + .5   # 위왼쪽 빛
            along = int((math.atan2(dy, dx) + math.pi) * R) % 16
            if k < 1.2: col = OUTL
            elif k < 2.2: col = W4 if lightness > .55 else W2
            elif k < 4.2: col = W3 if lightness > .45 else W2
            elif k < 5.2: col = W1 if lightness > .5 else W0
            elif k < TRACK[0]: col = OUTL
            elif k < TRACK[1]: col = W0 if k > TRACK[0] + 1 else OUTL   # 고리 홈(위쪽 한 줄은 그늘)
            elif k < TRACK[1] + 1: col = OUTL
            elif k < TRACK[1] + 2: col = P3 if lightness > .5 else P2
            elif k < TRACK[1] + 3: col = P2 if lightness > .5 else P1
            else: col = P1
            c.set(x, y, col)
    # 눈금: 종이 가장자리에 15°마다 점, 45°마다 두 칸
    for i in range(8):
        a = i * math.pi / 4
        rr = R - TRACK[1] - 4.5
        c.set(int(cx + math.cos(a) * rr), int(cy + math.sin(a) * rr), P4)
    return c

def dial_ring(R=DIAL_R):
    """진행 고리: 9시(아침)에서 아래로 돌아 3시(밤)까지 밝음 → 어둠. 8차: 디더링 없이 네 칸 계단."""
    S = R * 2 + 4
    c = Canvas(S, S)
    cx = cy = S / 2
    stops = [hx(0xFFF0C8), hx(0xE8A04C), hx(0x8A4430), hx(0x2A1C3E)]
    def at(t):
        t = max(0, min(1, t)) * (len(stops) - 1)
        i = min(int(t), len(stops) - 2)
        return stops[i], stops[i + 1], t - i
    for y in range(S):
        for x in range(S):
            dx, dy = x + .5 - cx, y + .5 - cy
            r = math.hypot(dx, dy)
            k = R - r
            if not (TRACK[0] + 1 <= k < TRACK[1]): continue
            ang = math.atan2(dy, dx)          # 오른쪽 0, 아래 +π/2(화면 좌표)
            t = (math.pi - ang) / math.pi if ang >= 0 else 1.0
            a, b, f = at(t)
            col = b if f >= .5 else a
            c.set(x, y, col)
    return c

# ── 9. 막대(게이지) 틀 · 채움 ─────────────────────────────────
def bar_frame(Wd=12, H=7):
    """게이지 틀: 먹선 · 나무 한 줄 · 먹선 · 홈(3칸). 9조각 경계 3."""
    c = Canvas(Wd, H)
    d = depths(rounded(Wd, H, 1))
    for y in range(H):
        for x in range(Wd):
            k = d[y][x]
            if k < 0: continue
            L = lit(x, y, Wd, H)
            if k == 0: col = OUTL
            elif k == 1: col = W4 if L else W2
            elif k == 2: col = OUTL
            else: col = W0 if y > 3 else hx(0x3A1B0B)
            c.set(x, y, col)
    return c

def bar_fill(Wd=8, H=4):
    c = Canvas(Wd, H)
    for x in range(Wd):
        c.set(x, 0, (255, 255, 255, 255))
        for y in range(1, H - 1): c.set(x, y, (225, 225, 225, 255))
        c.set(x, H - 1, (160, 160, 160, 255))
    return c

# ── 10. 숫자 칸 (돈 계수기) ───────────────────────────────────
def digit():
    w, h = 7, 11
    c = Canvas(w, h)
    for y in range(h):
        for x in range(w):
            edge = x == 0 or y == 0 or x == w - 1 or y == h - 1
            col = W1 if edge else (W0 if y == 1 or x == 1 else hx(0x3A1B0B))
            c.set(x, y, col)
    c.set(w - 2, h - 2, W1)
    return c

# ── 11. 새긴 선 (divider) ────────────────────────────────────
def divider(Wd=24, E=6):
    c = Canvas(Wd, 5)
    for x in range(E, Wd - E):
        c.set(x, 2, P4); c.set(x, 3, P0)
    for x in range(0, Wd):
        c.set(x, 2, P4); c.set(x, 3, P0)
    return c

# ── 12. 탭 · 제목 리본 ────────────────────────────────────────
def ribbon(H=14, E=6, C=12):
    Wd = E * 2 + C
    c = Canvas(Wd, H)
    # 가운데 판: 짙은 나무, 양 끝은 제비꼬리
    for y in range(H):
        for x in range(Wd):
            inside_tail = False
            if x < E:
                notch = abs(y - (H - 1) / 2)
                inside_tail = x >= (E - 1) - notch * 0 and False
            c.set(x, y, None)
    d = depths(rounded(Wd, H, 2))
    for y in range(H):
        for x in range(Wd):
            k = d[y][x]
            if k < 0: continue
            L = lit(x, y, Wd, H)
            if k == 0: col = OUTL
            elif k == 1: col = D4 if L else D0
            else: col = D2 if (y % 5) != 2 else D1
            c.set(x, y, col)
    return c

# ── 13. 그림자 원(시계 아래 옅은 그림자) 없음: Shadow 컴포넌트로 ──

def build():
    from metautil import sprite_meta
    sheets = {
        "frame": frame(),
        "frame_plain": frame(caps=False),
        "plate": plate(),
        "slot": slot("slot", 16, True),
        "panel": panel(),
        "shape": shape(12, 2),
        "shape_small": shape(8, 1),
        "inset": slot("inset", 16, False),
        "btn_normal": button(hx(0xF6C77E), hx(0xFFE3A8), hx(0xD9974A), W2, grain=hx(0xEBB56A)),
        "btn_normal_hover": button(hx(0xFFD89A), hx(0xFFF0CC), hx(0xE3A759), W2, grain=hx(0xF5C987)),
        "btn_primary": button(hx(0x8E4A1C), hx(0xC0703A), hx(0x5C2A0E), W0, grain=hx(0x7E4018)),
        "btn_primary_hover": button(hx(0xA3582A), hx(0xD4844A), hx(0x6A3212), W0, grain=hx(0x934E22)),
        "btn_danger": button(hx(0x5A1E14), hx(0x8A3A28), hx(0x3A120A), OUTL, grain=hx(0x4E1810)),
        "btn_danger_hover": button(hx(0x6E281A), hx(0x9E4A34), hx(0x44160C), OUTL, grain=hx(0x60221A)),
        "btn_dark": button(hx(0xC98A4E), hx(0xE8B06E), hx(0x9C5E2A), W1, grain=hx(0xBB7C42)),
        "btn_dark_hover": button(hx(0xD99A5C), hx(0xF2C080), hx(0xA86A34), W1, grain=hx(0xCB8C52)),
        "keycap": keycap(),
        "note": note(),
        "pin": pin(),
        "scroll": scroll(),
        "dial": dial(),
        "dial_ring": dial_ring(),
        "bar_frame": bar_frame(),
        "bar_fill": bar_fill(),
        "digit": digit(),
        "divider": divider(),
        "ribbon": ribbon(),
    }
    for name, c in sheets.items():
        path = c.save(name)
        sprite_meta(path, ppu=100, point=True, mip=False, force=True)
    return sheets

if __name__ == "__main__":
    sheets = build()
    # 미리보기: 3배로 늘려 한 장에(컬러 + 흑백)
    x, y, rowh = 10, 10, 0
    prev = Image.new("RGBA", (1400, 900), (60, 60, 60, 255))
    for name, c in sheets.items():
        im = c.image(3)
        if x + im.width > 1390: x, y, rowh = 10, y + rowh + 10, 0
        prev.alpha_composite(im, (x, y)); x += im.width + 10; rowh = max(rowh, im.height)
    prev.save("/tmp/claude-0/-home-claude/fd22fc7a-f823-51fc-b18c-21cbd3bcdafb/scratchpad/ui7_sheet.png")
    prev.convert("L").save("/tmp/claude-0/-home-claude/fd22fc7a-f823-51fc-b18c-21cbd3bcdafb/scratchpad/ui7_sheet_gray.png")
    print("ok", len(sheets))
