# Stardew-ish pixel UI prototype. Sprite generators here are ported 1:1 to BbangTheme.cs.
# Coordinates: y=0 is TOP here (Unity textures are bottom-up; the C# port flips).
import os
from PIL import Image, ImageDraw, ImageFont

FONT_DIR = "/home/claude/work/Assets/Resources/BbangFonts/"
OUT = "/tmp/claude-0/-home-claude/90a66461-1bcf-509e-9b9b-0d4b18db8187/scratchpad/"

def hx(v, a=255):
    return ((v >> 16) & 255, (v >> 8) & 255, v & 255, a)

CLEAR = (0, 0, 0, 0)
# palette
OUTLINE = hx(0x2E1507)
WOOD_HI = hx(0xF4AE55)
WOOD = hx(0xD17A2A)
WOOD_GRAIN = hx(0xBF6A22)
WOOD_LO = hx(0x9C4B16)
WOOD_IN = hx(0x5E2C0E)
PARCH = hx(0xFFE5AE)
PARCH_SH = hx(0xF2C987)
DARK = hx(0x5A2D14)
DARK_GRAIN = hx(0x4F2710)
DARK_HI = hx(0x8C4F27)
DARK_LO = hx(0x2F1609)
INK = hx(0x3A1E0E)
PAPER_TXT = hx(0xFFEFC9)

def rounded_mask(w, h, r):
    m = [[True] * w for _ in range(h)]
    cut = {1: [(0, 0)], 2: [(0, 0), (1, 0), (0, 1)], 3: [(0, 0), (1, 0), (2, 0), (0, 1), (0, 2), (1, 1)]}.get(r, [])
    for (cx, cy) in cut:
        for (x, y) in ((cx, cy), (w - 1 - cx, cy), (cx, h - 1 - cy), (w - 1 - cx, h - 1 - cy)):
            m[y][x] = False
    return m

def rings(mask):
    """depth of each pixel: 0 = outermost ring (4-neighbour erosion)."""
    h, w = len(mask), len(mask[0])
    depth = [[-1] * w for _ in range(h)]
    cur = [row[:] for row in mask]
    d = 0
    while any(any(r) for r in cur):
        nxt = [[False] * w for _ in range(h)]
        for y in range(h):
            for x in range(w):
                if not cur[y][x]: continue
                inner = all(0 <= x + dx < w and 0 <= y + dy < h and cur[y + dy][x + dx] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                if inner: nxt[y][x] = True
                else: depth[y][x] = d
        cur = nxt
        d += 1
    return depth

def top_left(x, y, w, h):
    # which edge is nearest: top/left -> True (highlight side)
    dists = [(y, True), (x, True), (h - 1 - y, False), (w - 1 - x, False)]
    return min(dists, key=lambda t: t[0])[1]

def grain(x, y):
    return ((x * 7 + y * 13 + (x * y) % 5) % 11) == 0

def img_from(px):
    h, w = len(px), len(px[0])
    im = Image.new("RGBA", (w, h))
    for y in range(h):
        for x in range(w):
            im.putpixel((x, y), px[y][x])
    return im

def frame_sprite():
    """큰 창: 어두운 테두리 + 나무 띠(위/왼 밝게, 아래/오 어둡게) + 안쪽 선 + 양피지."""
    w = h = 16
    m = rounded_mask(w, h, 2)
    dep = rings(m)
    px = [[CLEAR] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            d = dep[y][x]
            if d < 0: continue
            tl = top_left(x, y, w, h)
            if d == 0: c = OUTLINE
            elif d == 1: c = WOOD_HI if tl else WOOD_LO
            elif d == 2: c = (WOOD_GRAIN if grain(x, y) else WOOD) if tl else WOOD_LO
            elif d == 3: c = WOOD_IN
            elif d == 4: c = PARCH_SH if tl else PARCH
            else: c = PARCH
            px[y][x] = c
    return img_from(px), 5  # slice

def plaque_sprite(face=DARK, hi=DARK_HI, lo=DARK_LO, gr=DARK_GRAIN):
    w = h = 12
    m = rounded_mask(w, h, 2)
    dep = rings(m)
    px = [[CLEAR] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            d = dep[y][x]
            if d < 0: continue
            tl = top_left(x, y, w, h)
            if d == 0: c = OUTLINE
            elif d == 1: c = hi if tl else lo
            else: c = gr if grain(x, y) else face
            px[y][x] = c
    return img_from(px), 3

def inset_sprite(line=hx(0xB27B45), shade=hx(0xDDAA66), light=hx(0xFFF3D2), fill=hx(0xF7D79B)):
    w = h = 10
    m = rounded_mask(w, h, 1)
    dep = rings(m)
    px = [[CLEAR] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            d = dep[y][x]
            if d < 0: continue
            tl = top_left(x, y, w, h)
            if d == 0: c = line
            elif d == 1: c = shade if tl else light
            else: c = fill
            px[y][x] = c
    return img_from(px), 3

def button_sprite(face, hi, lo, bevel):
    w, h = 12, 14
    m = rounded_mask(w, h, 2)
    dep = rings(m)
    px = [[CLEAR] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            d = dep[y][x]
            if d < 0: continue
            if d == 0: c = OUTLINE
            elif y >= h - 3: c = bevel               # 아래 2줄: 버튼 옆면
            elif d == 1: c = hi if top_left(x, y, w, h - 2) else lo
            else: c = face
            px[y][x] = c
    return img_from(px), (4, 4, 4, 5)  # l, t, r, b

def keycap_sprite():
    w, h = 10, 11
    m = rounded_mask(w, h, 1)
    dep = rings(m)
    px = [[CLEAR] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            d = dep[y][x]
            if d < 0: continue
            if d == 0: c = OUTLINE
            elif y >= h - 3: c = hx(0xC08A50)
            else: c = hx(0xFFF1CF)
            px[y][x] = c
    return img_from(px), (3, 3, 3, 4)

def divider_sprite():
    im = Image.new("RGBA", (4, 2))
    for x in range(4):
        im.putpixel((x, 0), hx(0xC8955A))
        im.putpixel((x, 1), hx(0xFFF3D0))
    return im

# ── 9-slice renderer ──────────────────────────────────────────────
def nine(sprite, border, w, h, scale):
    im, _ = sprite if isinstance(sprite, tuple) else (sprite, None)
    if isinstance(border, int): l = t = r = b = border
    else: l, t, r, b = border
    sw, sh = im.size
    gw, gh = w // scale, h // scale  # target in art pixels
    gw = max(gw, l + r + 1); gh = max(gh, t + b + 1)
    out = Image.new("RGBA", (gw, gh), CLEAR)
    def blit(sx0, sy0, sx1, sy1, dx0, dy0, dx1, dy1):
        if sx1 <= sx0 or sy1 <= sy0 or dx1 <= dx0 or dy1 <= dy0: return
        piece = im.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.NEAREST)
        out.alpha_composite(piece, (dx0, dy0))
    xs = [(0, l, 0, l), (l, sw - r, l, gw - r), (sw - r, sw, gw - r, gw)]
    ys = [(0, t, 0, t), (t, sh - b, t, gh - b), (sh - b, sh, gh - b, gh)]
    for (sx0, sx1, dx0, dx1) in xs:
        for (sy0, sy1, dy0, dy1) in ys:
            blit(sx0, sy0, sx1, sy1, dx0, dy0, dx1, dy1)
    return out.resize((gw * scale, gh * scale), Image.NEAREST)

def shadow(canvas, x, y, w, h, off=6, alpha=70):
    sh = Image.new("RGBA", (w, h), (20, 8, 2, alpha))
    canvas.alpha_composite(sh, (x + off, y + off))

F = lambda size, bold=False: ImageFont.truetype(FONT_DIR + ("Galmuri11-Bold.ttf" if bold else "Galmuri11.ttf"), size)
FD = lambda size: ImageFont.truetype(FONT_DIR + "Galmuri14.ttf", size)

def text(d, xy, s, size, color=INK, bold=False, display=False, anchor="la"):
    d.text(xy, s, font=FD(size) if display else F(size, bold), fill=color, anchor=anchor)

def main():
    bg = Image.open(OUT + "proto_1234.png").convert("L").convert("RGBA").resize((1920, 1080))
    dim = Image.new("RGBA", bg.size, (20, 10, 4, 120))
    canvas = bg.copy()
    frame = frame_sprite(); plaque = plaque_sprite(); inset = inset_sprite()
    slot = inset_sprite(hx(0x8C5A2B), hx(0xC98E4F), hx(0xF9DDA2), hx(0xEFC47F))
    btn_n = button_sprite(hx(0xFCE3B0), hx(0xFFF6DA), hx(0xE0AE72), hx(0xB06B30))
    btn_p = button_sprite(hx(0xE48B33), hx(0xFFC56E), hx(0xC06A24), hx(0x7E3A10))
    btn_d = button_sprite(DARK, DARK_HI, DARK_LO, hx(0x22100A))
    key = keycap_sprite()
    S = 4
    d = ImageDraw.Draw(canvas)

    # HUD: day plaque top-left
    x, y, w, h = 32, 32, 360, 150
    shadow(canvas, x, y, w, h, 5)
    canvas.alpha_composite(nine(plaque[0], plaque[1], w, h, S), (x, y))
    text(d, (x + 28, y + 22), "1일차", 44, PAPER_TXT, display=True)
    text(d, (x + 28, y + 78), "08:30 오전", 26, hx(0xE9B874), bold=True)
    # bars
    for i, col in enumerate([hx(0xD9533C), hx(0xF2C24E)]):
        by = y + 112 + i * 18
        canvas.alpha_composite(nine(slot[0], slot[1], 300, 16, S), (x + 28, by))
        bar = Image.new("RGBA", (220, 8), col); canvas.alpha_composite(bar, (x + 32, by + 4))
    # bounty panel (frame)
    x, y, w, h = 32, 200, 360, 170
    shadow(canvas, x, y, w, h)
    canvas.alpha_composite(nine(frame[0], frame[1], w, h, S), (x, y))
    text(d, (x + 28, y + 26), "오늘의 주문서", 26, INK, bold=True)
    canvas.alpha_composite(nine(divider_sprite(), 0, 300, 8, S) if False else Image.new("RGBA", (1, 1)), (0, 0))
    for i, (n, r) in enumerate([("밀 1/3", "+170원"), ("호박 0/3", "+210원")]):
        text(d, (x + 28, y + 72 + i * 40), n, 24, INK)
        text(d, (x + w - 30, y + 72 + i * 40), r, 24, hx(0xB8402A), bold=True, anchor="ra")

    # top-right money + buttons
    x, y = 1240, 32
    shadow(canvas, x, y, 200, 56, 5)
    canvas.alpha_composite(nine(plaque[0], plaque[1], 200, 56, S), (x, y))
    text(d, (x + 26, y + 14), "1,000원", 28, PAPER_TXT, bold=True)
    for i, lab in enumerate(["수첩", "메뉴"]):
        bx = 1460 + i * 190
        canvas.alpha_composite(nine(btn_n[0], btn_n[1], 170, 56, S), (bx, y))
        text(d, (bx + 30, y + 12), lab, 26, INK, bold=True)
        canvas.alpha_composite(nine(key[0], key[1], 42, 36, 3), (bx + 110, y + 8))
        text(d, (bx + 131, y + 13), "Tab" if i == 0 else "Esc", 16, INK, bold=True, anchor="ma")

    # modal document
    canvas = Image.alpha_composite(canvas, dim)
    d = ImageDraw.Draw(canvas)
    x, y, w, h = 440, 200, 1040, 600
    shadow(canvas, x, y, w, h, 10, 110)
    canvas.alpha_composite(nine(frame[0], frame[1], w, h, S), (x, y))
    # title plate straddling the top edge
    tw, th = 420, 76
    tx, ty = x + (w - tw) // 2, y - th // 2
    shadow(canvas, tx, ty, tw, th, 6, 90)
    canvas.alpha_composite(nine(plaque[0], plaque[1], tw, th, S), (tx, ty))
    text(d, (tx + tw // 2, ty + 18), "레시피 연구", 40, PAPER_TXT, display=True, anchor="ma")
    text(d, (x + w // 2, y + 58), "익힌 레시피 9 / 36 · 보유금 1,293원", 22, hx(0x7B4D2C), anchor="ma")
    # close X
    cx, cy = x + w - 36, y - 16
    canvas.alpha_composite(nine(button_sprite(hx(0xD6523A), hx(0xF59074), hx(0xA83622), hx(0x6E1F12))[0], (4, 4, 4, 5), 56, 56, S), (cx, cy))
    text(d, (cx + 28, cy + 10), "X", 30, PAPER_TXT, display=True, anchor="ma")
    # tabs
    for i, (lab, spr) in enumerate([("전체 27", btn_p), ("지금 만들 수 있는 것 0", btn_n)]):
        bw = 200 if i == 0 else 330
        bx = x + 48 + (0 if i == 0 else 216)
        canvas.alpha_composite(nine(spr[0], spr[1], bw, 48, S), (bx, y + 100))
        text(d, (bx + bw // 2, y + 110), lab, 22, INK, bold=True, anchor="ma")
    # cells
    for i in range(4):
        cx0 = x + 48 + (i % 2) * 480
        cy0 = y + 170 + (i // 2) * 170
        canvas.alpha_composite(nine(inset[0], inset[1], 460, 150, S), (cx0, cy0))
        text(d, (cx0 + 110, cy0 + 20), ["숲 향 통구이", "숲속 과일 에이드", "베이컨 치즈 브런치", "셰프의 초밥 한상"][i], 26, INK, bold=True)
        text(d, (cx0 + 110, cy0 + 56), "특선 · 판매가 3,600원 · 화덕", 18, hx(0xB8402A), bold=True)
        text(d, (cx0 + 110, cy0 + 84), "돼지고기×2 · 허브 잎×2 · 감자", 18, hx(0x7B4D2C))
        canvas.alpha_composite(nine(slot[0], slot[1], 80, 80, S), (cx0 + 18, cy0 + 34))
        canvas.alpha_composite(nine(btn_d[0], btn_d[1], 130, 44, S), (cx0 + 312, cy0 + 90))
        text(d, (cx0 + 377, cy0 + 99), "9,000원", 20, PAPER_TXT, bold=True, anchor="ma")
    # divider
    div = divider_sprite().resize((4 * 4, 2 * 4), Image.NEAREST)
    for xx in range(x + 48, x + w - 48, 16):
        canvas.alpha_composite(div, (xx, y + 520))
    canvas.alpha_composite(nine(btn_n[0], btn_n[1], 260, 56, S), (x + w - 48 - 260, y + 536 - 10))
    text(d, (x + w - 48 - 130, y + 538), "준비로 돌아가기", 24, INK, bold=True, anchor="ma")

    # talk box bottom
    x, y, w, h = 400, 850, 1120, 200
    shadow(canvas, x, y, w, h, 8, 100)
    canvas.alpha_composite(nine(frame[0], frame[1], w, h, S), (x, y))
    text(d, (x + 44, y + 40), "어, 새 사장님이다! 춘팔 씨 맞죠?", 28, INK)
    text(d, (x + 44, y + 84), "도장 찍는 소리가 우리 집까지 들리던데요.", 28, INK)
    px0 = x + w - 250
    canvas.alpha_composite(nine(inset[0], inset[1], 180, 150, S), (px0, y + 20))
    try:
        face = Image.open("/home/claude/work/Assets/Bbang/Art/World/pepper.png").convert("RGBA")
        face = face.crop((40, 60, 440, 440)).resize((160, 152))
        canvas.alpha_composite(face, (px0 + 10, y + 16))
    except Exception as e: print(e)
    canvas.alpha_composite(nine(plaque[0], plaque[1], 190, 48, S), (px0 - 5, y + 150))
    text(d, (px0 + 90, y + 160), "피퍼 타커", 24, PAPER_TXT, bold=True, anchor="ma")

    canvas.convert("RGB").save(OUT + "ui_mock.png")
    # sprite sheet
    sheet = Image.new("RGBA", (400, 80), (60, 60, 60, 255))
    for i, im in enumerate([frame[0], plaque[0], inset[0], slot[0], btn_n[0], btn_p[0], btn_d[0], key[0]]):
        sheet.alpha_composite(im.resize((im.width * 3, im.height * 3), Image.NEAREST), (8 + i * 48, 8))
    sheet.save(OUT + "ui_sprites.png")

main()
