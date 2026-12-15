# 대장장이의 꿈 · 구루마 V2 적용 요청

안티그래비티 작업용 · Unity 6 URP · 2026-12-15

**요청**   손잡이 사이에서 양손으로 구루마를 끄는 자세와 이동 거리 기반 달리기를 Lv.1에 함께 적용한다. 아래 ZIP과 이 문서가 이번 작업 기준이다. 기존 Prime/Swift 보정본과 V1 파지 수치를 V2에 합치지 않는다.

[Blacksmith-Cart-V2-Unity.zip](https://drive.google.com/file/d/10LwyRJB_ClYwdVTlgh4oR4Nl_70MQs89/view?usp=drivesdk) · Google Drive `BlackSmith/ArtResource` · 파일 ID `10LwyRJB_ClYwdVTlgh4oR4Nl_70MQs89`  
압축 안의 `Preview/SideGrip-QuarterView.png`와 `Preview/SideGrip-Hands.png`가 목표 자세다. 기존 코드 참고점은 `e33456b`다. 현재 브랜치에서 변경된 클래스나 필드는 동등한 위치에 연결한다.

## 1. V2 전용 외형 생성

1. ZIP의 `CartV2/` 폴더만 `Assets/BlacksmithDream/Art/Vehicles/Cart/Lv01/CartV2/`에 넣는다. `Preview/`는 프로젝트에 넣을 필요 없다.
2. `Tools → Blacksmith → Build Cart V2 Visual` 또는 `BlacksmithDream.SideGrip.Editor.CartV2Builder.Build()`를 실행한다. 같은 경로에 `Cart_Lv01_V2.prefab`이 생성된다. 프로젝트에 asmdef가 있으면 Editor와 런타임 스크립트를 해당 어셈블리에 맞춘다.
3. `BlacksmithCart.prefab`의 `levelVisualPrefabs[0]`과 실제 씬의 Lv.1 오버라이드를 V2로 연결한다. `BlacksmithSceneBuilder`가 재생성할 때도 이 프리팹을 선택하게 한다. 기존 V1 파일과 나머지 슬롯은 보존한다.

| ZIP 파일 | 역할 |
|---|---|
| `Cart_Lv01_SideGrip.fbx` | 손잡이를 연장하고 중심 간격을 0.744m로 넓힌 수레. 양쪽 바퀴와 적재 기준점 유지 |
| `Smith_CartV2.fbx` | 28본 캐릭터, 손잡이를 감싼 고정형 장갑, 어깨·팔꿈치·다리를 함께 구동하는 CartIdle 2초와 CartRun 0.5초 |
| `Editor/CartV2Builder.cs` | 축·배율 정렬과 프리팹 생성. 기존 BaseColor 또는 FBX 내장 텍스처 사용 |
| `CartV2DistanceDriver.cs` | 전용 Generic Animator에서 두 클립 혼합, 실제 평면 이동 거리에 따라 보행 위상 갱신 |

## 2. 플레이어와 수레 연결

- V2 판별은 **활성 외형 인스턴스**의 `CartV2DistanceDriver` 유무로 한다. 기존 수레의 위치 추종과 바퀴 회전, `CargoSocket` 적재·투척은 유지한다. 루트와 `Visual`은 등배율이다. V2는 이미 실측 크기와 기울기를 반영했으므로 길이 1.95m 정규화, X축 1.36배, 13도 회전, 원점 재정렬을 다시 적용하지 않는다.
- `BlacksmithCartController`의 최초 배치와 매 프레임 추종에 같은 기준을 쓴다. V2에서는 수레 회전은 플레이어의 수평 회전과 일치시키고 잔여 트레일러 회전을 초기화한다. 플레이어 발밑에 기존 수평 제동 오프셋을 한 번만 더한 위치를 `RiderOrigin`과 일치시킨다. 바퀴 접지면의 Y를 유지한다.
- 프리팹 기준 `RiderOrigin = (0, 0, 1.05)`, 좌우 손잡이 `(±0.372, 0.723, 1.07)`이다. 기존 손잡이 중점 계산식을 유지하면 플레이어 기준 `cartHandleAnchorLocalOffset = (0, 0, +0.020)`을 V2에만 적용한다. 기존 `-0.15`를 더하거나 위치를 두 번 보정하지 않는다. 바퀴 피벗은 직속 `WheelLeft/Right`이고 반지름은 약 0.33m다.
- 캐릭터는 V2 내부에 포함된다. 원래 플레이어의 루트, 입력, 충돌, 카메라, 인벤토리는 유지한다. 아래 코드는 기존 컨트롤러에 연결할 호출 형태다. 참조는 외형 생성·교체 시점에 저장한다.

```csharp
// activeVisual = 현재 생성한 구루마 외형, originalBody = 기존 대장장이 본체 Renderer
var v2 = activeVisual.GetComponentInChildren<BlacksmithDream.SideGrip.CartV2DistanceDriver>(true);
if (v2 != null && v2.Ready)
    v2.Bind(playerRoot, originalBody);
```

- 활성화 이후 한 번 연결하고 재장착 또는 재활성화 시 다시 연결한다. `playerRoot`는 실제 이동 Transform이다. `originalBody`에는 기존 본체의 SkinnedMeshRenderer를 전달한다. `Bind`는 해당 렌더러의 표시만 끈다. 교체·해제 시 이전 드라이버의 `Unbind()`와 외형 비활성화로 복원한다. 위치 재설정 시 `ResetDistance()`를 호출한다.
- V2가 활성화된 동안 기존 `CartGripUpperBody` 가중치를 0으로 두고 기존 `BlacksmithCarryHandIK`의 수레용 손목·팔꿈치 보정을 건너뛴다. 새 캐릭터에는 V1 Animator Controller, 골반 Y 고정, 팔 IK를 추가하지 않는다. V1과 빈손 경로는 유지한다.
- `CartRun` 한 주기는 두 걸음에 2.50m다. 드라이버가 실제 XZ 변위로 자동 재생하므로 플레이어 속도, 부스트 수치, 전역 Animator 속도는 변경하지 않는다. 장갑은 구루마 전용 고정형이며 빈손 모드에는 기존 캐릭터를 쓴다.

## 작업 범위와 상태

채광·제작·후원·판매, 골드, 적재량, 발판 판정과 카메라 설정은 유지한다. 작업 후 변경한 파일과 적용 상태만 간단히 남긴다. 별도 테스트·녹화·캡처 작업은 제외한다.

Blender에서 두 FBX 재임포트, 손잡이와 양손 기준점, 직선 접지 구간, 루프 연결을 확인했다. Unity 프로젝트에서 컴파일과 씬 연결은 아직 진행하지 않았다. 이 문서는 적용 요청본이다.
