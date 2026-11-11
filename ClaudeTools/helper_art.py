import sys, math, json, os
sys.path.insert(0,'/home/claude/tools')
import kbase
from kbase import *
from PIL import Image, ImageDraw

OUTDIR = sys.argv[1] if len(sys.argv) > 1 else "/tmp/claude-0/art"
CX, CY, R = 190, 292, 122   # 머리 원

def arc_pts(a0, a1, r, n=24):
    return [(CX + math.cos(math.radians(a)) * r, CY - math.sin(math.radians(a)) * r) for a in [a0 + (a1 - a0) * i / n for i in range(n + 1)]]

def cook(d, o):
    # 머릿수건: 머리 윗부분을 덮는 흰 천 + 뒤통수 매듭 + 점무늬
    a0, a1 = 158, 36
    top = arc_pts(a0, a1, R + 7)
    poly(d, top, WHITE)
    line(d, [top[0], top[-1]], 5, GRAY)
    for (x, y) in ((112, 214), (150, 190), (196, 180), (240, 190), (272, 206), (132, 236), (176, 214), (220, 216)):
        ell(d, x, y, 7, 7, INK, None)
    # 매듭(뒤통수, 왼쪽)
    kx, ky = top[0][0] + 6, top[0][1] - 2
    poly(d, [(kx, ky), (kx - 44, ky - 34), (kx - 42, ky + 12)], WHITE, INK, 6)
    poly(d, [(kx, ky), (kx - 26, ky + 60), (kx - 4, ky + 56)], WHITE, INK, 6)
    ell(d, kx, ky, 12, 12, WHITE, INK, 6)
    # 앞치마(짙은 천) + 허리끈 + 주머니
    bib = [(196, 412), (290, 406), (296, 470), (304, 598), (176, 604), (182, 470)]
    poly(d, bib, DARK, INK, 7)
    line(d, [(196, 414), (170, 398)], 7)
    line(d, [(290, 408), (300, 396)], 7)
    line(d, [(180, 480), (122, 486)], 8)
    ell(d, 118, 488, 12, 10, DARK, INK, 5)
    poly(d, [(112, 494), (98, 532), (114, 530)], DARK, INK, 5)
    poly(d, [(122, 494), (132, 534), (144, 526)], DARK, INK, 5)
    poly(d, [(206, 520), (272, 518), (270, 566), (208, 568)], (98, 96, 94, 255), INK, 5)
    line(d, [(212, 532), (266, 530)], 3, GRAY)

def server(d, o):
    # 조끼(짙은 천, V자 목 · 단추) + 나비넥타이 + 팔에 걸친 흰 행주
    vest = [(96, 402), (206, 398), (246, 468), (294, 404), (312, 470), (300, 540), (100, 548)]
    poly(d, vest, DARK, INK, 7)
    line(d, [(246, 470), (248, 540)], 5, INK)
    for y in (490, 516):
        ell(d, 260, y, 7, 7, WHITE, INK, 3)
    # 셔츠 깃(흰 삼각)
    poly(d, [(210, 400), (246, 462), (228, 404)], WHITE, INK, 4)
    poly(d, [(290, 404), (248, 462), (270, 404)], WHITE, INK, 4)
    # 나비넥타이
    bx, by = 248, 416
    poly(d, [(bx, by), (bx - 44, by - 22), (bx - 46, by + 24)], INK, WHITE, 5)
    poly(d, [(bx, by), (bx + 44, by - 24), (bx + 46, by + 22)], INK, WHITE, 5)
    ell(d, bx, by, 12, 13, INK, WHITE, 4)
    # 팔에 걸친 행주
    poly(d, [(92, 468), (150, 462), (158, 556), (136, 552), (130, 500), (100, 506)], WHITE, INK, 6)
    for y in (478, 492):
        line(d, [(98, y), (148, y - 4)], 4, GRAY)

metas = {}
def save2(img, name):
    img.save(os.path.join(OUTDIR, name + ".png"))
    metas[name] = dict(pivot=bird_pivot, ppu=BIRD_PPU, size=img.size)

save2(accessory(cook), "helper_cook")
save2(accessory(server), "helper_server")
print(json.dumps(metas))
