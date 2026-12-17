# Antigravity 개발 인수인계 문서 — 대장장이의 꿈 (BlacksmithDream)

> **새 Antigravity 대화 또는 다른 PC에서 바로 이어서 작업할 때:**
> 로컬 [`docs/ANTIGRAVITY_HANDOFF.md`](file:///D:/blacksmithproject/docs/ANTIGRAVITY_HANDOFF.md) (또는 Google Drive `md/ANTIGRAVITY_HANDOFF.md`, ID `12efjK-nA5zOztEGIjQmLEW9kqBxfbGOW`)의 **0번 빠른 컨텍스트**만 먼저 읽고 `git pull` 후 바로 작업을 시작하면 토큰을 크게 절약할 수 있습니다.

## 0. 새 대화 빠른 컨텍스트 (환경 · 경로 · 필수 규칙)

- **최종 갱신일 / 최신 기준 커밋**: `2026-12-17` (KST) / `14e2f83` (`origin/main` 푸시 완료)
- **로컬 프로젝트 경로**: `D:\blacksmithproject`
- **Git 원격 / 실행 경로**: `https://github.com/hidecst/blacksmithproject.git` (`main`), 실행기 `D:\Program Files\Git\cmd\git.exe` (`$env:GIT_TERMINAL_PROMPT="0"; $env:GCM_INTERACTIVE="never"` 권장)
- **Unity 실행 경로 / 파이프라인**: `C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe` (Unity 6 URP, 세로 `720×1280`)
  - Windows PowerShell 5.1에서 Unity 배치 실행 시 반드시 `Start-Process -FilePath $unity -ArgumentList @(...) -Wait -PassThru -NoNewWindow` 사용 (`& $unity`는 비동기 즉시 반환됨)
  - 씬 재빌드·정적 검증: `-executeMethod BlacksmithDream.EditorTools.Stage1Verifier.RunAllVerificationsBatch` (`EditorTools` 네임스페이스 주의)
  - 배치 PlayMode 녹화/캡처: `-nographics` 제외, `GameHUDCanvas`를 임시 `ScreenSpaceCamera`(`worldCamera=Camera.main`, `planeDistance=1f`) + `Camera.targetTexture=rt(720×1280)`로 고정 후 `UnityEditor.Media.MediaEncoder`로 1배속(`Time.captureFramerate=30`) 인코딩
  - `BlacksmithDream.PlayModeTests.asmdef`는 `Assembly-CSharp`를 직접 참조하지 않으므로 `Type.GetType("..., Assembly-CSharp")` 리플렉션 사용
- **Google Drive 폴더 ID (`gdrive` CLI, `hidecst87@gmail.com`)**:
  - 프로젝트 루트: `18rCI0KKmhatslrNMYSUlD0BQENqtJ7oc`
  - `md/` (모든 인수인계 `.md`): `1yDH2wrsDPesm6CKO1zQycFcT5ugaAzaa` (`ANTIGRAVITY_HANDOFF.md` = `12efjK-nA5zOztEGIjQmLEW9kqBxfbGOW`)
  - `record/` (모든 시연 MP4): `148vP-2rCxaOMMOixBmtjWBvTK5KljBhz`
  - `ArtResource/`: `1Tp0f2UnmdfPDupQJ73bygigc-nIJsM9V` · `TableData/`: `1RR4wpC23vs6XydBr5g3X1xZ0E27AVtB2`
  - *주의*: 공용 Drive API 분당 한도(403 `RATE_LIMIT_EXCEEDED`)가 종종 발생하므로 단건 호출·간격 확보, ChatGPT 관리 문서(`GEMINI_HANDOFF.md` 등)는 명시 요청 없이 덮어쓰지 않음
- **현재 구현 완료 핵심 시스템 (반드시 보존)**:
  - **12시 광산 V2 + 타격 UI V3**: `MiningConfig.TickCnt=0.5s` 고정, `MiningYield` 10레벨 수량 확률(합 `100000`) 및 용량(`10→30`), 마지막 틱 초과 적재(`29/30 + 4 → 33/30 FULL`, `SaveSystem` 비절단 저장/복원 + 격리 테스트 슬롯), `MiningPickaxeVisual` 스윙, `MiningHitFeedback` V3(광산 말풍선 4종 `Hit!/Good!/Great!/Perfect!` + 구루마 `+1~+4` 배지, `BlacksmithCartController.OreGainFxAnchor`), 12시 이중 발판(`MineWorkPad` + 공용 `MineUpgradePad`), `MineUpgradePopupUI`(광물 용량·수량 확률 변화·5광물 확률)
  - **구루마 V2 상시 장착 (`useHandCartMode=true`)**: `Cart_Lv01_V2.prefab` 슬롯 0(V1 보존), `CartV2DistanceDriver` 거리 기반 달리기·고정 장갑, 광석(전방, 최대 12칸 축약 표시) + 장비 상자(후방, 최대 10층) 비겹침 적재
  - **9시 대장간 · 6시 상점(P0 정북 배치) · 3시 용병소(6단계 원정)** · **우하단 카메라 줌 슬라이더(`100%~20%`)** · **Stage B(기본 ON) / Stage C & Phase 2 P1~P3(프리셋 토글)** · **Figma 캐주얼 판타지 UI (`720×1280`)**
- **작업 스타일 / 토큰 절약 원칙**:
  - 로컬 파일 우선 참조(중복 Drive 조회 최소화), 요청된 범위의 PlayMode 테스트만 선별 실행, 3D/UI/이펙트 변경 시 반드시 렌더 프레임 육안 검수 후 완료 보고, 한국어 간결 답변 + 클릭 가능 `file:///` 링크 제공.

---

## 1. Google Drive 핵심 참조 파일 목록 (프로젝트 폴더 ID: `18rCI0KKmhatslrNMYSUlD0BQENqtJ7oc`)

| 파일명 | Drive ID | 역할 |
|---|---|---|
| **`ANTIGRAVITY_HANDOFF.md`** | `12efjK-nA5zOztEGIjQmLEW9kqBxfbGOW` | Unity 구현 상태, 파일 구조, 설정값, 검증 결과, 비교 영상 및 다음 작업 안내 |
| **`GEMINI_HANDOFF.md`** | `16qAo2R491lv27I5RdMt9VlYCMatDOejh` | 기획·테이블·시설 구조 최신 기준 (ChatGPT 관리) |
| **`Blacksmith-Movement-Sale-Feedback-Handoff.md`** | `1NRoxy8OXXePgr1RKb-tDqtbj3ECLkett` | 2차 이동·운반·판매 피드백(P0~P3) 상세 기획 |
| **`Blacksmith-Movement-Feedback-Prototype.md`** | `17woVUp-jIK_LawZByQzO-6iM0dRpFLCB` | 1차 이동 재미 강화 프로토타입(Stage A~D) 기획 |
| **`Blacksmith-First-3-Minutes.md`** | `1t9_gvJIx_rQraUgoSHxI3T81heYe0DOj` | 첫 3분 플레이 테스트 관찰 항목 |
| **`Blacksmith-Cart-Lv01-Unity.zip`** | `1rpP7OWcucQbwIsRmJPUP55ygPXqDa5D4` | 구루마 Lv.1 3D 모델·2K 텍스처·CartPull 클립·README 패키지 (ChatGPT 관리) |
| **`Blacksmith-Cart-V2-Unity.zip`** | `10LwyRJB_ClYwdVTlgh4oR4Nl_70MQs89` | 구루마 V2 사이드 그립 수레·고정 장갑 대장장이·`CartV2Builder`·`CartV2DistanceDriver` 패키지 |
| **`Blacksmith-Mining-Hit-FX-Antigravity.md`** | `1ZH6rX_K7zRNI69G8NbHt956M9ASI38ZN` | 채광 타격 UI V3(광산 말풍선 4종 + 구루마 `+1~+4` 배지) 및 테스트·녹화 인수인계 문서 |
| **`Blacksmith-Mining-Hit-FX-V3.zip`** | `1h-Hlql4fVWhjVyZrs6Ap8Al_x66QSveV` | V3 말풍선 4종(`Mining_*_Bubble.png`) + 구루마 적재 배지 4종(`Mining_Cart_Plus1~4.png`) + 3인자 `MiningHitFeedback.cs` 패키지 |
| **`Blacksmith-Mining-Hit-FX-V3-Demo.mp4`** | `1g_-wVG4-R6KWdaIdr78WZFWi2XokvVz5` | **[채광 타격 UI V3] 1배속 시연 영상** (광산 말풍선 4종 + 구루마 `+1/+2/+3/+4` 배지 4쌍, 틱 중간 이탈 중단, Lv.10 `29/30 → 33/30 FULL` `Perfect! + +4` 및 정지, 720×1280, 30fps, 11.13초, `record/` 폴더) |
| **`Blacksmith-Mining-Hit-FX.zip`** | `1m8S0JXlQggJZ0quLAnJY16xRVDo50Fng` | 초기 타격 문구 PNG 4종 패키지 (V3 이전 버전) |
| **`Blacksmith-Mining-V2-Unity.zip`** | `17LcVWFSoezTArkLDNwIK2LOXviM_IR-s` | 채광 V2(0.5초 고정 틱, `MiningYield` 수량 확률/용량, `MiningPickaxeVisual`, 마지막 틱 초과 적재) 패키지 |
| **`Blacksmith-Mining-Hit-FX-Demo.mp4`** | `1qZ9DYgic6Zo-8lhyXcJozMu3bzD-4q30` | [채광 타격 UI 초기] 1배속 시연 영상 (비교 보존용, `record/` 폴더) |
| **`Blacksmith-Cart-V2-Demo.mp4`** | `1iaE_UmV-Gbw2WFHJHKv8hug64l1YLJvA` | **[구루마 V2] 1배속 코어 루프 시연 영상** (연장·확장 손잡이, 장갑 파지, 이동 거리 동기화 달리기, 채광10→제작10→판매 `+150 G`, 720×1280, 30fps, 약 24초, `record/` 폴더) |
| **`Blacksmith-Cart-Lv01-WideGrip-Demo.mp4`** | `1zDQ8vLwL3tXoi55uFw1nSWexrZH-VsqN` | [구루마 V1 확장 손잡이] 1배속 코어 루프 시연 영상 (비교 보존용) |
| **`Blacksmith-Cart-Lv01-Demo.mp4`** | `1Nj2QUoEK5MDX4iKIc9tgQ3Knv531CrNE` | [구루마 Lv.1 초기] 1배속 상시 장착 시연 영상 (비교 보존용) |
| **`Blacksmith-Compare-Before-StageB.mp4`** | `1phqr_fHZi8zi9Wj6XOKgRVn9bY4kSi-b` | **[개선 전] 1배속 정상 플레이 비교 영상** (Stage B ON, Stage C & P1~P3 OFF, 720×1280, 30fps, 약 28초) |
| **`Blacksmith-Compare-After-Phase2.mp4`** | `1ixf-Nk2cnR2dfDvDufbMxYZWyo-bBW4u` | **[개선 후] 1배속 정상 플레이 비교 영상** (Stage B + P1·P2·P3 ON, Stage C OFF, 720×1280, 30fps, 약 28초) |
| **`Blacksmith-Movement-Feedback-Demo.mp4`** | `1EyrQ-di-ROSyspawlpt-XltOuODqo4_X` | 1차 Stage B + Stage C 시연 영상 (17초) |
| **`UI-Art-Guide.md`** | `1Zv472IUFwwq4LM1AtLvarEIbzt_EORgV` | Figma 캐주얼 판타지 UI 스타일 가이드 |
| **`MercenaryOffice-Prototype.md`** | `1CVoFIExCWVLZx1IP37GF9LTt52d5wGb1` | 3시 용병 사무소 6단계 흐름 기획 |
| **`TableData/`** | `1RR4wpC23vs6XydBr5g3X1xZ0E27AVtB2` | Google Sheets 데이터 테이블 모음 (`Mining`, `BlackSmith` 등) |
| **`ArtResource/`** | `1Tp0f2UnmdfPDupQJ73bygigc-nIJsM9V` | 캐릭터, 광석/상자, 건물 Lv01, 발판 등 3D/2D 아트 리소스 |

---

## 2. 현재까지 완료된 마일스톤 (Git 히스토리)

| 커밋 | 내용 |
|---|---|
| `2d2cd17` | 3시 용병 사무소 6단계 흐름(5초 원정 게이지 + 우하단 HUD + 3초 언스케일드 흔들림 공개 + 1회 보상 수령), 5등급 장비 상자 프리팹, Unity Recorder 5.1.8 |
| `84c6d56` | 4개 시설 Lv01 3D 건물 모델 교체 (`Blacksmith-Buildings-Lv01`), `FacilityVisualController` 기반 외형 분리 |
| `74729a0` | 마을 맵·길 확장 |
| `e91c510` | 3-레이어 스플랫 지면(`URP_GroundSplat.shader`, Grass/Dirt/StonePlaza + `GroundSplatMap.png`), `SkyboxGradient.shader`, 원경 언덕/안개 |
| `e292eb3` | Figma 캐주얼 판타지 UI 시스템 (`UiStylePalette.asset`, `NotoSansKR_Bold_SDF.asset`, 재사용 TMP 외곽선 머티리얼 5종, 9-slice 라운드 스프라이트 4종, 3D 립 공용 `FantasyButton` 프리팹 3종) |
| `aaabd47` | 4개 시설 건물 정렬 |
| `0488be0` | 대장장이 캐릭터 레벨·경험치·경험치 HUD·레벨업 팝업 전면 제거, 독립 `MineLevel`(Lv.1~10 MAX), 12시 채광/공용 업그레이드 이중 발판, 광산 업그레이드 팝업, 1~10레벨 외형 교체 슬롯, 저장 연동 |
| `5862b0b` | 이동 재미 강화 1차 프로토타입: Stage B(먼지·발소리, 시각 기울임, 적재 피드백, 발판 진입 눌림/타격음/햅틱) 기본 ON, Stage C(출발 부스트) 토글 OFF, Stage D 보류 |
| `2383c8f` | 1차 인수인계 문서 및 시연 영상 정리 |
| `01024e1` | 이동·운반·판매 피드백 2차 프로토타입(P0~P3): P0 6시 상점 발판 광장 쪽 재배치·정북(0°) 회전·직선 흙길, P1 상자 감쇠 스프링 관성, P2 일반 작업 발판 고속 진입 시각 슬라이딩·충격파·고대비 카툰 먼지, P3 판매 상자 풀링 투척·코인 HUD 흡수·상승 피치 판매음·방문 합계 팝업(`+150 G`)·HUD 골드 팝, 비교 프리셋 메뉴 및 `Phase2FeedbackPlayModeTests` 추가 |
| `0af149d` | **구루마(Hand Cart Lv.1) 상시 장착 시스템 통합**: `Blacksmith-Cart-Lv01` 3D 모델/2K BaseColor/CartPull 애니 적용, 독립 프리팹(`BlacksmithCart.prefab` + 10슬롯 `Cart_Lv01_Visual.prefab`), Z-up 보정·11.0° 손잡이 들림 정렬·`1:1` 무스케일 계약 앵커, 상시 양손 IK 파지(Idle/Run 오차 `0.000m`), 이동 거리 기반 양쪽 바퀴 회전(`WheelLeft`/`WheelRight`), `CargoSocket` 내 광석(전방)/장비 상자(후방) 비겹침 동시 적재, Stage B·P1~P3 호환 및 `HandCartPlayModeTests` 추가 (PlayMode **7/7 통과**) |
| `d2b0f1a` | **구루마 파지 자세(P0-A) 및 채광 진입 판정(P0-B) 수정** (구 `e33456b` 패치 반영): `CartGripUpperBody` 상체 AvatarMask 레이어(IK Pass ON) 추가, 손목-손바닥 분리 오프셋 및 손바닥 내측 파지 회전 보정, 정밀 버텍스 접지·`±12°` 트레일러 상한, Scene View 파지 Gizmo 추가, `MineWorkPad` 진입 반경 `1.55m`·활성 녹색 링 및 스테이션 점유 방어 동기화 |
| `fdb56be` | **구루마 Prime-Grip 모션 교체 및 최소 보정 IK·손잡이 접점 정렬**: Blender 팔 자세 보정 FBX 2종(`Blacksmith-CartPull-Idle-Prime-Grip.fbx`, `Blacksmith-CartPull-Run-Prime-Grip.fbx`) 추가(기존 Swift 클립 복구용 보존), Blender cm 스케일 정규화(`CreateFromThisModel` → 기존 28본 Humanoid Avatar 리타게팅), Base Layer `CartPullIdle`/`CartPullRun` + `IsCartMode` 연결 |
| `7ce3400` | **구루마 손잡이 간격 확장 및 손잡이 사이 배치·전방 측면 파지 보정**: V1 구루마 길이 `2.15m`·가로폭 배율 `1.56x`, 손잡이 사이 배치 및 측면 팔꿈치 힌트·Play Mode 실시간 조정 지원 |
| `a817c16` | **구루마 V2 통합 (`Cart_Lv01_V2.prefab`, 장갑 파지, 거리 기반 달리기 동기화)**: `CartV2/`(`Cart_Lv01_SideGrip.fbx`, `Smith_CartV2.fbx`, `CartV2Builder.cs`, `CartV2DistanceDriver.cs`) 적용 및 `BlacksmithCart.prefab` 슬롯 0 연결(V1 보존), `RiderOrigin`(플레이어 발밑 + 수평 제동 1회 오프셋)·플레이어 수평 회전 일치·`+0.020m` 기준 정렬, `Bind`/`Unbind`/`ResetDistance` 라이프사이클 연동, V2 활성 시 기존 `CartGripUpperBody` 가중치 0 및 `BlacksmithCarryHandIK` 수레 IK 스킵, 바퀴 회전축 자동 판별(`+X`), `SetVisualLevel` 지연 파괴 보정 및 `MineStation` 진입 프레임 동기화 (`Stage1Verifier` + PlayMode **7/7 통과**) |
| `02c125c` | **우측 하단 카메라 줌 스크롤/슬라이더 UI 추가 (`100%` 최대 ~ `20%` 5배 줌아웃)**: `QuarterViewCameraFollow` 1.0x~5.0x 부드러운 줌·마우스 휠 동기화·줌아웃 비례 안개/클립(`farClipPlane` 260m+) 자동 보정, `CameraZoomUiWidget` + `FantasyUiBuilder` 우측 하단(`BottomRight_ExpeditionWidget` 상단, 비겹침) 네이비/골드 세로 슬라이더 및 퍼센트 수치 표시, `Stage1Verifier` 및 `CameraZoomPlayModeTests` 추가 |
| `2f345d7` | **채광 V2(0.5초 틱·`MiningYield` 수량 확률·곡괭이 스윙·마지막 틱 초과 적재) 및 채광 타격 UI 4종(`Hit!`/`Good!`/`Great!`/`Perfect!`) 통합**: `GameTables.json` `MiningConfig.TickCnt=0.5`·`MineLevel`·`MiningYield`(10레벨, 확률 합 100000 검증) 동기화, `InventoryManager.TryAddMinedOreAllowingFinalOverflow` 및 비절단 저장/복원(`SaveSystem` 격리 테스트 슬롯 포함), 구루마 광물 비주얼 12칸 축약 분리, 광산 루트 직속 `MiningPickaxeAnchor`/`MiningHitAnchor` 배치, `GameHUDCanvas/MiningHitFxLayer` + `MiningHitFeedback` 연동, `MineUpgradePopupUI` 광물 용량·수량 확률 변화 표시 갱신 |
| `14e2f83` | **채광 타격 UI V3(광산 말풍선 4종 + 구루마 `+1~+4` 적재 배지) 개정 통합**: `MiningHitFeedback.cs` 동일 경로 GUID 보존 덮어쓰기, V3 투명 PNG 8종(`Mining_*_Bubble.png`, `Mining_Cart_Plus1~4.png`, Single/Full Rect/Alpha Is Transparency) 적용, `GameHUDCanvas/MiningHitFxLayer`에 `MiningCartGainLabel`(`raycastTarget=false`) 추가, `BlacksmithCartController.OreGainFxAnchor`(짐칸 기준·외형 교체 시 재바인딩) 및 `MineStation` 3인자 `Play(grantedOreCount, miningHitAnchor, oreGainFxAnchor)` 연동, V3 PlayMode 검증 및 1배속 시연 영상(`Blacksmith-Mining-Hit-FX-V3-Demo.mp4`) 완료 |

---

## 3. 2차 프로토타입(P0~P3) 변경 파일 및 핵심 구현

### P0. 6시 상점 발판 위치 및 동선 수정 (`BlacksmithSceneBuilder.cs`, `PrototypeConfig.asset`)
- `shopPadPosition`: `(0, 0, -8.4)` → **`(0, 0, -6.2)`** (중앙 광장과 상점 건물 사이에 배치해 강제 우회·건물 가림 제거)
- `ShopStation_6OClock` 위치: 발판 남쪽(`-Z`) `(0, 0, -8.75)`, `shopLv01Yaw = 0°`(정북 `+Z`, 발판·광장 정면 방향), `CounterReceivePoint`를 상점 북쪽 카운터(`local +Z = 0.55`)로 정렬
- `GroundSplatMap.png`: 중앙 광장 `(0,0)` → 6시 `ShopWorkPad` → 상점으로 이어지는 직선 흙길로 재생성 (`BlacksmithDream/Build Stage 1 Prototype Scene`으로 100% 재현)

### P1. 상자 관성 강화 (`BlacksmithController.cs`, `PrototypeConfig.cs`)
- `enableEnhancedStackInertia` (기본 `false`, 비교 프리셋 `true`): 프레임률 독립 서브스텝(`maxStep = 1/60s`) 2D 감쇠 스프링(`ω=11.5`, `ζ=0.68`)으로 출발 지연·급회전 바깥 쏠림·정지 전방 출렁임 후 `0.25~0.35초` 내 안정 복원.
- 높이 가중치 `w = u²` 적용(바닥 상자 `i=0` 및 양손 IK 소켓 `CarryCrateSocket`/`LeftHandHandle`/`RightHandHandle`은 완전 고정).
- 수량별 강도: `1~3개 25%` / `4~6개 50%` / `7~9개 75%` / `10개 100%`, 최상단 변위 상한 `0.12m`, 기울기 상한 `9°`, 수직 탄성 상한 `0.04m`.

### P2. 발판 슬라이딩 진입 및 타격감 (`WorkPad.cs`, `BlacksmithController.cs`, `MovementDustPool.cs`)
- `enablePadSlideFeedback` (기본 `false`, 비교 프리셋 `true`): `MineWorkPad` / `ForgeWorkPad` / `ShopWorkPad`에만 허용(`MineUpgradePad`·`MercenaryWorkPad` 모달 발판은 `allowSlideEntryFeedback = false`).
- 진입 실속도가 기본 이동속도의 `60%` 이상일 때 1회 발동(기존 `0.35초` 쿨다운·단일 타격음/햅틱 재사용): `visualRoot` 수평 시각 슬라이딩(최대 `0.08m`, Y축 접지 유지, 최대 `8°` 제동 기울임, `0.18초`, 신규 이탈 입력 시 즉시 중단), 상자 스택 제동 충격 전달, 발판 눌림 `92%`, 풀링 원형 충격파(`0.25초`, unscaled), 고대비 외곽 음영 카툰 먼지.
- 진입 프레임 즉시 작업 개시(입력 잠금·자동 중앙 스냅·작업 지연 없음).

### P3. 상자 자동 투척 및 연속 판매 피드백 (`ShopStation.cs`, `SaleFeedbackController.cs`, `GameHudController.cs`, `MovementFeedbackAudio.cs`)
- `enableSaleFeedback` (기본 `false`, 비교 프리셋 `true`):
  - `ShopStation.cs`가 기존 `SellPrice`·`sellTickSeconds(0.35초)`·`TryConsumeItem`·`AddGold` 단일 진실을 유지하며 실제 거래 확정 직전 상단 상자 좌표/회전을 캡처해 `OnCrateSaleCommitted` 1회 발행.
  - [SaleFeedbackController.cs](file:///D:/blacksmithproject/Assets/BlacksmithDream/Scripts/UI/SaleFeedbackController.cs): 풀링 3D 상자 복제본(동시 상한 10, 이차 베지어 높이 `0.45m`, 비행 `0.25초`, 회전 `20~40°`, 도착 펑 이펙트, 충돌/인벤토리 영향 0), 풀링 UI 코인 `1~3개`(동시 상한 24, `0.32초` HUD 골드 흡수), 상승 피치 판매음(`1.00 → 1.20`), 방문 마지막 판매 완료 시 1회 방문 합계 텍스트(`+150 G`, `0.75초`) + `GameHudController.TriggerGoldPop(1.12x, 0.18s)` + 완료 화음.
  - 부분 판매 후 이탈 시 완료 합계 문구 미표시, 재진입 시 새 방문 합계 시작.

---

## 3-B. 구루마(Hand Cart Lv.1) 상시 장착 시스템 변경 파일 및 핵심 구현

- **적용 리소스 (`Assets/BlacksmithDream/Art/Vehicles/Cart/Lv01/`)**:
  - `Blacksmith-Cart-Lv01.fbx`, `Blacksmith-Cart-Lv01-BaseColor.png` (2K sRGB → 모바일 1024px mipmap, `Mat_Cart_Lv01.mat`), `Blacksmith-CartPull-Idle.fbx`, `Blacksmith-CartPull-Run.fbx`
  - 참조 문서 사본: [Blacksmith-Cart-Lv01-README.md](file:///D:/blacksmithproject/docs/Blacksmith-Cart-Lv01-README.md)
- **프리팹 계약 및 Z-up / 앵커 보정 (`BlacksmithSceneBuilder.cs`)**:
  - `Cart_Lv01_Visual.prefab`: Blender Z-up(cm 스케일) FBX를 Unity Y-up으로 자동 보정 후 길이 `1.95m`, 바퀴 축(로컬 X) 폭 배율 `1.36x`, 앞손잡이 `13.0°` 들림, 실제 메쉬 버텍스 기반 `minY = 0.000` 바퀴 접지 적용.
  - `Model` 하위 cm 스케일 전파를 원천 차단하기 위해 `Cart_Lv01_Visual` 직속 `scale=(1,1,1)` 앵커 **`LeftHandHandle`**, **`RightHandHandle`**(`X=±0.279m, Y=0.713m, Z=0.891m`), 수직 정렬 **`CargoSocket`**(`0°` 직립, `Y=0.537m, Z=-0.418m`) 유지(원본 FBX 빈 노드는 `*_Raw`로 이름 변경).
  - `BlacksmithCart.prefab`: 대장장이 Animator 본에 페어런팅하지 않는 독립 형제 루트 + `Visual` 마운트 + 10레벨 외형 교체 슬롯 `levelVisualPrefabs[10]` (Lv.1 할당, 미제작 상위 레벨은 하위 최고 레벨로 안전 폴백).
- **독립 추종·바퀴 회전·비겹침 적재 ([BlacksmithCartController.cs](file:///D:/blacksmithproject/Assets/BlacksmithDream/Scripts/Player/BlacksmithCartController.cs))**:
  - **상시 장착(`useHandCartMode = true`)**: 빈 상태·적재 상태 모두 대장장이 뒤에서 구루마를 끌고 다니며, 손잡이 중심 기준점(`cartHandleAnchorLocalOffset = (0, 0, -0.15)`) 축으로 트레일러 꺾임각을 `±12°` 이내로 제한해 급회전/정지 시에도 양팔 가동 범위 유지 및 몸통 관통 방지.
  - **결정론적 바퀴 회전**: 프레임 이동 거리(`signedDist / wheelRadius`, `0.330m`)로 `WheelLeft`/`WheelRight` 회전(`wheelSpinLocalAxis = (-1,0,0)`), 정지 시 `0°`, 텔레포트/리셋 시 초기화.
  - **광석·장비 상자 비겹침 동시 표시**: `CargoSocket` 하위 `OreCargoZone`(전방 `+Z = 0.24m`, 5종 광석 `scale 0.44`)과 `CrateCargoZone`(후방 `-Z = -0.18m`, 5종 상자 `scale 0.50`, `stepY 0.24m`, 최대 10층 수직 적재 + 10/10 반짝임/차임 + P1 감쇠 스프링 관성)으로 완전 분리.

---

## 3-C. 구루마 파지 자세(P0-A) 및 채광 동작(P0-B) 수정 내역 (`e33456b`, 2026-12-15)

- **기준 문서**: `Blacksmith-Cart-Grip-CoreLoop-Fix.md` (구현 수정만 수행; 기획자 직접 플레이 확인 요청에 따라 별도 자동 테스트·PlayMode 테스트·영상 녹화 미실행)
- **수정 파일**:
  - `Assets/BlacksmithDream/Scripts/Data/PrototypeConfig.cs`
  - `Assets/BlacksmithDream/Scripts/Player/BlacksmithCarryHandIK.cs`
  - `Assets/BlacksmithDream/Scripts/Player/BlacksmithCartController.cs`
  - `Assets/BlacksmithDream/Scripts/Player/BlacksmithController.cs`
  - `Assets/BlacksmithDream/Scripts/World/MineStation.cs`, `ForgeStation.cs`, `ShopStation.cs`
  - `Assets/BlacksmithDream/Editor/BlacksmithSceneBuilder.cs`
  - `Assets/BlacksmithDream/Art/Characters/Blacksmith/BlacksmithCartUpperBody.mask` (+ `.meta`)
  - `Assets/BlacksmithDream/Art/Characters/Blacksmith/BlacksmithAnimator.controller`
  - `Assets/BlacksmithDream/Prefabs/Vehicles/Cart_Lv01_Visual.prefab`, `BlacksmithCart.prefab`
  - `Assets/BlacksmithDream/Scenes/MainGame.unity`
- **P0-A (양손 파지 자세) 원인 및 적용값**:
  - **원인**: ① 기존 `cartLeftHandGripLocalEuler=(0,90,90)`/`(0,-90,-90)`이 Unity Humanoid IK 기준 손가락을 몸통 안쪽(`±X`)·손바닥을 뒤(`-Z`)로 비틀었음, ② `LeftHand` 손목 본 원점을 손잡이 중심에 직접 꽂아 `0.28m` 길이의 주먹/손바닥이 손잡이를 관통, ③ 기존 손잡이 간격(`±0.210m`)과 뒤쪽 오프셋(`Z=-0.22m`)이 대장장이 허리폭(`±0.242m`)·팔 최대 가동거리(`0.372m`)와 충돌해 팔이 과신전됨, ④ 달리기(`Blacksmith_Run`) 팔 스윙/어깨 회전이 파지와 충돌.
  - **적용한 IK·앵커·레이어 보정**:
    - 구루마 지오메트리: 길이 `1.95m`, 바퀴 축(로컬 X) 폭 배율 **`1.36x`**(바퀴 원형 100% 유지, 손잡이 `X=±0.279m`로 허리 바깥 확보), 들림각 **`13.0°`**, 실제 메쉬 버텍스 기반 `Y=0.000` 접지(`Left/RightHandHandle = (±0.279, 0.713, 0.891)`, `CargoSocket = (0, 0.537, -0.418)`).
    - 앵커·트레일러: `cartHandleAnchorLocalOffset = (0, 0, -0.15)`, `cartMaxTrailYawDegrees = 12°`, `cartTrailFollowSpeed = 11` (좌/우팔 가동률 75%~93%, 팔꿈치 굽힘 44°~78° 유지), `BlacksmithController`의 `visualRoot` 슬라이드 오프셋을 `OnAnimatorIK` 직전 동일 프레임으로 동기화.
    - 손목-손바닥 분리 오프셋: `cartLeftWristLocalOffset = (-0.026, 0.095, -0.020)`, `cartRightWristLocalOffset = (+0.026, 0.095, -0.020)` + 해부학적 팔 최대 길이(`97%`) 안전 클램프(본 스케일 무변경).
    - 파지 회전 & 팔꿈치 힌트: `cartLeftHandGripLocalEuler = (77, 0, 92)`, `cartRightHandGripLocalEuler = (77, 0, -92)`(손바닥 내측 밀착·손가락 하향 감쌈·엄지 13° 손잡이 축 전방 정렬), `cartLeft/RightElbowHintLocalPos = (±0.42, 0.90, -0.22)`, 가중치 `Pos=1.00 / Rot=0.96 / Elbow=0.75`.
    - 상·하체 분리: `BlacksmithCartUpperBody.mask`(좌/우 팔·손가락·HandIK 활성, 하체/루트 비활성) 기반 Layer 1 `CartGripUpperBody`(`iKPass=1`, `CartPullIdle` 포즈) 추가 — 구루마 모드에서 Layer 1 weight `1.0`, 레거시 가슴 운반 모드에서 `0.0` 전환, Base Layer 골반 Y축 클램프(`lockBodyHeightDuringMotion`) 100% 보존.
    - Scene View Gizmo: `BlacksmithCarryHandIK` 및 `BlacksmithCartController`에 손잡이 접촉점·로컬축·손목 IK 타깃·팔꿈치 힌트·실제 손 본 축 Gizmo 추가.
  - **28본 리그 손가락 본 확인 결과**: `Blacksmith-Rig.fbx`는 `LeftHand→LeftHand_End`, `RightHand→RightHand_End`만 있는 28본 리그로 **개별 손가락 본이 없음**. 쿼터뷰 카메라 거리에서는 손목 오프셋·손바닥 회전 보정만으로 충분하나, 클로즈업에서 실제 손가락 감쌈이 필요할 경우 Blender에서 좌/우 손가락 본(최소 엄지+검지/중지 통합 2~3체인) 웨이트 페인팅 및 Humanoid Avatar 재매핑 작업(약 0.5~1일)이 필요함.
- **P0-B (채광 미시작) 원인 및 수정**:
  - **원인**: `Blacksmith-Cart-Lv01-Demo.mp4` 프레임(`00:02`~`00:13`) 및 씬/코드 대조 결과, `ForgeWorkPad`/`ShopWorkPad`(`radius = 1.45m`)와 달리 `MineWorkPad`만 `overrideRadius = 1.32m`로 더 좁게 설정되어 있었고, 발판 남쪽 돌 테두리(`중심 기준 ~1.35~1.48m`, `"채광"` 라벨 위)에 정지할 때 시각적으로는 발판 가장자리에 서 있으나 수평 거리 판정(`<= 1.32m`)을 통과하지 못해 `WorkPad.IsOccupied`가 `false`로 유지됨(활성 링 색상도 기본 금색과 대비가 약해 구분이 어려웠음).
  - **수정**: `MineWorkPad` 시각 지름(`MineDualPadRadius = 1.32m`)은 유지하면서 진입 판정 반경만 **`MineMiningPadTriggerRadius = 1.55m`**로 조정(`MineUpgradePad` `1.32m`와 합산 `2.87m < 중심간격 3.50m`, 비겹침 여백 `0.63m` 확보), `MineWorkPad` 활성 링 색상을 다른 발판과 동일한 선명한 녹색 `(0.28, 0.94, 0.39)`으로 통일, `MineStation`/`ForgeStation`/`ShopStation`에 `workPad.IsOccupied && _occupant == null` 방어 동기화 추가. 기존 Lv.1 채광 1.0초·제작 0.3초·판매 0.35초 및 용량·테이블·이탈 중지 규칙 100% 유지.
- **Git 푸시 상태**: 로컬 `main`에 `d2b0f1a`(+ 문서 `32841f7`) 및 후속 Prime-Grip 교체 커밋 `fdb56be`까지 모두 반영 후 `origin/main` 푸시 완료.

---

## 3-D. 구루마 Prime-Grip 모션 교체 및 손잡이 접점 보정 (`fdb56be`, 2026-12-15)

- **기준 문서**: [Blacksmith-CartPull-Prime-Handoff.md](file:///D:/blacksmithproject/docs/Blacksmith-CartPull-Prime-Handoff.md) (사용자 직접 플레이 확인 요청에 따라 자동 테스트·PlayMode 테스트·영상 녹화 미실행, Unity 배치 씬/프리팹 재빌드만 수행)
- **적용 클립 (`Assets/BlacksmithDream/Art/Vehicles/Cart/Lv01/`)**:
  - `Blacksmith-CartPull-Idle-Prime-Grip.fbx` → `Blacksmith_CartPullIdle_PrimeGrip` (1~60f, 30fps, Loop ON, Root Motion OFF, `heightFromFeet=true`)
  - `Blacksmith-CartPull-Run-Prime-Grip.fbx` → `Blacksmith_CartPullRun_PrimeGrip` (1~60f, 30fps, Loop ON, Root Motion OFF, `heightFromFeet=true`)
  - Blender 익스포트 스케일(`fileScale=0.01`) 정규화를 위해 각 보정 FBX는 `CreateFromThisModel` Humanoid Avatar로 임포트 후 `Blacksmith.prefab`의 기존 28본 Humanoid Avatar(`Blacksmith-Rig.fbx`)에 리타게팅 적용(발 접지·골반 높이·XZ 무드리프트 유지). 기존 Swift 클립(`Blacksmith-CartPull-Idle.fbx`, `Blacksmith-CartPull-Run.fbx`)은 복구용으로 보존.
- **Animator & 손잡이·최소 보정 IK 적용값**:
  - `BlacksmithAnimator.controller`: Base Layer에 `CartPullIdle`(기본 상태)·`CartPullRun` 및 `IsCartMode` 파라미터 추가(레거시 가슴 운반 `Idle`/`Run`/`CarryIdle`/`CarryRun` 전환 보존), `CartGripUpperBody` 레이어 기본 가중치 `0.0` (필요 시 인스펙터에서 블렌드 가능).
  - 구루마 손잡이 확장 및 손잡이 사이 배치 (`7ce3400` 반영): `cartLv01TargetLength = 2.15m`, `cartLv01WidthMultiplier = 1.56x`, `cartPullPitchUpDegrees = 11.5°`, `cartHandleAnchorLocalOffset = (0, 0, +0.08)` → `Left/RightHandHandle = (±0.352, 0.745, 0.983)` (손잡이 봉 축 방향 `-11.5°` 회전 정렬, 바퀴 `minY = 0.000`, `CargoSocket` 직립 유지, 트레일러 최대 꺾임각 `±10°`). 대장장이가 두 손잡이 사이에 서고 팔이 뒤로 젖혀지지 않도록 손목 오프셋 `(±0.018, 0.105, -0.020)`, 파지 회전 `(78.5, 0, ±92)`, 측면 팔꿈치 힌트 `(±0.42, 0.94, 0.00)`, IK 가중치 `Pos=1.00 / Rot=0.92 / Elbow=0.78` 적용 (`BlacksmithCartController`에서 Play Mode 중 길이·폭 실시간 튜닝 지원).
- **변경 파일**:
  - `Assets/BlacksmithDream/Art/Vehicles/Cart/Lv01/Blacksmith-CartPull-Idle-Prime-Grip.fbx` (+ `.meta`)
  - `Assets/BlacksmithDream/Art/Vehicles/Cart/Lv01/Blacksmith-CartPull-Run-Prime-Grip.fbx` (+ `.meta`)
  - `Assets/BlacksmithDream/Art/Characters/Blacksmith/BlacksmithAnimator.controller`
  - `Assets/BlacksmithDream/Editor/BlacksmithSceneBuilder.cs`
  - `Assets/BlacksmithDream/Scripts/Data/PrototypeConfig.cs`
  - `Assets/BlacksmithDream/Scripts/Player/BlacksmithController.cs`, `BlacksmithCarryHandIK.cs`, `BlacksmithCartController.cs`
  - `Assets/BlacksmithDream/Prefabs/Characters/Blacksmith.prefab`
  - `Assets/BlacksmithDream/Prefabs/Vehicles/Cart_Lv01_Visual.prefab`, `BlacksmithCart.prefab`
  - `Assets/BlacksmithDream/Scenes/MainGame.unity`
  - `docs/Blacksmith-CartPull-Prime-Handoff.md`, `docs/ANTIGRAVITY_HANDOFF.md`

---

## 4. 설정값 및 활성화 방법 (`PrototypeConfig.asset`)

| 구분 | 설정 필드 | 기본값 | 활성화 / 비교 방법 |
|---|---|---:|---|
| **Hand Cart Lv.1** | `useHandCartMode` | **`true`** | 상시 구루마 장착 ON (`false`로 전환 시 기존 가슴 운반 레거시 모드 즉시 복구 가능) |
| **Hand Cart Lv.1** | `cartLv01TargetLength`, `cartLv01WidthMultiplier`, `cartPullPitchUpDegrees`, `cartMaxTrailYawDegrees` | `2.15m` / `1.56x` / `11.5°` / `10°` | `PrototypeConfig` 인스펙터에서 길이·폭(Play Mode 실시간 반영)·들림각·손잡이 오프셋(`Z=+0.08m`)·최대 꺾임각·IK 가중치(`1.00/0.92/0.78`) 즉시 조정 |
| Stage B | `enableFootstepDustAndAudio`, `enableMotionTiltFeedback`, `enableCrateStackFeedback`, `enableWorkPadImpactFeedback` | `true` | 기본 활성화 유지 |
| Stage C | `enableCompletionDepartureBoost` | `false` | `PrototypeConfig.asset` 인스펙터에서 별도 토글 (+30%, 0.5초) |
| **Phase 2 (P1)** | `enableEnhancedStackInertia` | `false` | 메뉴 **`BlacksmithDream → Presets → Phase 2 Feedback — Comparison ON`** 또는 인스펙터 개별 체크 |
| **Phase 2 (P2)** | `enablePadSlideFeedback` | `false` | 위와 동일 (슬라이딩만 끄고 P1·P3 유지 가능) |
| **Phase 2 (P3)** | `enableSaleFeedback` | `false` | 위와 동일 (`Baseline Stage B Only (OFF)` 메뉴로 즉시 원복 가능) |
| Stage D | 불씨 시스템 / 콤보 / 점프 발판 | **보류** | 미구현 (실제 1배속 플레이 테스트 이후 검토) |

---

## 5. 자동 검증 결과, 판매 금액 정합성 근거 & 미실행 항목

### 자동 검증 실행 결과 (Windows Unity `6000.7.0f1` 배치 모드, 2026-12-17 채광 타격 UI V3 기준)
- `Stage1Verifier.RunAllVerificationsBatch`: **통과 (`EXIT=0`)** (`MiningHitFeedback` 말풍선 4종 + 구루마 `+1~+4` 4종 + `label`/`cartLabel` 연결 및 `BlacksmithCartController.OreGainFxAnchor` 짐칸 바인딩 검증 포함)
- PlayMode 테스트 (**채광·인벤토리·구루마 핵심 3종 + V3 녹화 1종 전체 통과, `FAILED=0`**):
  1. `MiningHitFxPlayModeTests.VerifyMiningV2PickaxeHitFxAndOverflow` — **Passed** (격리 저장 슬롯 `blacksmith_save_test_mining_v3.json`·결정론 큐 `[1,2,3,4]` 및 `[4]` 사용; 광산 말풍선 `Mining_{Hit,Good,Great,Perfect}_Bubble` 46/57.5/69/80.5 + 구루마 `Mining_Cart_Plus1~4` 44px 및 0.055초 지연 표시, `SetVisualLevel` 외형 교체 시 `OreGainFxAnchor` 재바인딩, 틱 중간 0.22초 이탈 즉시 중단, Lv.10 `29/30 → 33/30 FULL` `Perfect! + +4`·발판 대기 1.2초 무중복·33개 비절단 저장/복원·포지 제작 후 재채광 검증)
  2. `MineUpgradePlayModeTests.VerifyDualMinePadsUpgradePopupAndProgression` — **Passed**
  3. `HandCartPlayModeTests.VerifyHandCartAlwaysEquippedWheelsIKCargoAndSwap` — **Passed**
- **1배속 채광 타격 UI V3 시연 영상 (`Blacksmith-Mining-Hit-FX-V3-Demo.mp4`, Drive ID `1g_-wVG4-R6KWdaIdr78WZFWi2XokvVz5`, 720×1280, 30fps, 11.13초, `4.94 MB`, 격리 슬롯 `blacksmith_save_demo_mining_v3.json`)**:
  - `00:00.00 ~ 00:01.00` Lv.1 `0/10` 채광 발판 진입
  - `00:01.17 ~ 00:03.20` 4쌍 연속 시연 *(결정론 큐 `[1,2,3,4]`, 0.50초 틱)*: `00:01.17` `Hit! + +1` (`1/10`) → `00:01.67` `Good! + +2` (`3/10`) → `00:02.17` `Great! + +3` (`6/10`) → `00:02.67` `Perfect! + +4` (`10/10 FULL`)
  - `00:04.90 ~ 00:05.13` 틱 중간(0.23초) 이탈 시 곡괭이 즉시 숨김 및 후속 지급·양쪽 라벨 미발생 확인
  - `00:06.27 ~ 00:07.67` Lv.10 `29/30` 세팅 후 결정론 큐 `[4]` 진입 → `00:07.67` `Perfect!` 파열형 말풍선 + 구루마 `+4` 배지 + HUD `33 / 30 FULL`
  - `00:07.67 ~ 00:11.13` 발판 위 `3.46초` 대기 동안 추가 타격·지급·중복 표시 없이 완전 정지 확인

### 판매 금액 정합성 및 이탈/재진입 검증 근거 (`Phase2FeedbackPlayModeTests`)
- **철제 상자 10개 전량 판매**: 실제 골드 정확히 **`150 G`** (`15 G × 10`), 투척 `10회`, 판매음 `10회`(피치 `1.00 → 1.20`), 완료 합계 팝업 `1회("+150 G")`, 최종 인벤토리 `0개` (공중 복제본 미포함).
- **부분 판매(3개 이상) 후 이탈 → 재진입 잔여 판매**: 1차 이탈 시 완료 합계 팝업 **`0회`**(미표시), 2차 재진입 완료 시 총 보유 골드 정확히 **`150 G`** 유지, 2차 합계 팝업은 **2차 방문 판매 금액만** 정확히 표시.
- **혼합 등급 판매(철 15G + 구리 60G + 은 90G)**: 실제 골드 **`165 G`**, 합계 팝업 **`"+165 G"`**.
- **빈 주머니 상점 진입**: 투척 `0회`, 골드 변화 `0`, 합계 팝업 `0회`.
- **1배속 비교 녹화 양쪽 모두**: 최종 골드 **`150 G`** 동일 확인.

### 추후 선택적 Meshy 추가 모션 후보 (현재 생성·크레딧 소모 없음)
- **`Blacksmith-BrakeSlide` (짧은 제동 스텝 클립)**: 현재는 `visualRoot` 절차적 수평 오프셋(`0.08m`)과 제동 기울임(`8°`)으로 구현됨. 실기기 플레이에서 발이 땅을 딛고 멈추는 동작을 더 강조하고 싶다면 0.25초 짧은 브레이크 스텝 클립 추가를 검토할 수 있음.
- **`Blacksmith-CarryToss` (상자 투척 시 상체 반동 클립)**: 현재는 하단 상자·양손 IK를 안정 고정하고 상단 복제 상자 투척으로 구현됨. 추후 판매 순간 상체가 가볍게 들썩이는 짧은 상체 레이어 클립을 얹으면 타격감이 더 커질 수 있음.

### 미실행 / 실기기 미확인 항목 (명시 기록)
- **Android 테스트 빌드 (APK/AAB)**: **미실행** (Windows Unity 배치 검증 및 1배속 비교 녹화까지만 수행)
- **Android 실기기 햅틱 체감·프레임·블렌딩 검증**: **미실행**
- **실기기 게임 사운드 청감·음량 밸런스 검증**: **미실행** (배치 모드 MP4 녹화는 무음 비디오 트랙만 인코딩되므로, 발소리·발판음·상승 피치 판매음·완료 화음은 Unity 에디터/실기기 플레이로 직접 청취 필요)
- **실제 터치 입력 3분 반복 플레이 테스트 (`Blacksmith-First-3-Minutes.md` 관찰 항목)**: **미실행**

---

## 6. 씬 재현 및 배치 검증 커맨드

```powershell
# 1. 클론 / 풀
git clone https://github.com/hidecst/blacksmithproject.git
cd blacksmithproject

# 2. 씬 재빌드 & 자동 검증 (P0 상점 배치 및 P3 SaleFeedbackController 포함 100% 재현)
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath "<프로젝트경로>" -executeMethod BlacksmithDream.EditorTools.Stage1Verifier.RunAllVerificationsBatch -logFile verify.log

# 3. PlayMode 전체 테스트 (9종) — 토큰/시간 절약 시 -testFilter로 관련 테스트만 선별 실행
Start-Process -FilePath "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -ArgumentList @("-batchmode","-projectPath","D:\blacksmithproject","-runTests","-testPlatform","PlayMode","-testResults","playmode_results.xml","-logFile","playmode.log") -Wait -PassThru -NoNewWindow
```
