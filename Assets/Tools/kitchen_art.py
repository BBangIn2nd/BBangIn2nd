# Generates the night-kitchen art (bold ink outlines, white fills) used by BbangKitchen.
# Output: /home/claude/work/Assets/Bbang/Art/Kitchen/*.png (+ .meta with deterministic guids)
import os, math, hashlib, json
from PIL import Image, ImageDraw, ImageFilter

SRC = "/mnt/user-data/uploads/BBangIn2nd - 복사본/Assets/Hyunwoo/Bbang2_-_PlayerMorning_Idle.png"
OUT = "/home/claude/work/Assets/Bbang/Art/Kitchen"
os.makedirs(OUT, exist_ok=True)
S = 4                     # supersampling
INK = (18, 18, 18, 255)
WHITE = (250, 248, 244, 255)
PAPER = (232, 228, 220, 255)
GRAY = (178, 174, 168, 255)
DARK = (70, 68, 66, 255)
OL = 8                    # outline width (px at 1x)
metas = {}

def guid(name):
    return hashlib.md5(("bbang-kitchen-art/" + name).encode()).hexdigest()

def canvas(w, h):
    return Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))

def down(img):
    return img.resize((img.width // S, img.height // S), Image.LANCZOS)

def P(pts):
    return [(x * S, y * S) for x, y in pts]

def B(x0, y0, x1, y1):
    return [x0 * S, y0 * S, x1 * S, y1 * S]

def ell(d, cx, cy, rx, ry, fill=WHITE, outline=INK, w=OL):
    d.ellipse(B(cx - rx, cy - ry, cx + rx, cy + ry), fill=fill, outline=outline, width=int(w * S) if outline else 0)

def poly(d, pts, fill=WHITE, outline=INK, w=OL):
    d.polygon(P(pts), fill=fill)
    if outline:
        pts2 = P(pts) + [P(pts)[0]]
        d.line(pts2, fill=outline, width=int(w * S), joint="curve")
        for p in P(pts):
            r = w * S / 2
            d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=outline)

def line(d, pts, w=OL, fill=INK):
    d.line(P(pts), fill=fill, width=int(w * S), joint="curve")
    for p in (P(pts)[0], P(pts)[-1]):
        r = w * S / 2
        d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=fill)

def save(img, name, pivot, ppu):
    path = os.path.join(OUT, name + ".png")
    img.save(path)
    metas[name] = dict(guid=guid(name), pivot=pivot, ppu=ppu, size=img.size)

# ── 새 캐릭터(프레임 0) ─────────────────────────────────────────────
sheet = Image.open(SRC).convert("RGBA")
frame = sheet.crop((0, 0, 440, 568))
PAD_TOP = 150
BW, BH = 440, 568 + PAD_TOP
FEET_X, FEET_Y = 211, 556 + PAD_TOP   # feet contact point
BIRD_PPU = 640.0

def bird_base():
    base = Image.new("RGBA", (BW, BH), (0, 0, 0, 0))
    base.alpha_composite(frame, (0, PAD_TOP))
    return base

def accessory(draw_fn, behind=None):
    over = canvas(BW, BH)
    d = ImageDraw.Draw(over)
    draw_fn(d, PAD_TOP)
    out = bird_base()
    if behind is not None:
        back = canvas(BW, BH)
        behind(ImageDraw.Draw(back), PAD_TOP)
        b = down(back)
        merged = Image.new("RGBA", (BW, BH), (0, 0, 0, 0))
        merged.alpha_composite(b)
        merged.alpha_composite(out)
        out = merged
    out.alpha_composite(down(over))
    return out

bird_pivot = (FEET_X / BW, 1 - FEET_Y / BH)

def toque(d, o):
    # 모자 띠
    poly(d, [(112, o + 42), (262, o + 36), (258, o - 14), (116, o - 8)], WHITE)
    for x in (150, 186, 222):
        line(d, [(x, o + 36), (x - 2, o - 8)], 4, GRAY)
    # 부푼 윗부분
    for cx, cy, r in ((120, o - 44, 48), (250, o - 50, 46), (186, o - 78, 62)):
        ell(d, cx, cy, r, r * .92)
    d.rectangle(B(116, o - 70, 256, o - 16), fill=WHITE)
    for cx, cy, r in ((120, o - 44, 48 - OL), (250, o - 50, 46 - OL), (186, o - 78, 62 - OL)):
        ell(d, cx, cy, r, r * .92, WHITE, None)
    d.rectangle(B(122, o - 60, 250, o - 12), fill=WHITE)
    line(d, [(150, o - 30), (156, o - 60)], 4, GRAY)
    line(d, [(214, o - 32), (208, o - 70)], 4, GRAY)

save(accessory(toque), "chef", bird_pivot, BIRD_PPU)

def tophat(d, o):
    o += 16
    # 흰 테두리로 검은 머리와 떼어 냅니다.
    ell(d, 186, o + 24, 128, 30, WHITE, INK, OL)
    ell(d, 186, o + 22, 112, 20, INK, None)
    poly(d, [(120, o + 22), (252, o + 22), (246, o - 128), (126, o - 128)], INK, WHITE, 7)
    ell(d, 186, o - 128, 60, 13, DARK, WHITE, 6)
    d.rectangle(B(123, o - 6, 249, o + 12), fill=WHITE)
    line(d, [(123, o - 6), (249, o - 6)], 4, INK)
    line(d, [(123, o + 12), (249, o + 12)], 4, INK)
    # 깃털
    poly(d, [(236, o - 4), (300, o - 110), (286, o - 40)], WHITE)
    line(d, [(244, o - 10), (292, o - 90)], 4, GRAY)

save(accessory(tophat), "guest_tophat", bird_pivot, BIRD_PPU)

def beret(d, o):
    poly(d, [(60, o + 40), (70, o - 6), (150, o - 40), (262, o - 30), (318, o + 10), (300, o + 40), (190, o + 30)], PAPER)
    for i in range(6):
        x = 90 + i * 36
        line(d, [(x, o + 30), (x + 30, o - 20)], 4, GRAY)
    line(d, [(180, o - 36), (188, o - 64)], 10, INK)
    # 목도리
    poly(d, [(62, o + 232), (300, o + 226), (306, o + 272), (66, o + 280)], WHITE)
    for x in range(86, 300, 34):
        line(d, [(x, o + 278), (x + 22, o + 230)], 7, INK)
    poly(d, [(80, o + 262), (126, o + 268), (104, o + 380), (58, o + 372)], WHITE)
    for y in (300, 330, 356):
        line(d, [(70, o + y), (114, o + y + 6)], 6, INK)

save(accessory(beret), "guest_beret", bird_pivot, BIRD_PPU)

def flower(d, o):
    cx, cy = 128, o + 20
    ell(d, cx - 28, cy + 44, 42, 16, WHITE)  # 잎
    line(d, [(cx - 64, cy + 46), (cx + 8, cy + 42)], 4, GRAY)
    for k in range(6):
        a = k / 6 * math.tau
        ell(d, cx + math.cos(a) * 34, cy + math.sin(a) * 34, 26, 26, WHITE)
    ell(d, cx, cy, 24, 24, INK, WHITE, 6)
    ell(d, cx, cy, 8, 8, WHITE, None)
    # 두 번째 작은 꽃
    cx2, cy2 = 70, o + 70
    for k in range(5):
        a = k / 5 * math.tau + .3
        ell(d, cx2 + math.cos(a) * 20, cy2 + math.sin(a) * 20, 15, 15, PAPER)
    ell(d, cx2, cy2, 13, 13, INK, WHITE, 5)

save(accessory(flower), "guest_flower", bird_pivot, BIRD_PPU)

def glasses(d, o):
    # 눈 주위 동그란 안경(흰 테) + 코걸이 + 다리
    ex, ey = 205, o + 138
    d.ellipse(B(ex - 70, ey - 70, ex + 70, ey + 70), outline=WHITE, width=12 * S)
    d.ellipse(B(ex - 77, ey - 77, ex + 77, ey + 77), outline=INK, width=4 * S)
    line(d, [(ex - 70, ey - 8), (70, ey - 26)], 10, WHITE)
    line(d, [(ex + 66, ey - 16), (300, ey - 30)], 10, WHITE)
    # 나비넥타이
    bx, by = 196, o + 254
    poly(d, [(bx, by), (bx - 70, by - 38), (bx - 76, by + 40)], WHITE)
    poly(d, [(bx, by), (bx + 70, by - 38), (bx + 76, by + 40)], WHITE)
    ell(d, bx, by, 20, 22, INK, WHITE, 5)

save(accessory(glasses), "guest_glasses", bird_pivot, BIRD_PPU)

def cap(d, o):
    # 챙은 부리 쪽(오른쪽)으로
    poly(d, [(240, o + 30), (390, o + 18), (404, o + 44), (250, o + 58)], PAPER)
    d.pieslice(B(62, o - 110, 314, o + 110), 180, 360, fill=WHITE, outline=INK, width=OL * S)
    line(d, [(62, o), (314, o)], OL)
    for x in (120, 186, 252):
        line(d, [(x, o - 4), (186 + (x - 186) * .35, o - 104)], 5, GRAY)
    ell(d, 186, o - 108, 14, 10, INK, None)
    poly(d, [(64, o - 2), (312, o - 2), (312, o + 20), (64, o + 26)], DARK, INK, 5)

save(accessory(cap), "guest_cap", bird_pivot, BIRD_PPU)

def bow(d, o):
    cx, cy = 170, o + 6
    poly(d, [(cx, cy), (cx - 96, cy - 64), (cx - 104, cy + 40)], WHITE)
    poly(d, [(cx, cy), (cx + 96, cy - 70), (cx + 108, cy + 34)], WHITE)
    for dx, dy in ((-66, -18), (-54, 14), (64, -24), (76, 6), (-84, -8), (88, -40)):
        ell(d, cx + dx, cy + dy, 7, 7, INK, None)
    poly(d, [(cx - 18, cy + 10), (cx - 40, cy + 70), (cx - 16, cy + 62)], WHITE, INK, 6)
    poly(d, [(cx + 18, cy + 10), (cx + 44, cy + 66), (cx + 20, cy + 60)], WHITE, INK, 6)
    ell(d, cx, cy, 24, 26, WHITE)

save(accessory(bow), "guest_bow", bird_pivot, BIRD_PPU)

def merchant_hat(d, o):
    # 넓은 밀짚모자
    ell(d, 186, o + 32, 176, 36, PAPER)
    for k in range(7):
        x0 = 40 + k * 44
        line(d, [(x0, o + 38), (x0 + 30, o + 24)], 3, GRAY)
    poly(d, [(112, o + 30), (262, o + 30), (244, o - 64), (130, o - 64)], PAPER)
    ell(d, 187, o - 64, 57, 14, PAPER)
    d.rectangle(B(114, o + 2, 260, o + 22), fill=DARK)
    line(d, [(114, o + 2), (260, o + 2)], 4, INK)
    line(d, [(113, o + 22), (261, o + 22)], 4, INK)
    for y in (-40, -18):
        line(d, [(128, o + y), (246, o + y)], 3, GRAY)
    # 목에 두른 반다나
    poly(d, [(80, o + 232), (300, o + 228), (206, o + 300)], WHITE)
    for x, y in ((150, o + 244), (200, o + 256), (240, o + 240), (180, o + 272)):
        ell(d, x, y, 6, 6, INK, None)

def merchant_sack(d, o):
    # 등에 멘 큰 봇짐(몸 뒤, 배낭 위로 삐죽)
    ell(d, 70, o + 196, 66, 74, PAPER)
    line(d, [(38, o + 170), (96, o + 250)], 4, GRAY)
    line(d, [(30, o + 214), (70, o + 150)], 4, GRAY)
    poly(d, [(46, o + 128), (98, o + 124), (88, o + 100), (58, o + 102)], DARK)
    poly(d, [(18, o + 222), (54, o + 214), (58, o + 244), (24, o + 250)], WHITE, INK, 5)

save(accessory(merchant_hat, behind=merchant_sack), "merchant", bird_pivot, BIRD_PPU)

# ── 소품 ────────────────────────────────────────────────────────────
PROP_PPU = 640.0

def lantern():
    w, h = 220, 330
    img = canvas(w, h); d = ImageDraw.Draw(img)
    cx = w / 2
    line(d, [(cx - 30, 40), (cx, 12), (cx + 30, 40)], 9)           # 고리
    poly(d, [(cx - 70, 70), (cx + 70, 70), (cx + 46, 38), (cx - 46, 38)], DARK)  # 지붕
    poly(d, [(cx - 58, 74), (cx + 58, 74), (cx + 58, 250), (cx - 58, 250)], WHITE)  # 유리
    for x in (cx - 20, cx + 20):
        line(d, [(x, 76), (x, 248)], 4, GRAY)
    # 촛불
    poly(d, [(cx - 16, 246), (cx + 16, 246), (cx + 16, 190), (cx - 16, 190)], PAPER, INK, 5)
    poly(d, [(cx, 132), (cx + 16, 168), (cx, 186), (cx - 16, 168)], WHITE, INK, 5)
    poly(d, [(cx - 76, 250), (cx + 76, 250), (cx + 66, 286), (cx - 66, 286)], DARK)  # 받침
    return down(img)

save(lantern(), "lantern", (.5, (330 - 286) / 330), PROP_PPU)

def pan():
    w, h = 380, 200
    img = canvas(w, h); d = ImageDraw.Draw(img)
    line(d, [(236, 96), (360, 40)], 26, INK)
    line(d, [(240, 94), (356, 42)], 12, GRAY)
    ell(d, 140, 110, 128, 70, DARK)
    ell(d, 140, 104, 104, 54, INK, None)
    ell(d, 118, 96, 40, 16, (60, 58, 56, 255), None)
    return down(img)

save(pan(), "pan", (140 / 380, 1 - 110 / 200), PROP_PPU)

def board():
    w, h = 460, 260
    img = canvas(w, h); d = ImageDraw.Draw(img)
    # 도마(아이소 평행사변형)
    top = [(40, 150), (230, 44), (420, 130), (230, 236)]
    poly(d, [(40, 150), (230, 236), (230, 252), (40, 166)], GRAY)
    poly(d, [(230, 236), (420, 130), (420, 146), (230, 252)], DARK)
    poly(d, top, PAPER)
    for k in range(4):
        line(d, [(90 + k * 40, 150 + k * 6), (250 + k * 30, 70 + k * 12)], 3, GRAY)
    # 칼
    poly(d, [(170, 120), (300, 58), (318, 74), (196, 138)], WHITE)
    poly(d, [(300, 58), (360, 30), (372, 44), (318, 74)], INK, INK, 4)
    return down(img)

save(board(), "board", (.5, 1 - 150 / 260), PROP_PPU)

def pitcher():
    w, h = 300, 300
    img = canvas(w, h); d = ImageDraw.Draw(img)
    # 물병
    poly(d, [(60, 260), (150, 260), (160, 110), (140, 70), (70, 70), (50, 110)], WHITE)
    poly(d, [(140, 70), (176, 58), (150, 96)], WHITE)
    line(d, [(160, 130), (198, 150), (190, 210), (156, 222)], 12)
    d.rectangle(B(58, 170, 152, 250), fill=PAPER)
    line(d, [(56, 170), (154, 170)], 4, GRAY)
    ell(d, 105, 260, 46, 12, WHITE)
    # 잔
    poly(d, [(200, 262), (268, 262), (276, 170), (192, 170)], WHITE)
    d.rectangle(B(200, 210, 268, 256), fill=PAPER)
    ell(d, 234, 170, 42, 11, WHITE)
    ell(d, 234, 262, 34, 9, WHITE)
    return down(img)

save(pitcher(), "pitcher", (.5, 1 - 262 / 300), PROP_PPU)

def plate():
    w, h = 300, 170
    img = canvas(w, h); d = ImageDraw.Draw(img)
    ell(d, 150, 98, 136, 60, GRAY)
    ell(d, 150, 90, 132, 56, WHITE)
    ell(d, 150, 90, 86, 34, PAPER, GRAY, 4)
    return down(img)

save(plate(), "plate", (.5, 1 - 98 / 170), PROP_PPU)

def cloche():
    w, h = 260, 220
    img = canvas(w, h); d = ImageDraw.Draw(img)
    ell(d, 130, 186, 120, 26, GRAY)
    d.pieslice(B(22, 40, 238, 256), 180, 360, fill=WHITE, outline=INK, width=OL * S)
    line(d, [(24, 148), (236, 148)], OL)
    ell(d, 130, 38, 16, 14, WHITE)
    line(d, [(70, 100), (96, 76)], 6, GRAY)
    return down(img)

save(cloche(), "cloche", (.5, 1 - 186 / 220), PROP_PPU)

def window_night():
    # 뒤-왼쪽 벽("/")에 붙는 밤 창문. 2칸 너비.
    w, h = 640, 900
    img = canvas(w, h); d = ImageDraw.Draw(img)
    rise = 366 / 638
    def at(x, y):  # x: 0..638 along the wall, y: height above wall base line
        return (x + 1, h - 2 - x * rise - y)
    x0, x1, y0, y1 = 40, 600, 150, 690
    frame = [at(x0, y0), at(x1, y0), at(x1, y1), at(x0, y1)]
    poly(d, frame, DARK, INK, 12)
    m = 24
    glass = [at(x0 + m, y0 + m), at(x1 - m, y0 + m), at(x1 - m, y1 - m), at(x0 + m, y1 - m)]
    poly(d, glass, (26, 26, 30, 255), INK, 6)
    # 달과 별
    mx, my = at(420, 520)
    ell(d, mx, my, 54, 54, WHITE, None)
    ell(d, mx + 24, my - 16, 46, 46, (26, 26, 30, 255), None)
    for sx, sy, r in ((150, 560, 6), (230, 420, 4), (330, 610, 5), (500, 320, 4), (160, 300, 3), (380, 360, 3), (540, 560, 3)):
        px, py = at(sx, sy)
        ell(d, px, py, r, r, WHITE, None)
    # 창살
    xm = (x0 + x1) / 2
    line(d, [at(xm, y0 + m), at(xm, y1 - m)], 12, DARK)
    line(d, [at(x0 + m, (y0 + y1) / 2 + 40), at(x1 - m, (y0 + y1) / 2 + 40)], 10, DARK)
    # 창턱
    sill = [at(x0 - 20, y0 - 4), at(x1 + 20, y0 - 4), at(x1 + 20, y0 - 30), at(x0 - 20, y0 - 30)]
    poly(d, sill, PAPER, INK, 8)
    return down(img)

save(window_night(), "window_night", (0, 0), PROP_PPU)

def rug():
    # 2×3칸 아이소 러그(바닥에 깔림)
    hw, hh = 319, 183
    gw, gd = 3, 2
    w = (gw + gd) * hw + 8; h = (gw + gd) * hh + 8
    img = canvas(w, h); d = ImageDraw.Draw(img)
    def g(a, b):  # grid corner -> px (origin = bottom vertex)
        return (4 + gd * hw + (a - b) * hw, h - 4 - (a + b) * hh)
    outer = [g(0, 0), g(gw, 0), g(gw, gd), g(0, gd)]
    poly(d, outer, (120, 116, 110, 255), INK, 8)
    inner = [g(.18, .18), g(gw - .18, .18), g(gw - .18, gd - .18), g(.18, gd - .18)]
    poly(d, inner, (150, 146, 140, 255), (60, 58, 56, 255), 5)
    core = [g(.5, .5), g(gw - .5, .5), g(gw - .5, gd - .5), g(.5, gd - .5)]
    poly(d, core, (132, 128, 122, 255), (70, 68, 66, 255), 4)
    for k in range(1, gw * 2):
        a = k * .5
        px, py = g(a, gd / 2)
        poly(d, [(px, py - 26), (px + 44, py), (px, py + 26), (px - 44, py)], (170, 166, 160, 255), (60, 58, 56, 255), 3)
    return down(img)

save(rug(), "rug", (2 * 319 / ((3 + 2) * 319 + 8), 0), PROP_PPU)

json.dump(metas, open("/home/claude/tools/kitchen_art.json", "w"), indent=1)
print(json.dumps({k: (v["size"], [round(p, 3) for p in v["pivot"]]) for k, v in metas.items()}))
