# 6차 피드백 그림: 부동산 업자 · 낮 짐승 9종(프레임 3장) · 바깥 지역 장식(화산 · 정글 · 설원 · 수정).
# 인물 · 짐승은 주방 캐릭터와 같은 굵은 먹선, 장식은 숲 나무와 같은 32ppu 픽셀 그림.
# 출력: Assets/Resources/Bbang/{Characters,Creatures,World}/*.png (+ .meta, 단일 스프라이트)
import os, math, hashlib, random, sys
from PIL import Image, ImageDraw

sys.path.insert(0, "/home/claude")
import metautil

ROOT = "/home/claude/work/Assets/Resources/Bbang"
S = 3
INK = (18, 18, 18, 255)
WHITE = (250, 248, 244, 255)
PAPER = (232, 228, 220, 255)
GRAY = (178, 174, 168, 255)
MID = (128, 124, 118, 255)
DARK = (70, 68, 66, 255)
OL = 7
made = []


def canvas(w, h): return Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
def down(img): return img.resize((img.width // S, img.height // S), Image.LANCZOS)
def P(pts): return [(x * S, y * S) for x, y in pts]
def B(x0, y0, x1, y1): return [x0 * S, y0 * S, x1 * S, y1 * S]


def ell(d, cx, cy, rx, ry, fill=WHITE, outline=INK, w=OL):
    d.ellipse(B(cx - rx, cy - ry, cx + rx, cy + ry), fill=fill, outline=outline, width=int(w * S) if outline else 0)


def poly(d, pts, fill=WHITE, outline=INK, w=OL):
    d.polygon(P(pts), fill=fill)
    if outline:
        pp = P(pts)
        d.line(pp + [pp[0]], fill=outline, width=int(w * S), joint="curve")
        for p in pp:
            r = w * S / 2
            d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=outline)


def line(d, pts, w=OL, fill=INK):
    d.line(P(pts), fill=fill, width=int(w * S), joint="curve")
    for p in (P(pts)[0], P(pts)[-1]):
        r = w * S / 2
        d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=fill)


def limb(d, x0, y0, x1, y1, w=16, fill=WHITE):
    """굵은 다리(먹선 → 속 채움)."""
    line(d, [(x0, y0), (x1, y1)], w + OL * 2 - 4, INK)
    line(d, [(x0, y0), (x1, y1)], w - 4, fill)


def save(img, rel, pivot, ppu, point=False):
    path = os.path.join(ROOT, rel + ".png")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path)
    metautil.sprite_meta(path, ppu=ppu, pivot=pivot, point=point, force=True)
    made.append(path)


# ═══ 짐승(오른쪽을 봄 · 프레임 0 서기, 1 · 2 걷기) ═══════════════════════
CW, CH = 240, 200
FOOT = 188


def critter(draw):
    out = []
    for f in range(3):
        im = canvas(CW, CH)
        draw(ImageDraw.Draw(im), (0, 1, -1)[f], f)
        out.append(down(im))
    return out


def eye(d, x, y, r=7):
    ell(d, x, y, r, r, INK, None)
    ell(d, x + r * .3, y - r * .35, r * .35, r * .35, WHITE, None)


def pig(d, s, f):
    body = (244, 206, 204, 255)
    for i, (x, sign) in enumerate(((66, 1), (92, -1), (150, 1), (174, -1))):
        limb(d, x, 150, x + s * sign * 9, FOOT - 6, 20, body)
    ell(d, 118, 122, 80, 50, body)
    d.arc(B(22, 84, 50, 112), 60, 360, fill=INK, width=6 * S)  # 꼬리
    poly(d, [(172, 70), (160, 40), (190, 58)], body)  # 귀
    ell(d, 192, 104, 42, 38, body)
    poly(d, [(206, 68), (220, 38), (228, 72)], body)
    ell(d, 228, 114, 16, 14, (236, 186, 186, 255))
    ell(d, 223, 112, 3, 4, INK, None); ell(d, 233, 112, 3, 4, INK, None)
    eye(d, 200, 94, 6)
    ell(d, 176, 118, 10, 6, (236, 160, 160, 160), None)


def rabbit(d, s, f):
    fur = WHITE
    lift = (0, 10, -14)[f]
    if f == 2:  # 뛰어오름: 뒷다리 쭉
        limb(d, 70, 150 + lift, 40, FOOT - 20, 18, fur)
        limb(d, 150, 146 + lift, 176, FOOT - 22, 12, fur)
    else:
        ell(d, 76, FOOT - 12 + (4 if f == 1 else 0), 30, 12, fur)
        limb(d, 146, 150 + lift, 150, FOOT - 6, 12, fur)
    ell(d, 108, 138 + lift, 58, 42, fur)
    ell(d, 52, 124 + lift, 14, 14, WHITE)  # 꼬리
    for dx, ang in ((0, -14), (16, -2)):  # 긴 귀
        poly(d, [(150 + dx, 86 + lift), (132 + dx + ang, 24 + lift), (152 + dx + ang, 20 + lift), (166 + dx, 84 + lift)], fur)
        line(d, [(147 + dx + ang * .4, 70 + lift), (145 + dx + ang * .7, 38 + lift)], 5, GRAY)
    ell(d, 172, 108 + lift, 34, 30, fur)
    poly(d, [(184, 82 + lift), (196, 44 + lift), (204, 84 + lift)], PAPER)  # 뿔
    for y in (58, 70):
        line(d, [(190, y + lift), (200, y + 2 + lift)], 3, MID)
    eye(d, 186, 102 + lift, 6)
    ell(d, 205, 116 + lift, 5, 4, (230, 150, 160, 255), None)


def pheasant(d, s, f):
    body = (150, 112, 80, 255)
    poly(d, [(76, 104), (4, 64), (10, 84), (70, 126)], (120, 90, 64, 255))  # 긴 꼬리
    for x in (24, 40, 56):
        line(d, [(x, 72 + (x - 4) * .5), (x + 6, 90 + (x - 4) * .5)], 4, INK)
    for x, sign in ((104, 1), (128, -1)):
        line(d, [(x, 150), (x + s * sign * 10, FOOT - 4)], 5, INK)
        line(d, [(x + s * sign * 10 - 8, FOOT - 2), (x + s * sign * 10 + 12, FOOT - 2)], 4, INK)
    ell(d, 116, 124, 54, 36, body)
    for i in range(5):
        ell(d, 96 + i * 12, 118 + (i % 2) * 10, 5, 4, (90, 64, 44, 255), None)
    poly(d, [(146, 110), (160, 60), (184, 60), (170, 118)], DARK)  # 목
    ell(d, 174, 60, 20, 18, DARK)
    ell(d, 182, 62, 9, 11, (206, 70, 60, 255), None)
    poly(d, [(192, 58), (212, 64), (192, 70)], PAPER, INK, 4)
    eye(d, 184, 56, 4)
    line(d, [(150, 106), (170, 100)], 6, WHITE)  # 흰 목테


def goat(d, s, f):
    fur = WHITE
    for x, sign in ((70, 1), (92, -1), (146, 1), (166, -1)):
        limb(d, x, 130, x + s * sign * 10, FOOT - 8, 14, fur)
        ell(d, x + s * sign * 10, FOOT - 6, 9, 6, DARK, INK, 4)
    ell(d, 116, 110, 66, 40, fur)
    for i in range(6):
        d.arc(B(70 + i * 16, 94, 88 + i * 16, 112), 180, 360, fill=GRAY, width=3 * S)
    poly(d, [(52, 96), (36, 84), (48, 110)], fur)
    poly(d, [(160, 100), (176, 60), (206, 64), (196, 108)], fur)
    ell(d, 194, 78, 26, 20, fur)
    poly(d, [(208, 86), (230, 92), (216, 104)], fur)
    d.arc(B(150, 30, 196, 80), 180, 330, fill=INK, width=12 * S)  # 뿔
    d.arc(B(150, 30, 196, 80), 180, 330, fill=PAPER, width=6 * S)
    poly(d, [(206, 98), (214, 126), (222, 100)], PAPER, INK, 4)  # 수염
    eye(d, 196, 72, 5)


def lizard(d, s, f):
    skin = (222, 124, 74, 255)
    for x, sign, fr in ((72, 1, 0), (98, -1, 1), (150, -1, 0), (172, 1, 1)):
        dx = s * sign * 10
        line(d, [(x, 150), (x + dx - 8, FOOT - 4)], 16, INK)
        line(d, [(x, 150), (x + dx - 8, FOOT - 4)], 8, skin)
    poly(d, [(60, 146), (2, 164), (8, 172), (70, 160)], skin)
    ell(d, 118, 152, 66, 22, skin)
    for x, y in ((90, 142), (116, 148), (140, 140), (66, 154), (160, 150)):
        ell(d, x, y, 7, 5, (96, 40, 30, 255), None)
    ell(d, 196, 148, 32, 17, skin)
    line(d, [(206, 156), (226, 154)], 4, INK)
    eye(d, 204, 140, 5)
    for x in (100, 124, 148):  # 등 가시
        poly(d, [(x - 6, 132), (x, 120), (x + 6, 132)], (250, 190, 90, 255), INK, 4)


def frog(d, s, f):
    skin = (140, 196, 118, 255)
    lift = (0, 10, -18)[f]
    if f == 2:
        limb(d, 90, 156 + lift, 50, FOOT - 10, 16, skin)
        limb(d, 150, 156 + lift, 180, FOOT - 12, 12, skin)
    else:
        ell(d, 82, FOOT - 16 + (4 if f == 1 else 0), 32, 16, skin)
        ell(d, 160, FOOT - 12, 20, 10, skin)
    ell(d, 122, 142 + lift, 56, 38, skin)
    ell(d, 122, 150 + lift, 40, 22, (206, 226, 180, 255), None)
    for x in (104, 146):
        ell(d, x, 108 + lift, 18, 18, skin)
        ell(d, x, 106 + lift, 10, 10, WHITE)
        ell(d, x + 3, 106 + lift, 5, 5, INK, None)
    d.arc(B(96, 112 + lift, 160, 146 + lift), 20, 160, fill=INK, width=5 * S)
    for x, y in ((86, 132), (150, 128)):
        ell(d, x, y + lift, 6, 5, (90, 140, 70, 255), None)


def croc(d, s, f):
    skin = (96, 124, 84, 255)
    for x, sign in ((70, 1), (96, -1), (144, -1), (164, 1)):
        line(d, [(x, 160), (x + s * sign * 10 - 4, FOOT - 2)], 20, INK)
        line(d, [(x, 160), (x + s * sign * 10 - 4, FOOT - 2)], 11, skin)
    poly(d, [(56, 150), (0, 164), (4, 174), (64, 166)], skin)
    ell(d, 116, 158, 74, 22, skin)
    poly(d, [(170, 146), (236, 152), (236, 168), (170, 172)], skin)  # 주둥이
    for i in range(7):  # 이빨
        x = 180 + i * 8
        poly(d, [(x, 162), (x + 4, 170), (x + 8, 162)], WHITE, INK, 2)
    line(d, [(172, 162), (234, 162)], 4, INK)
    ell(d, 178, 140, 10, 8, skin)
    eye(d, 180, 138, 4)
    for x in range(52, 170, 16):  # 등 돌기
        poly(d, [(x, 142), (x + 6, 130), (x + 12, 142)], (70, 96, 62, 255), INK, 3)


def deer(d, s, f):
    fur = (206, 214, 226, 255)
    for x, sign in ((74, 1), (94, -1), (146, 1), (164, -1)):
        limb(d, x, 124, x + s * sign * 12, FOOT - 6, 11, fur)
        ell(d, x + s * sign * 12, FOOT - 5, 7, 5, DARK, INK, 3)
    ell(d, 118, 108, 60, 32, fur)
    for x, y in ((94, 100), (116, 94), (138, 104), (104, 116), (128, 114)):
        ell(d, x, y, 5, 4, WHITE, None)
    ell(d, 58, 96, 12, 10, WHITE)
    poly(d, [(152, 100), (166, 50), (188, 52), (176, 108)], fur)
    ell(d, 184, 48, 22, 16, fur)
    poly(d, [(198, 50), (220, 58), (200, 64)], fur)
    for base, sign in ((176, -1), (188, 1)):  # 가지 뿔
        line(d, [(base, 34), (base + sign * 10, 4)], 6, INK)
        line(d, [(base + sign * 4, 22), (base + sign * 20, 16)], 5, INK)
        line(d, [(base + sign * 8, 12), (base + sign * 2, 0)], 4, INK)
    poly(d, [(168, 38), (160, 24), (174, 34)], fur, INK, 4)
    eye(d, 190, 44, 4)


def snail(d, s, f):
    body = (196, 196, 204, 255)
    stretch = (0, 8, -4)[f]
    poly(d, [(36, FOOT - 6), (206 + stretch, FOOT - 6), (220 + stretch, FOOT - 30), (190 + stretch, FOOT - 40), (60, FOOT - 24)], body)
    for x, y in ((206, 116), (218, 122)):
        line(d, [(200 + stretch, 150), (x + stretch, y)], 5, INK)
        ell(d, x + stretch, y, 6, 6, INK, None)
    shell = (190, 160, 232, 255)
    ell(d, 110, 116, 56, 52, shell)
    pts = []
    for i in range(60):
        t = i / 59; a = t * math.pi * 3.6; r = 6 + t * 40
        pts.append((110 + math.cos(a) * r, 118 + math.sin(a) * r * .92))
    line(d, pts, 5, (120, 90, 170, 255))
    for x, h in ((84, 34), (110, 44), (136, 30)):  # 수정 가시
        poly(d, [(x - 10, 74), (x - 4, 74 - h), (x + 4, 74 - h - 4), (x + 10, 74)], (200, 236, 250, 255), INK, 4)


for name, fn in (("pig", pig), ("rabbit", rabbit), ("pheasant", pheasant), ("goat", goat), ("lizard", lizard),
                 ("frog", frog), ("croc", croc), ("deer", deer), ("snail", snail)):
    for i, im in enumerate(critter(fn)):
        save(im, f"Creatures/{name}_{i}", (0.5, 1 - (FOOT + 2) / CH), 200)


# ═══ 부동산 업자(주방 캐릭터와 같은 틀) ══════════════════════════════════
SRC = "/home/claude/work/Assets/Hyunwoo/Bbang2_-_PlayerMorning_Idle.png"
KS = 4
def kc(w, h): return Image.new("RGBA", (w * KS, h * KS), (0, 0, 0, 0))
def kdown(img): return img.resize((img.width // KS, img.height // KS), Image.LANCZOS)
def KP(pts): return [(x * KS, y * KS) for x, y in pts]
def KB(x0, y0, x1, y1): return [x0 * KS, y0 * KS, x1 * KS, y1 * KS]
KOL = 8


def kell(d, cx, cy, rx, ry, fill=WHITE, outline=INK, w=KOL):
    d.ellipse(KB(cx - rx, cy - ry, cx + rx, cy + ry), fill=fill, outline=outline, width=int(w * KS) if outline else 0)


def kpoly(d, pts, fill=WHITE, outline=INK, w=KOL):
    d.polygon(KP(pts), fill=fill)
    if outline:
        pp = KP(pts)
        d.line(pp + [pp[0]], fill=outline, width=int(w * KS), joint="curve")
        for p in pp:
            r = w * KS / 2
            d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=outline)


def kline(d, pts, w=KOL, fill=INK):
    d.line(KP(pts), fill=fill, width=int(w * KS), joint="curve")
    for p in (KP(pts)[0], KP(pts)[-1]):
        r = w * KS / 2
        d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=fill)


sheet = Image.open(SRC).convert("RGBA")
frame = sheet.crop((0, 0, 440, 568))
PAD_TOP = 150
BW, BH = 440, 568 + PAD_TOP
FEET_X, FEET_Y = 211, 556 + PAD_TOP


def realtor():
    o = PAD_TOP
    back = kc(BW, BH); db = ImageDraw.Draw(back)
    # 옆구리에 낀 둘둘 만 도면
    kpoly(db, [(10, o + 300), (60, o + 280), (120, o + 420), (70, o + 440)], PAPER)
    kell(db, 36, o + 290, 26, 14, WHITE)
    for t in (.35, .6):
        kline(db, [(10 + 50 * t + 22, o + 300 + 140 * t - 8), (10 + 50 * t + 44, o + 300 + 140 * t - 16)], 4, MID)
    out = Image.new("RGBA", (BW, BH), (0, 0, 0, 0))
    out.alpha_composite(kdown(back))
    out.alpha_composite(frame, (0, PAD_TOP))
    over = kc(BW, BH); d = ImageDraw.Draw(over)
    # 중절모(검은 머리와 떼어 내는 흰 테)
    kell(d, 186, o + 30, 150, 30, DARK, WHITE, 7)
    kpoly(d, [(112, o + 30), (262, o + 30), (250, o - 60), (186, o - 76), (124, o - 60)], DARK, WHITE, 7)
    kline(d, [(150, o - 58), (186, o - 42), (222, o - 58)], 6, INK)
    d.rectangle(KB(116, o + 2, 258, o + 20), fill=PAPER)
    kline(d, [(116, o + 2), (258, o + 2)], 4, INK)
    kline(d, [(116, o + 20), (258, o + 20)], 4, INK)
    # 네모 안경
    ex, ey = 205, o + 138
    d.rounded_rectangle(KB(ex - 66, ey - 52, ex + 66, ey + 52), radius=18 * KS, outline=WHITE, width=12 * KS)
    d.rounded_rectangle(KB(ex - 72, ey - 58, ex + 72, ey + 58), radius=22 * KS, outline=INK, width=4 * KS)
    kline(d, [(ex - 66, ey - 10), (70, ey - 26)], 10, WHITE)
    # 넥타이
    kpoly(d, [(176, o + 232), (216, o + 232), (206, o + 252), (186, o + 252)], DARK, INK, 5)
    kpoly(d, [(186, o + 250), (206, o + 250), (222, o + 356), (196, o + 384), (170, o + 356)], DARK, INK, 5)
    for y in (280, 316, 350):
        kline(d, [(184, o + y), (212, o + y - 14)], 4, GRAY)
    out.alpha_composite(kdown(over))
    return out


save(realtor(), "Characters/realtor", (FEET_X / BW, 1 - FEET_Y / BH), 640)


# ═══ 바깥 지역 장식(32ppu 픽셀, 먹선 없이 같은 색 어두운 가장자리) ═══════════
class Px:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.img)
    def rect(self, x0, y0, x1, y1, c): self.d.rectangle([x0, y0, x1, y1], fill=c + (255,))
    def poly(self, pts, c): self.d.polygon(pts, fill=c + (255,))
    def ell(self, cx, cy, rx, ry, c): self.d.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=c + (255,))
    def line(self, pts, c, w=1): self.d.line(pts, fill=c + (255,), width=w)
    def dot(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h: self.img.putpixel((int(x), int(y)), c + (255,))
    def finish(self, edge=.62, rim=1.12):
        src = self.img.copy(); px = src.load(); out = self.img.load()
        for y in range(self.h):
            for x in range(self.w):
                r, g, b, a = px[x, y]
                if a == 0: continue
                def clear(xx, yy): return xx < 0 or yy < 0 or xx >= self.w or yy >= self.h or px[xx, yy][3] == 0
                if clear(x - 1, y) or clear(x + 1, y) or clear(x, y + 1):
                    out[x, y] = (int(r * edge), int(g * edge), int(b * edge), a)
                elif clear(x, y - 1):
                    out[x, y] = (min(255, int(r * rim)), min(255, int(g * rim)), min(255, int(b * rim)), a)
        return self.img


BARK = [(66, 38, 28), (92, 54, 36), (118, 70, 44), (146, 92, 56)]
PALM = [(88, 66, 40), (122, 92, 56), (156, 120, 74), (184, 150, 96)]
LEAF = [(30, 64, 36), (42, 90, 46), (60, 118, 56), (88, 148, 70), (124, 178, 90)]
JUNGLE = [(20, 52, 38), (28, 74, 50), (40, 98, 62), (62, 126, 76)]
PINE = [(28, 58, 50), (40, 80, 64), (54, 102, 78)]
SNOW = [(196, 212, 226), (224, 234, 242), (246, 250, 252)]
ASH = [(40, 38, 38), (62, 58, 56), (86, 82, 78), (116, 110, 104)]
EMBER = [(210, 90, 40), (250, 160, 60), (255, 220, 120)]
CRY = [(96, 70, 150), (138, 104, 200), (178, 150, 232), (216, 200, 250), (246, 240, 255)]
ICE = [(120, 160, 196), (160, 200, 226), (200, 228, 244), (236, 248, 255)]
BAS = [(34, 34, 40), (52, 52, 60), (74, 74, 84), (100, 100, 110)]
rnd = random.Random(77)


def palm():
    p = Px(64, 90)
    pts = []
    for i in range(24):
        t = i / 23
        x = 30 + math.sin(t * 1.6) * 7 - t * 2
        y = 88 - t * 60
        pts.append((x, y))
    for i, (x, y) in enumerate(pts):
        c = PALM[1] if i % 3 else PALM[0]
        p.rect(x - 3, y - 2, x + 2, y + 1, c)
        p.dot(x + 1, y, PALM[3])
    tx, ty = pts[-1]
    for ang, ln in ((-165, 28), (-130, 24), (-55, 24), (-15, 28), (-95, 18), (165, 24), (15, 25), (-75, 20), (-110, 20)):
        a = math.radians(ang)
        for k in range(ln):
            t = k / ln
            x = tx + math.cos(a) * k
            y = ty + math.sin(a) * k + t * t * 14
            wdt = 4.2 * (1 - t) + 1
            p.ell(x, y, wdt, wdt * .7, LEAF[2 if k % 4 else 1])
            if k % 3 == 0: p.dot(x, y - 1, LEAF[4])
    for dx in (-3, 0, 3):
        p.ell(tx + dx, ty + 3, 2.2, 2.2, BARK[1])
    return p.finish()


def jungle_tree():
    p = Px(64, 82)
    p.poly([(26, 80), (38, 80), (36, 44), (28, 44)], BARK[1])
    p.poly([(20, 80), (26, 72), (28, 80)], BARK[0]); p.poly([(44, 80), (38, 72), (36, 80)], BARK[0])
    p.line([(31, 78), (31, 48)], BARK[2])
    for cx, cy, r, c in ((18, 34, 16, 0), (46, 32, 17, 0), (32, 24, 20, 1), (22, 20, 13, 2), (42, 18, 14, 2), (32, 12, 11, 3)):
        p.ell(cx, cy, r, r * .8, JUNGLE[c])
    for i in range(40):
        x = rnd.randint(8, 56); y = rnd.randint(6, 44)
        if p.img.getpixel((x, y))[3]: p.dot(x, y, JUNGLE[3])
    for x in (14, 24, 40, 50):  # 늘어진 덩굴
        ln = rnd.randint(10, 20)
        p.line([(x, 42), (x + 1, 42 + ln)], LEAF[1])
        p.dot(x + 1, 42 + ln, LEAF[3])
    return p.finish()


def snow_pine():
    p = Px(44, 86)
    p.rect(20, 70, 24, 85, BARK[1])
    for i, (top, bot, half) in enumerate(((6, 30, 10), (20, 46, 14), (34, 60, 17), (48, 74, 20))):
        p.poly([(22, top), (22 + half, bot), (22 - half, bot)], PINE[1])
        p.poly([(22, top), (22 + half, bot), (24, bot)], PINE[0])
        for k in range(half * 2):
            x = 22 - half + k
            y = bot - 1 - (k % 3 == 0)
            p.dot(x, y, SNOW[2]); p.dot(x, y - 1, SNOW[1])
        p.poly([(22, top), (22 + half * .45, top + (bot - top) * .45), (22 - half * .45, top + (bot - top) * .45)], SNOW[1])
    p.dot(22, 5, SNOW[2])
    return p.finish()


def charred_tree():
    p = Px(40, 72)
    p.poly([(16, 71), (24, 71), (22, 30), (18, 30)], ASH[1])
    p.line([(20, 34), (8, 16), (4, 10)], ASH[1], 3)
    p.line([(20, 30), (30, 14), (34, 6)], ASH[1], 3)
    p.line([(12, 22), (16, 12)], ASH[0], 2)
    p.line([(28, 18), (22, 8)], ASH[0], 2)
    p.line([(21, 50), (32, 42)], ASH[0], 2)
    for x, y in ((19, 60), (21, 44), (8, 17), (31, 13), (18, 38)):
        p.dot(x, y, EMBER[1]); p.dot(x + 1, y, EMBER[0])
    return p.finish(edge=.8)


def crystal(w, h, spires, seed=1):
    p = Px(w, h)
    r = random.Random(seed)
    for cx, ht, half in spires:
        base = h - 2
        top = base - ht
        p.poly([(cx - half, base), (cx - half, top + half), (cx, top), (cx, base)], CRY[2])
        p.poly([(cx, base), (cx, top), (cx + half, top + half), (cx + half, base)], CRY[1])
        p.line([(cx - half + 1, base - 2), (cx - half + 1, top + half + 1)], CRY[4])
        p.dot(cx, top + 1, CRY[4])
    for _ in range(3):
        x = r.randint(2, w - 3); y = r.randint(2, h // 2)
        if p.img.getpixel((x, y))[3]: p.dot(x, y, CRY[4])
    return p.finish(edge=.7, rim=1.2)


def ice_rock():
    p = Px(34, 24)
    p.ell(17, 14, 15, 9, ICE[1])
    p.ell(14, 11, 10, 6, ICE[2])
    p.ell(12, 9, 4, 2, ICE[3])
    p.line([(20, 8), (24, 16)], ICE[0])
    return p.finish(edge=.75)


def fern(seed):
    p = Px(28, 20)
    r = random.Random(seed)
    for ang in (-160, -135, -110, -90, -70, -45, -20):
        a = math.radians(ang + r.randint(-8, 8))
        x0, y0 = 14, 19
        for k in range(14):
            x = x0 + math.cos(a) * k; y = y0 + math.sin(a) * k + (k * k) * .035
            p.dot(x, y, LEAF[2]); p.dot(x, y + 1, LEAF[1])
            if k > 2 and k % 2 == 0:
                p.dot(x - 1, y - 1, LEAF[3]); p.dot(x + 1, y - 1, LEAF[3]); p.dot(x - 2, y, LEAF[2]); p.dot(x + 2, y, LEAF[2])
    return p.finish(edge=.8)


def vent():
    p = Px(28, 14)
    p.ell(14, 8, 13, 5, ASH[2])
    p.ell(14, 7, 9, 3, ASH[0])
    p.ell(14, 7, 5, 1.5, EMBER[0])
    p.dot(13, 7, EMBER[2]); p.dot(15, 7, EMBER[1])
    return p.finish(edge=.8)


def basalt_rock():
    p = Px(32, 28)
    for cx, top in ((9, 10), (16, 5), (23, 12)):
        p.rect(cx - 4, top, cx + 3, 26, BAS[1])
        p.rect(cx - 4, top, cx - 2, 26, BAS[2])
        p.poly([(cx - 4, top), (cx, top - 2), (cx + 3, top), (cx, top + 2)], BAS[3])
    return p.finish(edge=.7)


def tuft(colors, seed):
    p = Px(14, 10)
    r = random.Random(seed)
    for k in range(6):
        x = 2 + k * 2; h = r.randint(4, 8)
        p.line([(x, 9), (x + r.randint(-1, 1), 9 - h)], colors[k % len(colors)])
    return p.finish(edge=.85)


def snow_tuft():
    p = Px(16, 10)
    for cx, cy, rr in ((5, 7, 3), (10, 6, 4), (13, 8, 2)):
        p.ell(cx, cy, rr, rr * .7, SNOW[1])
        p.dot(cx - 1, cy - 1, SNOW[2])
    return p.finish(edge=.85)


W = "World/"
save(palm(), W + "palm", (30 / 64, 1 / 90), 32, True)
save(jungle_tree(), W + "jungle_tree", (.5, 1 / 82), 32, True)
save(snow_pine(), W + "snow_pine", (.5, 1 / 86), 32, True)
save(charred_tree(), W + "charred_tree", (.5, 1 / 72), 32, True)
save(crystal(44, 58, ((12, 30, 6), (24, 50, 8), (34, 26, 6)), 1), W + "crystal_big", (.5, 1 / 58), 32, True)
save(crystal(26, 76, ((13, 70, 9),), 2), W + "crystal_tall", (.5, 1 / 76), 32, True)
save(crystal(22, 20, ((7, 12, 4), (14, 17, 5)), 3), W + "crystal_small", (.5, 1 / 20), 32, True)
save(ice_rock(), W + "ice_rock", (.5, 2 / 24), 32, True)
save(fern(1), W + "fern", (.5, 1 / 20), 32, True)
save(fern(5), W + "fern2", (.5, 1 / 20), 32, True)
save(vent(), W + "vent", (.5, 3 / 14), 32, True)
save(basalt_rock(), W + "basalt_rock", (.5, 2 / 28), 32, True)
save(tuft(ASH[1:], 3), W + "tuft_ash", (.5, 1 / 10), 32, True)
save(snow_tuft(), W + "tuft_snow", (.5, 1 / 10), 32, True)

for folder in ("Characters", "Creatures", "World"):
    metautil.folder_meta(os.path.join(ROOT, folder))

# 미리보기
prev = Image.new("RGBA", (1400, 900), (150, 160, 150, 255))
x = y = 10; rowh = 0
for pth in made:
    im = Image.open(pth).convert("RGBA")
    k = 3 if im.width < 80 else (0.35 if im.width > 300 else 1)
    im = im.resize((max(1, int(im.width * k)), max(1, int(im.height * k))), Image.NEAREST if k >= 1 else Image.LANCZOS)
    if x + im.width > 1390: x = 10; y += rowh + 10; rowh = 0
    prev.alpha_composite(im, (x, y)); x += im.width + 10; rowh = max(rowh, im.height)
prev.convert("RGB").save("/tmp/claude-0/-home-claude/fd22fc7a-f823-51fc-b18c-21cbd3bcdafb/scratchpad/art7_preview.png")
prev.convert("L").convert("RGB").save("/tmp/claude-0/-home-claude/fd22fc7a-f823-51fc-b18c-21cbd3bcdafb/scratchpad/art7_preview_gray.png")
open("/home/claude/work/ClaudeTools/art7_files.txt", "w").write("\n".join(os.path.relpath(p, "/home/claude/work") for p in made))
print(len(made), "sprites")


# ═══ 낮 식당 건물(회색 상자 대신 먹선 2D 건물) ═══════════════════════════
def restaurant():
    W_, H_ = 440, 540
    im = canvas(W_, H_); d = ImageDraw.Draw(im)
    L, Bt, R = (20, 420), (220, 520), (420, 420)
    HW = 200  # 벽 높이

    def lw(t, h):  # 왼쪽 벽 위의 점
        return (L[0] + t * 200, L[1] + t * 100 - h)

    def rw(t, h):  # 오른쪽 벽 위의 점
        return (Bt[0] + t * 200, Bt[1] - t * 100 - h)

    # 바닥 그림자 · 디딤돌
    poly(d, [(L[0] - 10, L[1] + 4), (Bt[0], Bt[1] + 14), (R[0] + 10, R[1] + 4), (Bt[0], L[1] - 86)], (150, 146, 140, 120), None)
    # 벽
    poly(d, [lw(0, 0), lw(1, 0), lw(1, HW), lw(0, HW)], PAPER)
    poly(d, [rw(0, 0), rw(1, 0), rw(1, HW), rw(0, HW)], WHITE)
    for k in range(1, 7):  # 판자 줄
        h = k * HW / 7
        line(d, [lw(0.02, h), lw(0.98, h)], 3, GRAY)
        line(d, [rw(0.02, h), rw(0.98, h)], 3, GRAY)
    # 주춧돌
    poly(d, [lw(0, 0), lw(1, 0), lw(1, 22), lw(0, 22)], GRAY)
    poly(d, [rw(0, 0), rw(1, 0), rw(1, 22), rw(0, 22)], (200, 196, 190, 255))
    # 문(왼쪽 벽, 모서리 가까이)
    poly(d, [lw(.56, 18), lw(.86, 18), lw(.86, 142), lw(.56, 142)], DARK)
    poly(d, [lw(.6, 30), lw(.82, 30), lw(.82, 128), lw(.6, 128)], MID, INK, 4)
    ell(d, *lw(.79, 76), 5, 5, PAPER, INK, 3)
    # 문 위 작은 차양
    poly(d, [lw(.52, 150), lw(.9, 150), (lw(.9, 150)[0] + 14, lw(.9, 150)[1] + 18), (lw(.52, 150)[0] + 14, lw(.52, 150)[1] + 18)], GRAY)
    # 왼쪽 창
    poly(d, [lw(.12, 70), lw(.4, 70), lw(.4, 150), lw(.12, 150)], (246, 226, 170, 255))
    line(d, [lw(.26, 70), lw(.26, 150)], 5, INK)
    line(d, [lw(.12, 110), lw(.4, 110)], 5, INK)
    # 오른쪽 큰 창 + 줄무늬 차양
    poly(d, [rw(.18, 56), rw(.82, 56), rw(.82, 146), rw(.18, 146)], (246, 226, 170, 255))
    for t in (.39, .61):
        line(d, [rw(t, 56), rw(t, 146)], 5, INK)
    for i in range(6):
        t0, t1 = .12 + i * .13, .12 + (i + 1) * .13
        top0, top1 = rw(t0, 176), rw(t1, 176)
        poly(d, [top0, top1, (top1[0] + 10, top1[1] + 30), (top0[0] + 10, top0[1] + 30)], DARK if i % 2 == 0 else WHITE, INK, 4)
    # 창턱 화분
    for t in (.28, .5, .72):
        x, y = rw(t, 50)
        poly(d, [(x - 12, y - 4), (x + 12, y - 16), (x + 10, y + 2), (x - 10, y + 12)], MID, INK, 3)
        ell(d, x, y - 18, 11, 9, (170, 190, 150, 255), INK, 3)
    # 지붕(모임지붕)
    apex = (220, 60)
    eL, eF, eR, eB = (-4, 214), (220, 334), (444, 214), (220, 96)
    poly(d, [eL, eF, apex], DARK)
    poly(d, [eF, eR, apex], MID)
    for k in range(1, 6):  # 기와 줄
        t = k / 6
        a = (eL[0] + (apex[0] - eL[0]) * t, eL[1] + (apex[1] - eL[1]) * t)
        b = (eF[0] + (apex[0] - eF[0]) * t, eF[1] + (apex[1] - eF[1]) * t)
        c = (eR[0] + (apex[0] - eR[0]) * t, eR[1] + (apex[1] - eR[1]) * t)
        line(d, [a, b], 3, INK)
        line(d, [b, c], 3, (60, 58, 56, 255))
    line(d, [eF, apex], 6, INK)
    # 굴뚝
    poly(d, [(300, 70), (330, 84), (330, 150), (300, 136)], PAPER)
    poly(d, [(330, 84), (350, 74), (350, 140), (330, 150)], GRAY)
    poly(d, [(296, 64), (330, 80), (354, 68), (320, 54)], WHITE)
    # 매단 간판(빵 그림)
    x0, y0 = rw(.74, 196)
    line(d, [(x0, y0), (x0 + 34, y0 - 17)], 6, INK)
    line(d, [(x0 + 24, y0 - 12), (x0 + 24, y0 + 10)], 3, INK)
    ell(d, x0 + 24, y0 + 36, 28, 24, WHITE)
    ell(d, x0 + 24, y0 + 38, 17, 11, (214, 170, 110, 255), INK, 4)
    for dx in (-7, 0, 7):
        line(d, [(x0 + 24 + dx - 3, y0 + 33), (x0 + 24 + dx + 3, y0 + 43)], 3, INK)
    return down(im)


save(restaurant(), "World/restaurant", (0.5, 20 / 540), 400)
print("restaurant ok")
