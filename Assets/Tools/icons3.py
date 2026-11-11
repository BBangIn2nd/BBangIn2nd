# 14차 피드백: 고급 재료(바깥 지역 · 희귀 고기)만으로 만드는 요리 19종의 아이콘 시트.
# icons2.py의 재료 그림 · 그리기 도우미(접시 · 그릇 · 잔 · 배지)를 그대로 가져다 씁니다.
# 결과: Assets/Bbang/Art/Icons/bbang_icons3.png (+ .meta, 여러 스프라이트) 와 ClaudeTools/icons3_index.json
import json, os, sys, hashlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import icons2 as ic
from PIL import Image

ROOT = ic.ROOT
CELL = ic.CELL


def grill(im, n=3, k=.82):
    """구운 느낌: 조금 어둡게 + 비스듬한 석쇠 자국."""
    import numpy as np
    from PIL import ImageDraw
    a = np.asarray(im).astype(np.float32)
    a[..., :3] *= k
    base = Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGBA")
    marks = Image.new("L", (CELL, CELL), 0)
    d = ImageDraw.Draw(marks)
    for i in range(n):
        x = 62 + i * 30
        d.line([(x, 60), (x + 30, 140)], fill=255, width=7)
    m = np.asarray(marks) > 0
    b = np.asarray(base).copy()
    inside = b[..., 3] > 200
    sel = m & inside
    b[sel, :3] = (b[sel, :3] * .35).astype(np.uint8)
    return Image.fromarray(b, "RGBA")


def glaze(im, hue=38):
    """조림: 꿀빛으로 물들이고 반짝임."""
    return ic.sparkle(ic.recolor(im, 0, 360, hue, .7, 1.0, min_sat=0.02), 2, (255, 246, 200, 255))


def bingsu(syrup=(150, 60, 120, 255), dots=(120, 40, 110, 255)):
    from PIL import ImageDraw
    im = ic.canvas(); d = ImageDraw.Draw(im)
    d.chord([30 * ic.S, 90 * ic.S, 170 * ic.S, 186 * ic.S], 0, 180, fill=(250, 246, 238, 255), outline=ic.INK, width=6 * ic.S)
    ic.poly(d, [(36, 138), (60, 84), (84, 58), (100, 50), (118, 58), (142, 84), (164, 138)], (240, 248, 255, 255))
    ic.poly(d, [(70, 80), (100, 66), (130, 80), (120, 100), (80, 100)], syrup, outline=None)
    import random
    rnd = random.Random(5)
    for _ in range(9):
        x = rnd.randint(64, 136); y = rnd.randint(86, 128)
        ic.ell(d, x, y, 7, 6, dots, ic.INK, 2)
    return ic.down(im)


def dishes():
    I, _ = ic.build()
    src, recolor, badge, plate, bowl, drink, sparkle, flame = ic.src, ic.recolor, ic.badge, ic.plate_dish, ic.soup_bowl, ic.glass_drink, ic.sparkle, ic.flame
    M = {}
    # 화산
    M["AshFigRoast"] = badge(plate(grill(I["AshFig"])), I["VolcanoSalt"], .42, (112, 108))
    M["SulfurChiliSaute"] = badge(recolor(src(48), 0, 60, 48, 1.1, 1.05), I["SulfurFlower"])
    M["EmberFigPunch"] = drink("칵테일잔", (214, 64, 84, 255), I["EmberPomegranate"])
    M["ObsidianGoatGrill"] = badge(recolor(src(40), 10, 50, 24, .7, .7), I["ObsidianMushroom"])
    M["PhoenixPotatoStew"] = badge(bowl((236, 150, 60, 255), ((252, 214, 110, 255), (180, 70, 40, 255))), I["PhoenixEgg"])
    # 정글
    M["DurianPudding"] = badge(recolor(src(43), 30, 80, 50, 1.1, 1.05), I["Durian"])
    M["ChocoBanana"] = badge(plate(recolor(I["Banana"], 35, 70, 22, .75, .45)), I["Cacao"], .42, (112, 108))
    M["MangoSmoothie"] = drink("긴잔", (250, 196, 80, 255), I["Mango"])
    # 늪
    M["LotusSteam"] = badge(bowl((206, 176, 116, 255), ((236, 218, 188, 255), (150, 190, 100, 255))), I["LotusSeed"])
    M["BogFrogSaute"] = badge(recolor(src(49), 30, 70, 150, .6, .8), I["BogMushroom"])
    M["WatercressSalad"] = badge(recolor(src(41), 60, 170, 135, 1.0, .85), I["Watercress"])
    # 설원
    M["GlacierBingsu"] = badge(bingsu((150, 190, 240, 255), (90, 120, 200, 255)), I["GlacierIce"], .4, (118, 4))
    M["SnowHoneyApple"] = badge(plate(glaze(I["IceApple"])), I["SnowHoney"], .42, (112, 108))
    M["SnowPotatoRoast"] = badge(plate(grill(I["SnowPotato"], 2, .9)), I["ReindeerMoss"], .42, (112, 108))
    M["VenisonMintGrill"] = badge(recolor(src(40), 10, 50, 6, .9, .72), I["FrostMint"])
    # 수정 협곡
    M["CrystalClamSteam"] = badge(bowl((196, 186, 238, 255), ((232, 224, 252, 255), (150, 228, 226, 255))), I["CrystalClam"])
    M["StarFruitPlate"] = badge(plate(I["StarFruit"]), I["CrystalGrape"], .42, (112, 108))
    M["MoonMushroomGrill"] = badge(plate(grill(I["MoonMushroom"], 2, .9)), I["GlowMoss"], .42, (112, 108))
    # 세 지역 재료를 모은 만찬
    M["WildFeast"] = sparkle(badge(recolor(src(40), 10, 50, 20, .9, .9), I["Durian"], .38, (4, 8)), 2)
    return M


SPRITE_ENTRY = """    - serializedVersion: 2
      name: {name}
      rect:
        serializedVersion: 2
        x: {x}
        y: {y}
        width: {w}
        height: {h}
      alignment: 0
      pivot: {{x: 0.5, y: 0.5}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData:
      outline: []
      physicsShape: []
      tessellationDetail: 0
      bones: []
      spriteID: {sid}
      internalID: {iid}
      vertices: []
      indices:
      edges: []
      weights: []
"""


def write_meta(png_path, names, cols, rows):
    """bbang_icons2.png.meta를 틀로 여러 스프라이트 메타를 만듭니다(guid · 스프라이트 id는 이름으로 고정)."""
    tmpl = open(f"{ROOT}/Assets/Bbang/Art/Icons/bbang_icons2.png.meta", encoding="utf-8").read()
    rel = os.path.relpath(png_path, ROOT)
    guid = hashlib.md5(("bbang7/sprite/" + rel).encode()).hexdigest()
    head, rest = tmpl.split("  internalIDToNameTable:\n", 1)
    _, rest = rest.split("  externalObjects: {}\n", 1)
    table = "".join(f"  - first:\n      213: {21300000 + 2 * i}\n    second: {n}\n" for i, n in enumerate(names))
    body = "  externalObjects: {}\n" + rest
    pre, post = body.split("    sprites:\n", 1)
    _, post = post.split("    outline: []\n    customData: \n", 1)
    entries = ""
    for i, n in enumerate(names):
        c, r = i % cols, i // cols
        sid = hashlib.md5(("bbang14/spriteid/" + n).encode()).hexdigest()[:16] + "0800000000000000"
        entries += SPRITE_ENTRY.format(name=n, x=c * CELL, y=(rows - 1 - r) * CELL, w=CELL, h=CELL, sid=sid, iid=21300000 + 2 * i)
    post = "    outline: []\n    customData: \n" + post
    npre, npost = post.split("    nameFileIdTable:\n", 1)
    # 기존 표 줄들을 새 표로 바꿉니다.
    lines = npost.split("\n")
    k = 0
    while k < len(lines) and lines[k].startswith("      "):
        k += 1
    name_table = "".join(f"      {n}: {21300000 + 2 * i}\n" for i, n in enumerate(names))
    out = head.replace(head.split("\n")[1], "guid: " + guid) + "  internalIDToNameTable:\n" + table + pre + "    sprites:\n" + entries + npre + "    nameFileIdTable:\n" + name_table + "\n".join(lines[k:])
    open(png_path + ".meta", "w", encoding="utf-8").write(out)
    return guid


def main():
    M = dishes()
    names = list(M)
    cols = 10
    rows = (len(names) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * CELL, rows * CELL), (0, 0, 0, 0))
    for i, n in enumerate(names):
        im = M[n]
        if im.size != (CELL, CELL):
            im = im.resize((CELL, CELL), Image.LANCZOS)
        sheet.alpha_composite(im, ((i % cols) * CELL, (i // cols) * CELL))
    path = f"{ROOT}/Assets/Bbang/Art/Icons/bbang_icons3.png"
    sheet.save(path)
    guid = write_meta(path, names, cols, rows)
    json.dump({"guid": guid, "cols": cols, "rows": rows, "index": {n: i for i, n in enumerate(names)}},
              open(f"{ROOT}/ClaudeTools/icons3_index.json", "w"), indent=1, ensure_ascii=False)
    prev = Image.new("RGBA", sheet.size, (255, 252, 244, 255))
    prev.alpha_composite(sheet)
    prev.convert("RGB").save("/home/claude/icons3_preview.png")
    print(len(names), "icons", sheet.size, guid)


if __name__ == "__main__":
    main()
