# 14차 피드백: 고급 재료(바깥 지역 채집물 · 희귀 고기)만으로 만드는 요리 19종.
# - 18종은 핵심 재료를 처음 손에 넣으면 떠오르고(unlockOnFind), 1종(숲 너머 만찬)은 연구로만 배워요.
# - 아이콘은 icons3.py가 만든 bbang_icons3.png(여러 스프라이트)에서 가져와요.
# 사용: python3 ClaudeTools/content3.py  → Assets/Bbang/Content/Menus/*.asset(+meta), GameFlowSettings 목록 패치
import hashlib, json, os, re, sys

ROOT = "/home/claude/work"
MENU_DIR = f"{ROOT}/Assets/Bbang/Content/Menus"
SETTINGS = f"{ROOT}/Assets/Resources/Bbang/GameFlowSettings.asset"
MENU_SCRIPT = "51fbe7e9135abd14397ffc0062eff021"

STATION = {"도마": 1, "화덕": 2, "오븐": 3, "음료대": 4}
METHOD = {"썰기": 1, "손질": 2, "볶기": 3, "굽기": 4, "끓이기": 5, "젓기": 6, "반죽": 7, "붓기": 8, "담기": 9, "으깨기": 10}
GLASS = {None: 0, "긴잔": 1, "머그": 2, "와인잔": 3, "찻잔": 4, "병": 5, "칵테일잔": 6, "사발": 7}

# (에셋 이름, 요리 이름, 설명, [(재료 에셋, 개수)], 조리대, 방식, 잔, 단계, 값, 해금 재료(없으면 연구), 연구비, 주문 대사)
DISHES = [
    # 잿빛 화산
    ("AshFigRoast", "재 무화과 소금구이", "화산 소금을 뿌려 겉만 바삭하게 구운 무화과.",
     [("AshFig", 2), ("VolcanoSalt", 1)], "화덕", "굽기", None, 3, 1400, "AshFig", 0, ["무화과 구이 하나요!", "짭짤한 무화과요."]),
    ("SulfurChiliSaute", "유황 꽃 불고추 볶음", "코끝이 찡한 꽃잎과 불꽃 고추를 센 불에 볶았다.",
     [("SulfurFlower", 1), ("FireChili", 1)], "화덕", "볶기", None, 3, 1350, "SulfurFlower", 0, ["맵고 향긋한 걸로요!"]),
    ("EmberFigPunch", "불씨 석류 펀치", "석류알이 톡톡 터지는 붉은 펀치.",
     [("EmberPomegranate", 1), ("AshFig", 1)], "음료대", "붓기", "칵테일잔", 4, 1900, "EmberPomegranate", 0, ["석류 펀치 한 잔이요!"]),
    ("ObsidianGoatGrill", "흑요석 버섯 산양 구이", "까만 버섯을 곁들인 두툼한 산양 구이.",
     [("ObsidianMushroom", 1), ("GoatMeat", 1)], "화덕", "굽기", None, 4, 2200, "ObsidianMushroom", 0, ["산양 구이요, 버섯 듬뿍!"]),
    ("PhoenixPotatoStew", "불새 알 감자찜", "용암 감자에 불새 알을 풀어 뭉근히 찐 것.",
     [("PhoenixEgg", 1), ("LavaPotato", 1)], "화덕", "끓이기", None, 5, 2700, "PhoenixEgg", 0, ["불새 알 요리, 되죠?"]),
    # 안개 정글
    ("DurianPudding", "두리안 코코넛 푸딩", "냄새는 세도 한입 먹으면 조용해지는 푸딩.",
     [("Durian", 1), ("Coconut", 1)], "오븐", "반죽", None, 4, 2100, "Durian", 0, ["두리안 푸딩이요. 진짜로요."]),
    ("ChocoBanana", "초코 바나나", "갓 볶은 카카오를 녹여 바나나에 입혔다.",
     [("Banana", 1), ("Cacao", 1)], "도마", "담기", None, 4, 1800, "Cacao", 0, ["초코 바나나 하나요!"]),
    ("MangoSmoothie", "망고 코코넛 스무디", "망고를 코코넛 물에 갈아 만든 스무디.",
     [("Mango", 1), ("Coconut", 1)], "음료대", "붓기", "긴잔", 3, 1500, "Coconut", 0, ["시원한 스무디요!"]),
    # 늪
    ("LotusSteam", "연밥 연근 찜", "연밥과 연근을 한 솥에 쪄 낸 담백한 찜.",
     [("LotusSeed", 1), ("LotusRoot", 1)], "화덕", "끓이기", None, 3, 1450, "LotusSeed", 0, ["연근 찜 부탁해요."]),
    ("BogFrogSaute", "늪 버섯 개구리 볶음", "쫄깃한 늪 버섯과 개구리 다리를 함께 볶았다.",
     [("BogMushroom", 1), ("FrogLeg", 1)], "화덕", "볶기", None, 3, 1350, "BogMushroom", 0, ["늪 버섯 볶음 되나요?"]),
    ("WatercressSalad", "물냉이 연근 샐러드", "아삭한 물냉이에 얇게 썬 연근을 얹었다.",
     [("Watercress", 1), ("LotusRoot", 1)], "도마", "썰기", None, 3, 1200, "Watercress", 0, ["아삭한 샐러드요!"]),
    # 서리 설원
    ("GlacierBingsu", "서리 베리 빙수", "빙하 얼음을 곱게 갈아 서리 베리를 얹었다.",
     [("GlacierIce", 1), ("FrostBerry", 1)], "음료대", "붓기", "사발", 4, 2000, "GlacierIce", 0, ["빙수 한 그릇이요!"]),
    ("SnowHoneyApple", "눈꽃 꿀 사과 조림", "얼음 사과를 눈꽃 꿀에 천천히 졸였다.",
     [("SnowHoney", 1), ("IceApple", 1)], "화덕", "젓기", None, 4, 2100, "SnowHoney", 0, ["달콤한 사과 조림이요."]),
    ("SnowPotatoRoast", "눈감자 이끼 구이", "순록 이끼를 깔고 구운 포슬포슬한 눈감자.",
     [("SnowPotato", 2), ("ReindeerMoss", 1)], "화덕", "굽기", None, 3, 1250, "SnowPotato", 0, ["감자 구이 주세요!"]),
    ("VenisonMintGrill", "사슴 고기 민트 구이", "서리 민트를 얹어 잡내 없이 구운 사슴 고기.",
     [("Venison", 1), ("FrostMint", 1)], "화덕", "굽기", None, 4, 2300, "Venison", 0, ["사슴 고기요, 민트 올려서!"]),
    # 수정 협곡
    ("CrystalClamSteam", "수정 조개 찜", "빛 이끼 위에 수정 조개를 올려 쪘다. 국물이 반짝인다.",
     [("CrystalClam", 1), ("GlowMoss", 1)], "화덕", "끓이기", None, 5, 3200, "CrystalClam", 0, ["그 반짝이는 조개 요리요!"]),
    ("StarFruitPlate", "별빛 과일 접시", "별사탕 열매와 수정 포도를 보기 좋게 썰어 담았다.",
     [("StarFruit", 1), ("CrystalGrape", 1)], "도마", "썰기", None, 4, 2300, "StarFruit", 0, ["반짝이는 과일로요!"]),
    ("MoonMushroomGrill", "달빛 버섯 구이", "은은하게 빛나는 버섯을 통째로 구웠다.",
     [("MoonMushroom", 1), ("GlowMoss", 1)], "화덕", "굽기", None, 4, 2200, "MoonMushroom", 0, ["달빛 버섯 구이요!"]),
    # 세 지역 재료를 모은 특선(연구)
    ("WildFeast", "숲 너머 만찬", "설원 · 정글 · 화산에서 가져온 것만으로 차린 한 상.",
     [("Venison", 1), ("Durian", 1), ("ObsidianMushroom", 1)], "도마", "담기", None, 6, 5200, None, 8000, ["제일 비싼 걸로 주세요."]),
]


def guid(key):
    return hashlib.md5(("bbang7/" + key).encode()).hexdigest()


def yq(s):
    """유니티 YAML 문자열(따옴표 + \\u 이스케이프)."""
    return json.dumps(s, ensure_ascii=True)


def item_guids():
    out = {}
    for base in (f"{ROOT}/Assets/Bbang/Content/Items",):
        for f in os.listdir(base):
            if f.endswith(".asset"):
                meta = open(os.path.join(base, f + ".meta"), encoding="utf-8").read()
                out[f[:-6]] = re.search(r"guid: ([0-9a-f]+)", meta).group(1)
    return out


def main():
    items = item_guids()
    icons = json.load(open(f"{ROOT}/ClaudeTools/icons3_index.json", encoding="utf-8"))
    sheet = icons["guid"]
    made = []
    for key, name, desc, recipe, station, method, glass, tier, price, unlock, research, chat in DISHES:
        for it, _ in recipe:
            if it not in items: sys.exit("missing item " + it)
        idx = icons["index"][key]
        rec = "".join(f"  - item: {{fileID: 11400000, guid: {items[it]}, type: 2}}\n    count: {n}\n" for it, n in recipe)
        uof = f"{{fileID: 11400000, guid: {items[unlock]}, type: 2}}" if unlock else "{fileID: 0}"
        text = f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {MENU_SCRIPT}, type: 3}}
  m_Name: {key}
  m_EditorClassIdentifier: Assembly-CSharp::MenuSO
  menuName: {yq(name)}
  description: {yq(desc)}
  sprite: {{fileID: {21300000 + 2 * idx}, guid: {sheet}, type: 3}}
  price: {price}
  rank: 0
  recipe:
{rec}  itemSOList: []
  cookingSeconds: 3
  station: {STATION[station]}
  unlockPrice: {research}
  findableNote: 0
  tier: {tier}
  cookMethod: {METHOD[method]}
  glass: {GLASS[glass]}
  unlockOnFind: {uof}
  prefab: {{fileID: 0}}
  enemyChat:
""" + "".join(f"  - {yq(c)}\n" for c in chat)
        path = f"{MENU_DIR}/{key}.asset"
        open(path, "w", encoding="utf-8").write(text)
        g = guid("menu14/" + key)
        open(path + ".meta", "w", encoding="utf-8").write(
            f"fileFormatVersion: 2\nguid: {g}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
        made.append(g)
    # GameFlowSettings 요리 목록 끝에 붙입니다(이미 있으면 건너뜀).
    s = open(SETTINGS, encoding="utf-8").read()
    m = re.search(r"\n  menus:\n((?:  - \{[^\n]*\}\n)+)", s)
    block = m.group(1)
    add = "".join(f"  - {{fileID: 11400000, guid: {g}, type: 2}}\n" for g in made if g not in block)
    s = s[:m.end(1)] + add + s[m.end(1):]
    open(SETTINGS, "w", encoding="utf-8").write(s)
    print(len(made), "menus,", add.count("\n"), "added to settings")


if __name__ == "__main__":
    main()
