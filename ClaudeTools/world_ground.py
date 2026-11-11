# 1:1 마름모(정사각형을 45° 돌린) 바닥 타일. 32x32px = 1칸, 32ppu.
# 풀/흙 경계는 네 꼭짓점(N,E,S,W)이 풀인지로 16가지 모양(Wang corner)을 만듭니다.
# 무늬 잡음은 칸 좌표(u,v)에 대해 주기 1이라 이웃 칸과 이음새 없이 이어집니다.
import os, math, hashlib, re, random
from PIL import Image

OUT = "/home/claude/work/Assets/Bbang/Art/World/Ground"
os.makedirs(OUT, exist_ok=True)
N = 32

def hx(v): return ((v >> 16) & 255, (v >> 8) & 255, v & 255, 255)
G = [hx(0x1E4615), hx(0x32571D), hx(0x4B6C2E), hx(0x6D8740), hx(0x8AA355), hx(0xAABD68)]  # 어두운→밝은 풀
GF = [hx(0x163A12), hx(0x234A18), hx(0x32571D), hx(0x44662A), hx(0x5E7E38)]              # 숲 바닥
D = [hx(0x57483B), hx(0x855C22), hx(0x9E7A36), hx(0xBA9745), hx(0xCDAE5E), hx(0xDCC27A)]  # 흙
F = [hx(0x67231B), hx(0x8A3C24), hx(0x9E5333), hx(0xBD6F42), hx(0xD48D57)]               # 밭
W = [hx(0x3F63A0), hx(0x5782BA), hx(0x709FCF), hx(0x8CBADE), hx(0xADD6E0)]               # 물
TAU = 2 * math.pi

def uv(px, py):
    """픽셀 중심 → 칸 좌표. S=(0,0) E=(1,0) W=(0,1) N=(1,1)."""
    X = (px + .5 - N / 2) / (N / 2)       # -1..1 (왼→오)
    Y = (N - (py + .5)) / (N / 2)         # 0..2 (아래→위)
    u = (X + Y) / 2
    v = (Y - X) / 2
    return u, v

def inside(px, py):
    return abs(px + .5 - N / 2) + abs(py + .5 - N / 2) <= N / 2 + .5

def pnoise(u, v, seed, octaves=((1, 1), (2, 1), (1, 2), (3, 2), (2, 3))):
    # 주기 1의 삼각함수 합(이음새 없음)
    rnd = random.Random(seed)
    s = 0.0; tot = 0.0
    for (k, l) in octaves:
        a = 1.0 / (k + l)
        s += a * math.sin(TAU * (k * u + l * v) + rnd.random() * TAU)
        s += a * math.sin(TAU * (l * u - k * v) + rnd.random() * TAU)
        tot += 2 * a
    return s / tot  # 대략 -1..1

def hash01(u, v, seed):
    # 칸 좌표를 16등분한 격자에 붙은 난수(주기 1): 잔무늬용
    iu, iv = int((u % 1) * 16) % 16, int((v % 1) * 16) % 16
    h = hashlib.md5(f"{seed}:{iu}:{iv}".encode()).digest()
    return h[0] / 255.0

def shade(pal, t):
    t = max(0.0, min(0.999, t))
    return pal[int(t * len(pal))]

def grass_px(u, v, seed, pal=G, flowers=None, leaves=False):
    n = pnoise(u, v, seed) * .5 + .5
    fine = hash01(u * 2, v * 2, seed + 7)
    t = .25 + n * .45 + (fine - .5) * .3
    c = shade(pal, t)
    # 풀잎 반짝임
    if hash01(u * 2.5, v * 2.5, seed + 3) > .93: c = pal[-1]
    if flowers and hash01(u * 2, v * 2, seed + 11) > .955: c = flowers[int(hash01(u, v, seed + 12) * len(flowers)) % len(flowers)]
    if leaves and hash01(u * 2, v * 2, seed + 13) > .95: c = hx(0xC9772E) if hash01(u, v, seed + 14) > .5 else hx(0xB2452C)
    return c

def dirt_px(u, v, seed, stones=False):
    # 흙은 차분하게: 큰 얼룩 두 톤 + 드문 알갱이
    n = pnoise(u, v, seed + 50) * .5 + .5
    c = D[3] if n > .3 else hx(0xAE8B3F)
    speck = hash01(u * 2, v * 2, seed + 52)
    if speck > .975: c = D[1]
    elif speck < .02: c = D[4]
    if stones and hash01(u * 1.5, v * 1.5, seed + 53) > .93: c = D[5] if hash01(u, v, seed + 54) > .5 else D[0]
    return c

def farm_px(u, v, seed):
    row = (v * 4) % 1
    n = pnoise(u, v, seed + 70) * .5 + .5
    if row < .28: c = F[0] if n < .5 else F[1]      # 고랑
    elif row < .4: c = F[4]                          # 두둑 윗면 밝은 줄
    else: c = shade(F, .45 + n * .3)
    return c

def water_px(u, v, seed):
    n = pnoise(u, v, seed + 90) * .5 + .5
    c = shade(W, .3 + n * .45)
    wave = (u * 3 + v * 1 + pnoise(u, v, seed + 91) * .3) % 1
    if wave < .06 and hash01(u * 3, v * 3, seed + 92) > .4: c = W[4]
    return c

def render(fn):
    im = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    for py in range(N):
        for px in range(N):
            if not inside(px, py): continue
            u, v = uv(px, py)
            im.putpixel((px, py), fn(u, v))
    return im

def corner_value(u, v, mask):
    # mask 비트: N=8 E=4 S=2 W=1 (1이면 그 꼭짓점이 풀)
    S = 1.0 if mask & 2 else 0.0
    E = 1.0 if mask & 4 else 0.0
    Wv = 1.0 if mask & 1 else 0.0
    Nv = 1.0 if mask & 8 else 0.0
    uu, vv = max(0.0, min(1.0, u)), max(0.0, min(1.0, v))
    return S * (1 - uu) * (1 - vv) + E * uu * (1 - vv) + Wv * (1 - uu) * vv + Nv * uu * vv

def edge_tile(mask, seed=5):
    def g(u, v):
        return corner_value(u, v, mask) + pnoise(u, v, 900) * .16
    def fn(u, v):
        val = g(u, v)
        is_grass = val > .5
        if is_grass:
            c = grass_px(u, v, seed)
            # 흙과 맞닿은 풀 가장자리는 한 톤 어둡게(풀 덩어리 윤곽)
            if g(u - .045, v - .045) <= .5 or g(u + .045, v - .045) <= .5: c = G[1]
            return c
        c = dirt_px(u, v, seed)
        # 풀 바로 아래 흙은 그늘
        if g(u + .04, v + .04) > .5 or g(u + .05, v - .01) > .5 or g(u - .01, v + .05) > .5: c = D[1]
        return c
    return render(fn)

tiles = {}
for mask in range(16):
    tiles[f"edge_{mask:02d}"] = edge_tile(mask)
for i, s in enumerate((11, 23, 37)):
    tiles[f"meadow_{i}"] = render(lambda u, v, s=s: grass_px(u, v, s))
for i, s in enumerate((41, 53, 67)):
    tiles[f"forest_{i}"] = render(lambda u, v, s=s: grass_px(u, v, s, GF))
for i, s in enumerate((71, 83)):
    tiles[f"flowers_{i}"] = render(lambda u, v, s=s: grass_px(u, v, s, G, [hx(0xF2E6C8), hx(0xE8C04A), hx(0xD9738A)]))
for i, s in enumerate((97, 103)):
    tiles[f"orchard_{i}"] = render(lambda u, v, s=s: grass_px(u, v, s, G, None, True))
for i, s in enumerate((5, 17)):
    tiles[f"dirt_{i}"] = render(lambda u, v, s=s: dirt_px(u, v, s))
tiles["farm_0"] = render(lambda u, v: farm_px(u, v, 3))
for i, s in enumerate((7, 29)):
    tiles[f"water_{i}"] = render(lambda u, v, s=s: water_px(u, v, s))
for i, s in enumerate((13, 31)):
    tiles[f"plaza_{i}"] = render(lambda u, v, s=s: dirt_px(u, v, s, True))

ORDER = [f"edge_{m:02d}" for m in range(16)] + ["meadow_0", "meadow_1", "meadow_2", "forest_0", "forest_1", "forest_2",
         "flowers_0", "flowers_1", "orchard_0", "orchard_1", "dirt_0", "dirt_1", "farm_0", "water_0", "water_1", "plaza_0", "plaza_1"]
assert set(ORDER) == set(tiles)
for name, im in tiles.items():
    im.save(os.path.join(OUT, name + ".png"))

# .meta: 통짜 스프라이트 · 32ppu · 점 필터 · 가운데 기준
SRC_META = "/mnt/user-data/uploads/BBangIn2nd - 복사본/Assets/NightTeam/08_Assets/Forest Isometric Pack Free/Tileset/Slice 1.png.meta"
tmpl = open(SRC_META).read()
def meta_for(g):
    s = re.sub(r"guid: [0-9a-f]{32}", "guid: " + g, tmpl, count=1)
    s = re.sub(r"  alignment: \d+", "  alignment: 0", s)
    s = re.sub(r"  spritePivot: \{x: [^}]*\}", "  spritePivot: {x: 0.5, y: 0.5}", s)
    s = re.sub(r"  spritePixelsToUnits: [\d.]+", "  spritePixelsToUnits: 32", s)
    s = re.sub(r"AssetOrigin:\n(  .*\n)+", "", s)
    s = s.replace("  spriteMode: 2", "  spriteMode: 1")
    s = re.sub(r"  internalIDToNameTable:\n(?:  - first:\n      \d+: -?\d+\n    second: .*\n)+", "  internalIDToNameTable: []\n", s)
    s = re.sub(r"    sprites:\n(?:    - .*\n|      .*\n)+", "    sprites: []\n", s)
    s = re.sub(r"    nameFileIdTable:\n(?:      .*\n)+", "    nameFileIdTable: {}\n", s)
    return s
for name in tiles:
    g = hashlib.md5(("bbang-ground/" + name).encode()).hexdigest()
    open(os.path.join(OUT, name + ".png.meta"), "w").write(meta_for(g))
fg = hashlib.md5(("bbang-folder/Bbang/Art/World/Ground").encode()).hexdigest()
open(OUT + ".meta", "w").write("fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % fg)
print("ORDER", ORDER)

# 미리보기: 같은 규칙으로 작은 지도를 깔아 봅니다.
def preview():
    import random as R
    R.seed(4)
    size = 14
    grid = [[R.random() < .45 for _ in range(size)] for _ in range(size)]  # 흙 칸
    for _ in range(2):
        grid = [[sum(grid[(y + dy) % size][(x + dx) % size] for dx in (-1, 0, 1) for dy in (-1, 0, 1)) >= 5 for x in range(size)] for y in range(size)]
    def dirt_vertex(i, j):
        n = sum(grid[min(size - 1, max(0, j + dj))][min(size - 1, max(0, i + di))] for di in (-1, 0) for dj in (-1, 0))
        return n >= 2
    W_, H_ = size * N + N, size * N + N
    canvas = Image.new("RGBA", (W_, H_), (30, 30, 30, 255))
    for y in range(size):
        for x in range(size):
            mask = (0 if dirt_vertex(x + 1, y + 1) else 8) | (0 if dirt_vertex(x + 1, y) else 4) | (0 if dirt_vertex(x, y) else 2) | (0 if dirt_vertex(x, y + 1) else 1)
            name = f"edge_{mask:02d}" if 0 < mask < 15 else ("dirt_0" if mask == 0 else f"meadow_{(x * 7 + y * 3) % 3}")
            if x > 10 and y < 3: name = "water_0"
            if x < 3 and y > 10: name = "farm_0"
            sx = (x - y) * N // 2 + W_ // 2 - N // 2
            sy = H_ - N - (x + y) * N // 2
            canvas.alpha_composite(tiles[name], (sx, sy))
    canvas = canvas.resize((W_ * 2, H_ * 2), Image.NEAREST)
    canvas.save("/tmp/claude-0/-home-claude/90a66461-1bcf-509e-9b9b-0d4b18db8187/scratchpad/ground_preview.png")
    canvas.convert("L").save("/tmp/claude-0/-home-claude/90a66461-1bcf-509e-9b9b-0d4b18db8187/scratchpad/ground_preview_bw.png")
preview()
