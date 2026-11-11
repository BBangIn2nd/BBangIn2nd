# 7차 HUD 시안: ui7.py 스프라이트로 1920x1080 화면을 짜 보고, 게임과 같은 흑백 필터로 확인합니다.
import math, sys
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, "/home/claude/work/ClaudeTools")
import ui7

FONTS = "/mnt/user-data/uploads/BBangIn2nd - 복사본/Assets/Resources/BbangFonts/"
SCR = "/tmp/claude-0/-home-claude/fd22fc7a-f823-51fc-b18c-21cbd3bcdafb/scratchpad/"
BASE = "/mnt/user-data/uploads/BBangIn2nd - 복사본/ClaudeTools/bridge/shots/base7.png"

def font(kind, size):
    f = {"body": "Galmuri11.ttf", "bold": "Galmuri11-Bold.ttf", "display": "Galmuri14.ttf"}[kind]
    return ImageFont.truetype(FONTS + f, size)

SPR = {k: v.image() for k, v in ui7.build().items()} if False else None

def load():
    import os
    out = {}
    for name in ["frame", "frame_plain", "plate", "slot", "inset", "btn_normal", "btn_primary", "keycap", "note", "pin", "scroll",
                 "dial", "dial_ring", "bar_frame", "bar_fill", "digit", "divider", "ribbon"]:
        out[name] = Image.open(ui7.OUT + name + ".png").convert("RGBA")
    return out

def nine(img, b, w, h, s=3, tile=True):
    """9조각 그리기. b=(l,t,r,b) 텍셀, w,h 화면 픽셀, s=배율. 가장자리 · 가운데는 타일 반복."""
    l, t, r, bt = b
    W, H = img.size
    img = img.resize((W * s, H * s), Image.NEAREST)
    l, t, r, bt = l * s, t * s, r * s, bt * s
    W, H = W * s, H * s
    out = Image.new("RGBA", (w, h))
    def part(x0, y0, x1, y1): return img.crop((x0, y0, x1, y1))
    def fill(src, dx0, dy0, dw, dh):
        if dw <= 0 or dh <= 0: return
        sw, sh = src.size
        if not tile:
            out.alpha_composite(src.resize((dw, dh), Image.NEAREST), (dx0, dy0)); return
        for yy in range(0, dh, sh):
            for xx in range(0, dw, sw):
                piece = src.crop((0, 0, min(sw, dw - xx), min(sh, dh - yy)))
                out.alpha_composite(piece, (dx0 + xx, dy0 + yy))
    cw, ch = w - l - r, h - t - bt
    fill(part(l, t, W - r, H - bt), l, t, cw, ch)
    fill(part(l, 0, W - r, t), l, 0, cw, t)
    fill(part(l, H - bt, W - r, H), l, h - bt, cw, bt)
    fill(part(0, t, l, H - bt), 0, t, l, ch)
    fill(part(W - r, t, W, H - bt), w - r, t, r, ch)
    out.alpha_composite(part(0, 0, l, t), (0, 0))
    out.alpha_composite(part(W - r, 0, W, t), (w - r, 0))
    out.alpha_composite(part(0, H - bt, l, H), (0, h - bt))
    out.alpha_composite(part(W - r, H - bt, W, H), (w - r, h - bt))
    return out

def shadow(canvas, box_img, pos, off=6, alpha=90):
    sh = Image.new("RGBA", box_img.size, (0, 0, 0, 0))
    a = box_img.split()[3].point(lambda v: alpha if v > 0 else 0)
    sh.putalpha(a)
    canvas.alpha_composite(sh, (pos[0] + off, pos[1] + off))

def text(d, xy, s, f, fill, anchor="la", outline=None):
    if outline:
        for ox in (-2, 0, 2):
            for oy in (-2, 0, 2):
                if ox or oy: d.text((xy[0] + ox, xy[1] + oy), s, font=f, fill=outline, anchor=anchor)
    d.text(xy, s, font=f, fill=fill, anchor=anchor)

INK = ui7.hx(0x3A1E0E); INK2 = ui7.hx(0x6B3F1E); PAPER = ui7.hx(0xFFF1D2)

def icon_png(name, size, color):
    """게임 아이콘 대신 시안용 간단 그림(원 · 네모)."""
    im = Image.new("RGBA", (size, size))
    d = ImageDraw.Draw(im)
    if name == "heart":
        d.polygon([(size * .5, size * .9), (size * .08, size * .45), (size * .92, size * .45)], fill=color)
        d.ellipse((size * .06, size * .15, size * .52, size * .6), fill=color); d.ellipse((size * .48, size * .15, size * .94, size * .6), fill=color)
    elif name == "coin":
        d.ellipse((2, 2, size - 3, size - 3), fill=color); d.ellipse((size * .3, size * .3, size * .7, size * .7), outline=(255, 240, 200, 255), width=3)
    else:
        d.rectangle((3, 3, size - 4, size - 4), fill=color)
    return im.resize((size // 3, size // 3), Image.NEAREST).resize((size, size), Image.NEAREST)

def mock(out="mock7"):
    S = load()
    base = Image.open(BASE).convert("RGBA")
    # 옛 HUD를 덮기 위해 가운데 땅 조각으로 위쪽을 덮습니다.
    cv = base.copy()
    patch = base.crop((700, 520, 1300, 760))
    for y in range(0, 300, 240):
        for x in range(0, 1920, 600): cv.paste(patch, (x, y))
    cv.paste(base.crop((0, 600, 1920, 900)), (0, 700))
    d = ImageDraw.Draw(cv)

    # ── 왼쪽 위: 체력 · 돈 상자 ───────────────────────────
    box = nine(S["frame"], (10, 10, 10, 10), 480, 162)
    shadow(cv, box, (24, 20)); cv.alpha_composite(box, (24, 20))
    hx0, hy0 = 24 + 36, 20 + 34
    cv.alpha_composite(icon_png("heart", 36, ui7.hx(0xD8432C)), (hx0, hy0 - 2))
    bf = nine(S["bar_frame"], (4, 4, 4, 4), 360, 30)
    cv.alpha_composite(bf, (hx0 + 48, hy0))
    fill = nine(S["bar_fill"], (0, 1, 0, 1), int((360 - 24) * .72), 12, 3, tile=True).convert("RGBA")
    tint = Image.new("RGBA", fill.size, ui7.hx(0xFF6A4A)); fill = Image.composite(Image.blend(fill, tint, .55), fill, fill.split()[3])
    cv.alpha_composite(fill, (hx0 + 48 + 12, hy0 + 9))
    # 기력(달리기) 가는 줄
    sf = Image.new("RGBA", (int(336 * .9), 6), ui7.hx(0xF7CB85))
    cv.alpha_composite(sf, (hx0 + 60, hy0 + 36))
    # 돈: 동전 + 숫자 칸
    cy = hy0 + 56
    cv.alpha_composite(icon_png("coin", 36, ui7.hx(0xF0B030)), (hx0, cy))
    digits = "0003946"
    for i, ch in enumerate(digits):
        dg = S["digit"].resize((21, 33), Image.NEAREST)
        cv.alpha_composite(dg, (hx0 + 48 + i * 24, cy))
        lead = i < len(digits) - len(digits.lstrip("0"))
        text(d, (hx0 + 48 + i * 24 + 10, cy + 17), ch, font("display", 26), (120, 80, 50, 255) if lead else PAPER, "mm")

    # ── 가운데 위: 시계 원판 ─────────────────────────────
    dial = S["dial"].resize((S["dial"].width * 3, S["dial"].height * 3), Image.NEAREST)
    ring = S["dial_ring"].resize(dial.size, Image.NEAREST)
    cxp, cyp = 960, -8
    ox, oy = cxp - dial.width // 2, cyp - dial.height // 2
    shadow(cv, dial, (ox, oy), 6, 80)
    cv.alpha_composite(dial, (ox, oy))
    # 진행: 9시에서 6시 쪽으로 .38만큼
    prog = .38
    mask = Image.new("L", ring.size, 0)
    md = ImageDraw.Draw(mask)
    md.pieslice((0, 0, ring.width, ring.height), 180 - prog * 180, 180, fill=255)
    cv.paste(ring, (ox, oy), Image.composite(ring, Image.new("RGBA", ring.size), mask).split()[3])
    # 해 표시
    a = math.pi - prog * math.pi
    rr = (66 - 9.2) * 3
    mx, my = cxp + math.cos(a) * rr, cyp + math.sin(a) * rr
    d.ellipse((mx - 16, my - 16, mx + 16, my + 16), fill=ui7.hx(0xFFE08A), outline=ui7.hx(0x2B1408), width=3)
    text(d, (960, 12), "낮 · 오전", font("bold", 22), INK2, "mt")
    text(d, (960, 40), "2일차  짐승의 날", font("bold", 26), INK, "mt")
    text(d, (960, 76), "08:10", font("display", 48), INK, "mt")

    # ── 오른쪽 위: 미니맵 ───────────────────────────────
    mm = nine(S["frame_plain"], (10, 10, 10, 10), 300, 300)
    mapimg = base.crop((1140, 185, 1320, 365)).resize((252, 252), Image.NEAREST)
    shadow(cv, mm, (1920 - 24 - 300, 20))
    cv.alpha_composite(mm, (1920 - 24 - 300, 20))
    cv.alpha_composite(mapimg.resize((246, 246)), (1920 - 24 - 300 + 27, 20 + 27))
    # 위치 명판
    pl = nine(S["plate"], (5, 5, 5, 5), 300, 54)
    cv.alpha_composite(pl, (1920 - 24 - 300, 330))
    text(d, (1920 - 24 - 150, 357), "사과 과수원", font("bold", 24), PAPER, "mm")
    # 단추 셋
    for i in range(3):
        bt = nine(S["btn_normal"], (5, 5, 5, 7), 60, 64)
        cv.alpha_composite(bt, (1920 - 24 - 60 - i * 68, 396))

    # ── 주문서 쪽지 ─────────────────────────────────────
    nt = nine(S["note"], (6, 6, 6, 6), 300, 170)
    shadow(cv, nt, (40, 196), 5, 70)
    cv.alpha_composite(nt, (40, 196))
    pn = S["pin"].resize((21, 27), Image.NEAREST)
    cv.alpha_composite(pn, (40 + 140, 186))
    text(d, (64, 222), "주문서", font("bold", 22), INK2)
    for i, (have, need, pay) in enumerate(((0, 4, 280), (0, 2, 130))):
        yy = 262 + i * 44
        d.rectangle((64, yy, 64 + 34, yy + 34), fill=ui7.hx(0xC0703A))
        text(d, (112, yy + 17), f"{have}/{need}", font("bold", 26), INK, "lm")
        text(d, (310, yy + 17), f"{pay}", font("bold", 22), INK2, "rm")

    # ── 아래: 가방 ─────────────────────────────────────
    n = 8; slot = 84
    tb = nine(S["frame"], (10, 10, 10, 10), n * (slot + 6) + 48, slot + 54)
    tx = 960 - tb.width // 2; ty = 1080 - 24 - tb.height
    shadow(cv, tb, (tx, ty)); cv.alpha_composite(tb, (tx, ty))
    for i in range(n):
        sl = nine(S["slot"], (5, 5, 5, 5), slot, slot)
        cv.alpha_composite(sl, (tx + 27 + i * (slot + 6), ty + 27))
    tab = nine(S["plate"], (5, 5, 5, 5), 110, 42)
    cv.alpha_composite(tab, (tx + 24, ty - 34))
    text(d, (tx + 24 + 55, ty - 13), "0/8", font("bold", 22), PAPER, "mm")

    # ── 지역 두루마리 ───────────────────────────────────
    sc = nine(S["scroll"], (11, 0, 11, 0), 760, 36 * 4, 4)
    cv.alpha_composite(sc, (960 - 380, 300))
    text(d, (960, 300 + 58), "잿빛 화산", font("display", 72), INK, "mm")
    text(d, (960, 300 + 108), "뜨거운 재 위로 불씨가 날린다", font("bold", 24), INK2, "mm")

    cv.save(SCR + out + "_color.png")
    g = cv.convert("RGB")
    px = g.load()
    for y in range(g.height):
        for x in range(g.width):
            r, gg, b = px[x, y]
            v = (77 * r + 150 * gg + 29 * b) >> 8
            px[x, y] = (v, v, v)
    g.save(SCR + out + "_gray.png")

if __name__ == "__main__":
    mock()
    print("ok")
