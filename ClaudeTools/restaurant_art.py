# 10차: 식당 외관(낮). 낮 바닥은 1:1 마름모(45°)라 건물도 같은 각도(밀리터리 투영: 평면은 45° 돌린 정사각형, 세로는 곧게)로 그립니다.
# 박공지붕(용마루는 오른쪽 벽과 나란히) · 왼쪽 앞 벽(박공 쪽)에 문 · 오른쪽 벽에 큰 창 + 줄무늬 차양 · 굴뚝 · 매단 빵 간판.
import sys, math, json
sys.path.insert(0, '/home/claude/tools')
from kbase import S, INK, WHITE, PAPER, GRAY, DARK, canvas, down, P, B, ell, poly, line
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1] if len(sys.argv) > 1 else "/home/claude/work/Assets/Resources/Bbang/World/restaurant.png"
W_, H_ = 560, 790
U = 102          # 월드 1칸(유니티 단위)당 px — 그림 폭 560px이 게임에서 약 5.5칸
A = 204          # 발자국 마름모 반너비(px) = 2칸
Z = U            # 높이 1칸당 px(주인공 키 약 1.1칸)
CX, BY = 262, 758  # 앞 꼭짓점(발)
WALL = 2.4       # 벽 높이(칸)
RISE = .8        # 지붕 높이(처마 → 용마루)
E = .06          # 처마 내밀기(u, v 비율)
MID = (128, 124, 118, 255)
ROOF = (84, 80, 76, 255)
ROOF_DARK = (58, 55, 52, 255)
ROOF_LIT = (104, 100, 95, 255)
GLASS = (246, 226, 170, 255)
WALL_L = (226, 221, 211, 255)
WALL_R = (247, 244, 238, 255)
STONE = (168, 162, 154, 255)
WOOD = (120, 98, 78, 255)
OL = 4.5

def p(u, v, z=0.0):
    return (CX + (u - v) * A, BY - (u + v) * A - z * Z)

def quad(d, pts, fill, w=OL, outline=INK):
    poly(d, pts, fill, outline, w)

im = canvas(W_, H_)
d = ImageDraw.Draw(im)

# ── 땅 그림자(발자국보다 조금 넓게, 흐리게) ─────────────────────
sh = Image.new('RGBA', im.size, (0, 0, 0, 0))
sd = ImageDraw.Draw(sh)
g = [p(-.1, -.1), p(1.12, -.1), p(1.12, 1.12), p(-.1, 1.12)]
sd.polygon(P(g), fill=(40, 38, 36, 90))
sh = sh.filter(ImageFilter.GaussianBlur(10 * S))
im.alpha_composite(sh)
d = ImageDraw.Draw(im)

# ── 문 앞 디딤돌(왼쪽 앞 벽 바깥, 땅) ────────────────────────────
step = [p(0, .08), p(0, .40), p(-.13, .40), p(-.13, .08)]
quad(d, [(x, y - 10) for x, y in step], STONE, 3.5)
quad(d, [p(-.13, .08), p(-.13, .40), (p(-.13, .40)[0], p(-.13, .40)[1] - 10), (p(-.13, .08)[0], p(-.13, .08)[1] - 10)], MID, 3)
quad(d, [p(-.13, .08), p(0, .08), (p(0, .08)[0], p(0, .08)[1] - 10), (p(-.13, .08)[0], p(-.13, .08)[1] - 10)], (150, 144, 136, 255), 3)

# ── 벽 ────────────────────────────────────────────────────────
# 왼쪽 앞 벽(u = 0, v: 0 → 1) + 박공 삼각형
left_wall = [p(0, 0), p(0, 1), p(0, 1, WALL), p(0, .5, WALL + RISE), p(0, 0, WALL)]
quad(d, left_wall, WALL_L)
# 오른쪽 앞 벽(v = 0, u: 0 → 1)
right_wall = [p(0, 0), p(1, 0), p(1, 0, WALL), p(0, 0, WALL)]
quad(d, right_wall, WALL_R)
# 판자 줄(높이 일정한 선 = 45° 사선)
for k in range(1, 8):
    z = .25 + k * (WALL - .25) / 8
    line(d, [p(0, .02, z), p(0, .98, z)], 2.2, GRAY)
    line(d, [p(.02, 0, z), p(.98, 0, z)], 2.2, (200, 196, 190, 255))
for k in range(1, 4):  # 박공 판자(세로)
    v = k / 4
    top = WALL + RISE * (1 - abs(v - .5) / .5)
    line(d, [p(0, v, WALL + .04), p(0, v, top - .05)], 2.2, GRAY)
# 주춧돌 띠
quad(d, [p(0, 0), p(0, 1), p(0, 1, .25), p(0, 0, .25)], STONE, 3.5)
quad(d, [p(0, 0), p(1, 0), p(1, 0, .25), p(0, 0, .25)], (196, 190, 182, 255), 3.5)
for v in (.2, .45, .7):
    line(d, [p(0, v, 0), p(0, v, .25)], 2, (120, 114, 106, 255))
for u in (.25, .5, .75):
    line(d, [p(u, 0, 0), p(u, 0, .25)], 2, (150, 144, 136, 255))
# 모서리 기둥
line(d, [p(0, 0, .25), p(0, 0, WALL)], 6, INK)

# ── 왼쪽 앞 벽: 문 · 창 · 등 · 둥근 창 ───────────────────────────
v0, v1 = .10, .36
quad(d, [p(0, v0, .25), p(0, v1, .25), p(0, v1, 1.7), p(0, v0, 1.7)], (60, 56, 52, 255), 4)      # 문틀
quad(d, [p(0, v0 + .025, .27), p(0, v1 - .025, .27), p(0, v1 - .025, 1.65), p(0, v0 + .025, 1.65)], WOOD, 3)
quad(d, [p(0, v0 + .07, 1.08), p(0, v1 - .07, 1.08), p(0, v1 - .07, 1.5), p(0, v0 + .07, 1.5)], GLASS, 3)  # 문 창
line(d, [p(0, (v0 + v1) / 2, 1.08), p(0, (v0 + v1) / 2, 1.5)], 2.5, INK)
for z in (.45, .7):
    line(d, [p(0, v0 + .06, z), p(0, v1 - .06, z)], 2, (90, 72, 58, 255))
kx, ky = p(0, v0 + .05, .92)
ell(d, kx, ky, 5, 5, (230, 200, 120, 255), INK, 2.5)
# 문 위 작은 차양(박공 쪽으로 내민 지붕 조각)
cap0, cap1 = p(0, v0 - .04, 1.82), p(0, v1 + .04, 1.82)
quad(d, [cap0, cap1, (cap1[0] - 16, cap1[1] + 10), (cap0[0] - 16, cap0[1] + 10)], ROOF, 3)
# 문 옆 등불(벽 등)
lx, ly = p(0, v1 + .07, 1.55)
line(d, [(lx, ly), (lx - 16, ly - 2)], 3, INK)
quad(d, [(lx - 26, ly - 16), (lx - 8, ly - 16), (lx - 8, ly + 8), (lx - 26, ly + 8)], GLASS, 2.5)
quad(d, [(lx - 29, ly - 22), (lx - 5, ly - 22), (lx - 10, ly - 15), (lx - 24, ly - 15)], DARK, 2.5)
# 왼쪽 벽 창(두 짝)
w0, w1 = .56, .88
quad(d, [p(0, w0, .9), p(0, w1, .9), p(0, w1, 1.85), p(0, w0, 1.85)], (60, 56, 52, 255), 4)
quad(d, [p(0, w0 + .025, .94), p(0, w1 - .025, .94), p(0, w1 - .025, 1.81), p(0, w0 + .025, 1.81)], GLASS, 2.5)
line(d, [p(0, (w0 + w1) / 2, .94), p(0, (w0 + w1) / 2, 1.81)], 3, INK)
line(d, [p(0, w0 + .025, 1.38), p(0, w1 - .025, 1.38)], 3, INK)
quad(d, [p(0, w0 - .03, .84), p(0, w1 + .03, .84), (p(0, w1 + .03, .84)[0] - 12, p(0, w1 + .03, .84)[1] + 10), (p(0, w0 - .03, .84)[0] - 12, p(0, w0 - .03, .84)[1] + 10)], (200, 196, 190, 255), 3)

# ── 오른쪽 앞 벽: 큰 가게 창(11차: 창 속 빵 · 화분 동그라미는 뺐어요) ─────────
u0, u1 = .14, .86
quad(d, [p(u0, 0, .62), p(u1, 0, .62), p(u1, 0, 1.66), p(u0, 0, 1.66)], (60, 56, 52, 255), 4)
quad(d, [p(u0 + .02, 0, .66), p(u1 - .02, 0, .66), p(u1 - .02, 0, 1.62), p(u0 + .02, 0, 1.62)], GLASS, 2.5)
for t in (1 / 3, 2 / 3):
    u = u0 + (u1 - u0) * t
    line(d, [p(u, 0, .66), p(u, 0, 1.62)], 4, INK)
# 줄무늬 차양(벽에서 앞으로 내밀어 비스듬히)
aw_top, aw_out = 2.02, 1.8
n = 7
for i in range(n):
    a = .1 + (.8) * i / n
    b = .1 + (.8) * (i + 1) / n
    pts = [p(a, 0, aw_top), p(b, 0, aw_top), p(b, -.12, aw_out), p(a, -.12, aw_out)]
    quad(d, pts, DARK if i % 2 == 0 else WHITE, 3)
# 차양 앞 물결 끝단
for i in range(n):
    a = .1 + .8 * i / n
    b = .1 + .8 * (i + 1) / n
    m = (a + b) / 2
    pa, pb, pm = p(a, -.12, aw_out), p(b, -.12, aw_out), p(m, -.12, aw_out - .1)
    poly(d, [pa, pb, pm], DARK if i % 2 == 0 else WHITE, INK, 3)

# ── 지붕 ──────────────────────────────────────────────────────
ZR = WALL + RISE
ZE = WALL - RISE * (E / .5)
back = [p(-E, .5, ZR), p(1 + E, .5, ZR), p(1 + E, 1 + E, ZE), p(-E, 1 + E, ZE)]
quad(d, back, ROOF_DARK)
for k in range(1, 3):
    t = k / 3
    v = .5 + (.5 + E) * t
    z = ZR + (ZE - ZR) * t
    line(d, [p(-E + .01, v, z), p(1 + E - .01, v, z)], 2.5, (46, 44, 42, 255))
# 굴뚝(뒤 지붕면에서 솟음)
cu, cv = .72, .68
def cz(v):  # 뒤 지붕면 높이
    return ZR - (v - .5) / .5 * RISE
c0 = [p(cu, cv, cz(cv)), p(cu + .12, cv, cz(cv)), p(cu + .12, cv, ZR + .7), p(cu, cv, ZR + .7)]
c1 = [p(cu, cv, cz(cv)), p(cu, cv + .12, cz(cv + .12)), p(cu, cv + .12, ZR + .7), p(cu, cv, ZR + .7)]
quad(d, c1, (200, 190, 178, 255), 3.5)
quad(d, c0, (228, 220, 208, 255), 3.5)
for z in (ZR + .2, ZR + .45):
    line(d, [p(cu, cv, z), p(cu + .12, cv, z)], 2, GRAY)
topc = [p(cu - .02, cv - .02, ZR + .78), p(cu + .14, cv - .02, ZR + .78), p(cu + .14, cv + .14, ZR + .78), p(cu - .02, cv + .14, ZR + .78)]
quad(d, [p(cu - .02, cv - .02, ZR + .7), p(cu + .14, cv - .02, ZR + .7), p(cu + .14, cv - .02, ZR + .78), p(cu - .02, cv - .02, ZR + .78)], (170, 164, 156, 255), 3)
quad(d, topc, (90, 86, 82, 255), 3)
# 앞 지붕면
front = [p(-E, -E, ZE), p(1 + E, -E, ZE), p(1 + E, .5, ZR), p(-E, .5, ZR)]
quad(d, front, ROOF)
# 기와 줄(용마루와 나란히)
for k in range(1, 4):
    t = k / 4
    v = -E + (.5 + E) * t
    z = ZE + (ZR - ZE) * t
    line(d, [p(-E + .01, v, z), p(1 + E - .01, v, z)], 3, ROOF_DARK)
# 처마 두께(앞 지붕 아래 끝)
quad(d, [p(-E, -E, ZE), p(1 + E, -E, ZE), p(1 + E, -E, ZE - .1), p(-E, -E, ZE - .1)], ROOF_DARK, 3.5)
# 박공 끝 판(왼쪽 앞: u = -E 면의 두 빗변)
bb0, bb1, bb2 = p(-E, -E, ZE), p(-E, .5, ZR), p(-E, 1 + E, ZE)
line(d, [bb0, bb1, bb2], 12, INK)
line(d, [bb0, bb1, bb2], 6, WHITE)
# 용마루
line(d, [p(-E, .5, ZR), p(1 + E, .5, ZR)], 8, INK)
line(d, [p(-E + .01, .5, ZR), p(1 + E - .01, .5, ZR)], 3, ROOF_LIT)

# ── 매단 빵 간판(오른쪽 벽 모서리 가까이, 벽에서 앞으로) ─────────────
su = .93
bx0 = p(su, 0, 2.25)
bx1 = p(su, -.3, 2.25)
line(d, [bx0, bx1], 5, INK)
line(d, [p(su, 0, 2.0), p(su, -.18, 2.25)], 3, INK)
sx, sy = p(su, -.26, 2.25)
line(d, [(sx, sy), (sx, sy + 12)], 3, INK)
ell(d, sx, sy + 40, 32, 28, WHITE, INK, 4.5)
ell(d, sx, sy + 42, 20, 13, (214, 170, 110, 255), INK, 3.5)
for dx in (-8, 0, 8):
    line(d, [(sx + dx - 3, sy + 36), (sx + dx + 3, sy + 48)], 2.5, INK)

img = down(im)
img.save(OUT)
bb = img.getbbox()
meta = dict(size=img.size, pivot=(CX / W_, 1 - BY / H_), A=A, bbox=bb)
print(json.dumps(meta))
