# Offline prototype of the night kitchen layout (mirrors BbangKitchenLayout.cs math).
from PIL import Image, ImageDraw, ImageFilter
import json, math
BUNDLE = "/mnt/user-data/uploads/BBangIn2nd - 복사본/Assets/2D Restaurant Bundle/Sprite/Scene/"
ART = "/home/claude/work/Assets/Bbang/Art/Kitchen/"
artmeta = json.load(open("/home/claude/tools/kitchen_art.json"))
HW, HH = 319 / 640, 183 / 640
W, D = 12, 10
PX = 120  # screen px per unit
cache = {}

def sprite(name):
    if name in cache: return cache[name]
    if name in artmeta:
        im = Image.open(ART + name + ".png").convert("RGBA")
        m = artmeta[name]; piv = m["pivot"]; ppu = m["ppu"]
    else:
        im = Image.open(BUNDLE + name + ".png").convert("RGBA")
        piv = (.5, .65) if name.startswith("tile") else (.5, .5); ppu = 640
    cache[name] = (im, piv, ppu)
    return cache[name]

def world(gx, gy):
    return ((gx - gy) * HW, (gx + gy) * HH)

# prop geometry: bottom vertex x px, right-face px (gx), left-face px (gy), counter top height px
PROPS = {
    "cooker": (316, 258, 316, 264), "counter1": (360, 315, 360, 255), "counter2": (642, 337, 642, 253),
    "Refrigerator": (312, 242, 312, 0), "sink": (294, 234, 294, 0), "table2": (325, 278, 325, 330),
    "stool": (221, 214, 221, 200), "cabinet": (179, 309, 179, 0), "table1": (657, 575, 657, 300),
}
items = []  # (layer, sortY, name, pos, flip, scale, tint)

def put(name, pos, layer, sort_y=None, flip=False, scale=1.0, tint=None):
    items.append((layer, pos[1] if sort_y is None else sort_y, name, pos, flip, scale, tint))

def prop(name, fx, fy, flip=False, layer=0, scale=1.0):
    """fx, fy = grid corner of the footprint's front (bottom) vertex."""
    im, piv, ppu = sprite(name)
    bx, rgx, lgy, top = PROPS[name]
    w, h = im.size
    if flip: bx = w - bx; rgx, lgy = lgy, rgx
    ex, ey = rgx / 319, lgy / 319
    bvx, bvy = world(fx, fy)
    pos = (bvx + (w / 2 - bx) / ppu * scale, bvy + h / 2 / ppu * scale)
    cx, cy = world(fx + ex / 2, fy + ey / 2)
    put(name, pos, layer, cy, flip, scale)
    return (cx, cy), ex, ey, top / ppu * scale

def against_right(name, cell_gy, span=1, flip=False):
    im, piv, ppu = sprite(name); bx, rgx, lgy, top = PROPS[name]
    if flip: rgx, lgy = lgy, rgx
    ex, ey = rgx / 319, lgy / 319
    return prop(name, W - .5 - ex, cell_gy - .5 + (span - ey) / 2, flip)

def against_left(name, cell_gx, span=1):
    # facing -gy: bundle appliances need flipX
    im, piv, ppu = sprite(name); bx, rgx, lgy, top = PROPS[name]
    flip = name != "cabinet"
    if flip: rgx, lgy = lgy, rgx
    ex, ey = rgx / 319, lgy / 319
    return prop(name, cell_gx - .5 + (span - ex) / 2, D - .5 - ey, flip)

def free(name, gx, gy, flip=False, scale=1.0):
    im, piv, ppu = sprite(name); bx, rgx, lgy, top = PROPS[name]
    if flip: rgx, lgy = lgy, rgx
    ex, ey = rgx / 319 * scale, lgy / 319 * scale
    return prop(name, gx - ex / 2, gy - ey / 2, flip, 0, scale)

def kitchen_cell(gx, gy): return gx >= 8 and gy >= 4

# floor
for gx in range(W):
    for gy in range(D):
        x, y = world(gx, gy)
        put("tile1" if kitchen_cell(gx, gy) else "tile2", (x, y + 8.35 / 640), -3)
# walls
WALL_H = 1194 / 640
for gx in range(W):
    x0, y0 = world(gx - .5, D - .5)  # left-bottom corner of segment
    im, piv, ppu = sprite("wall2")
    put("wall1" if gx >= 8 else "wall2", (x0 + 160 / 640, y0 - 182 / 640 + 1377 / 2 / 640), -2)
for gy in range(D):
    x0, y0 = world(W - .5, gy - .5)   # right-bottom corner (flipped: right end is low)
    put("wall1" if gy >= 4 else "wall2", (x0 - 160 / 640, y0 - 182 / 640 + 1377 / 2 / 640), -2, flip=True)

def on_left_wall(name, gx_from, height, w_px=None, flip=False):
    """Place a '/' wall decoration whose bottom-left corner sits on wall segment start gx_from at height."""
    im, piv, ppu = sprite(name)
    w, h = im.size
    x0, y0 = world(gx_from - .5, D - .5)
    if name in artmeta:  # pivot (0,0) bottom-left
        put(name, (x0, y0 + height), -1)
    else:
        put(name, (x0 + w / 2 / ppu, y0 + height + h / 2 / ppu), -1)

def on_right_wall(name, gy_from, height):
    im, piv, ppu = sprite(name)
    w, h = im.size
    x0, y0 = world(W - .5, gy_from - .5)  # low (right) end of the '\' segment
    if name in artmeta:
        put(name, (x0 - w / ppu, y0 + height), -1, flip=True)
    else:
        put(name, (x0 - w / 2 / ppu, y0 + height + h / 2 / ppu), -1, flip=True)

on_left_wall("door", 1, 0.0)
on_left_wall("window_night", 3, 0.05)
on_left_wall("menu1", 5, 0.55)
on_left_wall("window_night", 6, 0.05)
on_left_wall("hang1", 8, 0.75)
on_right_wall("hang2", 7, 0.72)
on_right_wall("menu2", 1, 0.5)
on_right_wall("garland", 0, 1.25)

# kitchen line (back-right wall, facing -gx)
against_right("Refrigerator", 9)
c2, _, _, top = against_right("counter2", 7, 2)
put("board", (c2[0], c2[1] + top), 0, c2[1] - .001)
stove, _, _, top = against_right("cooker", 6)
put("pan", (stove[0] - .05, stove[1] + top), 0, stove[1] - .001)
against_right("cooker", 5)
drink, _, _, top = against_right("counter1", 4)
put("pitcher", (drink[0], drink[1] + top), 0, drink[1] - .001)
# pass counters along back-left wall (facing -gy)
for gx in (8, 9, 10):
    c, _, _, top = against_left("counter1", gx)
    if gx == 9: put("plate", (c[0], c[1] + top), 0, c[1] - .001)
against_left("cabinet", 0)

# rug + tables
rx, ry = world(1.5, 1.5)
put("rug", (rx, ry), -2.5)
TABLES = [((2, 6), (2, 5)), ((5, 6), (5, 5)), ((2, 3), (1, 3)), ((5, 3), (4, 3)), ((9, 1), (8, 1))]
for (tg, sg) in TABLES:
    t, _, _, top = free("table2", *tg)
    put("lantern", (t[0], t[1] + top * .92), 0, t[1] - .001, scale=.9)
    free("stool", *sg)
    # second decorative stool on the other side
# chef + guests
def bird(name, gx, gy, flip=False, raise_=0):
    x, y = world(gx, gy)
    put(name, (x, y + raise_), 0, y, flip)
bird("chef", 10, 6)
bird("guest_tophat", 2, 5, True, .2)
bird("guest_glasses", 1, 3, False, .2)
bird("guest_flower", 4, 3, False, .2)
bird("guest_cap", 1, 8)

# render
minx, maxx, miny, maxy = -D * HW - .5, W * HW + .5, -.8, (W + D) * HH + 2.4
img = Image.new("RGBA", (int((maxx - minx) * PX), int((maxy - miny) * PX)), (22, 22, 24, 255))
def to_px(x, y): return ((x - minx) * PX, (maxy - y) * PX)
items.sort(key=lambda it: (it[0], -it[1]))
for layer, sy, name, pos, flip, scale, tint in items:
    im, piv, ppu = sprite(name)
    s = PX / ppu * scale
    im2 = im.resize((max(1, int(im.width * s)), max(1, int(im.height * s))), Image.LANCZOS)
    if flip: im2 = im2.transpose(Image.FLIP_LEFT_RIGHT)
    pvx = (1 - piv[0]) if flip else piv[0]
    px, py = to_px(*pos)
    ox = int(px - pvx * im2.width); oy = int(py - (1 - piv[1]) * im2.height)
    img.alpha_composite(im2, (max(0, ox), max(0, oy)), (max(0, -ox), max(0, -oy)))
img = img.convert("L").convert("RGB")
img.save("/tmp/claude-0/-home-claude/90a66461-1bcf-509e-9b9b-0d4b18db8187/scratchpad/kitchen_proto.png")
print(img.size)
