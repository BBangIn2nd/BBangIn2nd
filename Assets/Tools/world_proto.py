# 낮 숲 지도 생성 시안(파이썬). C# BbangWorldData와 같은 규칙으로 작은 지역을 만들고,
# 실제 타일 · 나무 · 소품 그림으로 아이소 렌더링해 모양을 확인합니다.
import math, random, sys
import numpy as np
from PIL import Image, ImageOps

BASE = "/mnt/user-data/uploads/BBangIn2nd - 복사본/Assets/NightTeam/08_Assets/Forest Isometric Pack Free/"
PROPS = "/home/claude/work/Assets/Bbang/Art/World/Props/"
OUT = "/tmp/claude-0/-home-claude/90a66461-1bcf-509e-9b9b-0d4b18db8187/scratchpad/"

SEED = int(sys.argv[1]) if len(sys.argv) > 1 else 1234
HALF = int(sys.argv[2]) if len(sys.argv) > 2 else 40
SIZE = HALF * 2
rng = random.Random(SEED)

# ── 노이즈(Perlin 비슷) ─────────────────────────────────────────────
def perlin_grid(seed):
    r = np.random.RandomState(seed)
    return r.rand(256, 256) * 2 * np.pi
_grids = {}
def perlin(x, y, salt):
    if salt not in _grids: _grids[salt] = perlin_grid(SEED * 31 + salt)
    g = _grids[salt]
    x0, y0 = np.floor(x).astype(int), np.floor(y).astype(int)
    fx, fy = x - x0, y - y0
    def grad(ix, iy, dx, dy):
        a = g[iy % 256, ix % 256]
        return np.cos(a) * dx + np.sin(a) * dy
    n00 = grad(x0, y0, fx, fy); n10 = grad(x0 + 1, y0, fx - 1, fy)
    n01 = grad(x0, y0 + 1, fx, fy - 1); n11 = grad(x0 + 1, y0 + 1, fx - 1, fy - 1)
    u = fx * fx * fx * (fx * (fx * 6 - 15) + 10); v = fy * fy * fy * (fy * (fy * 6 - 15) + 10)
    return (n00 * (1 - u) + n10 * u) * (1 - v) + (n01 * (1 - u) + n11 * u) * v
def noise(x, y, scale, salt, octaves=3):
    s, amp, norm, f = 0, 1, 0, scale
    for i in range(octaves):
        s = s + (perlin(x * f + 13.1 * salt, y * f + 7.7 * salt, salt * 10 + i) * .5 + .5) * amp
        norm += amp; amp *= .5; f *= 2.03
    return s / norm
def rand01(x, y, salt):
    h = (x * 73856093) ^ (y * 19349663) ^ (SEED * 83492791 + salt * 2654435761)
    h = (h ^ (h >> 13)) * 1274126177
    return ((h ^ (h >> 16)) & 0xFFFFFF) / float(0xFFFFFF)

ys, xs = np.mgrid[-HALF:HALF, -HALF:HALF]
dist = np.sqrt(xs * xs + ys * ys)
edges = HALF - np.maximum(np.abs(xs), np.abs(ys))
feature = noise(xs, ys, .028 * 3, 1)
moist = noise(xs, ys, .022 * 3, 2)
detail = noise(xs, ys, .09, 3, 2)
patch = noise(xs, ys, .11, 4, 2)

PLAZA, MEADOW, FLOWERS, ORCHARD, FARM, FARMPATH, FOREST, WATER, ROAD, BORDER = range(10)
wild = np.clip((dist - 8) / 20, 0, 1)
f2 = (feature - feature.min()) / (feature.max() - feature.min()) + np.clip((8 - edges) / 8, 0, 1) * .5 - (1 - wild) * .3
q = lambda a, p: np.quantile(a, p)
B = np.full((SIZE, SIZE), MEADOW)
waterT, forestT, farmF, farmM, orchT, flowT = q(moist, .9), q(f2, .7), q(f2, .22), q(moist, .6), q(moist, .72), q(detail, .86)
B[(detail > flowT)] = FLOWERS
B[(moist > orchT)] = ORCHARD
B[(f2 < farmF) & (moist < farmM) & (dist > 10)] = FARM
B[f2 > forestT] = FOREST
B[(moist > waterT) & (dist > 14)] = WATER
B[dist < 7.5] = PLAZA
B[edges < 3] = BORDER
# 다수결 다듬기
for _ in range(2):
    nb = B.copy()
    for y in range(1, SIZE - 1):
        for x in range(1, SIZE - 1):
            if B[y, x] in (BORDER, PLAZA): continue
            win = B[y - 1:y + 2, x - 1:x + 2].ravel()
            vals, cnt = np.unique(win[(win != BORDER) & (win != PLAZA)], return_counts=True)
            if len(vals) == 0: continue
            best = vals[np.argmax(cnt)]
            if (win == B[y, x]).sum() <= 3 and cnt.max() >= 5: nb[y, x] = best
    B = nb
for y in range(SIZE):
    for x in range(SIZE):
        if B[y, x] == FARM and ((xs[y, x] % 7) == 0 or (ys[y, x] % 6) == 0): B[y, x] = FARMPATH
# 길(가짜 랜드마크 몇 곳으로)
marks = [(rng.randint(-HALF + 8, HALF - 8), rng.randint(-HALF + 8, HALF - 8)) for _ in range(4)]
for (mx, my) in marks:
    steps = int(math.hypot(mx, my) * 1.5) + 1
    nx, ny = -my / max(1, math.hypot(mx, my)), mx / max(1, math.hypot(mx, my))
    for s in range(steps + 1):
        t = s / steps
        wob = (noise(np.array(t * 6.), np.array(mx * .37), 1., 7, 2) - .5) * 2 * min(6, math.hypot(mx, my) * .12) * math.sin(math.pi * t)
        px, py = round(mx * t + nx * wob), round(my * t + ny * wob)
        for ox, oy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
            X, Y = px + ox + HALF, py + oy + HALF
            if 0 <= X < SIZE and 0 <= Y < SIZE and B[Y, X] not in (BORDER, PLAZA): B[Y, X] = ROAD

# ── 바닥: 모서리(듀얼 그리드) 자동 타일 ────────────────────────────────
DIRTLIKE = {ROAD, FARMPATH, PLAZA, FARM}
dirt = np.isin(B, list(DIRTLIKE)).astype(int)
# 꼭짓점 (i, j)는 셀 (i-1,j-1),(i,j-1),(i-1,j),(i,j)이 공유합니다. 둘 이상이 흙이면 흙 꼭짓점.
pad = np.pad(dirt, 1, mode="edge")
vert = (pad[:-1, :-1] + pad[:-1, 1:] + pad[1:, :-1] + pad[1:, 1:]) >= 2   # shape (SIZE+1, SIZE+1) indexed [j][i]
# 셀 (x, y)의 꼭짓점: S=(x,y) E=(x+1,y) W=(x,y+1) N=(x+1,y+1)
TRANS = {  # 풀인 꼭짓점 집합 → 슬라이스
    frozenset("NESW"): None, frozenset(): None,
    frozenset("ES"): 4, frozenset("NW"): 5, frozenset("NE"): 16, frozenset("SW"): 17,
    frozenset("NES"): 26, frozenset("ESW"): 27, frozenset("NEW"): 29, frozenset("NSW"): 30,
    frozenset("E"): 6, frozenset("N"): 7, frozenset("S"): 14, frozenset("W"): 15,
    frozenset("EW"): 8, frozenset("NS"): 13,
}
def grass_slice(b, p, x, y):
    j = (rand01(x, y, 5) - .5) * .12   # 경계를 들쭉날쭉하게(디더)
    p = p + j
    if b == FOREST: return 18 if p > .64 else 21
    if b == FLOWERS: return 3 if p > .42 else 2
    if b == ORCHARD: return 2 if p > .6 else 1
    if b == BORDER: return 21 if p > .45 else 18
    return 19 if p > .72 else 2 if p > .56 else 1
GROUND = np.zeros((SIZE, SIZE), int)
for y in range(SIZE):
    for x in range(SIZE):
        b = B[y, x]
        if b == WATER: GROUND[y, x] = 74; continue
        if b == FARM: GROUND[y, x] = 34; continue
        corners = {"S": vert[y, x], "E": vert[y, x + 1], "W": vert[y + 1, x], "N": vert[y + 1, x + 1]}
        grass = frozenset(k for k, v in corners.items() if not v)
        if len(grass) == 4: GROUND[y, x] = grass_slice(b, patch[y, x], x, y)
        elif len(grass) == 0: GROUND[y, x] = 25 if patch[y, x] > .62 else 24
        else: GROUND[y, x] = TRANS[grass]

# ── 나무: 숲 밀도장 + 무리 · 가장자리 · 빈터 ────────────────────────────
from scipy.ndimage import uniform_filter
forestness = uniform_filter((B == FOREST).astype(float), size=7, mode="nearest")
grove = noise(xs, ys, .07, 12)
species = noise(xs, ys, .035, 13)
clearing = noise(xs, ys, .09, 14)
DECOR = {}   # (x, y) -> (kind, style, height)
trees = []
def near_tree(x, y, r):
    for (tx, ty) in trees:
        if (tx - x) ** 2 + (ty - y) ** 2 < r * r: return True
    return False
order = [(x, y) for y in range(SIZE) for x in range(SIZE)]
random.Random(SEED + 99).shuffle(order)
for (x, y) in order:
    b = B[y, x]
    if b in (WATER, ROAD, FARM, FARMPATH, PLAZA): continue
    f = forestness[y, x]
    if b == BORDER: density = .85
    elif b == FOREST:
        density = f * (.35 + .65 * grove[y, x])
        if clearing[y, x] > .72: density *= .15   # 숲속 빈터
    elif b in (MEADOW, FLOWERS):
        density = .5 if grove[y, x] > .8 else .0   # 들판의 외딴 나무 무리
    elif b == ORCHARD: density = 0
    else: density = 0
    if density <= 0.02 or rand01(x, y, 21) > density: continue
    min_d = 1.6 + (1 - min(1, density)) * 2.2
    if near_tree(x, y, min_d): continue
    s = species[y, x]
    kind = "pine" if s < .46 else "oak" if s > .56 else ("pine" if rand01(x, y, 22) < .5 else "oak")
    h = (2.0 + f * .6 + rand01(x, y, 23) * .5) * (.8 if f < .3 else 1)
    trees.append((x, y)); DECOR[(x, y)] = ("tree", kind, h)
# 과수원: 줄 맞춘 과일나무(조금씩 비뚤게)
for y in range(SIZE):
    for x in range(SIZE):
        if B[y, x] == ORCHARD and xs[y, x] % 4 == 1 and ys[y, x] % 4 == 1 and rand01(x, y, 24) < .9:
            DECOR[(x, y)] = ("tree", "fruit", 1.8 + rand01(x, y, 25) * .3); trees.append((x, y))
# 덤불 · 풀: 나무 밑 · 숲 가장자리 · 물가에 모여서
rocky = noise(xs, ys, .12, 15)
for y in range(SIZE):
    for x in range(SIZE):
        if (x, y) in DECOR or B[y, x] in (WATER, ROAD, PLAZA, FARM, FARMPATH): continue
        f = forestness[y, x]
        edge_ness = f * (1 - f) * 4
        near = near_tree(x, y, 1.6)
        p = .04 + edge_ness * .25 + (.3 if near else 0) + (detail[y, x] - .5) * .3
        if B[y, x] == FLOWERS: p = .08
        if rocky[y, x] > .8 and rand01(x, y, 30) < .35: DECOR[(x, y)] = ("rock", 0, .5 + rand01(x, y, 31) * .4); continue
        if rand01(x, y, 32) < p: DECOR[(x, y)] = ("tuft", 0, .35)
# 꽃: 꽃밭엔 무리로, 길가엔 드문드문
for y in range(SIZE):
    for x in range(SIZE):
        if (x, y) in DECOR: continue
        b = B[y, x]
        road_side = b in (MEADOW, FLOWERS) and any(0 <= y + oy < SIZE and 0 <= x + ox < SIZE and B[y + oy, x + ox] == ROAD for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
        if b == FLOWERS and detail[y, x] > .6 and rand01(x, y, 40) < .45: DECOR[(x, y)] = ("prop", "flowers" if rand01(x, y, 41) < .5 else "flowers2", 0)
        elif road_side and rand01(x, y, 42) < .12: DECOR[(x, y)] = ("prop", "flowers", 0)
# 물가 갈대 · 밭 울타리
for y in range(1, SIZE - 1):
    for x in range(1, SIZE - 1):
        if (x, y) in DECOR or B[y, x] in (WATER, ROAD, FARM, FARMPATH, PLAZA, BORDER): continue
        if any(B[y + oy, x + ox] == WATER for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1))) and rand01(x, y, 50) < .45:
            DECOR[(x, y)] = ("prop", "reeds", 0)
        elif B[y - 1, x] in (FARM, FARMPATH) and rand01(x, y, 51) < .8: DECOR[(x, y)] = ("fence", False, 0)   # 밭이 남동쪽(-y) → ↗
        elif B[y, x - 1] in (FARM, FARMPATH) and rand01(x, y, 52) < .8: DECOR[(x, y)] = ("fence", True, 0)    # 밭이 남서쪽(-x) → ↖

# ── 손으로 만든 조각(스탬프) ────────────────────────────────────────
STAMPS = {
    "rest": [(0, 0, "bench"), (1, 1, "lamppost"), (-1, 1, "flowers"), (1, -1, "flowers2"), (-1, -1, "stump")],
    "logging": [(0, 0, "log"), (2, 1, "stump"), (1, 2, "stump"), (-1, 1, "woodpile"), (2, -1, "barrel")],
    "farmyard": [(0, 0, "haystack"), (2, 0, "haystack"), (1, 2, "cart"), (-1, 1, "crate"), (3, 2, "barrel")],
    "fairy": [(0, 0, "stump")] + [(round(math.cos(a) * 2), round(math.sin(a) * 2), "mushrooms") for a in np.linspace(0, 2 * math.pi, 8, endpoint=False)],
}
def clear_area(cx, cy, r):
    for yy in range(cy - r, cy + r + 1):
        for xx in range(cx - r, cx + r + 1):
            DECOR.pop((xx, yy), None)
def try_stamp(name, accept, count):
    placed = 0
    for _ in range(400):
        if placed >= count: break
        x, y = rng.randint(5, SIZE - 6), rng.randint(5, SIZE - 6)
        if not accept(x, y): continue
        clear_area(x, y, 3)
        for dx, dy, prop in STAMPS[name]:
            if 0 <= x + dx < SIZE and 0 <= y + dy < SIZE and B[y + dy, x + dx] not in (WATER, ROAD):
                DECOR[(x + dx, y + dy)] = ("prop", prop, 0)
        placed += 1
def near_biome(x, y, b, r):
    return (B[max(0, y - r):y + r + 1, max(0, x - r):x + r + 1] == b).any()
try_stamp("rest", lambda x, y: B[y, x] in (MEADOW, FLOWERS) and near_biome(x, y, ROAD, 2) and not near_biome(x, y, WATER, 3), 2)
try_stamp("logging", lambda x, y: B[y, x] in (MEADOW, FOREST) and .25 < forestness[y, x] < .6, 2)
try_stamp("farmyard", lambda x, y: B[y, x] == MEADOW and near_biome(x, y, FARM, 3) and not near_biome(x, y, ROAD, 1), 2)
try_stamp("fairy", lambda x, y: B[y, x] == FOREST and clearing[y, x] > .72, 2)

# ── 렌더 ────────────────────────────────────────────────────────────
tiles = {}
def tile(i):
    if i not in tiles: tiles[i] = Image.open(BASE + f"Tileset/Slice {i}.png").convert("RGBA")
    return tiles[i]
tree_img = {"pine": Image.open(BASE + "Trees/Tree_1.png").convert("RGBA"), "oak": Image.open(BASE + "Trees/Tree_2.png").convert("RGBA"),
            "fruit": Image.open(BASE + "Trees/Tree_3.png").convert("RGBA")}
props = {}
def prop(n):
    if n not in props: props[n] = Image.open(PROPS + n + ".png").convert("RGBA")
    return props[n]
tuft = Image.new("RGBA", (6, 5), (0, 0, 0, 0))
for (px_, py_) in ((1, 4), (2, 2), (3, 1), (3, 3), (4, 4), (5, 2)): tuft.putpixel((px_, py_), (70, 120, 50, 255))
rock = Image.new("RGBA", (10, 7), (0, 0, 0, 0))
from PIL import ImageDraw
ImageDraw.Draw(rock).ellipse([0, 1, 9, 6], fill=(128, 128, 132, 255)); ImageDraw.Draw(rock).ellipse([2, 1, 7, 4], fill=(170, 170, 170, 255))

W = SIZE * 32 + 64; H = SIZE * 16 + 200
img = Image.new("RGBA", (W, H), (30, 28, 26, 255))
def screen(x, y):   # 셀 (x, y) 윗면 중심의 화면 좌표
    return W // 2 + (x - y) * 16, H - 60 - (x + y) * 8
cells = sorted(((x, y) for y in range(SIZE) for x in range(SIZE)), key=lambda c: -(c[0] + c[1]))
for (x, y) in cells:
    sx, sy = screen(x, y)
    img.alpha_composite(tile(GROUND[y, x]), (sx - 16, sy - 9))
objs = []
for (x, y), (kind, a, h) in DECOR.items():
    sx, sy = screen(x, y)
    if kind == "tree":
        t = tree_img[a]; scale = h / (t.height / 32)
        t2 = t.resize((max(1, int(t.width * scale)), max(1, int(t.height * scale))), Image.NEAREST)
        if rand01(x, y, 60) < .5: t2 = ImageOps.mirror(t2)
        objs.append((sy, t2, sx - t2.width // 2, sy - t2.height + 2))
    elif kind == "tuft": objs.append((sy, tuft, sx - 3, sy - 4))
    elif kind == "rock": objs.append((sy, rock, sx - 5, sy - 5))
    elif kind == "fence":
        f = prop("fence"); f = ImageOps.mirror(f) if a else f
        objs.append((sy, f, sx - f.width // 2, sy - f.height + 10))
    elif kind == "prop":
        p = prop(a); objs.append((sy, p, sx - p.width // 2, sy - p.height + 3))
for _, im, ox, oy in sorted(objs, key=lambda o: o[0]):
    img.alpha_composite(im, (ox, oy))
img.save(OUT + f"proto_{SEED}.png")
gray = ImageOps.grayscale(img.convert("RGB"))
gray.save(OUT + f"proto_{SEED}_bw.png")
# 확대 크롭(식당 주변)
cx, cy = screen(HALF, HALF)
crop = img.crop((cx - 560, cy - 360, cx + 560, cy + 260)).resize((1120 * 1, 620 * 1), Image.NEAREST)
crop.save(OUT + f"proto_{SEED}_crop.png")
print("ok", len(trees), "trees", len(DECOR), "decor")
