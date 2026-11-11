# 15차: 사용자가 준 몬스터 그림(검은 실루엣 두 장씩 · 기본 / 반응)을 손님 그림으로 잘라 넣습니다.
# - 흰 바탕 중 가장자리와 이어진 곳만 투명하게 오리고(눈 · 입 같은 안쪽 흰 칠은 그대로),
#   덩어리를 둘로 나눠(작은 조각은 가까운 쪽에 붙임) 왼쪽/위 = 기본(_a), 오른쪽/아래 = 반응(_b)으로 씁니다.
# - 밤 식당이 어두워 검은 몸이 묻히지 않게 바깥에 얇은 종이색 테를 둘러요.
# - 기존 손님(monster_00~19)과 같은 크기(185px = 1칸, 발 기준 피벗)로 맞춥니다.
# 사용: python3 ClaudeTools/guests15.py <그림 폴더>  → Assets/Bbang/Art/Guests/monster_20~34_a/b.png(+ Single 메타)
import hashlib, os, sys
import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = "/home/claude/work"
OUT = f"{ROOT}/Assets/Bbang/Art/Guests"
META_TEMPLATE = f"{ROOT}/ClaudeTools/guest_meta_template.txt"

# (파일, 이름, 나누는 방향 'x' | 'y' | 'd'(대각), 기본이 앞쪽인지, 최대 높이 px[, 뚫린 틈 최대 넓이])
# 뚫린 틈: 다리가 엇갈려 생긴 닫힌 흰 틈(거미)은 이 넓이(원본 px)보다 크면 투명하게 둡니다. 눈 · 입 같은 작은 흰 칠은 남아요.
SOURCES = [
    ("001ba4d8-image.png", "꼬물이", "y", True, 150),
    ("04f53e5f-image.png", "팔뚝이", "y", True, 200),
    ("28420a17-image.png", "늑대냥", "d", True, 205),
    ("2bfa9597-image.png", "망토귀신", "x", True, 200),
    ("45e1e24b-image.png", "세모머리", "x", True, 215),
    ("4cbd6432-image.png", "까만냥", "x", True, 170),
    ("4d046360-image.png", "네모씨", "x", True, 190),
    ("4fa28957-image.png", "입술이", "d", True, 150),
    ("61bed811-image.png", "외눈문어", "d", False, 165),
    ("6dda3e65-image.png", "꼬마마녀", "x", True, 195),
    ("73ef8bf2-image.png", "세다리", "x", False, 185),
    ("8f97acd7-image.png", "눈알거미", "d", True, 185, 400),
    ("a571223d-image.png", "고개숙이", "x", True, 205),
    ("a7a50fd6-image.png", "가시별", "d", True, 165),
    ("c0893435-image.png", "왕눈물고기", "x", True, 210),
    # 나중에 따로 받은 네 장(중절모 · 울상 · 방긋이 · 눈알 넷). 눈알은 한 장에 네 마리라 위 · 아래 두 쌍으로 잘라 써요.
    ("b0eb0ae3-image.png", "중절모씨", "d", True, 205),
    ("a5977590-image.png", "울상이", "d", True, 175),
    ("c21699b7-image.png", "방긋이", "x", True, 195),
    ("@eyeball_top.png", "외눈콩", "x", True, 185),
    ("@eyeball_bottom.png", "삐죽눈", "x", True, 185),
]
EXTRA_DIR = f"{ROOT}/ClaudeTools/guests15_src"
MAX_W = 176
RIM = 3          # 종이색 테(px, 최종 크기 기준)
PAPER = (255, 236, 196)
FIRST_INDEX = 20


def load_gray(path):
    im = Image.open(path).convert("RGBA")
    bg = Image.new("RGBA", im.size, (255, 255, 255, 255))
    bg.alpha_composite(im)
    return np.asarray(bg.convert("L")).astype(np.float32)


def figures(gray, split, gap=None):
    """몸(안쪽 흰 칠 포함) 마스크 두 개와 가장자리 부드러운 알파를 돌려줍니다."""
    ink = gray < 200
    # 얇은 선(성게 외곽선)도 막히도록 한 번 두껍게 해서 바깥을 찾습니다.
    wall = ndimage.binary_dilation(ink, iterations=1)
    free = ~wall
    lab, n = ndimage.label(free)
    edge = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    outside = np.isin(lab, list(edge))
    if gap:
        sizes0 = ndimage.sum(free, lab, range(1, n + 1))
        big_gaps = [i + 1 for i, a in enumerate(sizes0) if a > gap and (i + 1) not in edge]
        outside |= np.isin(lab, big_gaps)
    body = ~outside
    blobs, m = ndimage.label(body, structure=np.ones((3, 3)))
    sizes = ndimage.sum(body, blobs, range(1, m + 1))
    order = np.argsort(sizes)[::-1]
    big = [order[0] + 1, order[1] + 1] if m >= 2 else [1]
    cents = {i: np.array(ndimage.center_of_mass(body, blobs, i)) for i in range(1, m + 1)}
    groups = {b: np.zeros_like(body) for b in big}
    for i in range(1, m + 1):
        if sizes[i - 1] < 12: continue
        target = min(big, key=lambda b: np.linalg.norm(cents[i] - cents[b])) if i not in big else i
        groups[target] |= blobs == i
    masks = list(groups.values())
    def key(mask):
        cy, cx = ndimage.center_of_mass(mask)
        return cx if split == "x" else cy if split == "y" else cx + cy
    masks.sort(key=key)
    # 바깥 테두리의 부드러운 가장자리: 바깥쪽 픽셀은 어두운 만큼만 남깁니다.
    soft = np.clip((255 - gray) / 255.0, 0, 1)
    return masks, soft


def cut(gray, mask, soft):
    grow = ndimage.binary_dilation(mask, iterations=2)
    alpha = np.where(mask, 1.0, np.where(grow, soft, 0.0))
    ys, xs = np.nonzero(alpha > .02)
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    rgb = np.repeat(gray[y0:y1, x0:x1, None], 3, axis=2)
    # 바깥 가장자리 픽셀은 먹색으로(흰 바탕이 섞여 번지지 않게)
    fringe = ~mask[y0:y1, x0:x1]
    rgb[fringe] = 0
    a = alpha[y0:y1, x0:x1]
    return np.dstack([rgb, a * 255]).astype(np.uint8)


def fit(rgba, s):
    im = Image.fromarray(rgba, "RGBA")
    w, h = max(1, round(im.width * s)), max(1, round(im.height * s))
    # 미리 곱한 알파로 줄여야 가장자리에 흰 테가 안 생겨요.
    pre = np.asarray(im).astype(np.float32)
    pre[..., :3] *= pre[..., 3:4] / 255.0
    small = Image.fromarray(pre.clip(0, 255).astype(np.uint8), "RGBA").resize((w, h), Image.LANCZOS)
    a = np.asarray(small).astype(np.float32)
    al = a[..., 3:4]
    a[..., :3] = np.where(al > 0, a[..., :3] * 255.0 / np.maximum(al, 1), 0)
    return a.clip(0, 255).astype(np.uint8)


def rim(rgba):
    """바깥에 얇은 종이색 테를 둘러요(몸 알파를 넓혀 그 아래 깔기)."""
    pad = RIM + 2
    h, w = rgba.shape[:2]
    canvas = np.zeros((h + pad * 2, w + pad * 2, 4), np.uint8)
    canvas[pad:pad + h, pad:pad + w] = rgba
    a = canvas[..., 3].astype(np.float32) / 255.0
    solid = a > .5
    ring = ndimage.distance_transform_edt(~solid)
    halo = np.clip(RIM + .5 - ring, 0, 1)
    out = np.zeros_like(canvas, dtype=np.float32)
    out[..., 0], out[..., 1], out[..., 2] = PAPER
    out[..., 3] = halo * 255
    # 위에 원래 그림을 덮어요.
    src = canvas.astype(np.float32)
    sa = src[..., 3:4] / 255.0
    out[..., :3] = src[..., :3] * sa + out[..., :3] * (1 - sa)
    out[..., 3] = np.maximum(out[..., 3], src[..., 3])
    return out.clip(0, 255).astype(np.uint8)


def meta(path, key, rgba):
    """monster_00_a 메타를 틀로(Single · 185px) 발끝 피벗을 맞춰 씁니다."""
    import re
    tmpl = open(META_TEMPLATE, encoding="utf-8").read()
    g = hashlib.md5(("bbang15/guest/" + key).encode()).hexdigest()
    sid = hashlib.md5(("bbang15/spriteid/" + key).encode()).hexdigest()[:16] + "0800000000000000"
    rows = np.nonzero(rgba[..., 3].max(axis=1) > 128)[0]
    feet = rgba.shape[0] - 1 - rows.max()
    py = round((feet + 1) / rgba.shape[0], 5)
    tmpl = re.sub(r"guid: [0-9a-f]+", "guid: " + g, tmpl, count=1)
    tmpl = re.sub(r"spritePivot: \{x: 0.5, y: [0-9.]+\}", f"spritePivot: {{x: 0.5, y: {py}}}", tmpl)
    tmpl = re.sub(r"spriteID: [0-9a-f]+", "spriteID: " + sid, tmpl)
    open(path + ".meta", "w", encoding="utf-8").write(tmpl)
    return g


def split_eyeballs(src_dir):
    """눈알 네 마리 그림을 위 · 아래 두 장(각 두 마리)으로 나눠 guests15_src에 둡니다."""
    im = Image.open(os.path.join(src_dir, "3bb18ea0-image.png")).convert("RGBA")
    bg = Image.new("RGBA", im.size, (255, 255, 255, 255))
    bg.alpha_composite(im)
    g = np.asarray(bg.convert("L"))
    rows = np.nonzero((g < 128).any(axis=1))[0]
    # 위 · 아래 사이에서 잉크가 없는 줄의 가운데를 경계로
    ink_rows = (g < 128).any(axis=1)
    mid = im.height // 2
    blank = [y for y in range(int(im.height * .35), int(im.height * .65)) if not ink_rows[y]]
    cut = blank[len(blank) // 2] if blank else mid
    os.makedirs(EXTRA_DIR, exist_ok=True)
    bg.crop((0, 0, im.width, cut)).convert("RGB").save(os.path.join(EXTRA_DIR, "eyeball_top.png"))
    bg.crop((0, cut, im.width, im.height)).convert("RGB").save(os.path.join(EXTRA_DIR, "eyeball_bottom.png"))


def main(src_dir):
    split_eyeballs(src_dir)
    made, seen = [], set()
    for k, src in enumerate(SOURCES):
        fname, name, split, a_first, max_h = src[:5]
        gray = load_gray(os.path.join(EXTRA_DIR, fname[1:]) if fname.startswith("@") else os.path.join(src_dir, fname))
        masks, soft = figures(gray, split, src[5] if len(src) > 5 else None)
        if len(masks) < 2: sys.exit("split failed " + fname)
        pair = masks if a_first else masks[::-1]
        idx = FIRST_INDEX + k
        crops = [cut(gray, mask, soft) for mask in pair]
        # 두 장(기본 · 반응)은 같은 배율로 줄여야 표정이 바뀔 때 몸 크기가 튀지 않아요.
        scale = min(max_h / max(c.shape[0] for c in crops), MAX_W / max(c.shape[1] for c in crops))
        for tag, crop in zip("ab", crops):
            rgba = rim(fit(crop, scale))
            path = f"{OUT}/monster_{idx:02d}_{tag}.png"
            Image.fromarray(rgba, "RGBA").save(path)
            meta(path, f"monster_{idx:02d}_{tag}", rgba)
            made.append((idx, tag, name, rgba.shape[1], rgba.shape[0]))
    for m in made: print(*m)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "/root/.claude/uploads/fd22fc7a-f823-51fc-b18c-21cbd3bcdafb")
