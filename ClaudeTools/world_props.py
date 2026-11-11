# Pixel-art props for the day forest, drawn in the Forest Isometric Pack style (32 ppu, no black outline,
# darker same-hue edges, 3-4 tone clusters). Output: /home/claude/work/Assets/Bbang/Art/World/props/*.png (+ .meta)
import os, math, hashlib, json, random, re
from PIL import Image, ImageDraw

OUT = "/home/claude/work/Assets/Bbang/Art/World/Props"
os.makedirs(OUT, exist_ok=True)
metas = {}

WOOD = [(72, 44, 30), (98, 62, 38), (128, 84, 50), (160, 110, 66), (190, 140, 88)]
BARK = [(66, 38, 28), (92, 54, 36), (118, 70, 44), (146, 92, 56)]
STRAW = [(130, 98, 40), (166, 128, 52), (200, 162, 72), (228, 196, 104), (244, 222, 140)]
STONE = [(70, 70, 76), (98, 98, 104), (128, 128, 132), (160, 160, 160), (196, 194, 188)]
CLOTH = [(128, 118, 100), (164, 152, 128), (200, 190, 164), (226, 218, 196), (244, 240, 226)]
LEAF = [(34, 70, 34), (48, 96, 42), (70, 126, 54), (100, 158, 70), (138, 186, 92)]
RED = [(110, 34, 30), (158, 48, 40), (196, 72, 56), (226, 110, 88)]
IRON = [(40, 40, 46), (62, 62, 70), (90, 90, 98)]
FLAME = [(210, 110, 40), (240, 170, 60), (255, 226, 130)]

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
    def get(self, x, y): return self.img.getpixel((x, y))
    def finish(self, edge=.62, rim=1.12):
        """바깥 테두리 픽셀은 같은 색을 어둡게, 위쪽이 비어 있는 픽셀은 살짝 밝게(부드러운 윤곽)."""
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

def save(img, name, pivot_px, ppu=32.0):
    img.save(os.path.join(OUT, name + ".png"))
    w, h = img.size
    metas[name] = dict(guid=hashlib.md5(("bbang-world-prop/" + name).encode()).hexdigest(),
                       pivot=(pivot_px[0] / w, 1 - pivot_px[1] / h), ppu=ppu, size=img.size)

rnd = random.Random(7)

# ── 그루터기 ──────────────────────────────────────────────────────
def stump():
    p = Px(22, 18)
    # 옆면(원통) 좌→우 명암
    for x in range(3, 19):
        t = (x - 3) / 15
        c = BARK[1] if t < .2 else BARK[2] if t < .55 else BARK[3] if t < .8 else BARK[2]
        p.rect(x, 7, x, 15, c)
    for x in (5, 9, 13, 16): p.line([(x, 9), (x, 14)], BARK[0])
    p.ell(11, 16, 9, 2, BARK[1])
    # 뿌리
    p.poly([(2, 16), (5, 13), (6, 17)], BARK[1]); p.poly([(19, 16), (16, 13), (15, 17)], BARK[2])
    # 윗면 나이테
    p.ell(11, 7, 8, 3, WOOD[3]); p.ell(11, 7, 6, 2, WOOD[4]); p.ell(11, 7, 3, 1, WOOD[3]); p.dot(11, 7, WOOD[2])
    # 풀
    for x in (1, 3, 18, 20): p.line([(x, 17), (x + (1 if x < 10 else -1), 14)], LEAF[2])
    return p.finish()
save(stump(), "stump", (11, 16))

# ── 쓰러진 통나무(↗ 방향) ───────────────────────────────────────────
def log():
    p = Px(46, 26)
    for i in range(0, 34):
        x0, y0 = 6 + i, 18 - i * .45
        for k in range(-4, 5):
            t = (k + 4) / 8
            c = BARK[3] if t < .25 else BARK[2] if t < .6 else BARK[1] if t < .85 else BARK[0]
            p.dot(x0, y0 + k, c)
    for i in range(3, 32, 5): p.line([(6 + i, 16 - i * .45), (7 + i, 20 - i * .45)], BARK[0])
    # 앞쪽 자른 면
    p.ell(7, 18, 3, 5, WOOD[3]); p.ell(7, 18, 2, 3, WOOD[4]); p.dot(7, 18, WOOD[2])
    # 이끼 · 버섯
    for i in (12, 13, 14, 22, 23): p.dot(6 + i, 13 - i * .45, LEAF[3]); p.dot(6 + i, 14 - i * .45, LEAF[2])
    p.ell(30, 6, 2, 1, RED[2]); p.dot(30, 8, CLOTH[3]); p.ell(34, 5, 1, 1, RED[2])
    return p.finish()
save(log(), "log", (22, 21))

# ── 나무 울타리(↗ 한 칸) ──────────────────────────────────────────
def fence():
    # 1:1 마름모 칸의 변(45°)을 따라 서는 울타리
    p = Px(36, 44)
    posts = [(4, 42), (18, 28), (32, 14)]
    for dy, c in ((-10, WOOD[3]), (-5, WOOD[2])):
        p.line([(posts[0][0], posts[0][1] + dy), (posts[2][0], posts[2][1] + dy)], c, 2)
    for x, y in posts:
        p.rect(x - 1, y - 14, x + 1, y, WOOD[2]); p.rect(x - 1, y - 14, x - 1, y, WOOD[3]); p.rect(x + 1, y - 13, x + 1, y, WOOD[1])
        p.dot(x, y - 15, WOOD[4])
    for x, y in posts: p.line([(x - 2, y + 1), (x + 2, y)], LEAF[2])
    return p.finish(edge=.7)
save(fence(), "fence", (18, 28))

# ── 건초더미 ──────────────────────────────────────────────────────
def haystack():
    p = Px(32, 28)
    p.ell(16, 18, 14, 9, STRAW[1]); p.ell(15, 15, 12, 9, STRAW[2]); p.ell(14, 11, 9, 7, STRAW[3]); p.ell(13, 8, 5, 4, STRAW[4])
    for _ in range(60):
        x, y = rnd.randint(4, 28), rnd.randint(4, 25)
        if p.get(x, y)[3] and rnd.random() < .7: p.line([(x, y), (x + rnd.choice((-1, 1)), y - 2)], rnd.choice(STRAW[0:3]))
    p.line([(3, 22), (29, 20)], WOOD[1], 1)
    return p.finish()
save(haystack(), "haystack", (16, 26))

# ── 손수레 ────────────────────────────────────────────────────────
def cart():
    p = Px(44, 34)
    # 짐칸(아이소 상자)
    p.poly([(6, 12), (28, 4), (40, 10), (18, 18)], WOOD[4])          # 윗면(안쪽)
    p.poly([(8, 13), (27, 6), (37, 10), (18, 17)], WOOD[1])          # 안쪽 바닥
    p.poly([(6, 12), (18, 18), (18, 27), (6, 21)], WOOD[2])           # 앞면
    p.poly([(18, 18), (40, 10), (40, 19), (18, 27)], WOOD[3])         # 옆면
    for x in (10, 14): p.line([(x, 15), (x, 23)], WOOD[1])
    for i in (24, 30, 35): p.line([(i, 16 - (i - 18) * .36), (i, 25 - (i - 18) * .36)], WOOD[2])
    # 짐(건초)
    p.ell(24, 8, 9, 4, STRAW[2]); p.ell(22, 6, 6, 3, STRAW[3])
    # 바퀴
    p.ell(29, 24, 6, 7, WOOD[1]); p.ell(29, 24, 4, 5, WOOD[3]); p.ell(29, 24, 1, 1, IRON[1])
    for a in range(0, 360, 60):
        r = math.radians(a); p.line([(29, 24), (29 + math.cos(r) * 4, 24 + math.sin(r) * 5)], WOOD[1])
    # 손잡이
    p.line([(6, 20), (1, 27)], WOOD[2], 2)
    return p.finish()
save(cart(), "cart", (22, 30))

# ── 벤치 ──────────────────────────────────────────────────────────
def bench():
    p = Px(34, 24)
    p.poly([(2, 14), (22, 5), (31, 9), (11, 18)], WOOD[3]); p.poly([(2, 14), (11, 18), (11, 20), (2, 16)], WOOD[1])
    p.poly([(11, 18), (31, 9), (31, 11), (11, 20)], WOOD[2])
    for i in range(1, 4): p.line([(2 + i * 5, 14 - i * 2.2 + 1), (11 + i * 5, 18 - i * 2.2 + 1)], WOOD[2])
    # 등받이
    p.poly([(12, 11), (31, 2), (31, 5), (12, 14)], WOOD[3]); p.line([(12, 14), (31, 5)], WOOD[1])
    for x, y in ((4, 16), (12, 20), (29, 12)): p.rect(x, y, x + 1, y + 4, WOOD[0])
    p.rect(30, 2, 31, 12, WOOD[1])
    return p.finish()
save(bench(), "bench", (16, 22))

# ── 버섯 무리 ─────────────────────────────────────────────────────
def mushrooms():
    p = Px(18, 14)
    for cx, cy, r in ((5, 8, 3), (11, 6, 4), (14, 10, 2)):
        p.rect(cx - 1, cy, cx, cy + (13 - cy), CLOTH[3])
        p.ell(cx, cy, r, max(1, r - 1), RED[2]); p.dot(cx - 1, cy - 1, CLOTH[4]); p.dot(cx + 1, cy, CLOTH[4])
    for x in (2, 8, 16): p.line([(x, 13), (x, 11)], LEAF[2])
    return p.finish(edge=.75)
save(mushrooms(), "mushrooms", (9, 13))

# ── 들꽃 무리 ─────────────────────────────────────────────────────
def flowers(seed, name):
    p = Px(20, 14); r = random.Random(seed)
    colors = [(236, 214, 96), (232, 150, 170), (244, 244, 236), (170, 150, 220)]
    for _ in range(9):
        x, y = r.randint(2, 17), r.randint(4, 11)
        p.line([(x, 13), (x, y)], LEAF[2])
        if r.random() < .5: p.dot(x - 1, y + 3, LEAF[3])
        c = r.choice(colors); p.dot(x, y - 1, c); p.dot(x - 1, y, c); p.dot(x + 1, y, c); p.dot(x, y + 1, c); p.dot(x, y, (250, 230, 120))
    return p.finish(edge=.8, rim=1.0)
save(flowers(3, "flowers"), "flowers", (10, 13))
save(flowers(11, "flowers2"), "flowers2", (10, 13))

# ── 갈대 ──────────────────────────────────────────────────────────
def reeds():
    p = Px(18, 26); r = random.Random(5)
    for i in range(7):
        x = 3 + i * 2 + r.randint(-1, 1); top = r.randint(3, 10)
        p.line([(x, 25), (x + r.choice((-1, 0, 1)), top)], LEAF[1 + i % 3])
        if r.random() < .6: p.rect(x, top - 3, x + 1, top + 1, WOOD[2])
    return p.finish(edge=.8, rim=1.0)
save(reeds(), "reeds", (9, 25))

# ── 가로등(나무 기둥 + 등불) ───────────────────────────────────────
def lamppost():
    p = Px(16, 48)
    p.rect(7, 12, 8, 46, WOOD[2]); p.rect(7, 12, 7, 46, WOOD[3]); p.rect(5, 45, 10, 47, WOOD[1])
    p.line([(8, 12), (13, 12)], WOOD[2]); p.line([(12, 12), (12, 15)], IRON[1])
    p.rect(10, 16, 14, 23, IRON[1]); p.rect(11, 17, 13, 22, FLAME[2]); p.dot(12, 19, (255, 255, 220))
    p.poly([(9, 16), (12, 13), (15, 16)], IRON[0])
    return p.finish(edge=.75)
save(lamppost(), "lamppost", (8, 47))

# ── 이정표 ────────────────────────────────────────────────────────
def signpost():
    p = Px(30, 40)
    p.rect(14, 6, 16, 39, WOOD[2]); p.rect(14, 6, 14, 39, WOOD[3])
    p.poly([(3, 8), (22, 8), (26, 11), (22, 14), (3, 14)], WOOD[3]); p.line([(6, 11), (19, 11)], WOOD[1])
    p.poly([(27, 17), (9, 17), (5, 20), (9, 23), (27, 23)], WOOD[3]); p.line([(11, 20), (24, 20)], WOOD[1])
    for x in (13, 15, 17): p.line([(x, 39), (x - 1, 36)], LEAF[2])
    return p.finish(edge=.7)
save(signpost(), "signpost", (15, 39))

# ── 나무통 ────────────────────────────────────────────────────────
def barrel():
    p = Px(18, 22)
    for x in range(2, 16):
        t = (x - 2) / 13
        c = WOOD[2] if t < .15 else WOOD[3] if t < .5 else WOOD[2] if t < .8 else WOOD[1]
        bulge = int(round(math.sin(t * math.pi) * 1))
        p.rect(x, 4 - bulge, x, 19 + bulge, c)
    for y in (7, 16): p.line([(2, y), (15, y)], IRON[1])
    p.ell(9, 4, 7, 2, WOOD[4]); p.ell(9, 4, 5, 1, WOOD[3])
    return p.finish()
save(barrel(), "barrel", (9, 20))

# ── 나무 상자 ─────────────────────────────────────────────────────
def crate():
    p = Px(22, 22)
    p.poly([(1, 7), (11, 2), (21, 7), (11, 12)], WOOD[4])
    p.poly([(1, 7), (11, 12), (11, 21), (1, 16)], WOOD[2])
    p.poly([(11, 12), (21, 7), (21, 16), (11, 21)], WOOD[3])
    p.line([(1, 7), (11, 12)], WOOD[1]); p.line([(11, 12), (21, 7)], WOOD[1])
    p.line([(2, 9), (10, 19)], WOOD[1]); p.line([(12, 19), (20, 9)], WOOD[1])
    p.line([(6, 5), (16, 10)], WOOD[2])
    return p.finish()
save(crate(), "crate", (11, 20))

# ── 모닥불 ────────────────────────────────────────────────────────
def campfire():
    p = Px(26, 20)
    for a in range(0, 360, 40):
        r = math.radians(a); x, y = 13 + math.cos(r) * 10, 14 + math.sin(r) * 4
        p.ell(x, y, 2, 1, STONE[2 + (a // 40) % 2])
    p.line([(8, 15), (18, 11)], WOOD[1], 2); p.line([(8, 11), (18, 15)], WOOD[2], 2)
    p.poly([(10, 12), (13, 2), (16, 12)], FLAME[0]); p.poly([(11, 12), (13, 5), (15, 12)], FLAME[1]); p.poly([(12, 12), (13, 8), (14, 12)], FLAME[2])
    return p.finish(edge=.8, rim=1.0)
save(campfire(), "campfire", (13, 16))

# ── 우물(돌 테두리 + 지붕) ─────────────────────────────────────────
def well():
    p = Px(40, 46)
    # 지붕 기둥
    p.rect(8, 10, 9, 32, WOOD[2]); p.rect(30, 10, 31, 32, WOOD[1])
    p.line([(9, 18), (30, 18)], WOOD[2]); p.line([(19, 18), (19, 24)], IRON[1]); p.rect(17, 24, 21, 27, WOOD[3])
    # 지붕
    p.poly([(2, 12), (20, 2), (38, 12), (20, 14)], WOOD[3]); p.poly([(2, 12), (20, 14), (20, 16), (2, 14)], WOOD[1])
    p.poly([(20, 14), (38, 12), (38, 14), (20, 16)], WOOD[2])
    for i in range(4): p.line([(5 + i * 4, 11 - i * 2), (22 + i * 4, 12 - i * .2)], WOOD[2])
    # 돌 테두리(원통)
    p.ell(20, 33, 15, 5, STONE[1])
    for x in range(5, 36):
        t = (x - 5) / 30
        c = STONE[3] if t < .3 else STONE[2] if t < .7 else STONE[1]
        p.rect(x, 33, x, 42, c)
    p.ell(20, 42, 15, 3, STONE[1])
    for y in (36, 39):
        for x in range(6, 35, 5): p.line([(x, y), (x + 3, y)], STONE[0])
    p.ell(20, 33, 13, 4, STONE[4]); p.ell(20, 33, 11, 3, (30, 34, 44)); p.ell(18, 33, 4, 1, (60, 70, 90))
    return p.finish()
save(well(), "well", (20, 44))

# ── 천막 ──────────────────────────────────────────────────────────
def tent():
    p = Px(50, 38)
    p.poly([(4, 30), (22, 6), (30, 34)], CLOTH[3])                # 앞면
    p.poly([(22, 6), (46, 18), (48, 30), (30, 34)], CLOTH[2])     # 옆면
    p.poly([(12, 31), (21, 14), (26, 33)], (60, 54, 48))           # 입구
    p.line([(22, 6), (46, 18)], CLOTH[4]); p.line([(22, 6), (4, 30)], CLOTH[1])
    for i in range(1, 4): p.line([(22 + i * 6, 9 + i * 3), (30 + i * 5, 34 - i * 1)], CLOTH[1])
    p.line([(22, 6), (22, 2)], WOOD[1]); p.dot(22, 1, RED[2]); p.dot(23, 2, RED[2])
    p.line([(4, 30), (1, 34)], WOOD[1]); p.line([(48, 30), (49, 34)], WOOD[1])
    return p.finish()
save(tent(), "tent", (26, 35))

# ── 허수아비 ──────────────────────────────────────────────────────
def scarecrow():
    p = Px(30, 46)
    p.rect(14, 12, 15, 45, WOOD[2])
    p.line([(3, 20), (27, 20)], WOOD[2], 2)
    p.poly([(9, 18), (21, 18), (23, 32), (7, 32)], CLOTH[1]); p.poly([(10, 19), (20, 19), (21, 31), (9, 31)], (120, 96, 72))
    for x in (11, 15, 19): p.line([(x, 21), (x, 30)], (96, 76, 58))
    for x, dx in ((3, -2), (27, 2)):
        for k in range(3): p.line([(x, 20), (x + dx, 22 + k * 2)], STRAW[2])
    p.ell(15, 11, 5, 5, STRAW[3]); p.dot(13, 11, (40, 30, 24)); p.dot(17, 11, (40, 30, 24)); p.line([(13, 13), (17, 13)], (80, 56, 40))
    p.poly([(7, 7), (23, 7), (19, 1), (11, 1)], STRAW[1]); p.line([(6, 7), (24, 7)], STRAW[0], 2)
    for x in (12, 14, 16, 18): p.line([(x, 32), (x + 1, 35)], STRAW[2])
    return p.finish()
save(scarecrow(), "scarecrow", (15, 45))

# ── 장작 더미 ─────────────────────────────────────────────────────
def woodpile():
    p = Px(30, 20)
    for row, y in enumerate((15, 11, 7)):
        for i in range(4 - row):
            x = 6 + row * 3 + i * 6
            p.ell(x, y, 3, 3, BARK[1]); p.ell(x, y, 2, 2, WOOD[3]); p.dot(x, y, WOOD[2])
    return p.finish(edge=.75)
save(woodpile(), "woodpile", (15, 18))

json.dump(metas, open("/home/claude/tools/world_props.json", "w"), indent=1)

# .meta: 32ppu 점 필터(숲 팩과 같은 느낌)
SRC_META = "/mnt/user-data/uploads/BBangIn2nd - 복사본/Assets/NightTeam/08_Assets/Forest Isometric Pack Free/Tileset/Slice 1.png.meta"
tmpl = open(SRC_META).read()
def fix_single(s):
    # 템플릿은 32x32 한 칸짜리 스프라이트 시트라 크기가 다른 소품이 잘립니다. 통짜(Single) 스프라이트로 바꿉니다.
    s = s.replace("  spriteMode: 2", "  spriteMode: 1")
    s = re.sub(r"  internalIDToNameTable:\n(?:  - first:\n      \d+: -?\d+\n    second: .*\n)+", "  internalIDToNameTable: []\n", s)
    s = re.sub(r"    sprites:\n(?:    - .*\n|      .*\n)+", "    sprites: []\n", s)
    s = re.sub(r"    nameFileIdTable:\n(?:      .*\n)+", "    nameFileIdTable: {}\n", s)
    return s
def meta_for(g, pivot, ppu):
    s = re.sub(r"guid: [0-9a-f]{32}", "guid: " + g, tmpl, count=1)
    s = re.sub(r"  alignment: \d+", "  alignment: 9", s)
    s = re.sub(r"  spritePivot: \{x: [^}]*\}", "  spritePivot: {x: %.5f, y: %.5f}" % pivot, s)
    s = re.sub(r"  spritePixelsToUnits: [\d.]+", "  spritePixelsToUnits: %g" % ppu, s)
    s = re.sub(r"AssetOrigin:\n(  .*\n)+", "", s)
    return fix_single(s)
for name, m in metas.items():
    open(os.path.join(OUT, name + ".png.meta"), "w").write(meta_for(m["guid"], tuple(m["pivot"]), m["ppu"]))
fg = hashlib.md5(("bbang-folder/Bbang/Art/World/Props").encode()).hexdigest()
open(OUT + ".meta", "w").write("fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % fg)

# 미리보기
sheet_items = list(metas.keys())
sc = 4
imgs = [Image.open(os.path.join(OUT, n + ".png")) for n in sheet_items]
W = sum(i.width * sc + 12 for i in imgs); H = max(i.height for i in imgs) * sc
bg = Image.new("RGBA", (W, H), (96, 120, 72, 255)); x = 0
for i in imgs:
    big = i.resize((i.width * sc, i.height * sc), Image.NEAREST)
    bg.alpha_composite(big, (x, H - big.height)); x += big.width + 12
bg.save("/tmp/claude-0/-home-claude/90a66461-1bcf-509e-9b9b-0d4b18db8187/scratchpad/props.png")
print(len(metas), "props")
