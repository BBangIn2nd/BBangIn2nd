# Generates new ItemSO / MenuSO assets and patches existing ones + GameFlowSettings.
import os, re, uuid, json, hashlib
UP = "/mnt/user-data/uploads/BBangIn2nd - 복사본/Assets"
WK = "/home/claude/work/Assets"
SHEET = "7008c94b2b80b9a428550c957ecf47f8"
ITEM_SCRIPT = "e6db21d8f37d450394e56440bd0464b9"
MENU_SCRIPT = "51fbe7e9135abd14397ffc0062eff021"
H = dict(들판=1, 꽃밭=2, 과수원=4, 밭=8, 숲=16, 물가=32)
ST = dict(Auto=0, 도마=1, 화덕=2, 오븐=3, 음료대=4)

def gid(name):  # deterministic guid per asset name so re-runs are stable
    return hashlib.md5(("bbang-content-" + name).encode()).hexdigest()

def icon(idx): return "{fileID: %d, guid: %s, type: 3}" % (21300000 + 2 * idx, SHEET)
def ref(g): return "{fileID: 11400000, guid: %s, type: 2}" % g
def q(s): return json.dumps(s, ensure_ascii=True)

# ── existing assets ──
EXIST_ITEMS = {  # name: (path, guid, habitat, weight)
    "Apple": ("NightTeam/02_SO/Item/Apple.asset", "94b5fce2553ecd641b42a5f3a60c357a", H["과수원"], 10),
    "Meat": ("NightTeam/02_SO/Item/Meat.asset", "e1a2545eab53f4b4e98b3f173f02172d", 0, 0),
    "Pumkin": ("NightTeam/02_SO/Item/Pumkin.asset", "ffa8437300a07f442b6ffd254f80a2e4", H["밭"], 8),
    "Tomato": ("NightTeam/02_SO/Item/Tomato.asset", "325b6b25095cdbb4cbccfeeda3742409", H["밭"], 10),
    "Watermelon": ("NightTeam/02_SO/Item/Watermelon.asset", "9d7851a29164e6c43bd606fb33119e9c", H["밭"], 5),
    "Lemon": ("Key/01.Scripts/SO/Items/Lemon data.asset", "85f54dff8c11758439e308c37385669b", H["과수원"], 7),
}
# ── new ingredients: key, id, 이름, icon, habitat, weight, price, rarity, desc
NEW_ITEMS = [
    ("Carrot", 106, "당근", 17, H["밭"], 10, 40, 0, "달큰하고 아삭한 뿌리채소."),
    ("Potato", 107, "감자", 18, H["밭"] | H["들판"], 10, 40, 0, "튀기고 으깨고, 어디든 어울려요."),
    ("Corn", 108, "옥수수", 19, H["밭"], 6, 50, 0, "알이 꽉 찬 옥수수."),
    ("Wheat", 109, "밀", 20, H["들판"] | H["밭"], 8, 40, 0, "빵과 쿠키의 기본."),
    ("Onion", 110, "양파", 21, H["밭"], 8, 40, 0, "볶을수록 단맛이 나요."),
    ("Cherry", 111, "체리", 25, H["과수원"], 5, 70, 1, "귀한 빨간 열매."),
    ("Orange", 112, "귤", 26, H["과수원"], 8, 50, 0, "새콤달콤한 귤."),
    ("Grape", 113, "포도", 27, H["과수원"] | H["숲"], 5, 70, 1, "숲 가장자리 덩굴에서 자라요."),
    ("Strawberry", 114, "딸기", 29, H["꽃밭"] | H["들판"], 7, 60, 0, "꽃밭 사이에 숨어 있어요."),
    ("Chili", 115, "고추", 30, H["밭"] | H["꽃밭"], 5, 50, 0, "한 입이면 정신이 번쩍."),
    ("Mushroom", 116, "버섯", 31, H["숲"], 12, 50, 0, "그늘진 숲 덤불의 단골."),
    ("Herb", 117, "허브 잎", 33, H["들판"] | H["꽃밭"] | H["숲"], 8, 30, 0, "향긋한 잎. 차로 우려요."),
    ("Egg", 118, "달걀", 35, H["들판"] | H["숲"], 6, 40, 0, "덤불 속 새 둥지에서."),
    ("Fish", 119, "물고기", 9, H["물가"], 10, 80, 0, "연못가 덤불 아래 얕은 물에서."),
    ("Shrimp", 120, "새우", 11, H["물가"], 5, 90, 1, "물가에서 드물게 잡혀요."),
    ("Cabbage", 121, "양배추", 16, H["밭"], 8, 40, 0, "잎이 겹겹이 쌓인 양배추."),
    ("Milk", 122, "우유", 1, 0, 0, 60, 0, "행상인에게서만 살 수 있어요."),
    ("Flour", 123, "밀가루", 8, 0, 0, 50, 0, "행상인에게서만 살 수 있어요."),
    ("Cheese", 124, "치즈", 0, 0, 0, 90, 1, "행상인에게서만 살 수 있어요."),
    ("Rice", 125, "쌀", 6, 0, 0, 50, 0, "행상인에게서만 살 수 있어요."),
]
# 등장 일차: 초반엔 기본 요리 재료만, 날이 갈수록 고급 재료가 퍼집니다.
APPEARS = dict(Apple=1, Lemon=1, Pumkin=1, Tomato=1, Watermelon=1, Wheat=1, Meat=1,
               Corn=2, Herb=2, Orange=2, Potato=2,
               Egg=3, Carrot=3, Onion=3, Cabbage=3, Strawberry=3, Rice=3, Flour=3, Milk=3,
               Mushroom=4, Fish=4, Grape=4, Chili=4,
               Cherry=5, Shrimp=5, Cheese=5)
ITEM_GUID = {k: v[1] for k, v in EXIST_ITEMS.items()}
for k, *_ in NEW_ITEMS: ITEM_GUID[k] = gid("item-" + k)

EXIST_MENUS = {  # key: (path, guid)
    "AppleOne": ("NightTeam/02_SO/Menu/AppleOne.asset", "89bbd56f6e640a744a49467ff8fb5bc1"),
    "AppleJuice": ("NightTeam/02_SO/Menu/AppleJuice.asset", "0a28761bb16e15741830bcf5625b0f07"),
    "DeliciousMeat": ("NightTeam/02_SO/Menu/DeliciousMeat.asset", "0b12a075f7b5d3746b804f02d94181e0"),
    "PumkinJuice": ("NightTeam/02_SO/Menu/PumkinJuice.asset", "97c649558be931946a7c36aecadf69c9"),
    "PumkinOne": ("NightTeam/02_SO/Menu/PumkinOne.asset", "075e1179f87ec92488e51f896a12cfa9"),
    "WatermeloneTomato": ("NightTeam/02_SO/Menu/WatermeloneTomato.asset", "8651349377bcfc042ab524731d5edc17"),
}
WATERMELON_SPRITE = "{fileID: 4022604101939813366, guid: 272a851863ec01a4db7f598d5b3f02ee, type: 3}"
# key, 이름, icon(int or raw), station, [(item,count)], price, unlock, tier, desc, lines
MENUS = [
    ("AppleOne", "사과 조각", 23, "도마", [("Apple", 1)], 250, 0, 1, "껍질째 예쁘게 썬 사과.", ["사과 좀 잘라 주세요.", "달콤한 걸로 주세요."]),
    ("AppleJuice", "사과주스", 5, "음료대", [("Apple", 2)], 500, 0, 1, "사과 두 알을 짜낸 주스.", ["시원한 사과주스 하나!", "목이 말라요. 사과주스요."]),
    ("DeliciousMeat", "고기구이", 40, "화덕", [("Meat", 1)], 450, 0, 1, "숯불 향 가득한 고기.", ["고기 구워 주세요!", "배고파요. 고기요!"]),
    ("PumkinJuice", "호박 수프", 39, "화덕", [("Pumkin", 2)], 550, 0, 1, "뭉근하게 끓인 호박 수프.", ["따뜻한 수프 있어요?", "호박 수프 주세요."]),
    ("PumkinOne", "호박 찜", 28, "화덕", [("Pumkin", 1)], 300, 0, 1, "포슬포슬 찐 호박.", ["호박 찜 하나요.", "부드러운 걸로요."]),
    ("WatermeloneTomato", "수박 화채", "WATERMELON", "음료대", [("Watermelon", 1), ("Tomato", 1)], 550, 0, 1, "수박과 토마토를 띄운 화채.", ["시원한 화채 주세요.", "더워요… 화채요!"]),
    ("Lemonade", "레모네이드", 60, "음료대", [("Lemon", 2)], 450, 0, 1, "톡 쏘는 레몬 음료.", ["레모네이드 하나요!", "상큼한 거 주세요."]),
    ("CornGrill", "군옥수수", 19, "화덕", [("Corn", 1)], 350, 100, 1, "알알이 톡톡 구운 옥수수.", ["군옥수수요!"]),
    ("HerbTea", "허브차", 3, "음료대", [("Herb", 2)], 350, 100, 1, "마음이 편해지는 차.", ["허브차 한 잔이요."]),
    ("OrangeJuice", "귤 주스", 26, "음료대", [("Orange", 2)], 450, 150, 1, "새콤한 귤을 짜낸 주스.", ["귤 주스 주세요."]),
    ("Bread", "식빵", 61, "오븐", [("Wheat", 2)], 400, 0, 1, "갓 구운 폭신한 식빵.", ["빵 냄새가 좋네요. 식빵 하나!"]),
    ("Onigiri", "주먹밥", 42, "도마", [("Rice", 1)], 350, 150, 1, "소박한 주먹밥.", ["주먹밥 하나요."]),
    ("Fries", "감자튀김", 65, "화덕", [("Potato", 2)], 450, 200, 2, "바삭한 감자튀김.", ["감자튀김 주세요!"]),
    ("Cookie", "쿠키", 62, "오븐", [("Wheat", 1), ("Egg", 1)], 450, 200, 2, "버터 향 쿠키.", ["쿠키 있어요?"]),
    ("GrilledFish", "생선구이", 46, "화덕", [("Fish", 1)], 650, 250, 2, "노릇하게 구운 생선.", ["생선구이 한 접시요."]),
    ("StrawberryMilk", "딸기 우유", 36, "음료대", [("Strawberry", 1), ("Milk", 1)], 550, 250, 2, "분홍빛 딸기 우유.", ["딸기 우유요!"]),
    ("VeggieSalad", "채소 샐러드", 41, "도마", [("Cabbage", 1), ("Tomato", 1), ("Carrot", 1)], 650, 300, 2, "아삭한 채소 샐러드.", ["샐러드 하나요.", "가볍게 먹고 싶어요."]),
    ("GrapeJuice", "포도 주스", 4, "음료대", [("Grape", 2)], 600, 300, 2, "진한 포도 주스.", ["포도 주스 주세요."]),
    ("MashedPotato", "감자 퓨레", 43, "화덕", [("Potato", 2), ("Milk", 1)], 650, 300, 2, "부드럽게 으깬 감자.", ["감자 퓨레 주세요."]),
    ("MushroomSaute", "버섯 볶음", 31, "화덕", [("Mushroom", 2), ("Onion", 1)], 600, 350, 2, "향긋한 숲 버섯 볶음.", ["버섯 볶음이요!"]),
    ("Sandwich", "샌드위치", 66, "도마", [("Flour", 1), ("Egg", 1), ("Cabbage", 1)], 750, 400, 2, "속이 꽉 찬 샌드위치.", ["샌드위치 하나 싸 주세요."]),
    ("Hotdog", "핫도그", 67, "화덕", [("Meat", 1), ("Flour", 1)], 750, 400, 2, "고기가 든 핫도그.", ["핫도그요!"]),
    ("ApplePie", "사과 파이", 45, "오븐", [("Apple", 2), ("Flour", 1)], 850, 450, 3, "계피 향 사과 파이.", ["사과 파이 한 조각이요."]),
    ("FriedRice", "채소 볶음밥", 49, "화덕", [("Rice", 1), ("Egg", 1), ("Carrot", 1)], 800, 500, 3, "고슬고슬 볶음밥.", ["볶음밥 주세요!"]),
    ("Pancake", "팬케이크", 64, "오븐", [("Flour", 1), ("Egg", 1), ("Milk", 1)], 850, 500, 3, "시럽을 듬뿍 올린 팬케이크.", ["팬케이크요!"]),
    ("Spaghetti", "토마토 스파게티", 54, "화덕", [("Flour", 1), ("Tomato", 2)], 950, 600, 3, "새콤한 토마토 스파게티.", ["스파게티 하나요."]),
    ("Parfait", "과일 파르페", 58, "음료대", [("Strawberry", 1), ("Cherry", 1), ("Milk", 1)], 950, 600, 3, "과일을 층층이 쌓은 파르페.", ["파르페 주세요!"]),
    ("SpicyBeef", "매운 고기덮밥", 55, "화덕", [("Meat", 1), ("Chili", 1), ("Rice", 1)], 1050, 700, 3, "불맛 나는 매운 덮밥.", ["매운 거 먹고 싶어요!"]),
    ("StrawberryCake", "딸기 케이크", 59, "오븐", [("Strawberry", 2), ("Egg", 1), ("Flour", 1)], 1150, 800, 4, "딸기를 올린 생크림 케이크.", ["케이크 있어요?", "특별한 날이에요. 케이크요!"]),
    ("Curry", "카레라이스", 52, "화덕", [("Rice", 1), ("Potato", 1), ("Carrot", 1), ("Onion", 1)], 1300, 900, 4, "재료를 푹 끓인 카레.", ["카레라이스 주세요."]),
    ("Pizza", "피자", 68, "오븐", [("Flour", 1), ("Tomato", 1), ("Cheese", 1)], 1250, 900, 4, "치즈가 늘어나는 피자.", ["피자 한 판이요!"]),
    ("Burger", "햄버거", 38, "화덕", [("Meat", 1), ("Flour", 1), ("Cabbage", 1), ("Tomato", 1)], 1400, 1000, 4, "두툼한 수제 햄버거.", ["햄버거 주세요!"]),
    ("Seafood", "해물 모둠", 48, "화덕", [("Shrimp", 1), ("Fish", 1), ("Lemon", 1)], 1550, 1200, 4, "물가의 재료로 차린 해물 요리.", ["해물 모둠 부탁해요."]),
    # 특선(연구로만 배움 · 레시피 쪽지로는 나오지 않음): 비싸게 팔리는 대신 연구비가 큽니다.
    ("HerbRoast", "숲 향 통구이", 44, "화덕", [("Meat", 2), ("Herb", 2), ("Potato", 1)], 3600, 9000, 5, "허브를 듬뿍 채워 천천히 구운 통구이. 식당의 자랑.", ["소문난 통구이 주세요!", "그 향 좋은 구이요!"]),
    ("FruitAde", "숲속 과일 에이드", 60, "음료대", [("Cherry", 1), ("Grape", 1), ("Lemon", 1), ("Strawberry", 1)], 3900, 11000, 5, "네 가지 과일을 겹겹이 담은 특선 음료.", ["제일 예쁜 음료요!", "과일 에이드 한 잔!"]),
    ("BaconBrunch", "베이컨 치즈 브런치", 63, "오븐", [("Meat", 1), ("Egg", 2), ("Cheese", 1), ("Flour", 1)], 4200, 13000, 5, "치즈를 녹인 베이컨 브런치 한 판.", ["브런치 세트요!", "치즈 듬뿍이요!"]),
    ("ChefSushi", "셰프의 초밥 한상", 47, "도마", [("Fish", 2), ("Rice", 1), ("Shrimp", 1)], 4800, 15000, 5, "물가 재료로 쥔 초밥 한상.", ["초밥 한상 부탁해요.", "오늘의 초밥이요!"]),
    ("GrandCourse", "숲의 왕 코스", 51, "화덕", [("Meat", 1), ("Fish", 1), ("Cheese", 1), ("Cherry", 1), ("Mushroom", 1)], 8800, 40000, 6, "숲의 모든 것을 한 접시에. 이 식당의 이름을 알린 코스.", ["코스 요리로 주세요.", "숲의 왕 코스요! 기다릴게요."]),
]
MENU_GUID = {k: v[1] for k, v in EXIST_MENUS.items()}
for m in MENUS:
    if m[0] not in MENU_GUID: MENU_GUID[m[0]] = gid("menu-" + m[0])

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
META = """fileFormatVersion: 2
guid: %s
NativeFormatImporter:
  externalObjects: {}
  mainObjectFileID: 11400000
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""

def write(path, text):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    open(path, "w", encoding="utf-8", newline="\n").write(text)

out = []
for key, iid, name, ic, hab, w, price, rarity, desc in NEW_ITEMS:
    body = HEADER + f"""  m_Script: {{fileID: 11500000, guid: {ITEM_SCRIPT}, type: 3}}
  m_Name: {key}
  m_EditorClassIdentifier: Assembly-CSharp::Key._01.Scripts.Item.ItemSO
  itemID: {iid}
  itemName: {q(name)}
  itemDesc: {q(desc)}
  rarity: {rarity}
  purchasePrice: {price}
  gatheringMoneyChance: 0.05
  gatheringMoneyMin: 10
  gatheringMoneyMax: 40
  minigameData: {{fileID: 0}}
  prefab: {{fileID: 0}}
  sprite: {icon(ic)}
  habitat: {hab}
  forageWeight: {w}
  appearsFromDay: {APPEARS.get(key, 1)}
"""
    p = f"{WK}/Bbang/Content/Items/{key}.asset"
    write(p, body); write(p + ".meta", META % ITEM_GUID[key]); out.append(p)

# patch existing items
for key, (rel, g, hab, w) in EXIST_ITEMS.items():
    s = open(f"{UP}/{rel}", encoding="utf-8").read()
    s = re.sub(r"\n  habitat: .*", "", s); s = re.sub(r"\n  forageWeight: .*", "", s); s = re.sub(r"\n  appearsFromDay: .*", "", s)
    s = s.rstrip("\n") + f"\n  habitat: {hab}\n  forageWeight: {w}\n  appearsFromDay: {APPEARS.get(key, 1)}\n"
    write(f"{WK}/{rel}", s); out.append(f"{WK}/{rel}")

def menu_body(key, name, ic, st, ings, price, unlock, tier, desc, lines, template=None):
    sprite = WATERMELON_SPRITE if ic == "WATERMELON" else icon(ic)
    recipe = "\n".join(f"  - item: {ref(ITEM_GUID[i])}\n    count: {c}" for i, c in ings)
    chat = "\n".join(f"  - {q(l)}" for l in lines)
    fields = f"""  menuName: {q(name)}
  description: {q(desc)}
  sprite: {sprite}
  price: {price}
  rank: 0
  recipe:
{recipe}
  itemSOList: []
  cookingSeconds: 3
  station: {ST[st]}
  unlockPrice: {unlock}
  findableNote: {0 if tier >= 5 else 1}
  tier: {tier}
"""
    if template is None:
        return HEADER + f"""  m_Script: {{fileID: 11500000, guid: {MENU_SCRIPT}, type: 3}}
  m_Name: {key}
  m_EditorClassIdentifier: Assembly-CSharp::MenuSO
""" + fields + "  prefab: {fileID: 0}\n  enemyChat:\n" + chat + "\n"
    # existing asset: keep header, m_Script, m_Name, prefab; replace the rest
    head = template.split("  menuName:")[0]
    prefab = re.search(r"\n  prefab: (.*)", template)
    return head + fields + f"  prefab: {prefab.group(1) if prefab else '{fileID: 0}'}\n  enemyChat:\n" + chat + "\n"

for m in MENUS:
    key = m[0]
    if key in EXIST_MENUS:
        rel = EXIST_MENUS[key][0]
        t = open(f"{UP}/{rel}", encoding="utf-8").read()
        write(f"{WK}/{rel}", menu_body(*m, template=t)); out.append(f"{WK}/{rel}")
    else:
        p = f"{WK}/Bbang/Content/Menus/{key}.asset"
        write(p, menu_body(*m)); write(p + ".meta", META % MENU_GUID[key]); out.append(p)

# GameFlowSettings: items & menus arrays
s = open(f"{UP}/Resources/Bbang/GameFlowSettings.asset", encoding="utf-8").read()
items = [EXIST_ITEMS[k][1] for k in EXIST_ITEMS] + [ITEM_GUID[k] for k, *_ in NEW_ITEMS]
menus = [MENU_GUID[m[0]] for m in MENUS]
s = re.sub(r"  items:\n(  - \{[^\n]*\}\n)+", "  items:\n" + "".join(f"  - {ref(g)}\n" for g in items), s)
s = re.sub(r"  menus:\n(  - \{[^\n]*\}\n)+", "  menus:\n" + "".join(f"  - {ref(g)}\n" for g in menus), s)
write(f"{WK}/Resources/Bbang/GameFlowSettings.asset", s)
print(len(out), "assets;", len(items), "items;", len(menus), "menus")
json.dump({"items": ITEM_GUID, "menus": MENU_GUID}, open("/home/claude/tools/content_guids.json", "w"), indent=1)
