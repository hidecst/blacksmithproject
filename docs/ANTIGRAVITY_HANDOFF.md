# Antigravity 개발 인수인계 문서 — 대장장이의 꿈 (BlacksmithDream)

> **회사 PC 등 다른 컴퓨터의 Antigravity에서 이어서 작업할 때:**
> Google Drive의 **`ANTIGRAVITY_HANDOFF.md`**(이 파일)와 **`GEMINI_HANDOFF.md`**를 먼저 읽고, GitHub 저장소(`https://github.com/hidecst/blacksmithproject.git`)를 클론해 작업을 이어가면 됩니다.

- **최종 갱신일**: 2026-12-14 (22:26 KST)
- **Git 원격 저장소**: `https://github.com/hidecst/blacksmithproject.git` (`main` 브랜치)
- **최신 코드 커밋**: `5862b0b` (`Implement movement feedback prototype (Stage B default ON, Stage C toggleable OFF)`)
- **Unity 버전 / 파이프라인**: Unity 6 (`6000.7.0f1`) URP, 세로 화면 `720×1280` (모바일 포트레이트)
- **협업 구조**:
  - 기획 / 아트 / 데이터 테이블: 사용자 + ChatGPT (Google Drive 폴더 & Google Sheets 관리)
  - Unity 개발 / 씬 빌더 / 자동 검증 / Git 관리: Antigravity (로컬 작업 후 `origin/main` 푸시; 사용자 요청 없이 ChatGPT 작성 Drive 문서를 임의 덮어쓰기 금지)

---

## 1. Google Drive 핵심 참조 파일 목록 (프로젝트 폴더 ID: `18rCI0KKmhatslrNMYSUlD0BQENqtJ7oc`)

| 파일명 | Drive ID | 역할 |
|---|---|---|
| **`ANTIGRAVITY_HANDOFF.md`** | *(이 문서)* | Unity 구현 상태, 파일 구조, 스위치/설정값, 검증 결과, 다음 작업 안내 |
| **`GEMINI_HANDOFF.md`** | `16qAo2R491lv27I5RdMt9VlYCMatDOejh` | 기획·테이블·시설 구조 최신 기준 (ChatGPT 관리) |
| **`Blacksmith-Movement-Feedback-Prototype.md`** | `17woVUp-jIK_LawZByQzO-6iM0dRpFLCB` | 이동 재미 강화 프로토타입(Stage A~D) 상세 기획 |
| **`Blacksmith-First-3-Minutes.md`** | `1t9_gvJIx_rQraUgoSHxI3T81heYe0DOj` | 첫 3분 플레이 테스트 관찰 항목 |
| **`Blacksmith-Movement-Feedback-Demo.mp4`** | `1EyrQ-di-ROSyspawlpt-XltOuODqo4_X` | Stage B + Stage C 이동 피드백 자동 시연 영상 (`720×1280`, 30fps, 17초) |
| **`UI-Art-Guide.md`** | `1Zv472IUFwwq4LM1AtLvarEIbzt_EORgV` | Figma 캐주얼 판타지 UI 스타일 가이드 |
| **`MercenaryOffice-Prototype.md`** | `1CVoFIExCWVLZx1IP37GF9LTt52d5wGb1` | 3시 용병 사무소 6단계 흐름 기획 |
| **`TableData/`** | `1RR4wpC23vs6XydBr5g3X1xZ0E27AVtB2` | Google Sheets 데이터 테이블 모음 (`Mining`, `BlackSmith` 등) |
| **`ArtResource/`** | `1Tp0f2UnmdfPDupQJ73bygigc-nIJsM9V` | 캐릭터, 광석/상자, 건물 Lv01, 발판 등 3D/2D 아트 리소스 |

---

## 2. 현재까지 완료된 마일스톤 (Git 히스토리)

| 커밋 | 내용 |
|---|---|
| `2d2cd17` | 3시 용병 사무소 6단계 흐름(5초 원정 게이지 + 우하단 HUD + 3초 언스케일드 흔들림 공개 + 1회 보상 수령), 5등급 장비 상자 프리팹, Unity Recorder 5.1.8 설치 |
| `84c6d56` | 4개 시설 Lv01 3D 건물 모델 교체 (`Blacksmith-Buildings-Lv01`), `FacilityVisualController` 기반 외형 분리 |
| `74729a0` | 마을 맵·길 확장 |
| `e91c510` | 3-레이어 스플랫 지면(`URP_GroundSplat.shader`, Grass/Dirt/StonePlaza + `GroundSplatMap.png`), `SkyboxGradient.shader`, 원경 언덕/안개 |
| `e292eb3` | Figma 캐주얼 판타지 UI 시스템 (`UiStylePalette.asset`, `NotoSansKR_Bold_SDF.asset`, 재사용 TMP 외곽선 머티리얼 5종, 9-slice 라운드 스프라이트 4종, 3D 립 공용 `FantasyButton` 프리팹 3종) |
| `aaabd47` | 4개 시설 건물 전부 각 발판의 12시(`+Z`) 방향 정남향(`180°`) 정렬 |
| `0488be0` | 대장장이 캐릭터 레벨·경험치·경험치 HUD·레벨업 팝업 전면 제거, 독립 `MineLevel`(Lv.1~10 MAX) 도입, 12시 채광(`MiningPad`) / 공용 업그레이드(`UpgradePad`) 이중 발판 분리, 광산 업그레이드 팝업, 1~10레벨 외형 교체 슬롯 구조, 골드/광산 레벨 저장 연동 |
| `138b5c4` | 크로스-PC 인수인계 문서(`docs/ANTIGRAVITY_HANDOFF.md`) 추가 |
| `5862b0b` | **이동 재미 강화 프로토타입 1차 구현** (`Blacksmith-Movement-Feedback-Prototype.md` 기준): Stage B 4종 기본 활성화, Stage C(작업 완료 출발 부스트 +30%/0.5초) 별도 토글(기본 OFF), Stage D(불씨 시스템) 1차 테스트 이후로 보류 |

---

## 3. 핵심 아키텍처 및 주요 파일 경로

### 데이터 & 핵심 로직 (`Assets/BlacksmithDream/Scripts/`)
- **테이블 JSON**: `Assets/BlacksmithDream/Resources/TableData/GameTables.json`
  - `ItemList` (11종: 골드, 광석 5종 `101001001..101005001`, 장비 상자 5종 `201001001..201005001`)
  - `MiningConfig` (`TickCnt = 1.0`)
  - `MineLevel` (Lv.1~10: 비용 0 / 300~2,700G, 채광 간격 1.00초~0.55초, 광석 보유량 10~19, 확률 그룹 1~10, Lv.10 `NextLevel = -1`)
  - `Mining` (50행: 10레벨 × 5광석), `Craft`, `SellPrice`, `DonateConfig`, `DonateList`, `DonateChance`, `DonateReward`
- **Core**:
  - `Scripts/Core/GameManager.cs` — 싱글톤, `DataRepo`, `Inventory`, `MineLevelData`, `IsMercenaryModalOpen` / `IsUpgradeModalOpen` (`Time.timeScale = 0` 및 드래그 입력 차단), `TryUpgradeMine()`, `PersistState()`
  - `Scripts/Core/MineLevel.cs` — 광산 Lv.1~10 독립 관리, 골드 부족/MAX 판별, 원자적 업그레이드 및 `OnMineLevelChanged` 이벤트
  - `Scripts/Core/InventoryManager.cs` — 광석 주머니(`SetOreBagCapacity` 동적 확장), 장비 상자(최대 10개 스택), 골드(`AddGold`, `TrySpendGold`)
  - `Scripts/Core/SaveSystem.cs` — `gold` 및 `mineLevel` 저장/복원 (`PlayerPrefs` JSON)
  - `Scripts/Core/MovementFeedbackAudio.cs` — 런타임 자체 합성 SFX(지면별 발소리 3종, 발판 타격음, 10개 적재 완료음, 출발 부스트음) 및 4-슬롯 `AudioSource` 풀링 (외부 유료 음원 미사용, 0.085초 중첩 방지)
  - `Scripts/Core/MobileHapticHelper.cs` — Android JNI `Vibrator`/`VibrationEffect.createOneShot(18ms, 65)` 지원 기기 1회 약한 햅틱 호출 (미지원 기기/에디터 안전 무시)
- **Effects**:
  - `Scripts/Effects/MovementDustPool.cs` — 단일 풀링 URP 카툰 파티클(`Sprites/Default` 알파 빌보드, `ParticleSystem.Emit` 무할당): 지면(잔디/흙길/돌광장)별 발걸음 먼지, 제동 먼지, 발판 착지 링 먼지, 10개 달성 상단 황금 반짝임, 출발 부스트 잔상
- **Player**:
  - `Scripts/Player/BlacksmithController.cs` — 드래그 조이스틱 이동, 3.1 거리 기반 발걸음 먼지/발소리, 3.2B `visualRoot` 전용 출발 전방 기울임(최대 4°)/회전 반대 뱅킹(최대 5°)/정지 제동, 3.2C 작업 완료 출발 부스트(토글형), 3.3 상자 수량 단계별(0 / 1~3 / 4~6 / 7~9 / 10) 통합 시각 탄성·기울임 및 10개 1회 축하(바닥 상자 및 양손 IK 고정 유지)
  - `Scripts/Player/BlacksmithCarryHandIK.cs` — `Animator` 오브젝트에 직접 부착, 손바닥 위(palm-up) 양손 IK 및 달리기 골반 높이 고정 (`LeftHandHandle`/`RightHandHandle`은 `CarryCrateSocket` 자식)
- **World**:
  - `Scripts/World/WorkPad.cs` — 수평 거리 기반 결정적 진입/이탈 판정 + `AccentRing` 발광 + 3.4 진입 타격감(시각 자식 전용 95% 눌림/복원 0.16초 `unscaledDeltaTime`, 착지 먼지, 타격음, 햅틱, 동일 발판 0.35초 쿨다운, `OnAnyPadEntered`)
  - `Scripts/World/FacilityUpgradePad.cs` — 공용 업그레이드 발판 (`facilityId` + 진입 1회 이벤트)
  - `Scripts/World/FacilityVisualController.cs` — 1~10레벨 외형 슬롯 배열(`levelVisualPrefabs[10]`), 상위 모델 미배정 시 하위 최고 레벨 모델 안전 폴백
  - `Scripts/World/MineStation.cs` (12시), `ForgeStation.cs` (9시), `ShopStation.cs` (6시) — 기존 작업/경제 규칙 유지 + 실제 수량 변화 후 정상 완료 시에만 `ReserveDepartureBoost(workPad)` 1회 호출
  - `Scripts/World/MercenaryOfficeStation.cs` (3시) — 6단계 용병 후원/원정/3초 언스케일드 공개/1회 보상 수령
- **UI**:
  - `Scripts/UI/GameHudController.cs` — 좌상단 광산 레벨 배지 + 광석/장비 상자 현황, 우상단 골드, 안내 스트립 (캐릭터 EXP HUD 제거됨)
  - `Scripts/UI/MineUpgradePopupUI.cs`, `MercenaryOfficeUI.cs`, `ExpeditionHudWidget.cs`, `FantasyButton.cs`, `UiStylePalette.cs`

### 씬 빌더 & 자동 검증 (`Assets/BlacksmithDream/Editor/` & `Tests/PlayMode/`)
- `Editor/BlacksmithSceneBuilder.cs` — 메뉴 `BlacksmithDream/Build Stage 1 Prototype Scene` 또는 배치 `BuildStage1SceneBatch`로 `MainGame.unity` 및 모든 프리팹·머티리얼·UI·`MovementFeedbackAudio`·`MovementDustPool` 결정적 재생성
- `Editor/FantasyUiBuilder.cs` — Figma 캐주얼 판타지 UI 자산 및 전체 HUD/팝업 생성
- `Editor/Stage1Verifier.cs` — 배치 검증 (`BlacksmithDream.EditorTools.Stage1Verifier.RunAllVerificationsBatch`)
- PlayMode 테스트 5종 (`Assets/BlacksmithDream/Tests/PlayMode/`):
  - `MovementFeedbackPlayModeTests.cs`
  - `MineUpgradePlayModeTests.cs`
  - `MercenaryPlayModeTests.cs`
  - `BuildingVisualsPlayModeTests.cs`
  - `CarryRunPlayModeTests.cs`

---

## 4. 이동 재미 강화 프로토타입 설정값 (`PrototypeConfig.asset`)

| 구분 | 설정 필드 (`PrototypeConfig`) | 기본값 | 비고 |
|---|---|---:|---|
| Stage B | `enableFootstepDustAndAudio` | `true` | 3.1 발걸음 먼지(2~4개, 0.25~0.45초, 1.0m 간격, 실속도 ≥ 0.20 m/s) + 지면별 발소리(피치 0.95~1.05) |
| Stage B | `enableMotionTiltFeedback` | `true` | 3.2B 출발 전방 기울임(최대 4°), 회전 반대 뱅킹(최대 5°), 복원 0.16초, 정지 제동 0.12초 |
| Stage B | `enableCrateStackFeedback` | `true` | 3.3 상자 0/1~3/4~6/7~9/10 단계별 탄성(최대 0.035m)·기울임(최대 4°)·정지 복귀(0.18초) + 10개 1회 반짝임/완료음 |
| Stage B | `enableWorkPadImpactFeedback` | `true` | 3.4 발판 시각 95% 눌림/복원(0.16초 unscaled), 0.35초 쿨다운, 착지 먼지/타격음/`enableWorkPadHaptic=true` |
| Stage C | `enableCompletionDepartureBoost` | `false` | 3.2C 작업 정상 완료 후 출발 부스트(+30% = `1.30x`, 0.50초, 종료 0.15초 완만 복귀, 5초 예약 만료). **B 검수 후 인스펙터에서 별도 켜기** |
| Stage D | 불씨 시스템 (3.5) | **보류** | 1차 플레이 테스트(A vs B vs C) 이후 필요 시 별도 구현(기본 비활성화 예정) |

---

## 5. 자동 검증 결과 & 미실행(실기기 미확인) 항목

### 실행 완료 (Windows Unity 6000.7.0f1 배치 모드)
- `Stage1Verifier.RunAllVerificationsBatch`: **통과 (`EXIT=0`)**
- PlayMode 테스트 **5 / 5 전원 통과 (`FAILED=0`)**:
  - `BuildingVisualsPlayModeTests` — Passed
  - `CarryRunPlayModeTests` — Passed
  - `MercenaryPlayModeTests` — Passed
  - `MineUpgradePlayModeTests` — Passed
  - `MovementFeedbackPlayModeTests` — Passed
- 17초 자동 시연 영상(`Blacksmith-Movement-Feedback-Demo.mp4`, 720×1280, 30fps) 녹화·프레임 검수 및 Google Drive 업로드 완료

### 미실행 / 실기기 미확인 항목 (명시 기록)
- **Android 테스트 빌드 (APK/AAB)**: **미실행** (Windows Unity 배치 빌드/PlayMode 자동 테스트까지만 수행)
- **Android 실기기 햅틱 체감 검증**: **미실행** (`MobileHapticHelper` JNI 구현 완료, 실기기 진동 세기/지원 여부 확인 필요)
- **실기기 사운드 음량·음색 청감 검증**: **미실행** (`footstepAudioVolume=0.34`, `workPadAudioVolume=0.40`, `maxCrateChimeVolume=0.44`는 초기 가안)
- **A vs B vs C 첫 3분 플레이 테스트 (`Blacksmith-First-3-Minutes.md` 기준)**: **미실행**
- **Stage D 불씨 시스템**: 1차 플레이 테스트 이후로 **구현 보류**

---

## 6. 다음 PC(회사 PC)에서 이어서 작업하는 방법

1. **Git 클론 (또는 최신 pull)**
   ```powershell
   git clone https://github.com/hidecst/blacksmithproject.git
   cd blacksmithproject
   ```
2. **Unity Hub**: Unity 6 (**`6000.7.0f1`**)으로 프로젝트 열기
3. **Antigravity 설정 팁**:
   - 좌측 **Projects**에 클론한 `blacksmithproject` 폴더를 프로젝트(활성 워크스페이스)로 열어 두고, 권한 프리셋을 **`Auto`**(또는 **`Turbo`**)로 설정하면 반복 승인 팝업 없이 작업 가능합니다.
   - Google Drive / Figma 플러그인 로그인 연결
4. **다음 예정 작업 후보**:
   - Stage B 실플레이/에디터 체감 튜닝 → `PrototypeConfig.asset`에서 `enableCompletionDepartureBoost = true` 켜고 Stage C 비교 테스트
   - 필요 시 Android APK 빌드 후 실기기 햅틱·사운드·첫 3분 플레이 테스트 수행
   - B/C 테스트 결과에 따라 Stage D(불씨 시스템) 진행 여부 또는 다음 시설(포지/상점/용병 사무소) 업그레이드 확장 진행

### 배치 검증 커맨드
```powershell
# 씬 재빌드 & 자동 검증
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath "<프로젝트경로>" -executeMethod BlacksmithDream.EditorTools.Stage1Verifier.RunAllVerificationsBatch -logFile verify.log

# PlayMode 전체 테스트 (5종)
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "<프로젝트경로>" -runTests -testPlatform PlayMode -testResults playmode_results.xml -logFile playmode.log
```

---

## 7. 유지해야 할 구현 규칙 & 트러블슈팅 메모

1. **Unity 배치 모드 실행 전 에디터 종료 확인**: 프로젝트가 열려 있으면 락 충돌 발생.
2. **배치 모드 스크린샷/영상 캡처**: `-batchmode`에서 `WaitForEndOfFrame()` 대신 `Camera.targetTexture` (`720×1280` `RenderTexture` + `cam.Render()` + `ReadPixels`) 사용 (`GameHUDCanvas`는 `ScreenSpaceCamera`, `planeDistance = 1f`로 임시 전환). MP4 녹화는 `UnityEditor.Media.MediaEncoder`로 결정적 30fps 인코딩 가능.
3. **Blender/Meshy FBX 축 규칙**: Meshy 건물/상자 FBX는 X `-90°`, Blender 발판 FBX(`MiningPad.fbx`, `UpgradePad.fbx`)는 Y `180°` 보정, 텍스처 머티리얼은 `_BaseColor = Color.white` 유지.
4. **URP 카툰 파티클**: `MovementDustPool`은 `Sprites/Default` 알파 빌보드를 사용해 셰이더 스트리핑/투명 블렌딩 누락을 방지.
5. **Unity 6.7 API**: `FindAnyObjectByType<T>()` / `FindObjectsByType<T>()` 사용.
6. **테스트 후 잔여 씬 정리**: Unity TestRunner 중단 시 `Assets/InitTestScene*.unity`가 남을 수 있으므로 커밋 전 확인·삭제.
