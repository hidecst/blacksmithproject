# 대장장이의 꿈 — 1단계 구현 결과 보고 (Gemini → 사용자 / ChatGPT)

- **작성일**: 2026-12-11
- **로컬 프로젝트 경로**: `D:\blacksmithproject`
- **Unity 버전**: `6000.7.0f1` (Universal 3D URP + Android Build Support / SDK / NDK / OpenJDK 설치 확인)
- **메인 씬**: `Assets/BlacksmithDream/Scenes/MainGame.unity` (Build Settings `[0]` 등록 완료)

---

## 1. 생성 / 변경된 주요 파일

### 문서 및 설정
- `.gitignore` — Unity 표준 무시 규칙 (`Library`, `Temp`, `Builds` 등 제외, `.meta` 포함)
- `docs/GEMINI_HANDOFF.md`, `docs/prototype.md` — Google Drive 최신 인수인계 문서 반영
- `docs/STAGE1_REPORT.md` — 본 1단계 작업 보고서

### 데이터 테이블 및 설정
- `Assets/BlacksmithDream/Resources/TableData/GameTables.json` — Google Sheets(`Item`, `Mining`, `BlackSmith`) 최신 스냅샷
- `Assets/BlacksmithDream/Resources/PrototypeConfig.asset` — 모든 미정 임시값을 인스펙터에서 즉시 조절 가능한 ScriptableObject
- `Assets/BlacksmithDream/Scripts/Data/GameDataModels.cs`
- `Assets/BlacksmithDream/Scripts/Data/GameDataRepository.cs`
- `Assets/BlacksmithDream/Scripts/Data/PrototypeConfig.cs`

### 코어 로직
- `Assets/BlacksmithDream/Scripts/Core/GameManager.cs` — 테이블/세이브/인벤토리/레벨 초기화 및 세로 고정
- `Assets/BlacksmithDream/Scripts/Core/InventoryManager.cs` — 광석 주머니 한도(10), 원자적 제작(`TryConsumeAndCraft`), 상자/골드 관리
- `Assets/BlacksmithDream/Scripts/Core/ProgressionManager.cs` — `BlackSmith.Level`(1~10, `NextLevel=-1` 시 `Max` 정지), 초과 경험치 보존
- `Assets/BlacksmithDream/Scripts/Core/SaveSystem.cs` — 누적 경험치·골드·광산 레벨 JSON 영구 저장

### 플레이어 및 월드 (1단계 루프)
- `Assets/BlacksmithDream/Scripts/Player/BlacksmithController.cs` — Unity Input System 터치/마우스 드래그 이동 + 에디터 WASD 보조, 임시 모델 흔들림·망치 스윙 연출
- `Assets/BlacksmithDream/Scripts/Player/QuarterViewCameraFollow.cs` — 대장장이 상시 추적 3D 쿼터뷰 카메라
- `Assets/BlacksmithDream/Scripts/World/WorkPad.cs` — 공통 원형 작업 발판(XZ 거리 판정, 활성 시 녹색 발광 링)
- `Assets/BlacksmithDream/Scripts/World/MineStation.cs` — 12시 광산, 0.3초/틱 자동 채광, 주머니 10개 한도, 이탈 즉시 중단
- `Assets/BlacksmithDream/Scripts/World/ForgeStation.cs` — 9시 대장간, 광석 포물선 투입 + 0.3초/개 자동 제작 + 상자 버블 팝, 이탈 시 광석 손실/중복 생성 방지
- `Assets/BlacksmithDream/Scripts/World/ParabolicProjectile.cs`, `CratePopEffect.cs`

### UI 및 자동 씬 빌더 / 검증
- `Assets/BlacksmithDream/Scripts/UI/GameHudController.cs` — 좌상단 레벨·경험치 바(`Max` 대응), 우상단 골드, 광석 주머니·철제 상자·1단계 목표(5개) 표시, 테스트 초기화 버튼
- `Assets/BlacksmithDream/Scripts/UI/ForgeProgressBarUI.cs` — 대장간 상단 월드 추적 제작 진행 바
- `Assets/BlacksmithDream/Scripts/UI/DragJoystickUI.cs` — 화면 플로팅 드래그 조이스틱
- `Assets/BlacksmithDream/Scripts/UI/UiFontInitializer.cs` — Windows/Android OS 한글 동적 폰트 자동 적용
- `Assets/BlacksmithDream/Editor/BlacksmithSceneBuilder.cs` — `BlacksmithDream > Build Stage 1 Prototype Scene` 메뉴로 씬·머티리얼·UI 재생성
- `Assets/BlacksmithDream/Editor/Stage1Verifier.cs` — 배치모드 자동 검증기

---

## 2. 사용한 미정 임시값 (`Assets/BlacksmithDream/Resources/PrototypeConfig.asset`)

| 항목 | 임시값 | 비고 |
|---|---:|---|
| `moveSpeed` | `5.2 m/s` | 이동 속도 (미정) |
| `minePadPosition` | `(0, 0, 4.6)` | 12시 광산 발판 위치 (미정) |
| `forgePadPosition` | `(-4.2, 0, 0)` | 9시 대장간 발판 위치 (미정) |
| `workPadRadius` | `1.45 m` | 공통 발판 반경 (미정) |
| `dragJoystickRadius` | `110 px` | 1080×1920 기준 드래그 반경 |
| `cameraOffset` | `(0, 12.5, -9.2)` | 3D 쿼터뷰 카메라 오프셋 |
| `craftTickSeconds` | `0.3 s` | 투입+제작 합산 기본 처리량 유지 |
| `resetTickOnPadExit` | `true` | 발판 이탈 시 미완성 틱 0초 초기화 (가안) |
| `crateCapacity` | `0` (무제한) | 상자 보관 한도 (미정) |
| `initialGold` | `0` | 검수 기준 초기 골드 |
| `oreArcHeight` | `2.0 m` | 포지 투입 포물선 높이 |
| `cratePopDuration` | `0.28 s` | 완성 상자 버블 팝 시간 |

---

## 3. 실제로 확인한 동작 (Unity 6000.7.0f1 배치모드 검증)

- C# 스크립트 전체 컴파일 통과 (**에러 0, 경고 0**).
- `MainGame.unity` 씬 자동 생성, URP Lit 머티리얼 및 스프라이트 생성, 세로 고정(`Portrait`), Build Settings 등록 확인.
- `Stage1Verifier` 자동 테스트 통과:
  - `GameTables.json` 로드 및 `MiningConfig.TickCnt = 0.3초`, `ActionConfig(Mining=1, Craft=1, Donate=10)` 일치 확인.
  - 광산 1레벨 50회 롤 모두 철광석(`101001001`) 1개 드롭 확인.
  - 빈 주머니 → 10개 채광 성공(+10 EXP), 11번째 채광 거부(수량 10 / EXP 10 유지) 확인.
  - 철광석 10개 제작 → 광석 0 / 철제 장비 상자 10 / 누적 EXP 20, 남은 광석 없을 때 중복 생성 없음 확인.
  - 누적 EXP 30 도달 시 레벨 2(0/70) 전환 및 최대 레벨 10(`NextLevel=-1`)에서 경험치 획득 중단(`IsMaxLevel=true`) 확인.
  - 씬 내 필수 컴포넌트(`GameManager`, `BlacksmithController`, `QuarterViewCameraFollow`, `MineStation`, `ForgeStation`, `GameHudController`, `ForgeProgressBarUI`, `DragJoystickUI`) 연결 확인.

---

## 4. 남은 작업 및 주의사항

1. **실기/에디터 수동 플레이 확인**: 배치모드에서는 로직·씬 구성만 검증했으며, Unity 에디터 Play 모드 및 실제 Android 기기에서의 터치 드래그 감각·카메라 거리·발판 가림 여부는 직접 확인이 필요합니다.
2. **Git 설치 및 원격 푸시**: 현재 PC에 Git이 미설치 상태(`winget` 설치 시 관리자 권한 UAC 필요)라 `hidecst/blacksmithproject` 원격 푸시는 아직 하지 않았습니다. Git 설치 후 `git init` → `origin` 연결 → 첫 커밋/푸시 진행 예정입니다.
3. **2단계(선택과 보상)**: 6시 장비 상점(자동 판매)과 3시 용병 사무소(파티 목록, 후원 5초 원정 / 3초 쿨타임, 우측 하단 원정 진행 아이콘, 결과 팝업) 구현 예정.
4. **3단계(아트 적용)**: Google Drive의 `Blacksmith-FBX.zip`, `IronCrate-FBX.zip` 임포트 및 카메라 비율 점검, 캐릭터 리깅/모션 추가 예정.
