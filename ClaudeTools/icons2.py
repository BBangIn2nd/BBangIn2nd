# 6차 피드백: 새 재료(45) · 고기(8) · 새 요리(30) 아이콘을 한 장의 시트로 만듭니다.
# 기존 음식 아이콘 시트(2D Restaurant Bundle)의 그림을 색만 바꿔 쓰거나, 같은 먹선 만화 톤으로 새로 그립니다.
# 결과: Assets/Bbang/Art/Icons/bbang_icons2.png (+ .meta, 여러 스프라이트) 와 ClaudeTools/icons2_index.json
import json, math, os, re, hashlib
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = "/home/claude/work"
SHEET = Image.open(f"{ROOT}/Assets/2D Restaurant Bundle/Sprite/Food Icon/food-icon.png").convert("RGBA")
CELL = 200
S = 4  # 그릴 때 4배로 그린 뒤 줄여 매끈하게
INK = (46, 36, 34, 255)


def src(idx):
    """원본 시트의 idx번 아이콘(왼쪽 위부터 10칸씩)."""
    col, row = idx % 10, idx // 10
    return SHEET.crop((col * CELL, row * CELL, col * CELL + CELL, row * CELL + CELL))


def recolor(im, hue_from, hue_to, new_hue, sat=1.0, val=1.0, min_sat=0.12):
    """색상 범위(0~360) 안의 픽셀만 새 색으로. 먹선 · 흰 반사광은 그대로 둡니다."""
    a = np.asarray(im).astype(np.float32) / 255.0
    rgb, alpha = a[..., :3], a[..., 3:]
    mx, mn = rgb.max(-1), rgb.min(-1)
    d = mx - mn
    h = np.zeros_like(mx)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    m = d > 1e-6
    rm = m & (mx == r); gm = m & (mx == g) & ~rm; bm = m & ~rm & ~gm
    h[rm] = ((g - b)[rm] / d[rm]) % 6
    h[gm] = (b - r)[gm] / d[gm] + 2
    h[bm] = (r - g)[bm] / d[bm] + 4
    h = h * 60.0
    s = np.where(mx > 0, d / np.maximum(mx, 1e-6), 0)
    v = mx
    if hue_from <= hue_to:
        sel = (h >= hue_from) & (h <= hue_to)
    else:
        sel = (h >= hue_from) | (h <= hue_to)
    sel &= s > min_sat
    h2 = np.where(sel, new_hue, h)
    s2 = np.where(sel, np.clip(s * sat, 0, 1), s)
    v2 = np.where(sel, np.clip(v * val, 0, 1), v)
    c = v2 * s2
    x = c * (1 - np.abs((h2 / 60.0) % 2 - 1))
    mm = v2 - c
    hp = (h2 // 60).astype(int) % 6
    out = np.zeros_like(rgb)
    for i, (rr, gg, bb) in enumerate([(c, x, 0), (x, c, 0), (0, c, x), (0, x, c), (x, 0, c), (c, 0, x)]):
        k = hp == i
        for ch, val_ in enumerate((rr, gg, bb)):
            vv = val_ if isinstance(val_, np.ndarray) else np.full_like(c, val_)
            out[..., ch] = np.where(k, vv + mm, out[..., ch])
    res = np.concatenate([out, alpha], -1)
    return Image.fromarray((np.clip(res, 0, 1) * 255).astype(np.uint8), "RGBA")


def tint_all(im, hue, sat=1.0, val=1.0):
    return recolor(im, 0, 360, hue, sat, val, min_sat=0.08)


def canvas():
    return Image.new("RGBA", (CELL * S, CELL * S), (0, 0, 0, 0))


def down(big):
    return big.resize((CELL, CELL), Image.LANCZOS)


def ell(d, cx, cy, rx, ry, fill, outline=INK, w=6):
    d.ellipse([(cx - rx) * S, (cy - ry) * S, (cx + rx) * S, (cy + ry) * S], fill=fill, outline=outline, width=w * S if outline else 0)


def poly(d, pts, fill, outline=INK, w=6):
    p = [(x * S, y * S) for x, y in pts]
    d.polygon(p, fill=fill)
    if outline:
        d.line(p + [p[0]], fill=outline, width=w * S, joint="curve")


def shade(c, k):
    return tuple(max(0, min(255, int(v * k))) for v in c[:3]) + (255,)


# ── 덧그림 ─────────────────────────────────────────────
def sparkle(im, n=3, color=(255, 255, 240, 255), seed=1):
    big = im.resize((CELL * S, CELL * S), Image.LANCZOS)
    d = ImageDraw.Draw(big)
    spots = [(150, 42, 16), (40, 60, 10), (160, 150, 11), (58, 150, 8)][:n]
    for x, y, r in spots:
        pts = []
        for i in range(8):
            a = i * math.pi / 4
            rr = r if i % 2 == 0 else r * 0.3
            pts.append((x + math.cos(a) * rr, y + math.sin(a) * rr))
        poly(d, pts, color, outline=INK, w=2)
    return down(big)


def flame(im, where=(150, 50), size=26):
    big = im.resize((CELL * S, CELL * S), Image.LANCZOS)
    d = ImageDraw.Draw(big)
    x, y = where
    for k, col in ((1.0, (236, 84, 40, 255)), (0.6, (255, 196, 64, 255))):
        s = size * k
        pts = [(x, y - s), (x + s * .55, y - s * .1), (x + s * .5, y + s * .5), (x, y + s * .75), (x - s * .5, y + s * .5), (x - s * .55, y - s * .1)]
        poly(d, pts, col, outline=INK if k == 1.0 else None, w=4)
    return down(big)


def frost(im):
    """위쪽 가장자리에 하얀 서리."""
    a = np.asarray(im).astype(np.float32)
    alpha = a[..., 3] > 30
    top = np.zeros_like(alpha)
    for x in range(CELL):
        ys = np.nonzero(alpha[:, x])[0]
        if len(ys): top[ys[0]:ys[0] + 12 + (x * 7 % 9), x] = True
    top &= alpha
    a[top, :3] = a[top, :3] * .3 + np.array([235, 245, 255]) * .7
    im2 = Image.fromarray(a.astype(np.uint8), "RGBA")
    return sparkle(im2, 2, (230, 244, 255, 255))


def glow_cracks(im, color=(255, 150, 40)):
    a = np.asarray(im).astype(np.float32)
    rng = np.random.default_rng(3)
    big = Image.new("L", (CELL, CELL), 0)
    d = ImageDraw.Draw(big)
    for _ in range(6):
        x, y = rng.integers(55, 145, 2)
        pts = [(x, y)]
        for _ in range(4):
            x += rng.integers(-16, 17); y += rng.integers(-16, 17)
            pts.append((x, y))
        d.line(pts, fill=255, width=4)
    m = (np.asarray(big) > 0) & (a[..., 3] > 200)
    a[m, :3] = np.array(color)
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def badge(base, item_img, scale=.5, pos=(96, 96)):
    """요리 그림 오른쪽 아래에 핵심 재료를 작게 붙입니다."""
    out = base.copy()
    small = item_img.resize((int(CELL * scale), int(CELL * scale)), Image.LANCZOS)
    # 흰 테두리(잘 보이게)
    a = np.asarray(small)[..., 3]
    halo = Image.fromarray(((a > 20) * 255).astype(np.uint8), "L").filter(ImageFilter.MaxFilter(9))
    white = Image.new("RGBA", small.size, (255, 252, 244, 255))
    out.paste(white, pos, halo)
    out.alpha_composite(small, pos)
    return out


def shrink(im, k=.82):
    out = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    s = im.resize((int(CELL * k), int(CELL * k)), Image.LANCZOS)
    out.alpha_composite(s, ((CELL - s.width) // 2, (CELL - s.height) // 2))
    return out


# ── 새로 그리는 것들 ─────────────────────────────────────
def banana():
    im = canvas(); d = ImageDraw.Draw(im)
    for off, col in ((0, (252, 214, 72, 255)), (-26, (246, 200, 60, 255))):
        pts = []
        for i in range(21):
            t = i / 20; a = math.pi * (1.1 + .75 * t)
            pts.append((100 + off * .3 + math.cos(a) * 74, 70 + off + math.sin(a) * -70))
        for i in range(20, -1, -1):
            t = i / 20; a = math.pi * (1.1 + .75 * t)
            w = 14 + 14 * math.sin(math.pi * t)
            pts.append((100 + off * .3 + math.cos(a) * (74 - w), 70 + off + math.sin(a) * -(74 - w)))
        poly(d, pts, col)
    ell(d, 38, 90, 5, 5, INK, None)
    return down(im)


def coconut():
    im = canvas(); d = ImageDraw.Draw(im)
    ell(d, 100, 104, 70, 64, (128, 84, 52, 255))
    d.pieslice([30 * S, 40 * S, 170 * S, 168 * S], 200, 340, fill=(250, 246, 234, 255), outline=INK, width=6 * S)
    ell(d, 100, 72, 56, 22, (250, 246, 234, 255))
    ell(d, 100, 72, 40, 12, (236, 230, 214, 255), None)
    for x, y in ((70, 130), (120, 142), (96, 118)):
        ell(d, x, y, 4, 4, (90, 58, 36, 255), None)
    return down(im)


def pineapple():
    im = canvas(); d = ImageDraw.Draw(im)
    for a, l in ((-40, 50), (-15, 62), (15, 62), (40, 50), (0, 70)):
        r = math.radians(a - 90)
        tip = (100 + math.cos(r) * l, 70 + math.sin(r) * l)
        poly(d, [(92, 72), tip, (108, 72)], (86, 160, 72, 255), w=5)
    ell(d, 100, 124, 50, 60, (236, 176, 52, 255))
    for i in range(-3, 4):
        d.line([((100 + i * 18 - 40) * S, 70 * S), ((100 + i * 18 + 40) * S, 180 * S)], fill=(190, 120, 32, 255), width=3 * S)
        d.line([((100 + i * 18 + 40) * S, 70 * S), ((100 + i * 18 - 40) * S, 180 * S)], fill=(190, 120, 32, 255), width=3 * S)
    big = Image.new("L", im.size, 0); ImageDraw.Draw(big).ellipse([50 * S, 64 * S, 150 * S, 184 * S], fill=255)
    body = canvas(); body.paste(im, (0, 0), big)
    top = canvas(); dt = ImageDraw.Draw(top)
    for a, l in ((-40, 50), (-15, 62), (15, 62), (40, 50), (0, 70)):
        r = math.radians(a - 90)
        tip = (100 + math.cos(r) * l, 70 + math.sin(r) * l)
        poly(dt, [(92, 74), tip, (108, 74)], (86, 160, 72, 255), w=5)
    top.alpha_composite(body)
    ImageDraw.Draw(top).ellipse([50 * S, 64 * S, 150 * S, 184 * S], outline=INK, width=6 * S)
    return down(top)


def durian():
    im = canvas(); d = ImageDraw.Draw(im)
    pts = []
    for i in range(36):
        a = i / 36 * math.pi * 2
        r = 70 if i % 2 == 0 else 58
        pts.append((100 + math.cos(a) * r, 108 + math.sin(a) * r * .9))
    poly(d, pts, (150, 170, 70, 255))
    ell(d, 100, 108, 44, 40, (170, 190, 86, 255), None)
    for i in range(10):
        a = i / 10 * math.pi * 2
        ell(d, 100 + math.cos(a) * 30, 108 + math.sin(a) * 26, 4, 4, (110, 130, 50, 255), None)
    poly(d, [(96, 44), (104, 44), (106, 20), (94, 22)], (110, 86, 54, 255), w=4)
    return down(im)


def lotus_root():
    im = canvas(); d = ImageDraw.Draw(im)
    ell(d, 100, 104, 72, 62, (236, 218, 188, 255))
    ell(d, 100, 104, 60, 50, (246, 232, 206, 255), None)
    for x, y, r in ((100, 104, 12), (70, 92, 10), (130, 92, 10), (74, 124, 10), (126, 124, 10), (100, 70, 9), (100, 140, 9)):
        ell(d, x, y, r, r, (196, 170, 136, 255), INK, 3)
    return down(im)


def star_fruit(col=(250, 170, 200, 255)):
    im = canvas(); d = ImageDraw.Draw(im)
    pts = []
    for i in range(10):
        a = -math.pi / 2 + i * math.pi / 5
        r = 74 if i % 2 == 0 else 36
        pts.append((100 + math.cos(a) * r, 108 + math.sin(a) * r))
    poly(d, pts, col)
    pts2 = [(100 + (x - 100) * .55, 108 + (y - 108) * .55 - 6) for x, y in pts]
    poly(d, pts2, shade(col, 1.12), outline=None)
    ell(d, 84, 88, 8, 6, (255, 255, 255, 220), None)
    return down(im)


def flower(petal=(250, 236, 120, 255), center=(236, 150, 60, 255), n=6):
    im = canvas(); d = ImageDraw.Draw(im)
    d.line([(100 * S, 110 * S), (104 * S, 186 * S)], fill=INK, width=10 * S)
    d.line([(100 * S, 110 * S), (104 * S, 186 * S)], fill=(90, 150, 70, 255), width=5 * S)
    poly(d, [(104, 160), (140, 140), (150, 150), (110, 172)], (100, 170, 80, 255), w=4)
    for i in range(n):
        a = i / n * math.pi * 2
        ell(d, 100 + math.cos(a) * 36, 84 + math.sin(a) * 36, 26, 26, petal)
    ell(d, 100, 84, 22, 22, center)
    return down(im)


def ice_crystal(col=(170, 220, 246, 255)):
    im = canvas(); d = ImageDraw.Draw(im)
    for dx, h, w in ((-38, 90, 22), (38, 80, 20), (0, 130, 28)):
        x = 100 + dx
        poly(d, [(x - w, 170), (x - w, 170 - h + 20), (x, 170 - h), (x + w, 170 - h + 20), (x + w, 170)], col)
        poly(d, [(x - 4, 166), (x - 4, 170 - h + 22), (x + 6, 170 - h + 12), (x + 6, 166)], shade(col, 1.15), outline=None)
    return down(im)


def snail_meat():
    im = canvas(); d = ImageDraw.Draw(im)
    ell(d, 100, 150, 76, 26, (230, 230, 236, 255))  # 접시
    ell(d, 100, 146, 62, 18, (246, 246, 250, 255), None)
    pts = []
    for i in range(80):
        t = i / 79; a = t * math.pi * 4.2; r = 10 + t * 44
        pts.append(((96 + math.cos(a) * r) * S, (104 + math.sin(a) * r * .85) * S))
    ell(d, 96, 104, 56, 48, (206, 170, 140, 255))
    d.line(pts, fill=(150, 108, 80, 255), width=7 * S)
    return down(im)


def glass_drink(kind, liquid, garnish=None):
    """음료 잔 그림(밤 주방의 잔 모양과 같은 7종)."""
    im = canvas(); d = ImageDraw.Draw(im)
    glass = (236, 244, 250, 200)
    if kind == "긴잔":
        poly(d, [(64, 36), (136, 36), (128, 176), (72, 176)], glass)
        poly(d, [(68, 70), (132, 70), (127, 170), (73, 170)], liquid, outline=None)
    elif kind == "머그":
        d.arc([118 * S, 70 * S, 170 * S, 140 * S], -90, 90, fill=INK, width=12 * S)
        poly(d, [(48, 50), (132, 50), (132, 170), (48, 170)], (250, 246, 238, 255))
        poly(d, [(56, 58), (124, 58), (124, 78), (56, 78)], liquid, outline=None)
    elif kind == "와인잔":
        d.line([(100 * S, 120 * S), (100 * S, 176 * S)], fill=INK, width=8 * S)
        ell(d, 100, 178, 32, 8, glass)
        d.chord([52 * S, 24 * S, 148 * S, 136 * S], 0, 180, fill=liquid, outline=INK, width=6 * S)
        d.chord([52 * S, 24 * S, 148 * S, 136 * S], 180, 360, fill=glass, outline=INK, width=6 * S)
    elif kind == "찻잔":
        ell(d, 100, 160, 72, 16, (250, 246, 238, 255))
        d.arc([132 * S, 90 * S, 168 * S, 130 * S], -90, 90, fill=INK, width=10 * S)
        d.chord([44 * S, 40 * S, 156 * S, 160 * S], 0, 180, fill=(250, 246, 238, 255), outline=INK, width=6 * S)
        ell(d, 100, 100, 56, 12, liquid)
    elif kind == "병":
        poly(d, [(84, 20), (116, 20), (116, 60), (140, 88), (140, 178), (60, 178), (60, 88), (84, 60)], glass)
        poly(d, [(64, 100), (136, 100), (136, 174), (64, 174)], liquid, outline=None)
        poly(d, [(84, 14), (116, 14), (116, 28), (84, 28)], (200, 80, 60, 255), w=4)
    elif kind == "칵테일잔":
        d.line([(100 * S, 100 * S), (100 * S, 176 * S)], fill=INK, width=8 * S)
        ell(d, 100, 178, 34, 8, glass)
        poly(d, [(36, 40), (164, 40), (100, 104)], glass)
        poly(d, [(46, 50), (154, 50), (100, 96)], liquid, outline=None)
    else:  # 사발
        d.chord([28 * S, 40 * S, 172 * S, 176 * S], 0, 180, fill=(250, 246, 238, 255), outline=INK, width=6 * S)
        ell(d, 100, 108, 72, 18, liquid)
    # 반짝임
    d.line([(70 * S, 60 * S), (70 * S, 90 * S)], fill=(255, 255, 255, 230), width=5 * S)
    out = down(im)
    if garnish is not None:
        out = badge(out, garnish, .46, (106, 4))
    return out


def plate_dish(food, plate=(246, 244, 238, 255)):
    """접시 위에 음식 그림."""
    im = canvas(); d = ImageDraw.Draw(im)
    ell(d, 100, 140, 88, 38, plate)
    ell(d, 100, 136, 70, 26, shade(plate, .95), None)
    out = down(im)
    f = food.resize((150, 150), Image.LANCZOS)
    out.alpha_composite(f, (25, 18))
    return out


def soup_bowl(soup, chunks=((236, 220, 180, 255),), steam=True):
    """국물 색이 보이는 그릇(스튜 · 수프 · 전골)."""
    im = canvas(); d = ImageDraw.Draw(im)
    d.chord([24 * S, 44 * S, 176 * S, 184 * S], 0, 180, fill=(250, 246, 238, 255), outline=INK, width=6 * S)
    ell(d, 100, 114, 76, 20, soup)
    ell(d, 100, 110, 58, 12, shade(soup, 1.12), None)
    import random
    rnd = random.Random(hash(soup) & 0xffff)
    for i in range(7):
        c = chunks[i % len(chunks)]
        x = 52 + i * 16 + rnd.randint(-4, 4); y = 110 + rnd.randint(-8, 6)
        ell(d, x, y, 8, 6, c, INK, 3)
    ell(d, 100, 186, 40, 6, (220, 214, 204, 255), INK, 4)
    if steam:
        for x in (74, 100, 126):
            d.arc([(x - 10) * S, 20 * S, (x + 10) * S, 50 * S], 90, 270, fill=(170, 170, 170, 255), width=4 * S)
            d.arc([(x - 10) * S, 50 * S, (x + 10) * S, 80 * S], 270, 90, fill=(170, 170, 170, 255), width=4 * S)
    return down(im)


def salt_pile(col=(240, 196, 204, 255)):
    im = canvas(); d = ImageDraw.Draw(im)
    ell(d, 100, 164, 80, 20, (120, 100, 90, 255))
    import random
    rnd = random.Random(7)
    poly(d, [(28, 164), (70, 90), (100, 70), (132, 92), (172, 164)], col)
    for i in range(26):
        x = rnd.randint(46, 154); y = rnd.randint(94, 158)
        if abs(x - 100) > (y - 70) * .9: continue
        r = rnd.randint(4, 8)
        poly(d, [(x, y - r), (x + r, y), (x, y + r), (x - r, y)], shade(col, rnd.choice((1.08, .9, 1.0))), INK, 2)
    return down(im)


def lotus_pod():
    im = canvas(); d = ImageDraw.Draw(im)
    d.line([(100 * S, 140 * S), (110 * S, 190 * S)], fill=INK, width=10 * S)
    d.line([(100 * S, 140 * S), (110 * S, 190 * S)], fill=(110, 150, 80, 255), width=5 * S)
    poly(d, [(40, 60), (160, 60), (130, 146), (70, 146)], (150, 190, 100, 255))
    ell(d, 100, 60, 60, 16, (180, 214, 128, 255))
    for x, y in ((76, 58), (100, 54), (124, 58), (88, 66), (112, 66), (100, 62)):
        ell(d, x, y, 7, 5, (230, 220, 170, 255), INK, 2)
    return down(im)


# ── 목록 ───────────────────────────────────────────────
# (키, 만드는 법)
def build():
    I = {}
    # 마을 숲
    I["Blueberry"] = recolor(src(27), 250, 330, 225, 1.0, .9)
    I["Peach"] = recolor(src(23), 330, 25, 16, .45, 1.1)
    I["Pear"] = recolor(src(23), 330, 25, 52, .55, 1.12)
    I["Radish"] = recolor(src(17), 10, 45, 40, .06, 1.2)
    I["Eggplant"] = recolor(src(30), 340, 30, 285, .8, .62)
    I["Cucumber"] = recolor(src(30), 340, 30, 105, .75, .78)
    I["Mugwort"] = recolor(src(33), 70, 160, 120, .45, .85)
    I["Fern"] = recolor(src(34), 20, 70, 95, .8, .85)
    I["Honey"] = recolor(src(2), 330, 30, 38, 1.0, 1.05)
    I["EdibleFlower"] = flower((248, 176, 196, 255), (250, 214, 90, 255))
    I["Clam"] = src(15)
    I["Crab"] = src(12)
    I["Seaweed"] = src(14)
    I["Chestnut"] = recolor(src(21), 20, 60, 24, 1.1, .62)
    # 화산
    I["FireChili"] = flame(recolor(src(30), 340, 30, 12, 1.1, 1.08), (60, 60), 24)
    I["LavaPotato"] = glow_cracks(recolor(src(18), 20, 70, 10, .9, .5))
    I["VolcanoSalt"] = salt_pile()
    I["ObsidianMushroom"] = sparkle(recolor(src(31), 0, 60, 260, .25, .38), 2, (255, 170, 80, 255))
    I["AshFig"] = recolor(src(21), 20, 60, 300, .7, .55)
    I["PhoenixEgg"] = flame(recolor(src(35), 0, 60, 18, 4.0, 1.0, min_sat=0.02), (150, 46), 22)
    I["SulfurFlower"] = flower((246, 232, 90, 255), (200, 150, 40, 255), 5)
    I["EmberPomegranate"] = sparkle(recolor(src(23), 330, 25, 352, 1.1, .78), 3, (255, 200, 90, 255))
    # 정글 · 늪
    I["Banana"] = banana()
    I["Coconut"] = coconut()
    I["Mango"] = recolor(src(26), 15, 50, 40, 1.0, 1.05)
    I["Pineapple"] = pineapple()
    I["Cacao"] = recolor(src(28), 15, 50, 16, .8, .6)
    I["Durian"] = durian()
    I["LotusRoot"] = lotus_root()
    I["Watercress"] = recolor(src(16), 60, 170, 135, 1.0, .82)
    I["BogMushroom"] = recolor(src(32), 330, 40, 160, .7, .8)
    I["LotusSeed"] = lotus_pod()
    # 설원
    I["FrostBerry"] = frost(recolor(src(25), 330, 25, 205, .7, 1.05))
    I["SnowMushroom"] = frost(recolor(src(31), 0, 60, 210, .12, 1.25))
    I["IceApple"] = frost(recolor(src(23), 330, 25, 190, .45, 1.15))
    I["SnowPotato"] = recolor(src(18), 20, 70, 250, .25, 1.12)
    I["ReindeerMoss"] = recolor(src(14), 60, 170, 90, .35, 1.1)
    I["FrostMint"] = frost(recolor(src(33), 70, 160, 170, .9, 1.05))
    I["GlacierIce"] = ice_crystal()
    I["SnowHoney"] = recolor(src(3), 60, 170, 48, .35, 1.15)
    # 수정 협곡
    I["CrystalGrape"] = sparkle(recolor(src(27), 250, 330, 272, .75, 1.15), 3)
    I["StarFruit"] = sparkle(star_fruit(), 2)
    I["GlowMoss"] = sparkle(recolor(src(14), 60, 170, 185, 1.0, 1.2), 3, (200, 255, 250, 255))
    I["MoonMushroom"] = sparkle(recolor(src(32), 330, 40, 240, .75, .9), 2)
    I["CrystalClam"] = sparkle(recolor(src(15), 0, 360, 262, .6, 1.05, min_sat=0.05), 3)
    # 고기
    I["RabbitMeat"] = recolor(src(44), 10, 45, 18, .7, 1.12)
    I["PheasantMeat"] = recolor(src(44), 10, 45, 14, 1.1, .82)
    I["GoatMeat"] = src(37)
    I["LizardTail"] = recolor(src(56), 0, 40, 22, 1.1, 1.0)
    I["FrogLeg"] = recolor(src(44), 10, 45, 70, .55, 1.08)
    I["CrocMeat"] = recolor(src(37), 340, 30, 8, .45, 1.15)
    I["Venison"] = recolor(src(63), 340, 30, 356, 1.1, .78)
    I["SnailMeat"] = snail_meat()

    # 요리(접시 · 그릇 · 잔 + 핵심 재료 배지)
    M = {}
    M["FireSkewer"] = badge(flame(recolor(src(53), 20, 60, 12, 1.2, .95), (152, 40), 22), I["LizardTail"], .42, (110, 110))
    M["LavaStew"] = badge(soup_bowl((214, 84, 40, 255), ((120, 70, 50, 255), (250, 170, 60, 255))), I["LavaPotato"])
    M["PhoenixOmelet"] = badge(plate_dish(recolor(src(64), 20, 60, 44, 1.2, 1.1)), I["PhoenixEgg"])
    M["ObsidianSaute"] = badge(recolor(src(49), 30, 70, 30, .5, .7), I["ObsidianMushroom"])
    M["PomegranateTea"] = glass_drink("찻잔", (200, 60, 70, 255), I["EmberPomegranate"])
    M["SaltSteak"] = badge(src(40), I["VolcanoSalt"])
    M["BananaMilk"] = glass_drink("병", (250, 226, 130, 255), I["Banana"])
    M["CoconutCurry"] = badge(recolor(src(52), 20, 60, 46, .6, 1.12), I["Coconut"])
    M["PineapplePunch"] = glass_drink("칵테일잔", (252, 206, 80, 255), I["Pineapple"])
    M["PineappleRice"] = badge(src(49), I["Pineapple"])
    M["CacaoCocoa"] = glass_drink("머그", (120, 72, 44, 255), I["Cacao"])
    M["LotusStew"] = badge(soup_bowl((168, 110, 60, 255), ((236, 218, 188, 255),)), I["LotusRoot"])
    M["CrocSteak"] = badge(recolor(src(40), 10, 45, 20, .7, 1.1), I["CrocMeat"])
    M["FrogFry"] = badge(recolor(src(65), 30, 60, 38, 1.0, 1.0), I["FrogLeg"])
    M["FrostSherbet"] = glass_drink("사발", (180, 214, 246, 255), I["FrostBerry"])
    M["SnowSoup"] = badge(soup_bowl((244, 238, 222, 255), ((200, 214, 236, 255),)), I["SnowMushroom"])
    M["IceCider"] = glass_drink("병", (206, 238, 226, 255), I["IceApple"])
    M["VenisonHotpot"] = badge(soup_bowl((190, 60, 44, 255), ((150, 60, 60, 255), (240, 230, 210, 255), (90, 150, 70, 255))), I["Venison"])
    M["MintTea"] = glass_drink("찻잔", (150, 214, 176, 255), I["FrostMint"])
    M["GoatCheeseToast"] = badge(src(61), src(0))
    M["CrystalGrapeJuice"] = glass_drink("와인잔", (160, 110, 220, 255), I["CrystalGrape"])
    M["StarParfait"] = badge(recolor(src(58), 330, 30, 300, .8, 1.05), I["StarFruit"])
    M["MoonRisotto"] = badge(recolor(src(49), 30, 70, 45, .25, 1.12), I["MoonMushroom"])
    M["Escargot"] = badge(snail_meat(), I["GlowMoss"], .38, (122, 6))
    M["BlueberryPie"] = badge(recolor(src(45), 25, 60, 232, .6, .8), I["Blueberry"])
    M["PeachPunch"] = glass_drink("사발", (250, 196, 170, 255), I["Peach"])
    M["RabbitStew"] = badge(recolor(src(52), 20, 60, 24, .9, .9), I["RabbitMeat"])
    M["PheasantRoast"] = badge(src(44), I["PheasantMeat"])
    M["ClamSoup"] = badge(soup_bowl((226, 232, 222, 255), ((240, 236, 226, 255), (90, 150, 70, 255))), I["Clam"])
    M["HoneyCake"] = badge(recolor(src(59), 330, 30, 40, .9, 1.05), I["Honey"])
    return I, M


def main():
    I, M = build()
    keys = list(I) + list(M)
    cols = 10
    rows = (len(keys) + cols - 1) // cols
    W, H = cols * CELL, rows * CELL
    sheet = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    index = {}
    for i, k in enumerate(keys):
        im = (I.get(k) or M.get(k))
        if im.size != (CELL, CELL): im = im.resize((CELL, CELL), Image.LANCZOS)
        c, r = i % cols, i // cols
        sheet.alpha_composite(im, (c * CELL, r * CELL))
        index[k] = i
    out_dir = f"{ROOT}/Assets/Bbang/Art/Icons"
    os.makedirs(out_dir, exist_ok=True)
    sheet.save(f"{out_dir}/bbang_icons2.png")
    json.dump({"cols": cols, "rows": rows, "index": index}, open(f"{ROOT}/ClaudeTools/icons2_index.json", "w"), indent=1)
    # 미리보기
    prev = Image.new("RGBA", (W, H), (255, 252, 244, 255))
    prev.alpha_composite(sheet)
    prev.convert("RGB").resize((W // 2, H // 2)).save("/tmp/claude-0/-home-claude/fd22fc7a-f823-51fc-b18c-21cbd3bcdafb/scratchpad/icons2_preview.png")
    print(len(keys), "icons", W, H)


if __name__ == "__main__":
    main()
