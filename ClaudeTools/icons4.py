# 16차 피드백: 밤 그림자를 쓰러뜨리면 떨어지는 재료(그림자 먹물 · 칠흑 고기)와 그 재료로만 만드는 최고급 요리 5종의 아이콘 시트.
# icons2.py의 원본 음식 그림 · 그리기 도우미(접시 · 잔 · 배지)와 icons3.py의 시트 메타 만들기를 그대로 씁니다.
# 결과: Assets/Bbang/Art/Icons/bbang_icons4.png (+ .meta, 여러 스프라이트) 와 ClaudeTools/icons4_index.json
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import icons2 as ic
import icons3 as ic3
from PIL import Image, ImageDraw

ROOT = ic.ROOT
CELL = ic.CELL
S = ic.S
INK = ic.INK


def darken(im, val=.32, hue=270, sat=.35):
    """색 있는 부분을 모두 먹빛으로(보랏빛이 살짝 도는 짙은 색). 흰 반사광 · 먹선은 그대로."""
    return ic.recolor(im, 0, 360, hue, sat, val, min_sat=0.08)


def shadow_ink():
    """그림자 먹물: 코르크 마개 유리병 안에 출렁이는 먹물, 먹물 속에서 두 눈이 내다봐요."""
    im = ic.canvas(); d = ImageDraw.Draw(im)
    glass = (232, 238, 244, 255)
    # 병 몸통(둥근 아래) + 목
    d.rounded_rectangle([46 * S, 64 * S, 154 * S, 182 * S], radius=36 * S, fill=glass, outline=INK, width=6 * S)
    d.rectangle([78 * S, 34 * S, 122 * S, 70 * S], fill=glass, outline=INK, width=6 * S)
    # 먹물(위가 물결치는 짙은 덩어리)
    ink = (26, 22, 32, 255)
    wave = [(52, 104)]
    for i in range(9):
        x = 52 + i * 12
        wave.append((x + 6, 98 if i % 2 == 0 else 108))
    wave += [(148, 104), (148, 150), (140, 170), (120, 176), (80, 176), (60, 170), (52, 150)]
    d.polygon([(x * S, y * S) for x, y in wave], fill=ink)
    # 두 눈(흰 눈 + 먹 눈동자)
    for cx in (82, 118):
        ic.ell(d, cx, 138, 11, 13, (250, 248, 242, 255), None)
        ic.ell(d, cx + 2, 141, 5, 6, ink, None)
    # 병 테두리를 다시 그어 먹물 위로 선이 보이게
    d.rounded_rectangle([46 * S, 64 * S, 154 * S, 182 * S], radius=36 * S, outline=INK, width=6 * S)
    # 코르크
    d.rounded_rectangle([72 * S, 16 * S, 128 * S, 42 * S], radius=6 * S, fill=(196, 150, 96, 255), outline=INK, width=5 * S)
    # 유리 반짝임
    d.line([(64 * S, 90 * S), (60 * S, 128 * S)], fill=(255, 255, 255, 235), width=6 * S)
    return ic.down(im)


def beast_meat():
    """칠흑 고기: 뼈가 붙은 큰 고깃덩이(원본 햄 그림)를 먹빛으로, 결 사이로 흰 줄."""
    im = darken(ic.src(37), val=.34, hue=280, sat=.4)
    return ic.sparkle(im, 2, (250, 248, 242, 255))


def latte():
    im = ic.canvas(); d = ImageDraw.Draw(im)
    # 손잡이 · 몸통 · 위에서 본 커피 면
    d.arc([128 * S, 84 * S, 176 * S, 150 * S], -90, 90, fill=INK, width=12 * S)
    d.rounded_rectangle([40 * S, 70 * S, 140 * S, 178 * S], radius=14 * S, fill=(250, 246, 238, 255), outline=INK, width=6 * S)
    ic.ell(d, 90, 70, 50, 16, (250, 246, 238, 255))
    ic.ell(d, 90, 72, 42, 11, (40, 32, 44, 255), None)
    # 거품으로 그린 두 눈(그림자 얼굴)
    for cx in (76, 104):
        ic.ell(d, cx, 72, 7, 5, (246, 240, 228, 255), None)
        ic.ell(d, cx + 1, 73, 3, 2.5, (40, 32, 44, 255), None)
    # 김
    for x in (74, 104):
        d.arc([(x - 9) * S, 12 * S, (x + 9) * S, 36 * S], 90, 270, fill=(170, 170, 170, 255), width=4 * S)
        d.arc([(x - 9) * S, 36 * S, (x + 9) * S, 58 * S], 270, 90, fill=(170, 170, 170, 255), width=4 * S)
    return ic.down(im)


def dishes(I):
    src, badge, plate, drink, sparkle = ic.src, ic.badge, ic.plate_dish, ic.glass_drink, ic.sparkle
    M = {}
    ink = I["ShadowInk"]
    # 먹물 파스타: 원본 스파게티를 먹빛 소스로(면은 조금 밝게 남겨 결이 보이게)
    pasta = ic.recolor(src(54), 330, 40, 280, .35, .28, min_sat=.2)      # 붉은 소스 → 먹빛
    pasta = ic.recolor(pasta, 40, 70, 45, .5, .72, min_sat=.2)            # 노란 면 → 조금 어둡게
    M["ShadowInkPasta"] = badge(pasta, ink)
    # 먹물 깜파뉴(빵): 식빵 덩이를 까맣게 + 치즈 배지
    M["InkCampagne"] = badge(sparkle(darken(src(61), .36), 1), I["Cheese"], .42, (108, 104))
    # 먹물 수정 조개 리조또
    M["InkClamRisotto"] = badge(ic.soup_bowl((40, 34, 48, 255), ((240, 236, 226, 255), (206, 196, 240, 255))), I["CrystalClam"])
    # 한밤 라떼(머그, 짙은 먹빛 위에 우유 거품으로 그린 눈 두 개)
    M["MidnightLatte"] = badge(latte(), ink, .42, (108, 104))
    # 칠흑 스테이크(자정의 밤 짐승 고기)
    M["PitchSteak"] = sparkle(badge(darken(src(40), .3, 280, .35), I["PitchMeat"], .44, (104, 100)), 3)
    return M


def main():
    I = {"ShadowInk": shadow_ink(), "PitchMeat": beast_meat()}
    base, _ = ic.build()
    I["Cheese"] = ic.src(0)
    I["CrystalClam"] = base["CrystalClam"]
    M = {"ShadowInk": I["ShadowInk"], "PitchMeat": I["PitchMeat"]}
    M.update(dishes(I))
    names = list(M)
    cols = 10
    rows = (len(names) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * CELL, rows * CELL), (0, 0, 0, 0))
    for i, n in enumerate(names):
        im = M[n]
        if im.size != (CELL, CELL):
            im = im.resize((CELL, CELL), Image.LANCZOS)
        sheet.alpha_composite(im, ((i % cols) * CELL, (i // cols) * CELL))
    path = f"{ROOT}/Assets/Bbang/Art/Icons/bbang_icons4.png"
    sheet.save(path)
    guid = ic3.write_meta(path, names, cols, rows)
    json.dump({"guid": guid, "cols": cols, "rows": rows, "index": {n: i for i, n in enumerate(names)}},
              open(f"{ROOT}/ClaudeTools/icons4_index.json", "w"), indent=1, ensure_ascii=False)
    # 미리보기(흑백 화면에서 어떻게 보이는지도 함께)
    prev = Image.new("RGBA", (sheet.width, sheet.height * 2), (255, 252, 244, 255))
    prev.alpha_composite(sheet)
    gray = Image.new("RGBA", sheet.size, (255, 252, 244, 255))
    gray.alpha_composite(sheet)
    prev.paste(gray.convert("L").convert("RGBA"), (0, sheet.height))
    prev.convert("RGB").save("/tmp/claude-0/icons4_preview.png")
    print(len(names), "icons", sheet.size, guid)


if __name__ == "__main__":
    main()
