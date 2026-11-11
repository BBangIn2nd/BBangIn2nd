# 16차 피드백: 도깨비 노름판의 사발(엎어 놓은 그릇). 주사위 둘을 덮었다가 들어 올려요.
# 결과: Assets/Resources/Bbang/UI/gamble_bowl.png (+ Single 메타)
import sys
from PIL import Image, ImageDraw
sys.path.insert(0, "/home/claude")
import metautil

ROOT = "/home/claude/work/Assets/Resources/Bbang/UI"
S = 4
W, H = 600, 380
INK = (46, 36, 34, 255)
BODY = (248, 238, 214, 255)
SHADE = (222, 204, 170, 255)
BAND = (150, 110, 70, 255)


def P(pts): return [(x * S, y * S) for x, y in pts]


def main():
    im = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))
    import math

    def dome(cx, base, rx, ry):
        pts = []
        for i in range(0, 181):
            a = math.radians(180 - i)
            pts.append((cx + math.cos(a) * rx, base - math.sin(a) * ry * (0.9 + 0.1 * math.sin(a))))
        return pts

    body = dome(300, 330, 270, 250)
    mask = Image.new("L", im.size, 0)
    ImageDraw.Draw(mask).polygon(P(body), fill=255)
    inner = Image.new("L", im.size, 0)
    ImageDraw.Draw(inner).polygon(P(dome(262, 336, 250, 236)), fill=255)
    from PIL import ImageChops
    shade_mask = ImageChops.subtract(mask, inner)
    im.paste(Image.new("RGBA", im.size, BODY), (0, 0), mask)
    im.paste(Image.new("RGBA", im.size, SHADE), (0, 0), shade_mask)
    d = ImageDraw.Draw(im)
    # 몸통을 두르는 띠 두 줄(둥근 몸을 따라 아래로 살짝 휘어요)
    for r, w in ((0.6, 7), (0.68, 4)):
        y = 330 - 250 * r * (0.9 + 0.1 * math.sqrt(1 - r * r))
        half = 270 * math.sqrt(1 - r * r) - 5
        d.arc([(300 - half) * S, (y - 14) * S, (300 + half) * S, (y + 14) * S], 0, 180, fill=BAND, width=w * S)
    # 몸통 테두리 · 입(아래 가장자리)
    d.line(P(body + [body[0]]), fill=INK, width=9 * S, joint="curve")
    d.line(P([(34, 330), (566, 330)]), fill=INK, width=11 * S)
    # 굽(엎었으니 위)
    d.rounded_rectangle([222 * S, 62 * S, 378 * S, 96 * S], radius=10 * S, fill=BODY, outline=INK, width=8 * S)
    d.line(P([(238, 86), (362, 86)]), fill=SHADE, width=6 * S)
    # 반짝임(왼쪽 위, 몸통 안쪽)
    d.arc([92 * S, 128 * S, 300 * S, 420 * S], 205, 238, fill=(255, 255, 255, 255), width=10 * S)
    out = im.resize((W, H), Image.LANCZOS)
    path = f"{ROOT}/gamble_bowl.png"
    out.save(path)
    metautil.sprite_meta(path, ppu=100, pivot=(0.5, 0.5), force=True)
    prev = Image.new("RGBA", (W, H), (200, 170, 120, 255))
    prev.alpha_composite(out)
    prev.convert("RGB").save("/tmp/claude-0/gamble_bowl_prev.png")
    print(path)


if __name__ == "__main__":
    main()
