# Antigravity 개발 인수인계 문서 — 대장장이의 꿈 (BlacksmithDream)

> 다른 PC에서 작업을 이어갈 때 Antigravity에게 **`docs/ANTIGRAVITY_HANDOFF.md`와 `docs/GEMINI_HANDOFF.md`를 읽고 이어서 작업하자**고 지시하면 현재까지의 구조·규칙·완료 내역·검증 방법을 그대로 이어받을 수 있습니다.

- **최종 갱신일**: 2026-12-14
- **Git 원격 저장소**: `https://github.com/hidecst/blacksmithproject.git` (`main` 브랜치)
- **Unity 버전 / 파이프라인**: Unity 6 (`6000.7.0f1`) URP, 세로 화면 `720×1280` (모바일 포트레이트)
- **협업 구조**:
  - 기획/아트/테이블: 사용자 + ChatGPT (Google Drive 폴더 & Google Sheets 관리)
  - Unity 개발/빌드/테스트/Git 관리: Antigravity (로컬 repo 작업 후 `origin/main` 푸시; 요청 없는 한 Drive 기획 문서는 임의 덮어쓰기 금지)

---

## 1. 현재까지 완료된 마일스톤 (Git 히스토리 기준)

| 커밋 | 내용 |
|---|---|
| `2d2cd17` | 3시 용병 사무소 6단계 흐름(5초 원정 게이지 + 우하단 HUD + 3초 언스케일드 흔들림 공개 + 1회 보상 수령), 5등급 장비 상자 프리팹, Unity Recorder 5.1.8 |
| `84c6d56` | 4개 시설 Lv01 3D 건물 모델 교체 (`Blacksmith-Buildings-Lv01`), `FacilityVisualController` 기반 외형 분리 |
| `74729a0` | 마을 맵·길 확장 |
| `e91c510` | 3-레이어 스플랫 지면(`URP_GroundSplat.shader`, Grass/Dirt/StonePlaza + `GroundSplatMap.png`), `SkyboxGradient.shader`, 원경 언덕/안개 |
| `e292eb3` | Figma 캐주얼 판타지 UI 시스템 (`UiStylePalette.asset`, `NotoSansKR_Bold_SDF.asset`, 재사용 TMP 외곽선 머티리얼 5종, 9-slice 라운드 스프라이트 4종, 3D 립 공용 `FantasyButton` 프리팹 3종) |
| `aaabd47` | 4개 시설 건물 전부 각 발판의 12시(`+Z`) 방향 정남향(`180°`) 정렬 |
| `0488be0` | 대장장이 캐릭터 레벨·경험치·경험치 HUD·레벨업 팝업 전면 제거, 독립 `MineLevel`(Lv.1~10 MAX) 도입, 12시 채광(`MiningPad`) / 공용 업그레이드(`UpgradePad`) 이중 발판 분리, 광산 업그레이드 팝업, 1~10레벨 외형 교체 슬롯 구조, 저장 연동 |

---

## 2. 핵심 아키텍처 및 주요 파일 경로

### 데이터 & 핵심 로직 (`Assets/BlacksmithDream/Scripts/`)
- **테이블 JSON**: `Assets/BlacksmithDream/Resources/TableData/GameTables.json`
  - `ItemList` (11종: 골드, 광석 5종 `101001001..101005001`, 장비 상자 5종 `201001001..201005001`)
  - `MiningConfig` (`TickCnt = 1.0`)
  - `MineLevel` (Lv.1~10: 비용 0 / 300~2,700G, 채광 간격 1.00초~0.55초, 광석 보유량 10~19, 확률 그룹 1~10, Lv.10 `NextLevel = -1`)
  - `Mining` (50행: 10레벨 × 5광석), `Craft`, `SellPrice`, `DonateConfig`, `DonateList`, `DonateChance`, `DonateReward`
- **Core**:
  - `Scripts/Core/GameManager.cs` — 싱글톤, `DataRepo`, `Inventory`, `MineLevelData`, `IsMercenaryModalOpen` / `IsUpgradeModalOpen` (`Time.timeScale = 0` 및 드래그 입력 차단), `TryUpgradeMine()`, `PersistState()`
  - `Scripts/Core/MineLevel.cs` — 광산 Lv.1~10 독립 관리, 골드 부족/MAX 판별, 원자적 업그레이드 및 `OnMineLevelChanged` 이벤트
  - `Scripts/Core/InventoryManager.cs` — 광석 주머니(`SetOreBagCapacity`로 동적 확장), 장비 상자(최대 10개 스택), 골드(`AddGold`, `TrySpendGold`)
  - `Scripts/Core/SaveSystem.cs` — `gold` 및 `mineLevel` 저장/복원 (`PlayerPrefs` JSON)
- **Player**:
  - `Scripts/Player/BlacksmithController.cs` — 드래그 조이스틱 이동, 최대 10개 수직 상자 운반 스택, 이동 시 출렁임, `Run`/`CarryIdle`/`CarryRun` 제어
  - `Scripts/Player/BlacksmithCarryHandIK.cs` — `Animator` 오브젝트에 직접 부착, 손바닥 위(palm-up) 양손 IK (`LeftHandHandle`/`RightHandHandle`은 `CarryCrateSocket` 자식)
- **World**:
  - `Scripts/World/WorkPad.cs` — 수평 거리 기반 결정적 진입/이탈 판정 + `AccentRing` 발광 피드백
  - `Scripts/World/FacilityUpgradePad.cs` — 모든 시설에서 공용 재사용하는 업그레이드 발판 (`facilityId` + 진입 1회 이벤트 `OnAnyFacilityUpgradeRequested`)
  - `Scripts/World/FacilityVisualController.cs` — 1~10레벨 외형 슬롯 배열(`levelVisualPrefabs[10]`), 상위 레벨 모델 미배정 시 하위 최고 레벨 모델로 안전 폴백
  - `Scripts/World/MineStation.cs` (12시) — 좌측 `MineWorkPad` (`-1.75, 0, 6.5`, 반경 1.32m), 우측 공용 `MineUpgradePad` (`+1.75, 0, 6.5`, 반경 1.32m), 레벨 변경 시 외형 동기화
  - `Scripts/World/ForgeStation.cs` (9시), `ShopStation.cs` (6시), `MercenaryOfficeStation.cs` (3시)
- **UI**:
  - `Scripts/UI/GameHudController.cs` — 좌상단 광산 레벨 배지 + 광석/장비 상자 현황, 우상단 골드, 안내 스트립 (캐릭터 EXP HUD 없음)
  - `Scripts/UI/MineUpgradePopupUI.cs` — 광산 업그레이드 모달 (현재→다음 레벨/속도/보유량/5광물 확률/비용/업그레이드·닫기 버튼)
  - `Scripts/UI/MercenaryOfficeUI.cs`, `ExpeditionHudWidget.cs`, `FantasyButton.cs`, `UiStylePalette.cs`

### 씬 빌더 & 자동 검증 (`Assets/BlacksmithDream/Editor/` & `Tests/PlayMode/`)
- `Editor/BlacksmithSceneBuilder.cs` — 메뉴 `BlacksmithDream/Build Stage 1 Prototype Scene` 또는 배치 메서드 `BlacksmithSceneBuilder.BuildStage1SceneBatch`로 모든 프리팹·머티리얼·UI·`MainGame.unity`를 결정적으로 재생성
- `Editor/FantasyUiBuilder.cs` — `UiStylePalette.asset`, `NotoSansKR_Bold_SDF.asset`, TMP 외곽선 머티리얼 5종, 9-slice 스프라이트 4종, `Btn_Primary_Green`/`Btn_Secondary_Blue`/`Btn_Confirm_Gold` 프리팹, 전체 HUD & 팝업 생성
- `Editor/Stage1Verifier.cs` — 배치 검증 (`BlacksmithDream.EditorTools.Stage1Verifier.RunAllVerificationsBatch`)
- PlayMode 테스트 4종 (`Assets/BlacksmithDream/Tests/PlayMode/`):
  - `MineUpgradePlayModeTests.cs`
  - `MercenaryPlayModeTests.cs`
  - `BuildingVisualsPlayModeTests.cs`
  - `CarryRunPlayModeTests.cs`

### 공용 프리팹 경로 (`Assets/BlacksmithDream/Prefabs/`)
- `Prefabs/Environment/UpgradePad.prefab` — 타 시설(포지, 상점, 용병 사무소) 업그레이드 추가 시 그대로 인스턴스화해 `facilityId`만 연결
- `Prefabs/Environment/MiningPad_Visual.prefab` — 황금 곡괭이 채광 발판
- `Prefabs/UI/Btn_Primary_Green.prefab`, `Btn_Secondary_Blue.prefab`, `Btn_Confirm_Gold.prefab`
- `Prefabs/Items/` — 광석 5종(`101001001..101005001`), 장비 상자 5종(`201001001..201005001`)
- `Prefabs/Buildings/` — 4개 시설 Lv01 모델 프리팹
- `Prefabs/Characters/Blacksmith.prefab`

---

## 3. 유지해야 할 구현 규칙 & 트러블슈팅 메모

1. **Unity 배치 모드 실행 전 에디터 종료 확인**: 프로젝트가 열려 있으면 배치 모드 락 충돌이 나므로 반드시 Unity 프로세스 종료 후 실행합니다.
2. **배치 모드 스크린샷 캡처**: `-batchmode`에서 `WaitForEndOfFrame()`이나 `ScreenCapture`를 쓰면 멈출 수 있으므로 항상 `Camera.targetTexture` (`720×1280` `RenderTexture` + `cam.Render()` + `ReadPixels`) 방식을 사용합니다 (`GameHUDCanvas`는 촬영 순간 `ScreenSpaceCamera`, `planeDistance = 1f`로 임시 전환).
3. **Blender/Meshy FBX 축 규칙**:
   - Meshy 건물/상자 FBX: Z-up → X `-90°` 보정
   - Blender 발판 FBX (`MiningPad.fbx`, `UpgradePad.fbx`): Y-up이나 문양이 남쪽을 향하므로 Y `180°` 보정 적용됨
   - 텍스처가 붙은 머티리얼은 `_BaseColor = Color.white` 유지 (색 곱셈 금지)
4. **9-slice UI 스프라이트**: `TextureImporter`에서 `SpriteImportMode.Single`, `spritePixelsPerUnit = 100f`, `mipmapEnabled = false`, `Uncompressed` 필수.
5. **Unity 6.7 API**: `FindAnyObjectByType<T>()` / `FindObjectsByType<T>()` 사용 (`FindObjectOfType` 금지).
6. **테스트 후 잔여 씬 정리**: Unity TestRunner가 중단되면 `Assets/InitTestScene*.unity`가 남을 수 있으므로 커밋 전 확인·삭제.

---

## 4. 다른 PC에서 세팅 및 검증 커맨드

```powershell
# 1. 클론
git clone https://github.com/hidecst/blacksmithproject.git
cd blacksmithproject

# 2. Unity Hub에서 Unity 6000.7.0f1로 프로젝트 열기 (또는 배치 검증 실행)
# 배치 검증:
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath "<프로젝트경로>" -executeMethod BlacksmithDream.EditorTools.Stage1Verifier.RunAllVerificationsBatch -logFile verify.log

# PlayMode 전체 테스트:
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "<프로젝트경로>" -runTests -testPlatform PlayMode -testResults playmode_results.xml -logFile playmode.log
```
