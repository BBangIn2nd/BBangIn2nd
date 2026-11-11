# ClaudeTools

이전 Claude가 이 프로젝트 작업에 쓴 보조 스크립트 모음입니다. Assets 밖에 있어서 Unity는 무시합니다.
각 파일 위쪽의 경로 상수(/home/claude/work/Assets, /mnt/user-data/uploads/... 등)는 이전 작업 환경 기준이므로,
쓰기 전에 이 프로젝트의 Assets 경로로 바꿔 주세요. Python 3 + Pillow 필요.

- world_ground.py : 1:1 마름모 바닥 타일 33장(+ .meta) -> Assets/Bbang/Art/World/Ground
- world_props.py  : 낮 소품 픽셀 아트(+ Single sprite .meta) -> Assets/Bbang/Art/World/Props
- world_art.py, kitchen_art.py, kitchen_meta.py : 피퍼·택시·밤 주방 잉크 그림
- content.py (+ content_guids.json) : 재료/요리 ScriptableObject 생성, GameFlowSettings 패치
- ui_mock.py : 스타듀풍 UI 스프라이트 시안 (BbangTheme.cs 생성기와 1:1 대응)
- world_proto.py, kitchen_proto.py, scene.py : 맵/주방 배치 미리보기
- compile.sh, defines_rt.txt, defines_ed.txt : Unity 참조 DLL로 csc 컴파일 검사 (DLL 경로는 환경에 맞게 수정)

그림을 바꾼 뒤에는 Unity 메뉴 "빵소매트릭/낮 월드 팔레트 다시 만들기"(또는 밤 식당 팔레트)를 실행하세요.
