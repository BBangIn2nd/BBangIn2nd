# 이상한 손님들 (BBangIn2nd - 복사본) 작업 인수인계

> 15차에 게임 이름을 "빵소매트릭"에서 **"이상한 손님들"**로 바꿨어요(타이틀 로고 · 제품 이름 · 편집기 메뉴). 옛 문서에 남은 "빵소매트릭"은 같은 게임이에요.

이 문서는 앞서 이 프로젝트를 작업한 Claude가 다음 Claude에게 남기는 인수인계예요. 프로젝트를 열자마자 바로 이어서 작업할 수 있게 규칙, 구조, 지금까지 한 일을 정리했어요.

## 0. 먼저 알아 둘 것

- 사용자: 윤석민. 답변은 **한국어로 간결하게** 해 주세요. 작업을 마치면 무엇을 바꿨는지 짧게 보고하면 돼요.
- 프로젝트 경로: `C:\UnityDev\BBangIn2nd - 복사본`
- 엔진: Unity **6000.3.18f1**, URP, Input System, TextMeshPro
  - 주의(10차에 확인): 실제로 쓰는 파이프라인은 품질 설정의 "New Universal Render Pipeline Asset" = **3D용 UniversalRenderer**예요. `Assets/Settings/Renderer2D.asset`(사용자 축 (0,1,0))은 안 쓰여요. 그래서 앞뒤 정렬 축은 카메라에 직접 걸어요(`BbangDayWorld.SetupCamera`, `BbangKitchen.BuildCamera`: `transparencySortMode = CustomAxis`, 축 (0,1,0)). 새 카메라를 만들면 똑같이 걸어 주세요. 안 걸면 카메라와의 거리순이라 따라다니는 주인공이 늘 맨 위에 그려져요.
- 목표: 스팀 인디 게임 수준의 완성도. 사용자는 **"AI 티" 나는 결과물을 가장 싫어해요.** UI든 대사든 템플릿 느낌이나 설명서 말투가 나면 안 돼요.
- 현재 단계: 게임은 사실상 완성이고, 이제는 외부 피드백을 받아 고치는 **후작업 단계**예요. 17번째 피드백까지 모두 반영했어요. 6차부터는 `Documentation/N차_피드백_반영_작업목록.md`(6 ~ 17차)에 정리돼 있어요.
- 사용자는 보통 번호 붙인 피드백 목록을 줘요. 전부 반영하고 Unity에서 직접 플레이해 확인한 뒤 보고하는 방식을 기대해요. 정말 결정이 필요할 때만 선택지로 물어보세요.

## 1. 게임 개요

- 주인공은 새 **춘팔**이에요. 숲속 식당을 떠안고 빚 **500,000원**을 갚아야 해요(타이틀 → 새 계약 → 계약서에 도장).
- 이웃 새 **피퍼 타커**가 튜토리얼과 매일 아침 대화를 맡아요.
- 하루 루프(`DailyPhase`): 낮 탐험(Exploration) → 오후 준비(Preparation) → 밤 영업(Service) → 정산(Results) → 다음 날
- **낮 탐험**
  - 시드로 절차 생성되는 400×400칸 지도예요. 가운데 **마을 숲**(들판, 숲, 꽃밭, 과수원, 흙길, 밭, 물가, 광장)을 **잿빛 화산 · 안개 정글(늪) · 서리 설원 · 수정 협곡**이 둘러싸요(6차). 새 지역에 들어서면 지역 타이틀이 크게 떠요.
  - 안개가 있고, 미니맵과 M(전체 지도)을 쓸 수 있어요.
  - 덤불: 가까이 가서 E로 뒤지면 재료가 나와요. 안에 든 재료마다 채집 미니게임이 달라요(연타 · 타이밍 · 순서 · 받기 · 당기기 · 캐기). 재료별 숙련도 10이면 미니게임 없이 바로 채집해요.
  - **특산품 구역(7차, `BbangZones`)**: 지도를 구역(마을 28칸 · 바깥 38칸 간격)으로 나누고 구역마다 재료 두 가지(주 65% · 부 35%)만 나와요. 가까울수록 흔한 재료, 멀수록 귀한 재료. 구역 이름("사과 과수원")이 미니맵 아래 이름판에 보여요. 월드 시드로 고정이라 날마다 안 바뀌어요.
  - 짐승 9종(`BbangCreatures`): 9차부터 **좌클릭(J)으로 때려서만** 잡아요(E · 올가미 포획 없음). 가까이 가면 E 대신 마우스 딱지가 떠요. 쓰러지면 고기(예전 포획 개수만큼)가 떨어지고, 한 대 맞은 짐승은 절반 속도로 달아나요. Shift로 뛰면 도망가요.
  - 랜드마크: 고목, 돌무덤, 우물, 허수아비, 야영지, 폐허, 연못, 택시 정류장(빠른 이동)이 있어요. 하루에 한 번 도전하면 보상과 **옛이야기 한 조각**을 얻어요.
  - 가방: 9칸(9차에 6 → 9, 한 칸에 같은 재료 16개). 상인 "튼튼한 가방"으로 단계마다 +3칸(최대 21칸). 꽉 차면 교체 창이 떠요. HUD 가방 막대는 칸이 많을수록 칸을 작게(84 → 52px) 그려 한 줄에 둬요.
  - 오늘의 숲 효과(예: "비 온 뒤")와 주문서(보너스 재료)가 있어요.
  - 해가 지면 그림자 몬스터가 나와요. F로 등불을 켜고(16차: 등불 업그레이드는 없고 충전 9초 · 빛 6.5칸으로 고정), 식당 문 앞에서 E를 누르면 귀가해요.
  - 16차: 그림자 체력 30(`BbangShade.MaxHp`, 맞으면 머리 위 체력 막대 `BbangHpBar`). 쓰러뜨리면 **그림자 먹물**(301)을 떨어뜨려요. 먹물 · 칠흑 고기(302)로만 만드는 최고급 요리 5종(`ClaudeTools/content4.py`, 아이콘 `bbang_icons4.png`).
  - 15차: 자정(밤 3단계)에는 **밤 짐승**(`BbangNightBeast`, 검은 짐승 + 빛나는 눈)이 한 마리 끝까지 쫓아와요. 물리 몸 없이 걸을 수 있는 칸만 밟고 칸 길찾기로 돌아오며, 오래 막히면 어둠에 스며들었다 가까이서 다시 나와요. 예전 임시 돼지 프리팹(`GameContent/Exploration/NightPursuer.prefab`)은 안 써요. 16차: 체력 600(`BbangNightBeast.MaxHp`, 멈칫은 2.5초에 한 번), 쓰러뜨리면 칠흑 고기 1 + 그림자 먹물 3.
  - 식당 건물(10차 · 11차 단순화): 바닥과 같은 45° 각도로 그린 그림(창 속 빵 · 화분 · 둥근 창 같은 잔장식은 없음)(`Resources/Bbang/World/restaurant.png`, `ClaudeTools/restaurant_art.py`). 충돌 모양 · 앞뒤 기준점 · 하루 시작 자리(문 앞 디딤돌)는 `BbangDayWorld.ReplaceHouseArt`가 그림의 발자국(`HouseFootprintPx` 204, `HouseDoorUV`)에 맞춰요.
- **오후 준비 화면**
  - 창고를 보여 줘요.
  - 레시피 연구: 연구로 배우는 요리는 27종(특선 요리는 연구로만). 요리는 모두 85종이고 나머지는 처음부터 알거나 재료를 찾으면 떠올라요.
  - 떠돌이 상인: **업그레이드만** 팔아요(가방, 시계, 장화, 칼). 셋을 고르게 올려야 다음 단계가 열려요. 16차: "기름 등불" 대신 **"느림보 시계"**(`UpgradeKind.Clock`, 같은 저장 칸 → 예전 등불 단계가 시계 단계로): 낮 4분 → 4분 40초 → 5분 20초 → 6분(`BbangUpgrades.DayLengthScale`, 밤은 그대로).
  - 16차 **도깨비 노름판**(`GameFlowHUD.Gamble.cs`): 판돈(+100 · +1,000 · +10,000 · +100,000 · 전부, 한도 없이 가진 돈까지)을 걸고 홀 · 짝. 맞히면 건 만큼 따고 틀리면 건 만큼 잃어요(반반). 사발 그림 `Resources/Bbang/UI/gamble_bowl.png`.
  - 부동산 업자 "구구 씨": 식당 넓히기(3단계) · 테이블 들이기(7단계). 밤 식당 안에도 서 있어요. 15차: 넓힐 때마다 오른쪽 벽 주방 줄 아래로 **조리대 한 자리**(최대 3, 부동산 창에서 도마 · 화덕 · 오븐 · 음료대 중 고름, `BbangUpgrades.ExtraStation`, 저장은 업그레이드 배열 뒤 세 칸).
  - 빚 갚기도 여기서 해요. 수첩 버튼은 6차에서 뺐어요(Tab으로 열어요).
- **밤 영업**(약 2분 30초)
  - 2D 아이소 주방이에요. 손님 주문 → 조리대(도마/화덕/오븐/음료대)에서 E → 요리 들고 손님에게 E. 잘못 만든 건 Q로 버려요.
  - 요리 방식 10종(`MenuSO.cookMethod`)마다 조리 미니게임이 다르고, 음료는 잔 7종(`MenuSO.glass`)으로 따르기 · 서빙 그림이 달라요.
  - 바깥 지역 재료나 새 고기를 처음 얻으면 그 재료의 요리가 저절로 떠올라요(`MenuSO.unlockOnFind`). 14차: 고급 재료로만 만드는 요리 19종(`ClaudeTools/content3.py`, 아이콘 `bbang_icons3.png`)을 더했고, 예전에 얻은 재료의 요리는 불러오기 · 준비 때 한꺼번에 떠올라요(`BbangRecipes.CatchUpFound`).
  - 14차: 손님은 비싼 요리일수록 훨씬 먼저 주문해요(`BbangKitchen.PriceWeight`, 값의 1.5제곱).
  - 진상 손님이 있어요: 재촉쟁이, 까다로운 미식가, 변덕쟁이, 먹튀(문 나가기 전에 E로 잡기), 14차 **난동꾼**(주문하고 10초쯤 지나거나 요리를 받으면 반드시 난동: 요리사를 때리거나 접시 · 잔 · 병을 던짐). 15차 비율: 재촉 · 미식가 · 변덕 · 먹튀는 첫 밤 6% → 여덟째 밤부터 20%(예전 최대 45%), 난동꾼은 밤마다 첫 밤 1 · 둘째 · 셋째 1~2 · 넷째부터 2 · 여섯째부터 40%로 3명(첫 명은 2~4번째 손님, 다음은 4~7명 뒤).
  - 14차: 밤 체력 100(영업마다 가득, 밤 HUD 맨 위 막대). 난동꾼에게 맞으면(첫 밤 20 · 12, 둘째 · 셋째 25 · 16, 그 뒤 30 · 20) 체력이 줄고 돈을 빼앗겨요(200원 + 날마다 50원, 최대 1,000원). 밤에 체력 0 → 정산 없이 곧장 다음 날(`GameManager.KnockedOutAtNight`). 좌클릭(J)으로 **배트**: 두 번(팔을 치켜든 순간이면 한 번) 맞히면 날아가고 제값(주문한 요리 기본값)을 내요(`BbangKitchen.Brawl.cs`, `BbangKitchenBrawl.cs`).
  - 8차: 알바(준비 창 → 알바 구하기). 서빙 알바는 배식대 · 오븐의 요리를 손님에게, 주방 알바는 빈 조리대에서 주문 요리를 미니게임 없이 만들어 배식대에. 일당은 영업 마칠 때(`BbangStaff`, `BbangKitchen.Staff.cs`).
  - 10차: 알바는 **뽑기**예요. 구인 공고(12차: 첫 값 500원, 같은 날 다시 붙일수록 두 배, 다음 날 500원으로)를 붙이면 능력치(걸음 · 손맛 · 싹싹함 1~5)가 다른 세 명이 찾아오고, 한 명을 골라 서빙이나 주방에 둬요. 일당은 능력치 합에 따라(250 ~ 1,090원). 주방 알바는 머릿수건 + 앞치마, 서빙 알바는 조끼 + 나비넥타이 그림.
  - 10차: 손님은 몬스터(`Bbang/Art/Guests`, 기본 얼굴 `_a` · 웃는 얼굴 `_b`). 별 둘 이상 요리를 받으면 웃어요. 15차: 20종 → **40종**(검은 실루엣 20종, `ClaudeTools/guests15.py`). 늘릴 땐 `BbangKitchenPalette.GuestKinds` · `CurrentVersion`과 `BbangKitchen.GuestNames`를 함께.
  - 식당 카메라는 고정(방 전체가 보임). 요리사를 따라가거나 당기는 연출 없음.
  - 평판 시스템이 있어요. 조리 중에 미니게임이 나와요.
- 미니게임: 채집 6종(Mash · Timing · Sequence · Catch · Tug · Dig), 포획(Lasso, 9차부터 게임에서 부르는 곳 없음 · 코드만 남음), 조리 10종(Chop · Sequence · Toss · Simmer · Stir · Knead · Pour · Plate · Mash · Timing)
- 저장: `persistentDataPath/bbang-campaign-v1.json` (`Key/01.Scripts/GameManager.Campaign.cs`). 타이틀의 "이어하기"로 불러와요. 15차에 제품 이름을 바꿔 폴더가 `LocalLow/DefaultCompany/이상한 손님들`이 됐어요. 새 폴더에 저장이 없으면 예전 폴더(`BBangIn2nd`)의 저장을 한 번 복사해 와요(`MigrateLegacySave`). 설정(PlayerPrefs)은 처음 한 번 기본값.
- **비주얼 스타일**
  - 월드(낮 숲·밤 식당)는 흑백 잉크 톤이에요. 6차 피드백으로 **UI도 흑백**이 됐어요(`BbangMonochrome` + `BbangUIMono` 셰이더). 그림은 컬러로 그려도 화면에서 흑백으로 보이니 명암 대비로 구분하세요.
  - 흑백 처리: 8차부터 `BbangMonochrome`이 씬을 넘어 살아 있는 전역 흑백 볼륨(우선순위 1000)을 들고, 모든 게임 카메라의 후처리를 켜요. 씬 볼륨에 기대지 마세요. 밤 식당 카메라 볼륨(`BbangKitchen.BuildCamera`)은 대비 · 옅은 비네트만 더해요(bloom 없음).
- **소리**
  - 효과음 · 환경음(바람 · 밤)은 `BbangSfx`가 코드로 합성해요(음원 파일 없음).
  - **배경 음악은 없어요.** 17차에 넣었다가 사용자 요청으로 바로 뺐어요(재생기 · 곡 · 설정 줄 모두 삭제). 다시 넣으라고 하면 `ClaudeTools/music17.py`(4곡 합성)와 `Documentation/17차_피드백_반영_작업목록.md`를 참고하세요.

## 2. 구조: 씬은 거의 안 건드리고 런타임에 코드로 짓기

- 씬: `KeyTestScene` = 타이틀 + 낮, `NightScene` = 밤 식당. 이름은 `Resources/Bbang/GameFlowSettings.asset`에 있어요(빚 금액도 여기에 있어요).
- `Bbang/Runtime/BbangBootstrap.cs`가 진입점이에요. 씬이 로드되면 낮 월드(`BbangDayWorld.Create`)나 밤 식당(`BbangKitchen.Ensure`)을 코드로 만들어요.
- 원래 팀원 폴더(`Key`, `NightTeam`, `Hyunwoo`, `Chehy`, `MorningInsik`, `2D Restaurant Bundle`)는 에셋과 기존 로직이에요. 많은 부분을 런타임에서 꺼 두거나 대체했어요(`BbangDayWorld.CleanLegacy`). 하루 단계, 시간, 저장은 여전히 `Key/01.Scripts/GameManager*.cs`가 맡아요.

### 주요 파일

| 경로 | 역할 |
|---|---|
| `Bbang/Runtime/World/BbangDayWorld.cs` | 낮 월드: 타일맵, 소품, 플레이어, 카메라, 울타리, 1:1 마름모 모드(`Flat`) |
| `Bbang/Runtime/World/BbangWorldData.cs` | 절차 생성: 바이옴, 길, 랜드마크 배치, 바닥 타일 인덱스(`Flat[]`) |
| `Bbang/Runtime/World/BbangWorldPalette.cs` | 낮 그림 묶음(Resources 에셋). 메뉴 "이상한 손님들/낮 월드 팔레트 다시 만들기". `CurrentVersion` 3 |
| `Bbang/Runtime/World/BbangBush.cs`, `BbangForage.cs`, `BbangInteractables.cs` | 덤불, 채집, 동물, 상호작용 |
| `Bbang/Runtime/World/BbangLandmark.cs` | 랜드마크 도전, 이름판, 택시, 옛이야기 페이지 호출 |
| `Bbang/Runtime/World/BbangStories.cs` | 장소별 옛 신화 텍스트(장소당 3조각) |
| `Bbang/Runtime/World/BbangPepper.cs` | 피퍼 NPC(말풍선 `!`/`…`, 폴짝) |
| `Bbang/Runtime/World/BbangNightfall.cs`, `BbangFog.cs` | 해질녘·밤 어둠, 몬스터, 안개 |
| `Bbang/Runtime/World/BbangNightBeast.cs` | 15차: 자정의 밤 짐승(그림 `Resources/Bbang/Creatures/nightbeast_*`, `ClaudeTools/nightbeast_art.py`) |
| `Bbang/Runtime/World/BbangRunState.cs` | 판 상태: 시드, 튜토리얼 플래그, 옛이야기 진행 저장 |
| `Bbang/Runtime/Kitchen/BbangKitchen*.cs` | 밤 식당 전체(방 배치, 손님 흐름, 상인), 테스트 키 |
| `Bbang/Runtime/Kitchen/BbangKitchenHud.cs` | 주문표, 손님 말풍선, 들고 있는 요리(8차: 조작 힌트 줄은 뺐어요) |
| `Bbang/Runtime/Kitchen/BbangStaff.cs`, `BbangKitchen.Staff.cs` | 8차: 알바 고용 · 일당 · 저장, 알바 행동(`BbangHelper`)과 일 찾기. 10차: `StaffMember`(능력치) · `Crew` · `Applicants`(구인 공고) |
| `Bbang/Runtime/Kitchen/BbangRecipes.cs`, `BbangProgress.cs`, `BbangKitchenTypes.cs` | 레시피, 해금 규칙, 손님 성격 |
| `Bbang/Runtime/Minigames/*.cs` | 미니게임 5종 |
| `Bbang/Runtime/UI/BbangTheme.cs` | 색 토큰 + 7차 UI 스킨(`Resources/Bbang/UI/*.png`, `ClaudeTools/ui7.py`가 그림)을 불러와 9조각 스프라이트로. 그림이 없으면 코드로 그린 대체 그림 |
| `Bbang/Runtime/UI/BbangUI.cs`, `BbangButton.cs` | UI 조립 도우미(Card, Button, VStack/HStack, Text, Scroll 등) |
| `Bbang/Runtime/UI/BbangKo.cs` | 한국어 조사 도우미(`IGa` 등). 이름 뒤 조사는 꼭 이걸로 붙이세요 |
| `GameContent/Runtime/GameFlowHUD.cs` | HUD 뼈대: 레이어, 상호작용 프롬프트. `Toast()`는 8차부터 화면에 안 띄워요(실패 경고만 소리) |
| `GameContent/Runtime/GameFlowHUD.Explore.cs` | 낮 HUD(날짜, 시간, 오늘의 숲, 주문서, 가방 바, 미니맵) |
| `GameContent/Runtime/GameFlowHUD.Service.cs` | 밤 HUD |
| `GameContent/Runtime/GameFlowHUD.Pages.cs` | 모든 창: 타이틀, 계약, 귀가 확인, 준비, 연구, 상인, 수첩, 정산, 가방 교체 등. `Document()`가 공통 창 틀 |
| `GameContent/Runtime/GameFlowHUD.Rewards.cs` | 획득 연출, 도감 쪽지 |
| `GameContent/Runtime/GameFlowHUD.Talk.cs` | 피퍼 대화, 튜토리얼, 할 일 표시와 화살표, 옛이야기 페이지 |
| `GameContent/Runtime/GameFlowHUD.Gamble.cs` | 16차: 도깨비 노름판(홀짝), 주사위 `BbangDiceFace`, 사발 연출 `BbangDiceTable` |
| `Bbang/Runtime/FX/BbangSfx.cs` | 합성 효과음 · 환경음 |
| `Bbang/Content/Items`, `Bbang/Content/Menus` | 재료(ItemSO)와 요리(MenuSO) 에셋 |
| `Bbang/Art/...` | 파이썬으로 생성한 그림(Kitchen, World/Ground, World/Props, pepper, taxi) |
| `Resources/BbangFonts` | 8차: **온글잎 박다현체**(`OnglipParkDahyun.ttf`, 게임 글꼴) + 없는 글자용 Galmuri11 / Galmuri11-Bold / Galmuri14 (OFL) |
| `Bbang/Runtime/World/BbangRegions.cs`, `BbangGroundTiles.cs` | 6차: 지역 이름 · 서식지, 꼭짓점 합성 바닥(물가선 · 거품) |
| `Bbang/Runtime/World/BbangZones.cs` | 7차: 특산품 구역(구역 나누기 · 재료 두 가지 배정 · 이름 · 도감 출처) |
| `Resources/Bbang/UI/*.png` | 7차 UI 스킨 그림(틀 · 명판 · 칸 · 쪽지 · 압정 · 두루마리 · 시계 원판 · 진행 고리 · 게이지 · 숫자 칸 · 버튼) |
| `Bbang/Runtime/World/BbangCreatures.cs`, `BbangMelee.cs`, `BbangGather.cs`, `BbangDex.cs`, `BbangSteam.cs` | 6차: 짐승 · 베기 · 채집 규칙과 숙련도 · 도감 출처 · 화산 증기 |
| `Bbang/Runtime/Kitchen/BbangCooking.cs`, `BbangKitchen.Realtor.cs` | 6차: 요리 방식 · 잔 그림, 부동산 업자 |
| `Bbang/Runtime/Minigames/BbangCookMinigames.cs`, `BbangGatherMinigames.cs` | 6차: 새 조리 · 채집 미니게임 |
| `GameContent/Runtime/GameFlowHUD.Options.cs`, `BbangOptions.cs`, `BbangProfile.cs` | 6차: 설정 창, 이름 입력, 부동산 창, 도감 상세 팝업 |
| `Resources/Bbang/{Characters,Creatures,World}` | 6차 그림: 걷기 프레임, 부동산 업자, 짐승 3프레임, 바깥 지역 장식, 식당 건물 |
| `Bbang/Art/Icons/bbang_icons2.png` | 6차 아이콘 83개(여러 스프라이트 시트, 에셋에서 fileID로 참조) |
| `Bbang/Art/Icons/bbang_icons3.png` | 14차 고급 재료 요리 아이콘 19개(`ClaudeTools/icons3.py`가 시트 + 여러 스프라이트 메타를 만듦) |
| `Bbang/Art/Icons/bbang_icons4.png` | 16차 그림자 먹물 · 칠흑 고기 + 요리 5종 아이콘(`ClaudeTools/icons4.py`) |
| `Bbang/Art/Guests/monster_NN_a/b.png` | 몬스터 손님 40종 × 기본 · 반응 얼굴(사용자가 준 그림을 자름, 185px = 1칸). 00~19 10차, 20~39 15차(검은 실루엣 + 종이색 테) |
| `Bbang/Art/Kitchen/helper_cook.png`, `helper_server.png` | 10차 알바 옷(`ClaudeTools/helper_art.py`, 새 몸 `kbase.py`) |

## 3. UI 규칙 (7차 스타듀밸리풍 스킨 + 흑백 필터, 8차 "덜 친절하게 · 덜 완벽하게")

- **8차 원칙(꼭 지키기):** "너무 잘 만들어서 AI 티가 난다"는 피드백이 있었어요.
  - 상태 알림 창(토스트) 없음. 알림은 화면 변화(돈 · 가방 · 시계 · 손님)와 소리로만.
  - 상시 조작 안내 줄 없음. 키 딱지는 그 순간 누를 키(상호작용 E, 미니게임 키)에만.
  - 창 · 카드에 작은 글씨 설명(부제, "~해요" 안내, 괄호 설명)을 달지 마세요. 필요하면 `BbangTip`(마우스를 올리면)으로.
  - 보상 · 획득 연출은 그림 + 이름만, 2초 이내, 좌클릭으로 넘길 수 있게.
  - 장식(결 · 못 · 얼룩 · 디더링 · 떠다니는 먼지 · 빛 번짐 · 카메라 흔들림)을 새로 늘리지 마세요.
- 스타일: 나무 틀 + 양피지, 짙은 나무 명판, 오목한 칸, 쪽지 + 압정, 두루마리. 8차에 결 · 못 · 얼룩을 빼 단순해졌어요. 둥근 흰 카드, 부드러운 그라데이션, 이모지 같은 "기본 템플릿" 느낌은 **금지**예요.
- 그림은 `ClaudeTools/ui7.py`로 그려요(수정 후 다시 실행 → png만 다시 올리면 돼요). `ui7_mock.py`는 1920x1080 시안 + 흑백 미리보기.
- 색: 따뜻한 나무 · 양피지 색으로 그리고 `BbangMonochrome`이 화면에서 흑백으로 바꿔요. **밝기 차이**로 구분하세요. TMP 테두리(outline) 색은 필터를 안 거치니 테두리는 먹색(`Ink`)만 쓰세요.

  | 토큰 | 색 |
  |---|---|
  | Paper | FFEAB9 |
  | PaperShade | F3CF91 |
  | PaperDeep | DDAE6C |
  | Ink | 3A1E0E |
  | InkSoft | 5A2D14 |
  | Graphite | 7B4D2C |
  | Pencil | A87B52 |
  | Stamp(짙은 빨강) | 9C2A1A |
  | Leaf(초록) | 4E8A2E |

- 스프라이트 용도(한 칸 = 3픽셀):

  | 스프라이트 | 용도 |
  |---|---|
  | `Card` | 나무 틀 양피지 창. 테 **30px**라 안쪽 여백을 **24 이상**(나무 띠 21px) 주세요. HUD 상자는 `FrameInset`(30) 기준 |
  | `FramePlain` | 못 없는 틀(미니맵 액자, `fillCenter = false`로 그림 위에 덮음) |
  | `Chip` | 짙은 나무 명판. 이름판, 제목판, 알림, 배너 |
  | `Panel` / `Slot` / `Inset` | 밝은 칸 / 오목한 재료 칸 / 큰 홈 |
  | `Note` + `Pin` | 찢긴 종이 쪽지(테 18px) + 빨간 압정. 주문서, 주문표, 손에 든 요리 |
  | `Scroll` | 지역 이름 두루마리(가로로만 늘어남) |
  | `Dial` + `DialRing` | 시계 원판 + 진행 고리(Filled Radial, 왼쪽에서 반시계로 절반까지) |
  | `BarFrame` / `BarFill` | 게이지(`BbangUI.Bar`가 높이에 맞춰 1~3배로) |
  | `Digit` | (8차부터 안 씀) 돈은 동전 + 숫자 하나(`MoneyCounter`) |
  | `Shape` | 색을 곱해 쓰는 입체 칩(회색 테 · 위 밝게) |
  | `Button*` | 나무판 버튼(Normal 밝은 나무 · Primary 짙은 나무 · Danger 가장 짙음 · Chip 중간 나무 + 짙은 그림) |
  | `DividerLine` | 새긴 두 줄 선(`BbangUI.Divider`, 리더에도 쓰임). 8차에 양 끝 마름모를 뺐어요 |

- 틀 · 명판 · 쪽지 · 버튼은 나뭇결이 늘어나지 않게 **Tiled**로 그려요(`BbangTheme.TypeFor(sprite)`로 타입을 정하세요. `Image.Type.Sliced`를 직접 쓰지 마세요).
- HUD 배치(7차 사용자 스케치): 왼쪽 위 상태 상자(체력 · 기력 · 돈) + 주문서 쪽지 / 가운데 위 반쯤 걸친 시계 원판(`SetDial`) / 오른쪽 위 미니맵 → 구역 이름판 + 특산품 그림 → 그림 단추. 원판은 창이 열리면 숨겨요.
- 새 창은 `Document()`로 만드세요. 제목 명판, 부제, 구분선, 오른쪽 위 X가 자동으로 붙어요. 여러 사실을 "A · B · C"로 잇지 말고 `facts:`(그림 + 짧은 말 꼬리표)를 쓰세요. X 동작은 `CloseActionFor(page)`에.
- 재료 칸은 그림 + 오른쪽 아래 개수(x5)만(`CountSlot`, `StockSlot`). 이름은 `BbangTip`으로.
- **폰트:** 게임 글꼴은 온글잎 박다현체(손글씨)예요. 글자 몸이 작아서 `BbangTheme.CreateHand`가 1.45배(`FaceInfo.scale`)로 키우고 줄 높이를 갈무리와 같게 맞춰요. 그래서 UI 크기 숫자는 예전 그대로 쓰면 돼요. 굵은 글씨 · 제목은 같은 글꼴을 SDF로 조금 두껍게 칠해요. 없는 글자(한글 2,780자 밖, ①② 같은 기호)는 갈무리로 그려져요. 새 특수문자를 쓰기 전에 fontTools로 들어 있는지 확인하세요.
- 긴 텍스트는 auto-size, NoWrap, Ellipsis로 넘침을 막아요.
- 9차: `BbangUI.Button`은 글자 폭보다 좁아지지 않아요(최소 폭 = 글자 + 여백 + 그림). 손글씨 글꼴은 숫자 · 영문이 넓으니 고정 폭 칸에 숫자를 넣을 땐 넉넉히 잡으세요.
- 9차: TMP 설정의 **한글 줄바꿈 규칙(띄어쓰기 단위)**을 켰어요(`TMP Settings.asset` `m_UseModernHangulLineBreakingRules: 1`). 낱말 중간에서 줄이 바뀌지 않아요.
- 9차: 스크롤 칸 안 격자는 스크롤 막대(16px)만큼 좁게 잡으세요(연구 520×2, 도감 200×5). 넘치면 오른쪽 칸이 막대 밑으로 들어가요.
- 9차: 미니게임의 횟수 · 퍼센트 글자는 먹색 그림(칼 · 틀 · 게이지 · 냄비) 위에 두지 마세요. 먹색 위 먹색 글자는 잘린 것처럼 보여요(썰기 · 받기 · 반죽에서 있었음).
- 9차 **흑백 규칙**: UI 그림은 꼭 `BbangUI.Image`로 만들거나, `AddComponent<Image/RawImage>()`로 직접 붙였으면 바로 `BbangMonochrome.Apply(그림)`을 부르세요. 흑백 검사는 `BbangUI.Rect`로 뭔가 만든 프레임에 한 번 더 돌지만(같은 모양으로 다시 그린 창 대비), 직접 붙인 그림은 그 전에 한 프레임이라도 색이 보일 수 있어요. 확인은 `BbangMonoProbe`(아래 7절).
- 9차: 낮 HUD 오른쪽 위 단추 줄은 [눈 · 1][수첩 · Tab][설정][메뉴 · Esc](키 딱지는 단추의 .5배, 단추 사이 16), 미니맵 오른쪽 아래에 M 키 딱지. 피퍼 첫 대화는 7줄(E 뒤지기 · 좌클릭 · Shift 달리기 · "처음엔 식당 가까이에서만" 안내 포함). 미니게임 제목에 "· 어려움" 같은 난이도 표시는 붙이지 않아요. 맞았을 때 연출은 `Bbang/Runtime/FX/BbangHurtFlash.cs`(플레이어) + `GameFlowHUD.HurtFlash`(화면 가장자리).
- 9차: **1 키 = 화면 UI 켜기/끄기**(`GameFlowHUD.UpdateUiToggle`). 숨기는 건 World Markers · HUD · Toasts 층뿐이고 창 · 대화 · 미니게임 · 보상 카드 · 전환은 그대로 떠요. 새 상시 UI는 이 세 층 중 하나에 넣어야 같이 숨어요.
- 9차: 미니게임 끝 도장은 "성공!" / "실패!"만(`Fail(reason)`의 reason은 화면에 안 씀). 끝나면 본문이 흐려져요. 끝 순간에 따로 대사를 띄우지 마세요.
- 9차: 숙련도는 숫자(N/10)만 보여 줘요. 효과를 %로 적지 마세요.
- 9차: 당기기(물가 · 늪 덤불)는 손을 멈추면 게이지가 줄지 않아요. "!" 뒤 0.3초는 반응 틈. 난이도를 바꿀 땐 `BbangTugTest Play "난이도 초당횟수"`로 직접 돌려 보세요(미니게임 입력은 편집기 전용 `BbangMinigame.TestPressed`로 넣을 수 있음).
- 9차: 타이틀 아래 저작 표기 줄과 오른쪽의 사장 초상 메달("사장 · 이름", 둥실둥실)은 뺐어요. 오른쪽은 숲 풍경만(출처는 `Documentation`에만). 13차: 로고 아래 설명글("낮에는 넓은 숲을 뒤져…")도 뺐어요. 타이틀은 작은 윗줄 · 로고 · 메뉴 단추만.
- 10차: 미니게임 카드 제목 아래에 숙련도 명판(`MinigameSetup.Badge`, "숙련도 3/10" · 요리 "숙련도 2/8"). 시간 게이지는 밝은 채움 + 모래시계, 마지막 2.5초 깜빡임(짙은 홈에 먹색 채움은 안 보여요).
- 11차: 미니게임 카드 순서는 머리글(높이 72, 세로 가운데) → **시간 게이지** → 본문 → 키 딱지. 구분선은 없어요. 위 여백 38(`HeaderTopPad`)은 나무 테와 게이지 사이에서 머리글이 가운데 오게 맞춘 값이에요.
- 10차 밤 식당: 벽에 붙은 조리대 · 배식대는 앞뒤 기준점을 벽선으로 둬요(`Prop(..., sortAt)`). 사람이 옆 칸 조리대에 가려지지 않게요.

## 4. 대사·텍스트 규칙 (5차 피드백)

- 피퍼 말투(9차부터): **조금 순수한 미소녀**. 밝고 조심스러운 존댓말("~요!", "~해 주세요", "~거든요"), 가끔 "앗 / 헤헤 / 와아 / 으음", 자기는 "저", 손님 · 상인께는 높임("가셨어요", "아저씨"). 과한 애교 · 하트 · 반말 · 물결 남발은 금지. 짧고 자연스럽게.
  - 예: "어? 새로 오신 사장님…? 앗, 맞다! 춘팔 씨죠? 반가워요!"
  - 설명서나 안내문 말투는 금지예요.
- 옛이야기는 할머니가 들려주는 옛날이야기 톤("~했대", "~했단다")이에요. 장소당 3조각이고, 하루에 한 조각씩 들을 수 있어요. 수첩 › 탐험에서 다시 들을 수 있어요.

  | 장소 | 이야기 |
  |---|---|
  | 우물 | 달 긷는 할미 |
  | 야영지 | 불씨를 물고 온 새 |
  | 돌무덤 | 잠든 거인 |
  | 폐허 | 그림자를 판 요리사 |
  | 고목 | 하늘을 받치던 나무 |
  | 허수아비 | 밭을 지킨 농부 |

- 게임 안 모든 텍스트는 한국어예요.

## 5. 튜토리얼 구조와 예외 처리 (GameFlowHUD.Talk.cs)

- `Say(id, blocking, flag, page, lines...)`로 대화를 큐에 넣으면 `UpdateTalk`이 처리해요.
  - blocking 대화: 게임을 일시정지하고 UI 방향키 이동을 잠가요. E, Space, Enter로 넘기고, 튜토리얼이면 Esc를 두 번 눌러 건너뛰어요.
  - non-blocking 대화: 저절로 넘어가는 짧은 말이에요. **띄우는 순간 플래그를 완료 처리**해서, 장면이 바뀌어 끊겨도 반복되지 않아요.
- 플래그는 `Tut` 비트값이고 `BbangRunState.TutorialFlags`에 저장돼요(-1 = 건너뜀). 대화가 끝나면 바로 `SaveCampaign`해요(밤 영업 중이나 장면 전환 중에는 빼고).
- 이미 들어가 있는 방어 로직:
  - 대화 중에는 뒤 페이지 버튼이 안 눌려요(`LockUiNavigation`).
  - 대화 직후에는 상호작용을 1초 잠가요(`LockInteract`).
  - 낮에 가방이 비어 있으면 귀가 확인 창의 E가 "더 둘러보기"예요(0.45초 가드).
  - 하루 단계가 바뀌거나 대화를 띄운 페이지가 닫히면 대화를 정리해요.
  - 다른 계약을 불러오면(시드가 바뀌면) 대화 상태를 초기화해요.
  - 첫날 빈손으로 돌아오면 피퍼가 쉬운 요리 2종의 재료를 3접시분 챙겨 줘요(`GiveStarterBasket`).
  - 피퍼 그림이 없어도 2.5초 뒤에는 튜토리얼이 시작돼요.
- 8차: 피퍼 NPC는 **첫날 튜토리얼에만** 식당 문 옆에 서요(`BbangDayWorld`, 둘째 날부터 · 건너뛰면 안 나옴). 대화 상자 속 피퍼(준비 · 정산 튜토리얼)는 그대로예요.
- 9차: **낮 튜토리얼은 첫 대화(`SayIntro`) 하나뿐**이에요. 마지막 줄에서 "짐승은 좌클릭으로 때려서 잡아요"라고 말해요. 8차의 화면 아래 큰 "좌클릭" 카드는 9차 마지막 요청으로 없앴어요(`Tut.Attack` 비트는 남아 있지만 안 씀). 걸어 다닐 때 피퍼가 따라다니며 하던 말(수확 · 해질녘 · 멀리 · 짐승 · 장소 · 가방 꽉 참)과 할 일 표시 · 덤불 화살표는 모두 뺐어요. 새 낮 대사를 다시 넣지 마세요. 준비 · 영업 · 정산 튜토리얼은 그대로예요.

## 6. 1:1 정사각 마름모 바닥 (5차 피드백)

- 팔레트에 평면 바닥 그림이 있으면(`HasFlatGround`) Grid cellSize가 (1,1,1)이 돼요. `CellToWorld`는 마름모의 아래 꼭짓점을 돌려줘요.
- 타일은 32x32px, 32ppu, 중앙 pivot이에요.
- 풀/흙 경계는 네 꼭짓점이 풀인지(N8 E4 S2 W1)로 16가지 모양(Wang corner)을 만들어요. 바탕 타일은 초원, 숲, 꽃밭, 과수원, 흙, 밭, 물, 광장이 있어서 모두 33장이에요.
- 울타리도 45° 각도로 새로 그렸어요.
- 그림을 바꾼 뒤에는 Unity 메뉴에서 "이상한 손님들/낮 월드 팔레트 다시 만들기"를 실행하세요. 누락된 그림이 있으면 팔레트가 자동으로 다시 만들어져요.
- **새 PNG를 추가할 때:** .meta를 반드시 **Single sprite(spriteMode 1)**로 만드세요. Multiple(spriteMode 2) 메타를 복사해 쓰면 그림이 로드되지 않아요. 예전에 소품 19개 중 4개만 뜬 적이 있어요.

## 7. 편집기 전용 테스트 키 (`#if UNITY_EDITOR`)

| 장면 | 키 |
|---|---|
| 어디서나(게임 중) | 4 또는 F8 = 돈 +500,000원(9차, 준비 창 "빚 갚기" 한 번이면 엔딩) |
| 낮 | 5 = 식당 앞으로 순간이동 · 6 = 미니게임 타이머 느리게 · 7 = 다음 랜드마크로(택시 정류장 포함) · 8 = 가방 채우기 · 9 또는 F10 = 1시간 빨리 감기 |
| 밤 | 0 또는 F9 = 아는 레시피 재료를 창고에 채우기 · P = 손님 인내심 4배 · 7 = 진상 손님 성격 강제(14차: 난동꾼까지) · 8 = 영업 바로 끝내기 |

- 로그: `Logs/bbang-play.log` (`BbangLogTap`이 기록해요). 에러나 경고 확인에 쓰세요.
- 14차 시험 도구: `FillStock`, `ForceTrait n`, `BrawlerDue n`, `RecipeReport`, `DiscoverOnly "id …"`, `BrawlNow`(앉은 손님을 난동꾼으로), `BatSwing`, `ChefNearBrawler d`, `ChefTo "x y"`, `ChefHit n`, `BrawlInfo`, `KillPlayer`(낮, 멈칫 중 쓰러짐 재현).
- 10차 시험 도구: `BbangDevTools NewGame`(타이틀에서 새 계약 바로 시작 — 저장을 덮으니 `SaveInfo`로 먼저 떠 두기), `HouseInfo`, `HouseSpot "u v"`, `PlaceActors "cx cy [hx hy]..."`, `StaffPost`, `StaffHire "번호 자리"`, `StaffRoundTrip`, `GuestSmile`. 사용자 저장이 엔딩 단계일 수 있어서 낮 · 준비를 시험할 땐 `NewGame`이 편해요.
- 편집기 브리지(6차): `Assets/GameContent/Editor/ClaudeBridge.cs`. `ClaudeTools/bridge/cmd.txt`에 명령(refresh · play · stop · wait · shot 이름 · invoke 형식 메서드 [인자] · status)을 적으면 실행하고 `out.txt`, `compile.txt`, `shots/*.png`를 남겨요.
  - Unity 창이 뒤에 있으면 에셋 새로고침이 미뤄져요. 파일을 넣은 뒤에는 Unity를 한 번 클릭하고 Ctrl+R을 누르세요.
  - 시험용 함수는 `BbangDevTools`(순간이동 · 사냥 시험 · 재료 주기 · 창 열기 · 조리 미니게임 열기 · 8차 알바 `Staff "1 1"` / `StaffReport`). 목록은 6~8차 작업 문서 끝에 있어요.
  - **7차: Unity 창이 가려지거나 최소화돼도** `invoke BbangDevTools Capture 이름`으로 화면을 찍을 수 있어요(월드 + UI를 따로 그려 합성). `RunInBackground` → `Continue` → `SkipTutorial` 순서로 부르면 클릭 없이 낮부터 시험할 수 있어요. 브리지는 `play` 뒤 명령을 버리니 `play`는 따로 보내세요.
  - 클라우드에서 파일을 넣을 때는 매번 **새 경로에서** 올리세요. 같은 경로를 다시 올리면 예전 내용이 들어간 적이 있어요.
- 9차 **흑백 검사기**(`GameContent/Editor/BbangMonoProbe.cs`): `invoke BbangMonoProbe Begin 이름` → `Mark 장면` … → `End` → `audit/mono_이름.txt`. 캔버스가 그려지기 직전마다 흑백 재질 없는 그림 · 색 남은 글자 · 후처리 꺼진 카메라를 적어요. `Click 버튼이름_번호`로 버튼을 누르고, 설정을 누를 땐 `SaveOptions`/`RestoreOptions`로 값을 되돌리세요.
- 9차 **UI 글자 넘침 검사**(`GameContent/Editor/BbangUiAudit.cs`): `invoke BbangUiAudit Overflow 이름` → `ClaudeTools/bridge/audit/이름.txt`. 화면 캔버스의 모든 글자를 훑어 …잘림 · 칸밖(자기 칸) · 틀밖(담긴 그림 틀) · 화면밖 · 글자끼리 겹침을 적어요(스크롤 마스크에 가려진 줄은 뺌). 미니게임은 `MinigameWorst 이름`(횟수 · 상태 글자에 가장 긴 값을 넣고 본문 밖 · 먹색 그림과 겹침 검사 + 캡처). 창을 여는 도우미: `HudField 필드 값`, `Dex n`, `Gather 1~6`, `Cook 1~10`, `CloseMinigame`, `Story`, `Talk`, `Region 이름`, `SaveInfo 이름` / `RestoreSave 이름`(저장 파일 백업 · 되돌리기). 사냥 확인: `BbangDevTools SpawnNear 짐승id`, `TestHunt 짐승id`(쫓아가며 벰).
- 알려진 무해 경고: `IsPointerOverGameObject() from within event processing…` (원래 코드에서 나오는 것)
- 검증 메뉴: "이상한 손님들/검증/…" (전체 연결, 레시피 데이터, 손님 데이터, 낮 입력 진단)
- 실행 파일 빌드: "이상한 손님들/Windows 실행 파일 만들기"(`Builds/StrangeGuests/이상한 손님들.exe`)
- 15차 시험 도구: `TimeInfo`, `NightTime 1~3`, `SetHp n`, `FenceSpot 0~1`, `Shades n`, `Walk "dx dy 초"` → `WalkReport`, `DeathReturn`, `Beast "dx dy"` / `BeastInfo`, `RoomLevel n`, `GuestFrom n`, `SetProductName 이름`(편집 모드에서), 밤 손님 비율 `TraitStats` · `Patience 배율` · `Speed 배속` · `ChefSafe`.
- 16차 시험 도구: `ShadeHits n`, `BeastHit n`, `Drops`, `SetUpgrade "종류 단계"`(0 가방 · 1 시계 · 2 장화 · 3 칼), `DayRate`(두 번 불러 1초당 게임 분). `BbangCatchTest Play "난이도 [숙련도]"`(받기 자동 플레이) · `BbangCatchTest Simmer`(끓이기 대신 누르기), `BbangMinigame.TestHeld`(꾹 누르는 키 대신 넣기).

## 8. 이전 Claude의 작업 방식 (참고)

- 흐름: 코드 수정 → Unity 참조 DLL로 컴파일 검사(런타임, 에디터, 플레이어 빌드 3종 모두 에러 0) → 프로젝트에 반영 → Unity 편집기에서 직접 플레이하며 화면 확인
- **Play 중에는 .cs를 저장하지 마세요.** Play를 멈추고 반영한 뒤 Unity에서 Ctrl+R로 리컴파일하세요.
- 화면 제어로 Unity를 테스트할 때 알아 둘 점:
  - Claude 데스크톱 앱 창이 화면 오른쪽을 가려서 클릭을 가로챌 수 있어요. 버튼은 왼쪽 부분을 클릭하세요.
  - Esc 키는 도구를 통해 게임에 잘 전달되지 않아요. E, 숫자 키, 클릭을 쓰세요.
  - 미니게임 키는 짧게 누르고 떼기(hold 0.08초, 간격 0.12초)가 잘 먹혀요.
- 시작 순서: 타이틀 → 새 계약 → 계약서 도장 → 떠나기. 튜토리얼 전체를 보려면 새 계약으로 시작하세요.
- 프로젝트 루트의 `ClaudeTools/` 폴더에 이전 Claude가 쓴 스크립트를 모아 뒀어요. 파일 안의 경로 상수는 이전 환경(`/home/claude/...`) 기준이라 쓰려면 고쳐야 해요.

  | 파일 | 용도 |
  |---|---|
  | `world_ground.py` | 1:1 마름모 바닥 타일 33장 + 메타 |
  | `world_props.py` | 낮 소품(울타리, 허수아비 등) 픽셀 아트 + Single 메타(`fix_single`) |
  | `world_art.py`, `kitchen_art.py` | 피퍼, 택시, 밤 주방 잉크 그림 |
  | `content.py` | 재료·요리 ScriptableObject 생성 및 GameFlowSettings 패치 |
  | `content2.py`, `icons2.py` | 6차: 새 재료 53 · 요리 30 · 방식/잔 지정 · 아이콘 시트 |
  | `content3.py`, `icons3.py` | 14차: 고급 재료 요리 19종 에셋 + 아이콘 시트(icons2를 불러 씀) |
  | `content4.py`, `icons4.py`, `gamble_art.py` | 16차: 그림자 재료 2종 · 요리 5종 에셋 + 아이콘, 노름판 사발 그림 |
  | `music17.py` | 17차: 배경 음악 4곡 합성(numpy · scipy · ffmpeg) → ogg + 오디오 메타. 지금은 게임에서 뺐어요(다시 넣을 때만) |
  | `art7.py`, `walk_art.py` | 6차: 짐승 · 부동산 업자 · 바깥 지역 장식 · 식당 건물, 플레이어 걷기 프레임 |
  | `ui_mock.py` | UI 스프라이트 시안. BbangTheme.cs 생성기와 1:1로 대응해요 |
  | `world_proto.py`, `kitchen_proto.py` | 맵과 주방 배치 미리보기 |
  | `compile.sh`, `defines_*.txt` | 컴파일 검사 스크립트(참조 DLL 경로는 환경에 맞게 수정) |

## 9. 지금까지 한 일 (라운드별 요약)

1. **1~2차: 기반 재작성**
   - 프로젝트 분석, UI 디자인 시스템과 HUD 재작성, 낮 월드 50배 절차 생성 + 안개 + 미니맵
   - 랜덤 스폰, 미니게임 포획, 로그라이크 요소, 효과음과 연출
   - 재료·레시피 추가와 해금, 낮 시간 압박 + 해질녘 몬스터 + 등불, 덤불 통일
   - 밤 식당을 2D 아이소 주방 게임플레이로 재구성, 준비 화면과 영업 HUD 개편
2. **3차: 콘텐츠 확장**
   - 재료 단계적 등장, 오후 떠돌이 상인 + 가방 확장, 랜드마크 상호작용, 버그 수정 다수
3. **4차: 난이도와 내용 보강**
   - 진상 손님, 빚 50만 원, 고가 연구 요리, 업그레이드 단계 잠금
   - 희귀 재료는 바깥쪽에서, 택시, 랜드마크 이야기, 맵 자연스럽게
   - 피퍼 타커 튜토리얼 추가
4. **5차(최근 피드백)**
   - 레시피 연구 글자 넘침 수정
   - UI 스타듀밸리풍 전면 교체
   - 1:1 마름모 타일
   - 대사를 자연스럽게, 랜드마크를 옛 신화로 교체
   - 튜토리얼 예외 처리 강화
   - 확인 중 밤 주문표 글자 잘림, 말풍선, 폰트에 없는 ✓ 기호도 수정

5. **6차(외부 피드백 전면 반영)** — 자세한 목록은 `Documentation/6차_피드백_반영_작업목록.md`
   - 아트: UI 흑백화, 걷기 애니메이션, 식당 건물 2D, 하단 그림자, 물/땅 경계 자연화
   - UI: 아이콘 중심, 수첩 버튼 삭제, 이름 입력, 도감 상세, 지역 타이틀, 설정 창
   - 낮: 베기 공격 복구, 포획 + 도축, 짐승 · 고기 9종, 채집 미니게임 6종, 숙련도, 판타지 지역 4곳, 지도 2.3배, 채집물 69종
   - 밤: 상인 업그레이드 전용, 부동산 업자(식당 · 테이블 확장), 요리 방식 10종, 잔 7종, 발견 해금 요리 30종

6. **7차** — 자세한 목록은 `Documentation/7차_피드백_반영_작업목록.md`
   - UI를 손으로 찍은 스타듀밸리풍 스킨으로 전면 교체(흑백 필터 유지), 사용자 스케치대로 HUD 재배치(체력 · 돈 / 시계 원판 / 미니맵)
   - 지역 특산품 구역(구역마다 재료 두 가지), 지역 이름 두루마리, 가방 꽉 참 창 그림 + 개수만, 어색한 부제 · 문구 정리

7. **8차("AI 티" 덜어내기)** — 자세한 목록은 `Documentation/8차_피드백_반영_작업목록.md`
   - 흑백이 풀리던 문제(전역 흑백 볼륨 + 즉시 UI 검사), 토스트 · 조작 줄 · 작은 설명 글 삭제, 스킨 장식 · 먼지 · 빛 번짐 · 카메라 흔들림 삭제, 돈 숫자 칸 삭제
   - 글꼴을 온글잎 박다현체로, 알바(서빙 · 주방), 좌클릭 공격 튜토리얼, 보상 카드 좌클릭 넘기기, 포획 게이지 다시 그림 + 토끼 쉽게, 피퍼는 첫날만, 준비 창 "저장하고 끝내기"

8. **9차** — 자세한 목록은 `Documentation/9차_피드백_반영_작업목록.md`
   - 타이틀 저작 표기 삭제, 짐승은 좌클릭으로 때려서만 잡기(가까이 가면 마우스 딱지), 낮 튜토리얼을 첫 대화 하나로, UI 글자 넘침 전수 검사(검사 도구 추가) 후 부동산 · 상인 값 단추 · 포획 퍼센트 수정
   - 미니게임 횟수 글자 잘림(썰기 · 받기 · 반죽), 1 키 UI 켜기/끄기, "좌클릭" 카드 삭제, 숙련도는 숫자만, 미니게임 끝 글자는 성공!/실패!만, 물가 덤불(당기기) 쉽게, 설정 +/- 때 흑백이 잠깐 풀리던 것, 타이틀 사장 메달 삭제, 테스트 키 4/F8(+500,000원), 빚을 다 갚으면 엔딩이 준비 창에 가려지던 것
   - 지역 두루마리 글자 정가운데, 레시피 카드에 "레시피를 획득했다!", 맞았을 때 연출(깜빡 · 멈칫 · 가장자리 어둡게 · 작은 흔들림), HUD에 눈(1) 단추 · 미니맵 M 딱지, 피퍼 말투를 순수한 미소녀로

9. **10차** — 자세한 목록은 `Documentation/10차_피드백_반영_작업목록.md`
   - 밤 식당 앞뒤 순서(사람이 조리대에 가려지던 것), 알바 옷 구분(주방 머릿수건 + 앞치마 · 서빙 조끼 + 나비넥타이), 미니게임 숙련도 명판, 시간 게이지 뚜렷하게
   - 알바 뽑기(구인 공고 300원 → 세 명 중 한 명, 능력치 걸음 · 손맛 · 싹싹함), 식당 외관을 45° 각도로 새로 그림(충돌 · 정렬 · 시작 자리 맞춤, 건물 뒤로 가면 뒤에 그려지게), 몬스터 손님 20종(웃는 얼굴)

10. **11차** — `Documentation/11차_피드백_반영_작업목록.md`: 미니게임 머리글 가운데 · 시간 게이지를 위로, 식당 외관 잔장식 빼기
11. **12차** — `Documentation/12차_피드백_반영_작업목록.md`: 준비 튜토리얼의 상인 대사 한 줄 빼기, 구인 공고 값 500원부터 두 배씩
12. **13차** — 타이틀 로고 아래 설명글 빼기
13. **14차** — `Documentation/14차_피드백_반영_작업목록.md`: 맞은 순간 멈칫(0.05배속) 중 일시정지되면 느린 시간이 남던 버그(밤 식당이 느려짐) + 넉백이 난간 속으로 파고들던 것, 밤 식당 난동꾼 · 배트 · 밤 체력(0이면 곧장 다음 날) · 쫓아내면 제값, 난동꾼이 밤마다 확률로 꼭 나오게, 고급 재료로만 만드는 요리 19종 · 고급 요리 먼저 주문
14. **15차** — `Documentation/15차_피드백_반영_작업목록.md`: 손님 40종(검은 실루엣 20종), 게임 이름 "이상한 손님들"(저장 폴더 옮기기), 느린 배속이 남는 틈 막기 + 지킴이(`BbangHitStop`), 정산 창 진상 줄 빼기, 자정의 돼지 → 밤 짐승(칸 길찾기 · 스며들기), 끓이기 게이지 뚜렷하게, 식당 넓히기마다 조리대 한 자리, 받기 쉽게, 진상 비율 줄이고 난동꾼 자주
15. **16차** — `Documentation/16차_피드백_반영_작업목록.md`: 등불 업그레이드 → 느림보 시계(낮이 길어짐), 그림자 체력 30 + 그림자 먹물 · 최고급 요리 5종, 밤 짐승 체력 600 + 칠흑 고기, 오후 도깨비 노름판(홀짝, 판돈 한도 없음)
16. **17차** — `Documentation/17차_피드백_반영_작업목록.md`: 배경 음악 4곡을 넣었다가 요청으로 다시 뺌(지금 BGM 없음). 16차 노름판 한도 없앤 것 확인

모든 변경은 Unity에서 플레이해서 확인했어요. 컴파일 에러는 0개예요.

## 10. 참고: 앞으로 손볼 만한 것 (사용자가 요청하지 않았으면 먼저 하지 말 것)

- **저장 파일 지키기:** 사용자가 틈틈이 직접 플레이해요(9차 중에도 새 계약으로 다시 시작함). 시험 배치를 돌리기 전에 먼저 `invoke BbangUiAudit SaveInfo 이름`으로 **지금 저장을 백업**하고, 끝에 `RestoreSave 이름`으로 그 백업을 되돌리세요. 옛 백업(`x0` 등)으로 되돌리면 사용자의 새 진행을 덮어써요. 14차에 확인: 사용자가 빌드한 실행 파일(`BBangIn2nd.exe`)도 **같은 저장 파일**을 써요(에디터가 꺼져 있어도 저장이 바뀌어 있을 수 있음).
- Unity가 닫혀 있으면 브리지 명령(cmd.txt)이 그대로 남아요. 그땐 Unity Hub에서 "BBangIn2nd - 복사본"을 열면 남은 명령부터 처리해요.
- `GrilledFish`(생선구이) 요리 에셋이 프로젝트에 없어서 GameFlowSettings 목록에 빈칸이 있어요(원래부터, 빈 참조 2개).
- 14차에 확인: 이 클라우드 작업 폴더의 사본은 불완전했어요(요리 · 재료 에셋의 .meta 일부가 없었음). 에셋을 다룰 땐 기기에서 먼저 받아(stage) 쓰세요. `Resources/Bbang/*Palette.asset`은 편집기가 만드는 것이라 올리지 마세요.

- 수첩 › 탐험의 옛이야기 목록에 아직 못 찾은 장소 이름(우물, 야영지 등)이 "아직 몰라요"와 함께 보여요. 원하면 이름을 숨기는 처리를 할 수 있어요.
- 밤 주문표에서 진상 태그가 길면 "수상한…"처럼 말줄임돼요(의도한 동작).
