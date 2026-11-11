# Day-world & tutorial art in the same bold-ink style as the kitchen art.
# Output: /home/claude/work/Assets/Bbang/Art/World/*.png (+ .meta with deterministic guids)
import os, math, hashlib, json, re
from PIL import Image, ImageDraw

SRC = "/mnt/user-data/uploads/BBangIn2nd - 복사본/Assets/Hyunwoo/Bbang2_-_PlayerMorning_Idle.png"
OUT = "/home/claude/work/Assets/Bbang/Art/World"
os.makedirs(OUT, exist_ok=True)
S = 4
INK = (18, 18, 18, 255)
WHITE = (250, 248, 244, 255)
PAPER = (232, 228, 220, 255)
GRAY = (178, 174, 168, 255)
MID = (128, 124, 118, 255)
DARK = (70, 68, 66, 255)
OL = 8
metas = {}

def guid(name): return hashlib.md5(("bbang-world-art/" + name).encode()).hexdigest()
def canvas(w, h): return Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
def down(img): return img.resize((img.width // S, img.height // S), Image.LANCZOS)
def P(pts): return [(x * S, y * S) for x, y in pts]
def B(x0, y0, x1, y1): return [x0 * S, y0 * S, x1 * S, y1 * S]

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

def rrect(d, x0, y0, x1, y1, r, fill=WHITE, outline=INK, w=OL):
    d.rounded_rectangle(B(x0, y0, x1, y1), radius=r * S, fill=fill, outline=outline, width=int(w * S) if outline else 0)

def save(img, name, pivot, ppu):
    img.save(os.path.join(OUT, name + ".png"))
    metas[name] = dict(guid=guid(name), pivot=pivot, ppu=ppu, size=img.size)

# ── 피퍼 타커(이웃 새 · 수첩을 든 안내인) ─────────────────────────────
sheet = Image.open(SRC).convert("RGBA")
frame = sheet.crop((0, 0, 440, 568))
PAD_TOP = 150
BW, BH = 440, 568 + PAD_TOP
FEET_X, FEET_Y = 211, 556 + PAD_TOP
BIRD_PPU = 640.0

def bird_with(draw_fn, behind=None):
    base = Image.new("RGBA", (BW, BH), (0, 0, 0, 0))
    if behind is not None:
        back = canvas(BW, BH)
        behind(ImageDraw.Draw(back), PAD_TOP)
        base.alpha_composite(down(back))
    base.alpha_composite(frame, (0, PAD_TOP))
    over = canvas(BW, BH)
    draw_fn(ImageDraw.Draw(over), PAD_TOP)
    base.alpha_composite(down(over))
    return base

def pepper(d, o):
    # 털모자(방울 · 골지 띠)
    d.pieslice(B(58, o - 96, 322, o + 118), 180, 360, fill=PAPER, outline=INK, width=OL * S)
    for k in range(7):
        x = 84 + k * 36
        line(d, [(x, o + 8), (190 + (x - 190) * .45, o - 88)], 4, GRAY)
    rrect(d, 54, o - 8, 326, o + 34, 12, WHITE)
    for x in range(72, 320, 18):
        line(d, [(x, o - 2), (x, o + 28)], 3, GRAY)
    ell(d, 190, o - 104, 30, 28, WHITE)
    for a in range(0, 360, 45):
        r = math.radians(a)
        line(d, [(190 + math.cos(r) * 8, o - 104 + math.sin(r) * 8), (190 + math.cos(r) * 22, o - 104 + math.sin(r) * 20)], 3, GRAY)
    # 반달 돋보기 안경(눈 아래쪽에 걸침)
    ex, ey = 206, o + 150
    d.chord(B(ex - 66, ey - 30, ex + 66, ey + 66), 0, 180, fill=None, outline=WHITE, width=12 * S)
    d.chord(B(ex - 72, ey - 36, ex + 72, ey + 72), 0, 180, fill=None, outline=INK, width=4 * S)
    line(d, [(ex - 66, ey + 16), (86, ey - 4)], 9, WHITE)
    # 길게 늘어진 줄무늬 목도리
    poly(d, [(84, o + 232), (300, o + 226), (304, o + 268), (88, o + 276)], WHITE)
    for x in range(104, 300, 30):
        line(d, [(x, o + 272), (x + 16, o + 230)], 8, DARK)
    poly(d, [(250, o + 256), (292, o + 262), (286, o + 420), (244, o + 412)], WHITE)
    for y in (300, 336, 372):
        line(d, [(252, o + y), (288, o + y + 6)], 7, DARK)
    for x in (254, 266, 278):
        line(d, [(x, o + 414), (x - 2, o + 438)], 4, INK)
    # 품에 안은 수첩
    poly(d, [(156, o + 332), (238, o + 316), (252, o + 410), (170, o + 426)], PAPER)
    poly(d, [(170, o + 340), (228, o + 328), (238, o + 398), (180, o + 410)], WHITE, INK, 4)
    for k in range(4):
        y = 350 + k * 14
        line(d, [(184, o + y + 6), (226, o + y - 2)], 3, GRAY)
    line(d, [(160, o + 336), (174, o + 424)], 6, DARK)

save(bird_with(pepper), "pepper", (FEET_X / BW, 1 - FEET_Y / BH), BIRD_PPU)

# ── 택시(식당 가는 숲 택시) ───────────────────────────────────────────
def taxi():
    w, h = 560, 400
    img = canvas(w, h); d = ImageDraw.Draw(img)
    gy = 340                                   # 바닥
    ell(d, 280, gy + 10, 240, 26, (0, 0, 0, 60), None)   # 그림자
    # 차체 아랫부분
    rrect(d, 40, 200, 520, gy - 18, 34, WHITE)
    # 옆줄 체커 무늬
    for k in range(14):
        x0 = 70 + k * 30
        if x0 + 30 > 500: break
        top = 262 if k % 2 == 0 else 280
        d.rectangle(B(x0, top, x0 + 30, top + 18), fill=INK)
    line(d, [(64, 262), (500, 262)], 4, INK)
    line(d, [(64, 298), (500, 298)], 4, INK)
    # 지붕 · 창문
    poly(d, [(140, 206), (190, 118), (380, 118), (450, 206)], WHITE)
    poly(d, [(170, 196), (206, 136), (282, 136), (282, 196)], (60, 60, 64, 255), INK, 6)
    poly(d, [(300, 196), (300, 136), (368, 136), (420, 196)], (60, 60, 64, 255), INK, 6)
    line(d, [(186, 172), (210, 146)], 5, (150, 150, 156, 255))
    line(d, [(316, 172), (336, 150)], 5, (150, 150, 156, 255))
    # 지붕 등
    rrect(d, 226, 70, 334, 116, 12, WHITE)
    for i, ch in enumerate("TAXI"):
        x = 240 + i * 22
        if ch == "T": line(d, [(x, 82), (x + 16, 82)], 5); line(d, [(x + 8, 82), (x + 8, 104)], 5)
        if ch == "A": line(d, [(x, 104), (x + 8, 82), (x + 16, 104)], 5); line(d, [(x + 4, 96), (x + 12, 96)], 4)
        if ch == "X": line(d, [(x, 82), (x + 16, 104)], 5); line(d, [(x + 16, 82), (x, 104)], 5)
        if ch == "I": line(d, [(x + 8, 82), (x + 8, 104)], 5)
    # 문 · 손잡이
    line(d, [(292, 204), (292, gy - 22)], 5, INK)
    line(d, [(230, 222), (258, 222)], 6, INK)
    line(d, [(326, 222), (354, 222)], 6, INK)
    # 전조등 · 범퍼
    ell(d, 500, 236, 16, 20, (255, 244, 196, 255), INK, 6)
    ell(d, 62, 238, 12, 16, (196, 64, 52, 255), INK, 6)
    rrect(d, 30, gy - 40, 110, gy - 18, 8, PAPER, INK, 6)
    rrect(d, 450, gy - 40, 532, gy - 18, 8, PAPER, INK, 6)
    # 바퀴
    for cx in (140, 420):
        ell(d, cx, gy - 12, 46, 46, INK)
        ell(d, cx, gy - 12, 24, 24, GRAY, INK, 5)
        ell(d, cx, gy - 12, 8, 8, INK, None)
    return down(img)

save(taxi(), "taxi", (.5, 1 - 350 / 400), 380.0)

# ── 정류장 표지판(둥근 판 + 기둥 + 작은 지붕 벤치) ──────────────────────
def stop_sign():
    w, h = 220, 420
    img = canvas(w, h); d = ImageDraw.Draw(img)
    ell(d, 110, 402, 60, 12, (0, 0, 0, 60), None)
    rrect(d, 100, 150, 120, 404, 6, DARK)
    ell(d, 110, 100, 78, 78, WHITE)
    ell(d, 110, 100, 60, 60, PAPER, INK, 5)
    # 자동차 그림
    rrect(d, 70, 96, 150, 124, 8, INK, None)
    poly(d, [(84, 98), (96, 78), (126, 78), (138, 98)], INK, None)
    ell(d, 86, 126, 9, 9, WHITE, INK, 3)
    ell(d, 134, 126, 9, 9, WHITE, INK, 3)
    rrect(d, 64, 190, 156, 228, 8, WHITE)
    line(d, [(80, 209), (140, 209)], 5, GRAY)
    return down(img)

save(stop_sign(), "taxi_sign", (.5, 1 - 404 / 420), 380.0)

json.dump(metas, open("/home/claude/tools/world_art.json", "w"), indent=1)

# metas (same importer template as the kitchen art)
SRCM = "/mnt/user-data/uploads/BBangIn2nd - 복사본/Assets/2D Restaurant Bundle/Sprite/Scene/"
tmpl = open(SRCM + "cooker.png.meta").read()
tmpl = re.sub(r"AssetOrigin:\n(  .*\n)+", "", tmpl)
def meta_for(g, pivot, ppu):
    s = tmpl.replace("guid: 314cb7ba8fd770946b0261915d580f00", "guid: " + g)
    s = s.replace("    enableMipMap: 0", "    enableMipMap: 1").replace("    filterMode: 0", "    filterMode: 1")
    s = s.replace("  alignment: 0", "  alignment: 9")
    s = s.replace("  spritePivot: {x: 0.5, y: 0.5}", "  spritePivot: {x: %.5f, y: %.5f}" % pivot)
    s = s.replace("  spritePixelsToUnits: 640", "  spritePixelsToUnits: %g" % ppu)
    return s
for name, m in metas.items():
    open(os.path.join(OUT, name + ".png.meta"), "w").write(meta_for(m["guid"], tuple(m["pivot"]), m["ppu"]))
fg = hashlib.md5(("bbang-folder/Bbang/Art/World").encode()).hexdigest()
open(OUT + ".meta", "w").write("fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % fg)
print({k: v["size"] for k, v in metas.items()})
