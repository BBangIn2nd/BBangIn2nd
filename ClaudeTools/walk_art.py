# 플레이어 걷기 프레임 4장: 대기 그림(0번)의 다리를 지우고 걸음마다 다른 자세로 다시 그립니다.
# 결과: Assets/Resources/Bbang/Characters/player_walk_0..3.png (439x543, 가운데 기준점, 100ppu)
import math, os, sys
from PIL import Image, ImageDraw
W = "/home/claude/work/Assets"
OUT = f"{W}/Resources/Bbang/Characters"
os.makedirs(OUT, exist_ok=True)
sheet = Image.open(f"{W}/Hyunwoo/Bbang2_-_PlayerMorning_Idle.png").convert("RGBA")
H = sheet.height
# 0번 프레임 영역(유니티 rect x0 y6 w439 h543, 아래 기준) → 위 기준 행 19..561
base = sheet.crop((0, H - 6 - 543, 439, H - 6))
BW, BH = base.size
HIP_Y = 476 - (H - 6 - 543)        # 잘라 낸 그림 기준 엉덩이 줄
GROUND = 558 - (H - 6 - 543)       # 발바닥 줄
SS = 4                             # 초고해상도로 그린 뒤 줄여 계단 현상을 없앱니다.

def legs_frame(pose):
    img = base.copy()
    px = img.load()
    # 엉덩이 줄 아래를 모두 지웁니다(다리 · 발).
    for y in range(HIP_Y, BH):
        for x in range(BW):
            px[x, y] = (0, 0, 0, 0)
    layer = Image.new("RGBA", (BW * SS, BH * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    S = lambda v: v * SS
    ink = (14, 14, 14, 255)
    edge = (70, 70, 70, 255)
    def leg(hx, angle, lift, bend):
        # hx: 엉덩이 가운데 x, angle: 도(+ = 앞(오른쪽)으로), lift: 발 들기(px), bend: 무릎 굽힘(0~1)
        hy = HIP_Y - 8
        length = (GROUND - 16 - hy) / max(.5, math.cos(math.radians(angle))) - lift
        a = math.radians(angle)
        ax, ay = hx + math.sin(a) * length, hy + math.cos(a) * length
        # 무릎을 살짝 앞으로(굽힌 다리)
        kx, ky = (hx + ax) / 2, (hy + ay) / 2
        def thick(p0, p1, w0, w1):
            dx, dy = p1[0] - p0[0], p1[1] - p0[1]
            n = math.hypot(dx, dy) or 1
            nx, ny = -dy / n, dx / n
            return [(p0[0] + nx * w0, p0[1] + ny * w0), (p1[0] + nx * w1, p1[1] + ny * w1),
                    (p1[0] - nx * w1, p1[1] - ny * w1), (p0[0] - nx * w0, p0[1] - ny * w0)]
        upper = thick((hx, hy), (kx, ky), 30, 28)
        lower = thick((kx, ky), (ax, ay), 28, 26)
        toe_drop = 6 if lift > 0 else 0
        foot = [(ax - 30, ay - 8), (ax + 26, ay - 6), (ax + 68, ay + 8 + toe_drop), (ax + 66, ay + 16 + toe_drop),
                (ax - 30, ay + 16)]
        shapes = [upper, lower, foot]
        for poly in shapes:
            d.polygon([(S(x), S(y)) for x, y in poly], fill=ink)
        return shapes, (kx, ky)
    # 원래 그림처럼 뒷다리 먼저, 앞다리를 위에 그리고 둘 사이에 옅은 선을 넣습니다.
    back_angle, back_lift, back_bend, front_angle, front_lift, front_bend = pose
    leg(152, back_angle, back_lift, back_bend)
    shapes, knee = leg(212, front_angle, front_lift, front_bend)
    # 앞다리 윤곽선(뒷다리와 구분)
    for poly in shapes:
        pts = [(S(x), S(y)) for x, y in poly] + [(S(poly[0][0]), S(poly[0][1]))]
        d.line(pts, fill=edge, width=S(3))
    for poly in shapes[:2]:
        d.polygon([(S(x), S(y)) for x, y in poly], fill=ink)
    small = layer.resize((BW, BH), Image.LANCZOS)
    out = Image.alpha_composite(small, img)   # 외투 밑단이 다리 위에 오도록 몸을 나중에 덮습니다.
    return out

# (뒷다리 각도, 들기, 굽힘, 앞다리 각도, 들기, 굽힘)
POSES = [
    (-20, 0, 0, 22, 0, 0),     # 앞다리 앞으로 · 뒷다리 뒤로(딛기)
    (8, 14, 0, -3, 0, 0),      # 뒷다리를 들어 앞으로 옮기는 중
    (22, 0, 0, -20, 0, 0),     # 뒷다리 앞으로 · 앞다리 뒤로
    (-3, 0, 0, 8, 14, 0),      # 앞다리를 들어 옮기는 중
]
for i, pose in enumerate(POSES):
    legs_frame(pose).save(f"{OUT}/player_walk_{i}.png")
# 미리보기
prev = Image.new("RGBA", (BW * 4 + 30, BH), (200, 230, 200, 255))
for i in range(4):
    f = Image.open(f"{OUT}/player_walk_{i}.png")
    prev.paste(f, (i * (BW + 10), 0), f)
prev.save("/tmp/walk_prev.png")
print("ok", BW, BH, HIP_Y, GROUND)
