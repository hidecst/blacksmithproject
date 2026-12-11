# 대장장이의 꿈 | Gemini 중간 개발 보고 (`GEMINI_PROGRESS.md`)

- **작성일**: 2026-12-11
- **저장소**: `https://github.com/hidecst/blacksmithproject` (`main`)
- **로컬 경로**: `D:\blacksmithproject`
- **Unity 버전**: `6000.7.0f1` (Universal 3D URP, Android Build Support / SDK / NDK / OpenJDK 설치 확인)
- **메인 씬**: `Assets/BlacksmithDream/Scenes/MainGame.unity` (Build Settings `[0]`, 세로 고정 `Portrait`)

---

## 1. 현재까지 완료된 구현 요약

### A. 1단계: 첫 플레이 루프 (완료)
- **화면/카메라/조작**: 세로 고정 3D 쿼터뷰 카메라 상시 추적(`QuarterViewCameraFollow`), Unity Input System 기반 터치·마우스 플로팅 드래그 이동(`BlacksmithController`, `DragJoystickUI`) + 에디터 WASD 보조.
- **공통 작업 발판 (`WorkPad`)**: 모든 건물 공통 원형 돌 발판(XZ 거리 판정, 진입 시 녹색 발광 링, 이탈 시 즉시 작업 중단).
- **12시 광산 (`MineStation`)**: `MiningConfig.TickCnt = 0.3초`, 초기 주머니 광석 한도 `10개`(가득 차면 채광 및 채광 경험치 중단), `Mining` 확률표 기반 드롭, 채광 `+1 EXP`.
- **9시 대장간 (`ForgeStation`)**: `BlackSmith.Craft` 테이블 기반 1:1 제작(`0.3초/개`, 광석 종류별 독립 처리), 광석 포물선 투입 + 대장간 상단 월드 추적 진행 바(`ForgeProgressBarUI`) + 완성 상자 버블 팝, 제작 `+1 EXP`.
  - 이탈 시 미완성 틱 0초 초기화(`resetTickOnPadExit = true`) + 원자적 커밋(`TryConsumeAndCraft`)으로 광석 손실 및 중복 상자 생성 차단.
- **레벨/경험치/저장 (`ProgressionManager`, `SaveSystem`)**: `BlackSmith.Level`(1~10, `NextLevel=-1` 시 `Max` 정지), 초과 경험치 보존, JSON 영구 저장(`Application.persistentDataPath/blacksmith_save.json`).
- **HUD (`GameHudController`)**: 좌상단 레벨 배지 + `EXP x / y`(`Max` 대응), 우상단 골드, 상단 광석 주머니·철제 상자·진행 안내 배너, 좌하단 `테스트 초기화` 버튼, OS 한글 동적 폰트 자동 적용(`UiFontInitializer`).

### B. 2단계(일부): 6시 장비 상점(판매소) & 전체 테이블 적용 (완료)
- **6시 판매소 (`ShopStation`, `ShopProgressBarUI`)**:
  - 6시 방향 `(0, 0, -4.6)`에 카메라 시야를 가리지 않는 저높이 판매소 오브젝트 + 공통 발판 배치.
  - `BlackSmith.SellPrice` 테이블 기준 자동 판매 (철제 `15G` / 구리 `60G` / 은빛 `90G` / 금빛 `130G` / 미스릴 `180G`), **판매 경험치 0**, 상자 카운터 투입 + 골드 코인 팝 연출 + 황금 진행 바.
  - 채광/제작 `0.3초`와 완전히 분리된 독립 조절값(`sellTickSeconds = 0.35초`, `sellStartDelaySeconds = 0.0초`) 적용.
  - 판매/초기화로 보유 상자가 0개가 되면 가슴 앞 대표 상자가 자동 숨김되고 빈손 모션으로 복귀하며, 대장간 적재 상자 표시도 보유 수량과 동기화.
- **Google Drive `TableData` 전체 반영 (`GameTables.json`, `GameDataRepository`)**:
  - `Item.ItemList` (11행)
  - `Mining.Mining` (50행, 1~10레벨 확률표 합계 `100000`, 4레벨 철 `65000`), `MiningConfig` (`TickCnt = 0.3초`)
  - `BlackSmith.Level` (10행), `ActionConfig` (`Mining=1`, `Craft=1`, `Donate=10`, 판매 `0`), `Craft` (5행), `SellPrice` (5행)
  - `BlackSmith.DonateConfig` (`ComeBackTime=5초`, `CoolTime=3초`), `DonateList` (`1001 보통 용병단`, 철제 상자 5개), `DonateChance` (실패 10% / 소박 30% / 중박 30% / 대박 30%), `DonateRewardGroup` (`0 / 100 / 250 / 1,000`골드) — `RollDonateOutcome()` 및 성공률 계산 메서드까지 준비 완료.

### C. 3단계(선행 적용): 실제 3D 아트 & 리깅/애니메이션 적용 (완료)
- **철광석 프리팹 (`Assets/BlacksmithDream/Prefabs/Items/IronOre_101001001.prefab`)**:
  - Drive `ArtResource/Item/IronOre/IronOre-FBX.zip` 적용 (`ItemIdx = 101001001`, URP Lit + `512px` 텍스처, 외경 `0.46m` 정규화, 콜라이더 제거).
  - **채광 직후 주워 담기(`MineStation`)**와 **대장간 포지 투입(`ForgeStation`)**, 12시 광산 수레 장식에 동일 프리팹 사용.
- **철제 장비 상자 프리팹 (`Assets/BlacksmithDream/Prefabs/Items/IronCrate_201001001.prefab`)**:
  - Drive `ArtResource/Item/IronCrate/IronCrate-FBX.zip` 적용 (`ItemIdx = 201001001`, URP Lit + `512px` 텍스처, `0.72m` 바닥 피벗 정규화).
  - 대장간 제작 완료 상자, 대장장이 가슴 앞 운반 상자, 6시 판매소 진열/투입 상자에 공용 적용.
- **리깅된 대장장이 & 5종 애니메이션 (`Assets/BlacksmithDream/Prefabs/Characters/Blacksmith.prefab`)**:
  - Drive `Blacksmith-Unity-Animation.zip` (`Blacksmith-Rig.fbx` + 5종 모션 + `Blacksmith-BaseColor.png`) 적용.
  - `Humanoid` Avatar 생성 및 5개 모션 FBX Avatar 재사용, `Apply Root Motion = false`, `Loop Time` & `Root Transform Bake Into Pose` 적용.
  - `BlacksmithAnimator.controller`: `Idle` / `Run` / `CarryIdle` / `CarryRun` / `Pickup` 5개 상태 구성, 이동 여부(`IsMoving`)와 상자 보유 여부(`IsCarrying`) 기반 `0.12초` 짧은 블렌딩 전환.
  - 대장장이 키 `1.90m` (발바닥 `y = 0`), 가슴 앞 `CarryCrateSocket`에 대표 상자 1개 표시/숨김 연동.

---

## 2. 사용 중인 미정 임시값 (`Assets/BlacksmithDream/Resources/PrototypeConfig.asset`)

| 항목 | 현재 임시값 | 설명 |
|---|---:|---|
| `moveSpeed` | `5.2 m/s` | 대장장이 이동 속도 |
| `minePadPosition` | `(0, 0, 4.6)` | 12시 광산 발판 위치 |
| `forgePadPosition` | `(-4.2, 0, 0)` | 9시 대장간 발판 위치 |
| `shopPadPosition` | `(0, 0, -4.6)` | 6시 판매소 발판 위치 |
| `workPadRadius` | `1.45 m` | 공통 발판 반경 |
| `cameraOffset` | `(0, 12.5, -9.2)` | 3D 쿼터뷰 카메라 오프셋 |
| `craftTickSeconds` | `0.3 s` | 제작 1개당 처리량 (투입+제작 합산) |
| `sellTickSeconds` | `0.35 s` | 판매소 상자 1개당 자동 판매 간격 (독립) |
| `sellStartDelaySeconds` | `0.0 s` | 판매소 발판 진입 후 판매 시작 지연 |
| `resetTickOnPadExit` | `true` | 발판 이탈 시 미완성 틱 0초 초기화 |
| `crateCapacity` | `0` (무제한) | 상자 보유 한도 (추후 10 등 조정 가능) |
| `initialGold` | `0` | 검수 기준 초기 골드 |
| `blacksmithTargetHeight` | `1.90 m` | 리깅 대장장이 키 |
| `ironOreTargetWorldSize` | `0.46 m` | 철광석 한 덩이 크기 (사용자 플레이 확인 완료) |
| `ironCrateTargetWorldSize` | `0.72 m` | 철제 장비 상자 크기 |
| `carriedCrateLocalOffset` | `(0, 0.88, 0.56)` | 가슴 앞 운반 상자 소켓 위치 |

---

## 3. 자동 검증 및 사용자 플레이 확인 내역

- **Unity `6000.7.0f1` 배치모드 자동 검증 (`Stage1Verifier`)**:
  - 컴파일 **에러 0, 경고 0**
  - 전체 테이블 수치(`Item`, `Mining` 50행, `MiningConfig`, `Level` 1~10/Max, `ActionConfig`, `Craft`, `SellPrice`, `DonateConfig/List/Chance/RewardGroup`) 검증 통과
  - 10개 채광(+10 EXP, 11번째 거부) → 10개 제작(+10 EXP, 합계 20) → 5개 판매(`75G`, `0 EXP`) → 30 EXP 레벨 2 전환 → 10레벨 `Max` 정지 검증 통과
  - `IronOre_101001001.prefab` 크기(`0.460m`)·공용 참조(`MineStation == ForgeStation`), `IronCrate_201001001.prefab`, `Blacksmith.prefab` Humanoid Avatar 및 5개 Animator 상태 클립 검증 통과
- **사용자 Unity 에디터 직접 플레이 확인**:
  - 1단계 이동·채광·제작 루프 정상 동작 확인
  - 철광석 프리팹 크기(`0.46m`) 적정 확인
  - 리깅 캐릭터 운반 모션 ↔ 초기화 시 빈손 모션 복귀 확인

---

## 4. 주요 커밋 이력 (`origin/main`)

1. `61957b0` — Unity 6 URP 프로젝트 초기화 및 1단계 프로토타입(광산·대장간·HUD·검증)
2. `b82d0c0` — 철광석(`101001001`)·철제 상자(`201001001`) 프리팹 및 리깅 대장장이 Humanoid 5종 Animator 적용
3. `b2823a7` — 6시 판매소(`ShopStation`) 자동 판매 및 Google Drive 전체 `TableData` 연동

---

## 5. 다음 작업 예정 (남은 항목)

1. **3시 용병 사무소 (`MercenaryOfficeStation`) 및 원정 시스템 (2단계 완료 목표)**:
   - 발판 진입 시 파티 목록 UI 표시(`보통 용병단`, 성공률 90%, 보상 `성공 시 100~1,000 골드`, 철제 상자 5개 필요).
   - 후원 버튼(중복 클릭 방지, 1회 차감, `+10 EXP`), 5초 원정(`ComeBackTime`) 동안 우측 하단 회전 아이콘 + 진행 바(원정 중 채광·제작·판매 동시 가능).
   - 원정 종료 결과 팝업(성공 2단계 문구 + 골드 지급 / 실패 0골드 문구) 및 복귀 후 3초 쿨타임(`CoolTime`).
   - `GEMINI_HANDOFF.md` 6장 플레이 검수표(초기 골드 0 기준 5개 후원 + 5개 판매 → 잔액 `75 / 175 / 325 / 1,075` 검증 포함) 전체 통과.
2. **세부 폴리싱 및 3단계 확장**:
   - 원정 실패 팝업 문구 확정, 상자 보유 한도 확정(`10` 등), 건물 4종(광산/대장간/판매소/용병 사무소) 실제 3D 아트 교체, 채광/망치질 전용 모션 및 곡괭이·망치 소품 추가, Android 실기기 APK 빌드 테스트.
