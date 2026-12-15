# 대장장이의 꿈 | 구루마 Prime 모션 교체 요청

- 작성일: 2026-12-15
- 대상: Antigravity / Unity 개발
- 기존 수정 요청: [Blacksmith-Cart-Grip-CoreLoop-Fix.md](https://docs.google.com/document/d/19MWyJwutftSn4hc-7VgdsDhKngDlqm1_/edit)
- 이번 요청은 구루마 파지 개선을 위해 기존 Swift 모션을 대체하는 작업이다. 아래의 보정된 모션을 우선 활용한다. 채광 발판 오류 수정 요청은 기존 MD의 §3 기준을 유지한다.
- 사용자 직접 플레이 확인 방식 유지. 자동 테스트, 수동 플레이 테스트, 스크린샷, 영상 녹화와 업로드 작업은 요청하지 않는다.

## 1. 교체 리소스

ArtResource 폴더의 `Blacksmith-CartPull-Prime-Unity.zip` 사용.

| 파일 | 용도 |
|---|---|
| `Blacksmith-CartPull-Idle-Prime-Grip.fbx` | 기본 대기 클립 교체 권장 |
| `Blacksmith-CartPull-Run-Prime-Grip.fbx` | 기본 이동 클립 교체 권장 |
| `Source/Blacksmith-CartPull-Idle-Prime.fbx` | Meshy Prime 원본 보관 |
| `Source/Blacksmith-CartPull-Run-Prime.fbx` | Meshy Prime 원본 보관 |

Prime으로 클립을 재생성했지만 원본 달리기는 팔 흔들림과 수평 Root Motion이 남아 있었다. 보정본은 Blender에서 원본의 하체 움직임을 유지하면서 좌우 팔을 허리 뒤쪽에 배치하도록 상체 관절 애니메이션을 베이크하고, 골반의 수평 위치 이동을 고정한 파일이다. 기존 28본 리그, 30fps, 약 2초 길이 유지. FBX 재임포트 및 대표 프레임 확인 완료. Unity 안에서 구루마와의 실제 접점을 맞춘 상태는 아니다.

## 2. Unity 적용 요청 (최소 변경)

1. 기존 `Assets/BlacksmithDream/Art/Vehicles/Cart/Lv01/`에 보정 FBX 두 개 추가. Unity Humanoid Avatar 및 기존 캐릭터 메시, 리깅을 재사용한다. 이전 Swift 애니메이션은 복구용으로 보존.
2. CartPull Idle/Run 상태(또는 기존 Override Controller)에 보정 클립 연결. 기존 전환 파라미터, 이동 입력, 캐릭터 루트, 골반 Y축 보정 및 접지 구조 유지. Root Motion 비활성화. Loop Time 설정. 리임포트 시 2~61프레임으로 표시될 수 있으므로 실제 가져온 클립 범위를 사용한다.
3. 기존 구루마 프리팹, 좌우 바퀴, CargoSocket, 구루마 성장용 외형 슬롯 유지. 구루마를 끌 때 팔 근육/관절이 다시 부자연스럽게 꺾이지 않도록 기존 양손 IK가 새 클립을 최소한으로 보정하도록 연결한다. 기존 IK weight 및 Hint를 무조건 높이지 않는다.
4. 손목 본과 손바닥 실제 접촉 지점은 다르므로 LeftHandHandle/RightHandHandle의 위치와 방향을 자연스러운 손 자세에 맞춰 조절한다. 카트의 위치·손잡이 높이·너비·각도를 합리적인 범위에서 튜닝한다. 팔 길이 변경이나 새 전신 리깅 작업은 도입하지 않는다.
5. 현재 리그에는 개별 손가락 관절이 없고 손가락 끝을 나타내는 본만 존재한다. 이 리그로 실제로 손가락을 각각 굽혀 손잡이를 감싸는 정밀 애니메이션을 만들 수 없다. 손의 회전과 카트 손잡이 접점 및 기존 손 형태를 최대한 자연스럽게 맞춘다. 추가 손가락 리깅, 모델 재생성, 유료 리소스는 별도 기획 요청 전에는 하지 않는다.
6. 구루마를 잡는 자세의 보정과 애니메이션 교체에 집중한다. 기존 광산/포지/상점/후원 룰, 골드, 이동속도, 적재량 및 기존 Stage B/Phase2 피드백은 그대로 둔다.

완료 후 변경 파일, 적용 클립 및 커밋 ID만 인수인계 문서에 간단하게 기록한다. 기획자가 직접 플레이 후 추가 수정을 판단할 예정이다.

