# 16차 피드백: 밤 그림자를 쓰러뜨려 얻는 재료 2종과, 그 재료로만 만드는 최고급 요리 5종.
# - 그림자 먹물(301): 밤 그림자(체력 30)를 쓰러뜨리면 하나. 칠흑 고기(302): 자정의 밤 짐승(체력 600)을 쓰러뜨리면 하나(+ 먹물 셋).
# - 요리는 재료를 처음 주우면 떠올라요(unlockOnFind). 아이콘은 icons4.py가 만든 bbang_icons4.png.
# - 재료 번호가 300번대라 보급 상자 덤(200 미만)에는 안 섞여요.
# 사용: python3 ClaudeTools/content4.py  → Assets/Bbang/Content/Items · Menus/*.asset(+meta), GameFlowSettings 목록 패치
import hashlib, json, os, re, sys

ROOT = "/home/claude/work"
ITEM_DIR = f"{ROOT}/Assets/Bbang/Content/Items"
MENU_DIR = f"{ROOT}/Assets/Bbang/Content/Menus"
SETTINGS = f"{ROOT}/Assets/Resources/Bbang/GameFlowSettings.asset"
MENU_SCRIPT = "51fbe7e9135abd14397ffc0062eff021"
ITEM_SCRIPT = "e6db21d8f37d450394e56440bd0464b9"

STATION = {"도마": 1, "화덕": 2, "오븐": 3, "음료대": 4}
METHOD = {"썰기": 1, "손질": 2, "볶기": 3, "굽기": 4, "끓이기": 5, "젓기": 6, "반죽": 7, "붓기": 8, "담기": 9, "으깨기": 10}
GLASS = {None: 0, "긴잔": 1, "머그": 2, "와인잔": 3, "찻잔": 4, "병": 5, "칵테일잔": 6, "사발": 7}

# (에셋 이름, 번호, 이름, 설명, 희귀도(0 흔함 ~ 4 전설), 값)
ITEMS = [
    ("ShadowInk", 301, "그림자 먹물", "밤 그림자가 흩어지며 남긴 먹물. 병 속에서 가끔 눈을 뜬다.", 3, 600),
    ("PitchMeat", 302, "칠흑 고기", "자정의 밤 짐승을 쓰러뜨려야 얻는 고기. 빛을 먹은 듯 새까맣다.", 4, 3000),
]

# (에셋 이름, 요리 이름, 설명, [(재료 에셋, 개수)], 조리대, 방식, 잔, 단계, 값, 해금 재료, 주문 대사)
DISHES = [
    ("ShadowInkPasta", "그림자 먹물 파스타", "그림자 먹물로 버무린 새까만 파스타. 새우가 숨어 있다.",
     [("ShadowInk", 1), ("Flour", 1), ("Shrimp", 1)], "화덕", "볶기", None, 6, 4800, "ShadowInk", ["그 까만 파스타요!", "먹물 파스타 되나요?"]),
    ("InkCampagne", "먹물 치즈 깜파뉴", "먹물 반죽에 치즈를 듬뿍 넣어 구운 까만 빵.",
     [("ShadowInk", 1), ("Flour", 1), ("Cheese", 1)], "오븐", "반죽", None, 6, 4500, "ShadowInk", ["까만 빵 하나요.", "먹물 깜파뉴 주세요!"]),
    ("InkClamRisotto", "먹물 수정 조개 리조또", "수정 조개를 올린 먹물 리조또. 한 숟갈마다 반짝인다.",
     [("ShadowInk", 1), ("Rice", 1), ("CrystalClam", 1)], "화덕", "젓기", None, 6, 6800, "ShadowInk", ["반짝이는 까만 리조또요!"]),
    ("MidnightLatte", "한밤 라떼", "우유에 그림자 먹물과 꿀을 풀었다. 거품 위로 눈이 뜬다.",
     [("ShadowInk", 1), ("Milk", 1), ("Honey", 1)], "음료대", "붓기", "머그", 6, 4200, "ShadowInk", ["한밤 라떼 한 잔이요."]),
    ("PitchSteak", "칠흑 스테이크", "자정의 밤 짐승 고기를 화산 소금만 쳐서 구웠다. 이 숲에서 가장 비싼 접시.",
     [("PitchMeat", 1), ("ShadowInk", 1), ("VolcanoSalt", 1)], "화덕", "굽기", None, 6, 18000, "PitchMeat", ["제일 까맣고 제일 비싼 거요.", "칠흑 스테이크… 정말 있어요?"]),
]

HEADER = """%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 0}
  m_Enabled: 1
  m_EditorHideFlags: 0
"""
META = "fileFormatVersion: 2\nguid: %s\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"


def guid(key):
    return hashlib.md5(("bbang16/" + key).encode()).hexdigest()


def yq(s):
    return json.dumps(s, ensure_ascii=True)


def item_guids():
    out = {}
    for f in os.listdir(ITEM_DIR):
        if f.endswith(".asset") and os.path.exists(os.path.join(ITEM_DIR, f + ".meta")):
            meta = open(os.path.join(ITEM_DIR, f + ".meta"), encoding="utf-8").read()
            out[f[:-6]] = re.search(r"guid: ([0-9a-f]+)", meta).group(1)
    return out


def sprite_ref(icons, key):
    return f"{{fileID: {21300000 + 2 * icons['index'][key]}, guid: {icons['guid']}, type: 3}}"


def patch_list(s, field, guids):
    m = re.search(r"\n  " + field + r":\n((?:  - \{[^\n]*\}\n)+)", s)
    block = m.group(1)
    add = "".join(f"  - {{fileID: 11400000, guid: {g}, type: 2}}\n" for g in guids if g not in block)
    return s[:m.end(1)] + add + s[m.end(1):], add.count("\n")


def main():
    icons = json.load(open(f"{ROOT}/ClaudeTools/icons4_index.json", encoding="utf-8"))
    new_items = []
    for key, iid, name, desc, rarity, price in ITEMS:
        text = HEADER + f"""  m_Script: {{fileID: 11500000, guid: {ITEM_SCRIPT}, type: 3}}
  m_Name: {key}
  m_EditorClassIdentifier: Assembly-CSharp::Key._01.Scripts.Item.ItemSO
  itemID: {iid}
  itemName: {yq(name)}
  itemDesc: {yq(desc)}
  rarity: {rarity}
  purchasePrice: {price}
  gatheringMoneyChance: 0
  gatheringMoneyMin: 0
  gatheringMoneyMax: 0
  minigameData: {{fileID: 0}}
  prefab: {{fileID: 0}}
  sprite: {sprite_ref(icons, key)}
  habitat: 0
  forageWeight: 0
  appearsFromDay: 1
  gatherStyle: 0
"""
        path = f"{ITEM_DIR}/{key}.asset"
        open(path, "w", encoding="utf-8").write(text)
        g = guid("item/" + key)
        open(path + ".meta", "w", encoding="utf-8").write(META % g)
        new_items.append(g)
    items = item_guids()
    new_menus = []
    for key, name, desc, recipe, station, method, glass, tier, price, unlock, chat in DISHES:
        for it, _ in recipe:
            if it not in items: sys.exit("missing item " + it)
        rec = "".join(f"  - item: {{fileID: 11400000, guid: {items[it]}, type: 2}}\n    count: {n}\n" for it, n in recipe)
        text = HEADER + f"""  m_Script: {{fileID: 11500000, guid: {MENU_SCRIPT}, type: 3}}
  m_Name: {key}
  m_EditorClassIdentifier: Assembly-CSharp::MenuSO
  menuName: {yq(name)}
  description: {yq(desc)}
  sprite: {sprite_ref(icons, key)}
  price: {price}
  rank: 0
  recipe:
{rec}  itemSOList: []
  cookingSeconds: 3
  station: {STATION[station]}
  unlockPrice: 0
  findableNote: 0
  tier: {tier}
  cookMethod: {METHOD[method]}
  glass: {GLASS[glass]}
  unlockOnFind: {{fileID: 11400000, guid: {items[unlock]}, type: 2}}
  prefab: {{fileID: 0}}
  enemyChat:
""" + "".join(f"  - {yq(c)}\n" for c in chat)
        path = f"{MENU_DIR}/{key}.asset"
        open(path, "w", encoding="utf-8").write(text)
        g = guid("menu/" + key)
        open(path + ".meta", "w", encoding="utf-8").write(META % g)
        new_menus.append(g)
    s = open(SETTINGS, encoding="utf-8").read()
    s, ni = patch_list(s, "items", new_items)
    s, nm = patch_list(s, "menus", new_menus)
    open(SETTINGS, "w", encoding="utf-8").write(s)
    print(len(new_items), "items", len(new_menus), "menus;", ni, "items and", nm, "menus added to settings")


if __name__ == "__main__":
    main()
