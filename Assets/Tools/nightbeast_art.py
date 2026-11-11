# 15차: 자정에 나오는 밤 짐승 그림(예전 임시 돼지 그림을 대신함).
# 검은 실루엣(사용자가 준 손님 그림과 같은 결) + 흰 눈 · 이빨 · 엄니. 등뼈를 따라 솟은 뻣뻣한 털, 가늘고 꺾인 다리, 발톱.
# 프레임: 0 = 웅크려 서기, 1 · 2 = 달리기. 눈만 따로 뽑은 그림(nightbeast_eyes_N)은 밤 어둠 위에 떠서 빛나요.
# 출력: Assets/Resources/Bbang/Creatures/nightbeast_{0,1,2}.png, nightbeast_eyes_{0,1,2}.png (+ Single 메타, 200ppu)
import math, os, sys
from PIL import Image, ImageDraw

sys.path.insert(0, "/home/claude")
import metautil

ROOT = "/home/claude/work/Assets/Resources/Bbang/Creatures"
S = 4
W, H = 320, 230
FOOT = 216
INK = (12, 12, 14, 255)
WHITE = (250, 248, 242, 255)
PPU = 200


def P(pts, dx=0, dy=0): return [((x + dx) * S, (y + dy) * S) for x, y in pts]


def leg(d, pts, w):
    d.line(P(pts), fill=INK, width=int(w * S), joint="curve")
    for x, y in pts:
        r = w * S / 2
        d.ellipse([x * S - r, y * S - r, x * S + r, y * S + r], fill=INK)


def claw(d, x, y, flip=1):
    for k in range(3):
        d.polygon(P([(x - 5 + k * 5, y - 3), (x - 2 + k * 5 + 5 * flip, y + 4), (x + 1 + k * 5, y - 2)]), fill=INK)


def beast(f):
    """f: 0 서기, 1 · 2 달리기(다리 교차)."""
    body = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))
    eyes = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(body)
    e = ImageDraw.Draw(eyes)
    bob = (0, -6, 2)[f]
    # 다리(뒤 두 다리는 몸 뒤, 앞 두 다리는 몸 앞에 다시 그림)
    swing = (0, 1, -1)[f]
    def legs(front):
        if not front:
            leg(d, [(92, 150 + bob), (70 - swing * 14, 184), (84 - swing * 20, FOOT - 4)], 10)
            leg(d, [(206, 150 + bob), (226 + swing * 12, 180), (214 + swing * 18, FOOT - 4)], 10)
            claw(d, 84 - swing * 20, FOOT - 4, -1); claw(d, 214 + swing * 18, FOOT - 4)
        else:
            leg(d, [(112, 156 + bob), (96 + swing * 16, 188), (110 + swing * 22, FOOT)], 12)
            leg(d, [(222, 152 + bob), (244 - swing * 14, 186), (232 - swing * 20, FOOT)], 12)
            claw(d, 110 + swing * 22, FOOT, -1); claw(d, 232 - swing * 20, FOOT)
    legs(False)
    # 꼬리(끝으로 갈수록 가늘어지는 채찍)
    tail = [(62, 118), (44, 106), (30, 92), (22, 74), (26, 60)]
    for i in range(len(tail) - 1):
        wdt = 7 - i * 1.4
        d.line(P([tail[i], tail[i + 1]], 0, bob), fill=INK, width=max(2, int(wdt * S)))
    # 몸통: 엉덩이는 낮고 어깨가 불룩 솟은 구부정한 덩어리
    trunk = [(58, 128), (66, 104), (88, 86), (122, 74), (160, 60), (196, 56), (222, 66), (240, 86), (244, 112),
             (236, 142), (212, 160), (170, 166), (122, 164), (86, 158), (64, 146)]
    d.polygon(P(trunk, 0, bob), fill=INK)
    # 등뼈를 따라 솟은 뻣뻣한 털(어깨가 가장 길게)
    spine = [(70, 102), (92, 86), (118, 76), (146, 66), (172, 58), (198, 56), (220, 64)]
    for i in range(len(spine) - 1):
        (x0, y0), (x1, y1) = spine[i], spine[i + 1]
        for t in (0.0, .5):
            x = x0 + (x1 - x0) * t; y = y0 + (y1 - y0) * t
            h = 14 + 22 * math.sin(math.pi * (i + t) / (len(spine) - 1)) + (4 if (i + int(t * 2)) % 2 else 0)
            lean = -6 - (i * 1.5)
            d.polygon(P([(x - 7, y + 4), (x + lean, y - h), (x + 8, y + 3)], 0, bob), fill=INK)
    # 머리: 어깨 앞에서 낮게 내민 긴 주둥이, 쩍 벌린 입(입 안도 먹색, 흰 이빨만 보여요)
    hx = (0, 4, -2)[f]
    def Q(pts): return P(pts, hx, bob)
    upper = [(214, 70), (240, 64), (266, 74), (298, 92), (318, 104), (316, 114), (292, 114), (262, 116), (240, 112), (222, 100)]
    lower = [(236, 112), (262, 120), (296, 132), (314, 142), (306, 154), (276, 152), (248, 142), (230, 128)]
    d.polygon(Q(upper), fill=INK)
    d.polygon(Q(lower), fill=INK)
    d.polygon(Q([(246, 112), (300, 112), (300, 134), (250, 124)]), fill=INK)
    # 윗니(아래로) · 아랫니(위로): 가늘고 뾰족하게
    for i, x in enumerate(range(252, 312, 7)):
        L = 11 if i % 3 == 0 else 7
        d.polygon(Q([(x - 2.6, 113), (x + .4, 113 + L), (x + 2.8, 113)]), fill=WHITE)
    for i, x in enumerate(range(256, 308, 7)):
        L = 10 if i % 3 == 1 else 6
        yb = 122 + (x - 252) * .34
        d.polygon(Q([(x - 2.6, yb + 3), (x + .2, yb - L + 3), (x + 2.8, yb + 3)]), fill=WHITE)
    # 엄니: 아래턱 양옆에서 입 밖으로 크게 휘어 올라간 흰 초승달(주둥이 윗선 위로 끝이 삐져나와요)
    for bx, by, h, lean in ((274, 146, 58, 10), (298, 150, 50, 12)):
        tusk = [(bx - 6, by), (bx - 9, by - h * .4), (bx - 4, by - h * .75), (bx + lean, by - h), (bx + 1, by - h * .72),
                (bx - 1, by - h * .4), (bx + 5, by)]
        d.polygon(Q(tusk), fill=WHITE)
        d.line(Q(tusk + [tusk[0]]), fill=INK, width=int(2.5 * S), joint="curve")
    # 귀(찢어진 뾰족 귀 두 개, 뒤로 젖힘)
    d.polygon(Q([(224, 76), (206, 40), (240, 70)]), fill=INK)
    d.polygon(Q([(236, 72), (232, 36), (254, 72)]), fill=INK)
    legs(True)
    # 눈: 사납게 기운 흰 눈 두 개(몸 그림에도, 어둠 위에 빛나는 그림에도)
    for g in (d, e):
        for ex, ey, tilt in ((258, 86, 1), (280, 92, 1)):
            g.polygon(Q([(ex - 9, ey - 3), (ex + 9, ey + 2), (ex + 4, ey + 5), (ex - 6, ey + 2)]), fill=WHITE)
            g.ellipse([(ex + hx + 1) * S, (ey + bob - .6) * S, (ex + hx + 4.2) * S, (ey + bob + 3.2) * S], fill=INK)
    return body.resize((W, H), Image.LANCZOS), eyes.resize((W, H), Image.LANCZOS)


def main():
    os.makedirs(ROOT, exist_ok=True)
    pivot = (0.5, 1 - (FOOT + 2) / H)
    for f in range(3):
        b, e = beast(f)
        for name, im in ((f"nightbeast_{f}", b), (f"nightbeast_eyes_{f}", e)):
            path = os.path.join(ROOT, name + ".png")
            im.save(path)
            metautil.sprite_meta(path, ppu=PPU, pivot=pivot, force=True)
            print(path)
    prev = Image.new("RGBA", (W * 3 + 40, H + 20), (150, 150, 150, 255))
    for f in range(3):
        b, _ = beast(f)
        prev.alpha_composite(b, (10 + f * (W + 10), 10))
    prev.convert("RGB").save("/tmp/claude-0/sheet/nightbeast.png")


if __name__ == "__main__":
    main()
