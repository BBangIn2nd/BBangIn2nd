# 6차 피드백 콘텐츠: 바깥 지역 재료 45종 + 짐승 고기 8종 + 새 요리 30종, 기존 요리의 조리 방식 · 잔 지정.
# 먼저 icons2.py 로 아이콘 시트를 만든 뒤 실행합니다.
#   python3 ClaudeTools/icons2.py && python3 ClaudeTools/content2.py
import os, re, json, hashlib

UP = "/mnt/user-data/uploads/BBangIn2nd - 복사본/Assets"   # 기기에서 가져온 원본(기존 에셋 머리말 · 설정)
WK = "/home/claude/work/Assets"
ITEM_SCRIPT = "e6db21d8f37d450394e56440bd0464b9"
MENU_SCRIPT = "51fbe7e9135abd14397ffc0062eff021"
OLD_SHEET = "7008c94b2b80b9a428550c957ecf47f8"
ICON_PNG = "Bbang/Art/Icons/bbang_icons2.png"
NEW_SHEET = hashlib.md5(b"bbang7/icons2-sheet").hexdigest()
IDX = json.load(open("/home/claude/work/ClaudeTools/icons2_index.json"))

H = dict(들판=1, 꽃밭=2, 과수원=4, 밭=8, 숲=16, 물가=32, 화산=64, 정글=128, 설원=256, 수정=512, 늪=1024)
GS = dict(Auto=0, 연타=1, 타이밍=2, 순서=3, 받기=4, 당기기=5, 캐기=6)
CM = dict(Auto=0, 썰기=1, 손질=2, 볶기=3, 굽기=4, 끓이기=5, 젓기=6, 반죽=7, 붓기=8, 담기=9, 으깨기=10)
GL = dict(Auto=0, 긴잔=1, 머그=2, 와인잔=3, 찻잔=4, 병=5, 칵테일잔=6, 사발=7)
ST = dict(Auto=0, 도마=1, 화덕=2, 오븐=3, 음료대=4)


def gid(name):
    return hashlib.md5(("bbang-content-" + name).encode()).hexdigest()


def q(s): return json.dumps(s, ensure_ascii=True)
def ref(g): return "{fileID: 11400000, guid: %s, type: 2}" % g
def old_icon(i): return "{fileID: %d, guid: %s, type: 3}" % (21300000 + 2 * i, OLD_SHEET)
def new_icon(key): return "{fileID: %d, guid: %s, type: 3}" % (21300000 + 2 * IDX["index"][key], NEW_SHEET)


# ── 새 재료: 키, id, 이름, 서식지, 무게, 값, 희귀도, 채집법, 등장일, 설명 ──
V = [
    ("Blueberry", 130, "블루베리", "숲", 8, 60, 0, "받기", 2, "숲 그늘 덩굴에 알알이 맺혀요."),
    ("Peach", 131, "복숭아", "과수원", 6, 70, 0, "받기", 3, "껍질에 솜털이 보송한 복숭아."),
    ("Pear", 132, "배", "과수원", 6, 60, 0, "받기", 2, "물이 많은 둥근 배."),
    ("Radish", 133, "무", "밭", 8, 40, 0, "캐기", 2, "땅속 깊이 박힌 하얀 무."),
    ("Eggplant", 134, "가지", "밭", 6, 50, 0, "연타", 3, "윤기 나는 보랏빛 가지."),
    ("Cucumber", 135, "오이", "밭", 7, 40, 0, "연타", 2, "가시가 오돌토돌한 오이."),
    ("Mugwort", 136, "쑥", "들판|꽃밭", 8, 30, 0, "순서", 1, "들판 어디에나 나는 향긋한 쑥."),
    ("Fern", 137, "고사리", "숲", 7, 40, 0, "타이밍", 2, "돌돌 말린 어린 고사리."),
    ("Honey", 138, "꿀", "꽃밭", 4, 90, 1, "타이밍", 3, "벌이 자리를 비운 틈에 살짝."),
    ("EdibleFlower", 139, "식용 꽃", "꽃밭", 7, 50, 0, "순서", 2, "요리에 얹으면 눈이 즐거워요."),
    ("Clam", 140, "조개", "물가", 7, 70, 0, "캐기", 3, "모래를 파면 나오는 조개."),
    ("Crab", 141, "게", "물가", 5, 90, 1, "타이밍", 4, "집게를 피해 잽싸게."),
    ("Seaweed", 142, "미역", "물가", 7, 40, 0, "당기기", 2, "물가 바위에 붙은 미역."),
    ("Chestnut", 143, "밤", "숲", 6, 50, 0, "받기", 3, "가시 송이째 떨어지는 밤."),
    # 잿빛 화산
    ("FireChili", 144, "불꽃 고추", "화산", 9, 120, 1, "연타", 1, "만지기만 해도 손끝이 뜨거워요."),
    ("LavaPotato", 145, "용암 감자", "화산", 8, 110, 1, "캐기", 1, "뜨거운 재 속에서 저절로 익은 감자."),
    ("VolcanoSalt", 146, "화산 소금", "화산", 7, 100, 1, "캐기", 1, "분홍빛이 도는 화산 암염."),
    ("ObsidianMushroom", 147, "흑요석 버섯", "화산", 6, 150, 2, "타이밍", 1, "갓이 까만 유리처럼 반짝여요."),
    ("AshFig", 148, "재 무화과", "화산", 6, 130, 1, "받기", 1, "재를 털어 내면 속이 꿀처럼 달아요."),
    ("PhoenixEgg", 149, "불새 알", "화산", 3, 220, 2, "타이밍", 1, "아직 따뜻한 커다란 알."),
    ("SulfurFlower", 150, "유황 꽃", "화산", 6, 110, 1, "순서", 1, "노란 꽃잎에서 톡 쏘는 냄새."),
    ("EmberPomegranate", 151, "불씨 석류", "화산", 4, 180, 2, "받기", 1, "알알이 불씨처럼 빛나요."),
    # 안개 정글 · 늪
    ("Banana", 152, "바나나", "정글", 9, 100, 1, "받기", 1, "높은 가지에서 송이째 떨어져요."),
    ("Coconut", 153, "코코넛", "정글", 7, 120, 1, "받기", 1, "머리 조심! 단단한 코코넛."),
    ("Mango", 154, "망고", "정글", 7, 120, 1, "받기", 1, "잘 익어 말랑한 망고."),
    ("Pineapple", 155, "파인애플", "정글", 6, 140, 1, "연타", 1, "뾰족한 잎을 피해 비틀어 따요."),
    ("Cacao", 156, "카카오 열매", "정글", 5, 160, 2, "연타", 1, "쪼개면 하얀 과육 속에 씨앗이."),
    ("Durian", 157, "두리안", "정글", 3, 200, 2, "당기기", 1, "냄새는 고약해도 맛은 왕."),
    ("LotusRoot", 158, "연근", "늪", 7, 110, 1, "당기기", 1, "진흙 속에서 길게 뽑아요."),
    ("Watercress", 159, "물냉이", "늪", 8, 90, 0, "당기기", 1, "쌉싸름한 늪가 풀."),
    ("BogMushroom", 160, "늪 버섯", "늪", 6, 120, 1, "타이밍", 1, "축축한 통나무 위에 돋아요."),
    ("LotusSeed", 161, "연밥", "늪", 5, 130, 1, "순서", 1, "연꽃이 지고 남은 씨앗 주머니."),
    # 서리 설원
    ("FrostBerry", 162, "서리 베리", "설원", 9, 110, 1, "순서", 1, "얼음 속에 갇혀 더 달아졌어요."),
    ("SnowMushroom", 163, "눈꽃 버섯", "설원", 7, 130, 1, "타이밍", 1, "눈송이처럼 하얀 버섯."),
    ("IceApple", 164, "얼음 사과", "설원", 6, 140, 1, "받기", 1, "베어 물면 사각사각 얼음 소리."),
    ("SnowPotato", 165, "눈감자", "설원", 8, 110, 1, "캐기", 1, "눈 밑에서 겨울을 난 감자."),
    ("ReindeerMoss", 166, "순록 이끼", "설원", 7, 90, 0, "당기기", 1, "사슴들이 좋아하는 이끼."),
    ("FrostMint", 167, "서리 민트", "설원", 7, 110, 1, "순서", 1, "숨만 쉬어도 시원해지는 잎."),
    ("GlacierIce", 168, "빙하 얼음", "설원", 5, 150, 2, "연타", 1, "천 년 묵은 투명한 얼음."),
    ("SnowHoney", 169, "눈꽃 꿀", "설원", 3, 220, 2, "타이밍", 1, "추위에 굳어 하얗게 된 꿀."),
    # 수정 협곡
    ("CrystalGrape", 170, "수정 포도", "수정", 7, 180, 2, "받기", 1, "알맹이가 유리구슬처럼 비쳐요."),
    ("StarFruit", 171, "별사탕 열매", "수정", 5, 220, 2, "순서", 1, "톡 깨물면 입안에서 반짝."),
    ("GlowMoss", 172, "빛 이끼", "수정", 8, 140, 1, "당기기", 1, "밤에도 은은하게 빛나요."),
    ("MoonMushroom", 173, "달빛 버섯", "수정", 5, 220, 2, "타이밍", 1, "달이 뜨면 갓이 활짝 펴져요."),
    ("CrystalClam", 174, "수정 조개", "수정", 4, 260, 3, "캐기", 1, "바위틈에서 노래하는 조개."),
]
MEATS = [
    ("RabbitMeat", 201, "뿔토끼 고기", 90, 0, "담백하고 부드러운 살코기."),
    ("PheasantMeat", 202, "꿩고기", 110, 0, "쫄깃한 숲꿩 다리살."),
    ("GoatMeat", 203, "산양 고기", 130, 0, "누린내 없이 고소해요."),
    ("LizardTail", 204, "도마뱀 꼬리살", 150, 1, "불에 강해 오래 구워도 촉촉해요."),
    ("FrogLeg", 205, "개구리 다리", 100, 0, "닭고기처럼 담백해요."),
    ("CrocMeat", 206, "악어 고기", 260, 2, "잡기 어려운 만큼 귀한 고기."),
    ("Venison", 207, "사슴 고기", 200, 1, "기름기 적은 붉은 살코기."),
    ("SnailMeat", 208, "달팽이 살", 170, 1, "수정 달팽이의 쫄깃한 살."),
]
ITEM_GUID = json.load(open("/home/claude/work/ClaudeTools/content_guids.json"))["items"]
for k, *_ in V: ITEM_GUID[k] = gid("item-" + k)
for k, *_ in MEATS: ITEM_GUID[k] = gid("item-" + k)

# 행상인이 이제 업그레이드만 팔아서, 가게 전용이던 식료품은 밖에서 구합니다.
EXIST_FIX = {
    #  key: (id, 이름, 기존 아이콘, 서식지, 무게, 값, 희귀도, 등장일, 설명)
    "Milk": (122, "우유", 1, "", 0, 60, 0, 3, "산양을 붙잡으면 얻어요. 보급 상자에도 가끔 들어 있어요."),
    "Flour": (123, "밀가루", 8, "들판|밭", 4, 50, 0, 3, "들판 풍차 아래 누가 흘린 밀가루 자루."),
    "Cheese": (124, "치즈", 0, "설원", 4, 90, 1, 5, "산양 목동이 눈 속에 묻어 둔 치즈. 보급 상자에도."),
    "Rice": (125, "쌀", 6, "밭|늪", 5, 50, 0, 3, "물 댄 밭과 늪가에서 자라는 벼."),
}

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


def hab(s):
    v = 0
    for part in filter(None, s.split("|")): v |= H[part]
    return v


def write(path, text):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    open(path, "w", encoding="utf-8", newline="\n").write(text)


def item_asset(key, iid, name, sprite, habitat, weight, price, rarity, style, day, desc):
    return HEADER + f"""  m_Script: {{fileID: 11500000, guid: {ITEM_SCRIPT}, type: 3}}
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
  sprite: {sprite}
  habitat: {habitat}
  forageWeight: {weight}
  appearsFromDay: {day}
  gatherStyle: {GS[style]}
"""


out = []
for key, iid, name, h, w, price, rar, style, day, desc in V:
    p = f"{WK}/Bbang/Content/Items/{key}.asset"
    write(p, item_asset(key, iid, name, new_icon(key), hab(h), w, price, rar, style, day, desc)); write(p + ".meta", META % ITEM_GUID[key]); out.append(p)
for key, iid, name, price, rar, desc in MEATS:
    p = f"{WK}/Bbang/Content/Items/{key}.asset"
    write(p, item_asset(key, iid, name, new_icon(key), 0, 0, price, rar, "Auto", 1, desc)); write(p + ".meta", META % ITEM_GUID[key]); out.append(p)
for key, (iid, name, ic, h, w, price, rar, day, desc) in EXIST_FIX.items():
    p = f"{WK}/Bbang/Content/Items/{key}.asset"
    write(p, item_asset(key, iid, name, old_icon(ic), hab(h), w, price, rar, "Auto", day, desc)); write(p + ".meta", META % ITEM_GUID[key]); out.append(p)

# ── 새 요리: 키, 이름, 아이콘, 방식, 잔, 조리대(비우면 방식대로), 재료, 값, 단계, 떠오르게 하는 재료, 설명, 주문 대사 ──
N = [
    # 화산
    ("FireSkewer", "불꽃 도마뱀 꼬치", "굽기", "", "", [("LizardTail", 1), ("FireChili", 1)], 1300, 3, "FireChili", "불꽃 고추를 발라 숯불에 구운 꼬치.", ["매운 꼬치 있어요?", "불꽃 꼬치 하나!"]),
    ("LavaStew", "용암 감자 스튜", "끓이기", "", "", [("LavaPotato", 2), ("Onion", 1)], 1250, 3, "LavaPotato", "뚝배기째 부글부글 끓는 스튜.", ["뜨끈한 스튜요!"]),
    ("SaltSteak", "화산 소금 스테이크", "굽기", "", "", [("GoatMeat", 1), ("VolcanoSalt", 1)], 1500, 3, "VolcanoSalt", "분홍 암염만 뿌려 구운 산양 스테이크.", ["소금 스테이크 주세요."]),
    ("ObsidianSaute", "흑요석 버섯 볶음", "볶기", "", "", [("ObsidianMushroom", 2), ("Onion", 1)], 1600, 4, "ObsidianMushroom", "까만 버섯을 센 불에 휘리릭.", ["까만 버섯 볶음이요!"]),
    ("PomegranateTea", "불씨 석류차", "붓기", "찻잔", "", [("EmberPomegranate", 1), ("Honey", 1)], 1700, 4, "EmberPomegranate", "마시면 속이 후끈해지는 붉은 차.", ["석류차 한 잔이요."]),
    ("PhoenixOmelet", "불새 알 오믈렛", "젓기", "", "", [("PhoenixEgg", 1), ("Milk", 1)], 2400, 5, "PhoenixEgg", "한 알로 네 명이 먹는 거대한 오믈렛.", ["소문난 오믈렛 주세요!", "불새 알이요? 그걸로!"]),
    # 정글 · 늪
    ("BananaMilk", "바나나 우유", "붓기", "병", "", [("Banana", 1), ("Milk", 1)], 1100, 3, "Banana", "병째 들고 마시는 달콤한 우유.", ["바나나 우유요!"]),
    ("CoconutCurry", "코코넛 카레", "끓이기", "", "", [("Coconut", 1), ("Rice", 1), ("Carrot", 1)], 1500, 3, "Coconut", "코코넛 즙으로 부드럽게 끓인 카레.", ["순한 카레 있어요?"]),
    ("PineapplePunch", "망고 파인 펀치", "붓기", "칵테일잔", "", [("Mango", 1), ("Pineapple", 1)], 1500, 3, "Mango", "노란 과일 둘을 섞은 여름 음료.", ["펀치 한 잔 주세요!"]),
    ("PineappleRice", "파인애플 볶음밥", "볶기", "", "", [("Pineapple", 1), ("Rice", 1), ("Egg", 1)], 1600, 4, "Pineapple", "새콤달콤 과일이 씹히는 볶음밥.", ["파인애플 볶음밥이요."]),
    ("CacaoCocoa", "카카오 코코아", "붓기", "머그", "", [("Cacao", 1), ("Milk", 1)], 1700, 4, "Cacao", "열매를 직접 볶아 만든 진한 코코아.", ["코코아 한 잔이요."]),
    ("LotusStew", "연근 꿀조림", "끓이기", "", "", [("LotusRoot", 2), ("Honey", 1)], 1400, 3, "LotusRoot", "꿀에 졸여 반짝이는 연근.", ["연근 조림 주세요."]),
    ("FrogFry", "개구리 다리 튀김", "볶기", "", "", [("FrogLeg", 2), ("Flour", 1)], 1200, 3, "FrogLeg", "겉은 바삭, 속은 촉촉.", ["그… 개구리 튀김이요."]),
    ("CrocSteak", "악어 꼬리 스테이크", "굽기", "", "", [("CrocMeat", 1), ("Watercress", 1)], 2600, 5, "CrocMeat", "사냥꾼들이 자랑하는 두툼한 스테이크.", ["악어 스테이크요! 진짜 있어요?"]),
    # 설원
    ("FrostSherbet", "서리 베리 셔벗", "으깨기", "사발", "음료대", [("FrostBerry", 2), ("Milk", 1)], 1300, 3, "FrostBerry", "얼린 베리를 곱게 으깬 셔벗.", ["시원한 셔벗이요."]),
    ("SnowSoup", "눈꽃 버섯 크림수프", "젓기", "", "", [("SnowMushroom", 1), ("Milk", 1), ("Flour", 1)], 1600, 4, "SnowMushroom", "하얀 버섯을 녹여 넣은 크림수프.", ["크림수프 주세요."]),
    ("IceCider", "얼음 사과 사이다", "붓기", "병", "", [("IceApple", 2)], 1400, 3, "IceApple", "톡 쏘는 사과 사이다.", ["사이다요!"]),
    ("MintTea", "서리 민트차", "붓기", "찻잔", "", [("FrostMint", 2)], 1100, 3, "FrostMint", "속이 뻥 뚫리는 민트차.", ["민트차 한 잔이요."]),
    ("VenisonHotpot", "사슴 고기 전골", "끓이기", "", "", [("Venison", 1), ("SnowPotato", 1), ("Onion", 1)], 2300, 4, "Venison", "눈 오는 밤에 어울리는 전골.", ["전골 하나요. 둘이 먹을 거예요."]),
    ("GoatCheeseToast", "산양 치즈 토스트", "굽기", "", "", [("Cheese", 1), ("Flour", 1)], 1200, 3, "Cheese", "치즈가 주욱 늘어나는 토스트.", ["치즈 토스트요!"]),
    # 수정 협곡
    ("CrystalGrapeJuice", "수정 포도 주스", "붓기", "와인잔", "", [("CrystalGrape", 2)], 1900, 4, "CrystalGrape", "잔 속에서 별이 반짝이는 주스.", ["제일 반짝이는 주스요."]),
    ("StarParfait", "별사탕 파르페", "담기", "긴잔", "음료대", [("StarFruit", 1), ("Milk", 1), ("Strawberry", 1)], 2200, 4, "StarFruit", "별사탕 열매를 층층이 쌓은 파르페.", ["별사탕 파르페요!"]),
    ("MoonRisotto", "달빛 버섯 리조또", "젓기", "", "", [("MoonMushroom", 1), ("Rice", 1), ("Cheese", 1)], 2600, 5, "MoonMushroom", "천천히 저어 만든 은빛 리조또.", ["리조또 부탁해요."]),
    ("Escargot", "수정 달팽이 구이", "손질", "", "", [("SnailMeat", 2), ("GlowMoss", 1)], 2800, 5, "SnailMeat", "껍데기째 손질해 구운 협곡 별미.", ["달팽이 요리요. 들어 봤어요!"]),
    # 마을 숲
    ("BlueberryPie", "블루베리 파이", "반죽", "", "", [("Blueberry", 2), ("Flour", 1)], 1000, 3, "Blueberry", "보랏빛 과즙이 흐르는 파이.", ["블루베리 파이 한 조각!"]),
    ("PeachPunch", "복숭아 화채", "붓기", "사발", "", [("Peach", 1), ("Pear", 1)], 900, 2, "Peach", "복숭아와 배를 띄운 화채.", ["화채 한 그릇이요."]),
    ("RabbitStew", "뿔토끼 스튜", "끓이기", "", "", [("RabbitMeat", 1), ("Carrot", 1), ("Potato", 1)], 1200, 3, "RabbitMeat", "당근과 감자를 듬뿍 넣은 스튜.", ["토끼 스튜요."]),
    ("PheasantRoast", "꿩 허브 구이", "굽기", "", "", [("PheasantMeat", 1), ("Herb", 1)], 1100, 3, "PheasantMeat", "허브를 채워 구운 꿩 다리.", ["꿩 구이 주세요."]),
    ("ClamSoup", "조개 미역국", "끓이기", "", "", [("Clam", 1), ("Seaweed", 1)], 900, 2, "Clam", "시원한 국물의 미역국.", ["미역국 한 그릇이요."]),
    ("HoneyCake", "꿀 카스텔라", "반죽", "", "", [("Honey", 1), ("Egg", 1), ("Flour", 1)], 1300, 3, "Honey", "꿀을 넣어 촉촉한 카스텔라.", ["카스텔라 있어요?"]),
]
STATION_OF = {"썰기": "도마", "손질": "도마", "담기": "도마", "반죽": "오븐", "으깨기": "오븐", "붓기": "음료대"}

# 기존 요리의 조리 방식 · 잔
EXIST_METHOD = {
    "AppleOne": ("썰기", ""), "AppleJuice": ("붓기", "긴잔"), "DeliciousMeat": ("굽기", ""), "PumkinJuice": ("끓이기", ""),
    "PumkinOne": ("끓이기", ""), "WatermeloneTomato": ("붓기", "사발"), "Lemonade": ("붓기", "긴잔"), "CornGrill": ("굽기", ""),
    "HerbTea": ("붓기", "찻잔"), "OrangeJuice": ("붓기", "긴잔"), "Bread": ("반죽", ""), "Onigiri": ("담기", ""), "Fries": ("볶기", ""),
    "Cookie": ("반죽", ""), "GrilledFish": ("굽기", ""), "StrawberryMilk": ("붓기", "병"), "VeggieSalad": ("썰기", ""),
    "GrapeJuice": ("붓기", "와인잔"), "MashedPotato": ("으깨기", ""), "MushroomSaute": ("볶기", ""), "Sandwich": ("담기", ""),
    "Hotdog": ("굽기", ""), "ApplePie": ("반죽", ""), "FriedRice": ("볶기", ""), "Pancake": ("젓기", ""), "Spaghetti": ("끓이기", ""),
    "Parfait": ("담기", "긴잔"), "SpicyBeef": ("볶기", ""), "StrawberryCake": ("반죽", ""), "Curry": ("끓이기", ""), "Pizza": ("반죽", ""),
    "Burger": ("굽기", ""), "Seafood": ("손질", ""), "HerbRoast": ("굽기", ""), "FruitAde": ("붓기", "칵테일잔"),
    "BaconBrunch": ("굽기", ""), "ChefSushi": ("손질", ""), "GrandCourse": ("담기", ""),
}

MENU_GUID = json.load(open("/home/claude/work/ClaudeTools/content_guids.json"))["menus"]
for m in N: MENU_GUID[m[0]] = gid("menu-" + m[0])


def extra_fields(method, glass, unlock):
    s = f"  cookMethod: {CM[method or 'Auto']}\n  glass: {GL[glass or 'Auto']}\n"
    s += f"  unlockOnFind: {ref(ITEM_GUID[unlock]) if unlock else '{fileID: 0}'}\n"
    return s


def set_fields(text, method, glass):
    """기존 요리 에셋에 cookMethod / glass 를 넣거나 바꿉니다(나머지는 그대로)."""
    for name, val in (("cookMethod", CM[method or "Auto"]), ("glass", GL[glass or "Auto"])):
        if re.search(rf"\n  {name}: .*", text):
            text = re.sub(rf"\n  {name}: .*", f"\n  {name}: {val}", text)
        else:
            text = text.replace("\n  prefab:", f"\n  {name}: {val}\n  prefab:", 1)
    return text


for key, name, method, glass, station, ings, price, tier, unlock, desc, lines in N:
    st = station or STATION_OF.get(method, "화덕")
    recipe = "\n".join(f"  - item: {ref(ITEM_GUID[i])}\n    count: {c}" for i, c in ings)
    chat = "\n".join(f"  - {q(l)}" for l in lines)
    body = HEADER + f"""  m_Script: {{fileID: 11500000, guid: {MENU_SCRIPT}, type: 3}}
  m_Name: {key}
  m_EditorClassIdentifier: Assembly-CSharp::MenuSO
  menuName: {q(name)}
  description: {q(desc)}
  sprite: {new_icon(key)}
  price: {price}
  rank: 0
  recipe:
{recipe}
  itemSOList: []
  cookingSeconds: 3
  station: {ST[st]}
  unlockPrice: 0
  findableNote: 0
  tier: {tier}
""" + extra_fields(method, glass, unlock) + "  prefab: {fileID: 0}\n  enemyChat:\n" + chat + "\n"
    p = f"{WK}/Bbang/Content/Menus/{key}.asset"
    write(p, body); write(p + ".meta", META % MENU_GUID[key]); out.append(p)

# 기존 요리: 기기에서 가져온 파일(없으면 작업본)에 방식 · 잔만 덧씁니다.
EXIST_PATHS = {
    "AppleOne": "NightTeam/02_SO/Menu/AppleOne.asset", "AppleJuice": "NightTeam/02_SO/Menu/AppleJuice.asset",
    "DeliciousMeat": "NightTeam/02_SO/Menu/DeliciousMeat.asset", "PumkinJuice": "NightTeam/02_SO/Menu/PumkinJuice.asset",
    "PumkinOne": "NightTeam/02_SO/Menu/PumkinOne.asset", "WatermeloneTomato": "NightTeam/02_SO/Menu/WatermeloneTomato.asset",
}
missing = []
for key, (method, glass) in EXIST_METHOD.items():
    rel = EXIST_PATHS.get(key, f"Bbang/Content/Menus/{key}.asset")
    src = f"{UP}/{rel}" if os.path.exists(f"{UP}/{rel}") else f"{WK}/{rel}"
    if not os.path.exists(src): missing.append(rel); continue
    t = open(src, encoding="utf-8").read()
    write(f"{WK}/{rel}", set_fields(t, method, glass)); out.append(f"{WK}/{rel}")

# GameFlowSettings: 재료 · 요리 목록에 새것을 덧붙입니다(기존 순서 유지).
s = open(f"{UP}/Resources/Bbang/GameFlowSettings.asset", encoding="utf-8").read()
m = re.search(r"  items:\n((?:  - [^\n]*\n)+)", s)
items = re.findall(r"guid: (\w+)", m.group(1))
for k, *_ in V + MEATS:
    if ITEM_GUID[k] not in items: items.append(ITEM_GUID[k])
s = s.replace(m.group(0), "  items:\n" + "".join(f"  - {ref(g)}\n" for g in items))
m = re.search(r"  menus:\n((?:  - [^\n]*\n)+)", s)
menus = re.findall(r"guid: (\w+)", m.group(1))
for mm in N:
    if MENU_GUID[mm[0]] not in menus: menus.append(MENU_GUID[mm[0]])
s = s.replace(m.group(0), "  menus:\n" + "".join(f"  - {ref(g)}\n" for g in menus))
hint = '  explorationRouteHint: ' + q("마을 숲: 과수원·밭·꽃밭·물가 / 숲 너머: 잿빛 화산 · 안개 정글 · 서리 설원 · 수정 협곡")
s = re.sub(r'  explorationRouteHint: .*', lambda _m: hint, s)
write(f"{WK}/Resources/Bbang/GameFlowSettings.asset", s)
out.append(f"{WK}/Resources/Bbang/GameFlowSettings.asset")

# 아이콘 시트 메타(여러 스프라이트, 200px 칸)
tmpl = open("/home/claude/work/Assets/2D Restaurant Bundle/Sprite/Food Icon/food-icon.png.meta", encoding="utf-8").read()
cols, rows = IDX["cols"], IDX["rows"]
names = sorted(IDX["index"].items(), key=lambda kv: kv[1])
table = "".join(f"  - first:\n      213: {21300000 + 2 * i}\n    second: {k}\n" for k, i in names)
sprites = ""
for k, i in names:
    c, r = i % cols, i // cols
    sprites += f"""    - serializedVersion: 2
      name: {k}
      rect:
        serializedVersion: 2
        x: {c * 200}
        y: {(rows - 1 - r) * 200}
        width: 200
        height: 200
      alignment: 0
      pivot: {{x: 0.5, y: 0.5}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData:
      outline: []
      physicsShape: []
      tessellationDetail: 0
      bones: []
      spriteID: {hashlib.md5(('icon2-' + k).encode()).hexdigest()[:16]}0800000000000000
      internalID: {21300000 + 2 * i}
      vertices: []
      indices:
      edges: []
      weights: []
"""
nft = "".join(f"      {k}: {21300000 + 2 * i}\n" for k, i in names)
meta = re.sub(r"guid: \w+\nAssetOrigin:(?:\n  .*)+\n", lambda _m: f"guid: {NEW_SHEET}\n", tmpl, 1)
meta = re.sub(r"  internalIDToNameTable:\n(?:  - first:\n      213: \d+\n    second: [^\n]+\n)+", lambda _m: "  internalIDToNameTable:\n" + table, meta)
meta = re.sub(r"    sprites:\n(?:    - serializedVersion: 2\n(?:      .*\n|        .*\n)+)+", lambda _m: "    sprites:\n" + sprites, meta)
meta = re.sub(r"    nameFileIdTable:\n(?:      [^\n]+: \d+\n)+", lambda _m: "    nameFileIdTable:\n" + nft, meta)
write(f"{WK}/{ICON_PNG}.meta", meta)
out.append(f"{WK}/{ICON_PNG}")

json.dump({"items": ITEM_GUID, "menus": MENU_GUID}, open("/home/claude/work/ClaudeTools/content_guids.json", "w"), indent=1, ensure_ascii=False)
print(len(out), "files;", len(items), "items;", len(menus), "menus; missing", missing)
open("/home/claude/work/ClaudeTools/content2_files.txt", "w").write("\n".join(os.path.relpath(p, "/home/claude/work") for p in out))
