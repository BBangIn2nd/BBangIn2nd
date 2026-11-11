# 손님 데이터 만들기

Project 창에서 우클릭 → **Create → SO → 손님 → 손님 정보**로 `CustomerDefinitionSO`를 만듭니다. 작성한 손님을 **출현 목록**(`CustomerCatalogSO`)의 Customers에 넣으면 등장합니다. Weight는 상대적인 등장 비중입니다.

- Display Name: 화면과 주문 정보에 표시할 이름.
- Species: Pixel(픽셀), Piker(피커), Immuno(이뮤노). 픽셀은 정상적인 말로 주문합니다.
- Sprite: 손님 이미지. Sprite Height와 Sprite Offset으로 기존 3D 공간 속 2D 몸의 크기/위치를 조정합니다. 기존 콜라이더와 이동은 그대로 사용합니다.
- Orders: 손님이 요구할 기존 MenuSO와 선택 비중, 주문별 대사/지불 금액. 비어 있으면 기존 MakeFood 메뉴에서 고릅니다.
- Order Dialogue / Wrong Order Dialogue / Satisfied Dialogue / Leaving Dialogue / Complaints: 사람이 직접 작성하는 손님 대사입니다. `{menu}`는 해당 MenuSO의 음식 이름으로 바뀝니다.
- 금액은 **주문별 Override Payment → 손님 Override Payment → MenuSO Price** 순으로 선택하고 Tip을 더합니다. 정상 제공 및 진상전 승리 완료 때 한 번 지급합니다. 오답/취소/퇴장/환불 패배는 음식 대금을 지급하지 않습니다.
- Patience Seconds: 카운터에서 실제 주문을 끝낸 뒤 기다리는 시간. 0은 무제한입니다. 줄 서는 중과 대사 표시 중에는 차감하지 않습니다.
- Enable Mood Changes: 이뮤노만 사용하는 선택 사항. Mood Check Interval마다 Cancellation Chance를 검사하고, 성공적으로 응대하면 Bonus Tip Chance에 따라 Bonus Tip을 추가합니다.
- Override Troublemaker Chance: 켜면 이 손님의 진상 확률을 사용합니다. 끄면 기존 N_CustomerManager의 확률을 유지합니다. 종족의 조급함/변덕과 진상 전투는 별개입니다.
- 출현 목록의 Disruption Tolerance Seconds: 진상 행동을 해결하지 못했을 때 다른 대기 손님이 떠나기까지의 시간. 0은 사용하지 않습니다. 진상 처리 중에는 새 손님 입장을 잠시 기다립니다.

확인된 사용자 설정에 따라 **샘플 3종은 모두 기본 주문만 사용합니다.** 피커의 Patience는 0, 이뮤노의 Enable Mood Changes는 꺼져 있습니다. 특수 행동을 원하면 각 SO에서 직접 켜고 수치를 정하세요. 픽셀에는 추가 주문 해석이나 종족 특수 행동이 없습니다. 메뉴 가격은 프로젝트에 이미 있던 MenuSO 값을 사용합니다. 진상으로 대기 손님이 떠나는 시간 45초는 검토용 플레이테스트 값이며 확정 기획이 아닙니다.

`Resources/GameContent/CustomerCatalog.asset`는 기존 밤 씬의 기본 출현 목록입니다. 통합 게임 설정에서 다른 목록을 지정할 수 있습니다. 새 손님 SO만 만든 것으로는 출현하지 않으므로 목록에 반드시 등록하세요. 기존/추가 프리팹의 `N_CustomerInteract`에 특정 Definition을 지정하면 그 데이터가 출현 목록보다 우선합니다.

저장소에는 세 종의 확정 캐릭터 이미지가 포함되지 않았고, 기존 밤 씬의 캐릭터 스프라이트 참조 일부도 원본이 없습니다. 통합 설정은 빈 Sprite에 기존 플레이어 이미지의 첫 프레임을 임시로 연결합니다. 각 종의 최종 이미지는 손님 SO의 Sprite에서 교체하세요. 이 임시 외형은 최종 캐릭터 아트가 아닙니다. Sprite를 비워 두면 기존 프리팹 외형을 유지합니다.

## 연결과 검증

통합 관리자는 밤 씬의 `N_CustomerManager.ConfigureService(catalog, count)`를 시작 전에 호출합니다. 준비 중에는 줄 이동/주문/재입장이 시작되지 않습니다. `BeginService()`에서 기존 줄의 손님을 먼저 등록하고, 정해진 수만 입장시킵니다. `OnServiceCompleted`는 마지막 손님 처리 후 한 번 발생합니다. `StopService()`는 남은 손님과 진행 중 진상 행동, 입장 예약을 중지하며 추가 수익을 지급하지 않습니다.

1. 샘플을 복제해 Orders를 음식 1개로 제한하고 진상 확률을 Override 0으로 설정합니다. Sprite/대사/Payment를 바꾸고 영업을 시작해 그대로 나타나는지 확인합니다.
2. 틀린 음식에는 수익이 없고 올바른 음식에는 설정한 금액이 정확히 한 번 증가하는지 확인합니다.
3. 일일 인원을 초기 줄보다 작게/크게 설정해 초과 입장이 없고 마지막 손님 후 결과로 넘어가는지 확인합니다.
4. 피커의 Patience를 짧게 설정하고, 이뮤노의 Cancellation Chance를 1로 설정해 무보상 퇴장과 다음 손님의 주문을 확인합니다.
5. 진상 확률을 1로 설정해 기존 4종 대응을 검증하고, 대기 손님의 이탈과 승리 수익/환불 패배를 확인합니다.
6. 준비/정산/씬 전환 도중 손님이 생성되거나 수익이 뒤늦게 지급되지 않는지 확인합니다.

위 항목은 실제 Unity 플레이 검증 절차입니다. 이 문서 자체는 플레이 검증 통과를 의미하지 않습니다.
