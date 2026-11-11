# Generates the night-kitchen art (bold ink outlines, white fills) used by BbangKitchen.
# Output: /home/claude/work/Assets/Bbang/Art/Kitchen/*.png (+ .meta with deterministic guids)
import os, math, hashlib, json
from PIL import Image, ImageDraw, ImageFilter

SRC = "/mnt/user-data/uploads/BBangIn2nd - 복사본/Assets/Hyunwoo/Bbang2_-_PlayerMorning_Idle.png"
OUT = "/tmp/claude-0/art"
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

