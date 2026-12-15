using UnityEngine;

namespace BlacksmithDream.Data
{
    [CreateAssetMenu(fileName = "PrototypeConfig", menuName = "BlacksmithDream/Prototype Config")]
    public class PrototypeConfig : ScriptableObject
    {
        [Header("Player Movement (Temporary Values - Tunable)")]
        [Tooltip("대장장이 기본 이동 속도 (m/s). 기획 미정 임시값")]
        public float moveSpeed = 5.2f;

        [Tooltip("캐릭터 회전 보간 속도")]
        public float turnSpeed = 14f;

        [Tooltip("화면 드래그 반경 (픽셀, 720x1280 세로 기준)")]
        public float dragJoystickRadius = 74f;

        [Tooltip("드래그 데드존 비율 (0~1)")]
        [Range(0.02f, 0.3f)]
        public float dragDeadZone = 0.08f;

        [Tooltip("이동 가능한 플레이 영역 반경 (m)")]
        public float arenaBoundsHalfExtent = 12.5f;

        [Header("Camera (3D Quarter-View Follow)")]
        public Vector3 cameraOffset = new Vector3(0f, 12.5f, -9.2f);
        public Vector3 cameraLookOffset = new Vector3(0f, 0.7f, 0.6f);
        public float cameraFollowSmooth = 8f;

        [Header("Mining & Crafting Rules")]
        [Tooltip("초기 광산 레벨 (대장장이 레벨과 별도)")]
        public int initialMineLevel = 1;

        [Tooltip("초기 광석 주머니 총 한도 (확정: 10개)")]
        public int initialOreBagCapacity = 10;

        [Tooltip("0보다 크면 MineLevel/MiningConfig.TickCnt(1.00~0.55초) 대신 이 값 사용")]
        public float overrideMiningTickSeconds = -1f;

        [Tooltip("제작 1개당 기본 소요 시간 (투입+제작 합산 0.3초 유지)")]
        public float craftTickSeconds = 0.3f;

        [Tooltip("발판 이탈 시 진행 중인 미완성 틱을 0초로 초기화할지 여부 (미정 가안: true)")]
        public bool resetTickOnPadExit = true;

        [Tooltip("상자 보관 한도 (0 이하 = 무제한, 기본 10개)")]
        public int crateCapacity = 10;

        [Header("Shop / Auto-Sell Rules (Independent from 0.3s Mining/Craft)")]
        [Tooltip("6시 판매소 발판 진입 후 첫 판매 시작 지연 시간 (초, 미정 임시값)")]
        public float sellStartDelaySeconds = 0.0f;

        [Tooltip("장비 상자 1개당 자동 판매 간격 (초, 채광/제작 0.3초와 별도 조절)")]
        public float sellTickSeconds = 0.35f;

        [Tooltip("판매 시 상자가 상점 카운터로 날아가는 포물선 높이 (m)")]
        public float sellCrateArcHeight = 1.6f;

        [Header("Mercenary Office / Expedition Rules")]
        [Tooltip("3시 용병 사무소 발판 위치 (임시 배치값)")]
        public Vector3 mercenaryPadPosition = new Vector3(6.5f, 0f, 0f);

        [Tooltip("결과 공개 검은 박스 쉐이킹 연출 시간 (초, unscaledDeltaTime)")]
        public float mercenaryRevealShakeSeconds = 3.0f;

        [Tooltip("0보다 크면 테이블(DonateConfig.ComeBackTime=5초) 대신 이 값 사용")]
        public float overrideExpeditionSeconds = -1f;

        [Tooltip("0보다 크면 테이블(DonateConfig.CoolTime=3초) 대신 이 값 사용")]
        public float overrideExpeditionCooldownSeconds = -1f;

        [Tooltip("용병소 팝업/결과 공개 중 Time.timeScale = 0 일시정지 여부")]
        public bool pauseGameWhileMercenaryUiOpen = true;

        [Header("Stage 1 Goal & Initial Economy")]
        [Tooltip("초기 골드 (검수 기준: 0)")]
        public int initialGold = 0;

        [Tooltip("1단계 첫 플레이 목표 철제 장비 상자 개수")]
        public int stage1GoalIronCrateCount = 5;

        [Header("Visual Timing & Item Scale (Temporary Values)")]
        [Tooltip("대장장이 리깅 모델 목표 키 (m)")]
        public float blacksmithTargetHeight = 1.90f;

        [Tooltip("대장장이 FBX 정면 보정 Y 회전각 (도)")]
        public float blacksmithModelYawOffset = 0f;

        [Tooltip("쿼터뷰에서 철광석(101001001) 한 덩이 목표 크기 (m)")]
        public float ironOreTargetWorldSize = 0.46f;

        [Tooltip("쿼터뷰에서 철제 장비 상자(201001001) 목표 크기 (m)")]
        public float ironCrateTargetWorldSize = 0.72f;

        [Tooltip("운반 중 가슴 앞 고정 상자 소켓 위치 (대장장이 루트 로컬 좌표)")]
        public Vector3 carriedCrateLocalOffset = new Vector3(0f, 0.78f, 0.42f);

        [Tooltip("운반 중 품에 쌓이는 상자 스케일 배율")]
        public float carriedCrateScale = 0.64f;

        [Tooltip("품(양손 위)에 시각적으로 쌓이는 최대 상자 개수")]
        public int carriedCrateMaxVisualStack = 10;

        [Tooltip("품에 쌓이는 상자 1층당 세로 간격 (m)")]
        public float carriedCrateStackStepY = 0.36f;

        [Tooltip("달릴 때 상자 소켓의 상하(Y) 미세 움직임 진폭 (m)")]
        public float carriedCrateRunBobAmplitude = 0.035f;

        [Tooltip("달릴 때 상자 소켓 상하(Y) 움직임 속도")]
        public float carriedCrateRunBobSpeed = 12f;

        [Tooltip("이동 시 상자 탑 위쪽 층(2~10층) 출렁임 강도 (0이면 고정)")]
        public float carriedCrateStackSway = 0.03f;

        [Header("Carry Two-Hand IK (Tunable in Play Mode)")]
        [Tooltip("바닥 상자 왼쪽 아래 손잡이 위치 (CarryCrateSocket 로컬 좌표)")]
        public Vector3 leftHandHandleLocalOffset = new Vector3(-0.21f, 0.02f, -0.06f);

        [Tooltip("바닥 상자 오른쪽 아래 손잡이 위치 (CarryCrateSocket 로컬 좌표)")]
        public Vector3 rightHandHandleLocalOffset = new Vector3(0.21f, 0.02f, -0.06f);

        [Tooltip("왼손 IK 목표 회전(오일러각) — (0, 0, 180): 손바닥이 하늘을 향해 상자 바닥을 받침")]
        public Vector3 leftHandHandleLocalEuler = new Vector3(0f, 0f, 180f);

        [Tooltip("오른손 IK 목표 회전(오일러각) — (0, 0, 180): 손바닥이 하늘을 향해 상자 바닥을 받침")]
        public Vector3 rightHandHandleLocalEuler = new Vector3(0f, 0f, 180f);

        [Tooltip("양손 IK 위치 가중치 (1 = 손잡이에 완전 밀착)")]
        [Range(0f, 1f)]
        public float carryHandIkPositionWeight = 1.0f;

        [Tooltip("양손 IK 회전 가중치 (손바닥 위 향하게 유지)")]
        [Range(0f, 1f)]
        public float carryHandIkRotationWeight = 1.0f;

        [Header("Animation Y-Height Stability")]
        [Tooltip("달리기/운반 달리기 중 골반 높이가 기준보다 아래로 꺼지지 않도록 고정")]
        public bool lockBodyHeightDuringMotion = true;

        [Tooltip("Idle 기준 골반 높이에서 허용할 최대 하강 폭 (m)")]
        public float maxAllowedBodyDipY = 0.03f;

        [Tooltip("Idle 기준 골반 높이에서 허용할 최대 상승 폭 (m)")]
        public float maxAllowedBodyRiseY = 0.10f;

        [Tooltip("CarryRun에 안정적인 빈손 Run 하체 모션 + 양손 IK 사용 (생성형 CarryRun Y꺼짐/회전 방지)")]
        public bool useCleanRunClipForCarryRun = true;

        [Tooltip("채광 직후 대장장이에게 주워 담기는 광석 포물선 최고 높이 (m)")]
        public float minePickupArcHeight = 1.35f;

        [Tooltip("채광 직후 주워 담는 연출 시간 (초)")]
        public float minePickupDuration = 0.24f;

        [Tooltip("포지로 날아가는 광석 포물선 최고 높이 (m)")]
        public float oreArcHeight = 2.0f;

        [Tooltip("완성 상자 버블 팝 연출 시간 (초)")]
        public float cratePopDuration = 0.28f;

        [Header("Station Layout (Temporary Distances)")]
        [Tooltip("12시 광산 채광 발판 위치 (임시 배치값)")]
        public Vector3 minePadPosition = new Vector3(-1.75f, 0f, 6.5f);

        [Tooltip("12시 광산 공용 업그레이드 발판 위치 (채광 발판과 겹치지 않게 분리)")]
        public Vector3 mineUpgradePadPosition = new Vector3(1.75f, 0f, 6.5f);

        [Tooltip("9시 대장간 발판 위치 (임시 배치값)")]
        public Vector3 forgePadPosition = new Vector3(-6.5f, 0f, 0f);

        [Tooltip("6시 장비 상점(판매소) 발판 위치 (중앙 광장과 상점 건물 사이 배치 — 가림 방지)")]
        public Vector3 shopPadPosition = new Vector3(0f, 0f, -6.2f);

        [Tooltip("공통 작업 발판 반경 (m)")]
        public float workPadRadius = 1.45f;

        [Header("Building Lv01 Visual Scale & Orientation (Relative to 1.90m Blacksmith)")]
        [Tooltip("12시 광산 Lv01 목표 높이 (m)")]
        public float mineLv01TargetHeight = 3.20f;

        [Tooltip("9시 포지 Lv01 목표 높이 (m)")]
        public float forgeLv01TargetHeight = 3.45f;

        [Tooltip("6시 장비 상점 Lv01 목표 높이 (m)")]
        public float shopLv01TargetHeight = 2.65f;

        [Tooltip("3시 용병 사무소 Lv01 목표 높이 (m)")]
        public float mercenaryLv01TargetHeight = 3.45f;

        [Tooltip("각 시설 Lv01 모델 Y 회전 보정각 (도) — 12/9/3시는 남쪽(180°), 6시 상점은 발판·광장 쪽 정북(0°)")]
        public float mineLv01Yaw = 180f;
        public float forgeLv01Yaw = 180f;
        public float shopLv01Yaw = 0f;
        public float mercenaryLv01Yaw = 180f;

        [Header("Movement Feedback Prototype — Feature Switches")]
        [Tooltip("[Stage B] 달리기 먼지 이펙트 및 발소리 (기본 켜기)")]
        public bool enableFootstepDustAndAudio = true;

        [Tooltip("[Stage B] 출발/정지/방향 전환 시각 피드백 (기본 켜기)")]
        public bool enableMotionTiltFeedback = true;

        [Tooltip("[Stage B] 상자 적재 수량별 시각 피드백 및 10개 달성 연출 (기본 켜기)")]
        public bool enableCrateStackFeedback = true;

        [Tooltip("[Stage B] 작업 발판 진입 눌림/먼지/타격음/햅틱 피드백 (기본 켜기)")]
        public bool enableWorkPadImpactFeedback = true;

        [Tooltip("[Stage C] 작업 완료 후 출발 부스트 (실제 이동속도 +30%, 기본 끄기 — B 검수 후 별도 활성화)")]
        public bool enableCompletionDepartureBoost = false;

        [Header("Movement Feedback — 3.1 Footstep & Dust")]
        [Tooltip("이동 판정 최소 실제 속도 (m/s)")]
        public float footstepMinRealSpeed = 0.20f;

        [Tooltip("거리 기반 발걸음 발생 간격 (m)")]
        public float footstepDistanceInterval = 1.0f;

        [Tooltip("발소리 랜덤 피치 최소 배율")]
        public float footstepPitchMin = 0.95f;

        [Tooltip("발소리 랜덤 피치 최대 배율")]
        public float footstepPitchMax = 1.05f;

        [Tooltip("1회 발걸음당 먼지 입자 최소 개수")]
        public int footstepDustMinCount = 2;

        [Tooltip("1회 발걸음당 먼지 입자 최대 개수")]
        public int footstepDustMaxCount = 4;

        [Tooltip("먼지 입자 최소 수명 (초)")]
        public float footstepDustLifetimeMin = 0.25f;

        [Tooltip("먼지 입자 최대 수명 (초)")]
        public float footstepDustLifetimeMax = 0.45f;

        [Tooltip("발소리 볼륨 (0~1)")]
        [Range(0f, 1f)]
        public float footstepAudioVolume = 0.34f;

        [Header("Movement Feedback — 3.2 Motion Tilt & Brake (Stage B)")]
        [Tooltip("출발 시 진행 방향 전방 기울임 최대 각도 (도)")]
        public float startForwardLeanMaxDegrees = 4.0f;

        [Tooltip("급격한 방향 전환 시 반대 방향 좌우 기울임 최대 각도 (도)")]
        public float turnBankMaxDegrees = 5.0f;

        [Tooltip("기울임 복원 시간 (초)")]
        public float leanRecoverySeconds = 0.16f;

        [Tooltip("정지 제동 피드백 지속시간 (초)")]
        public float brakeFeedbackDuration = 0.12f;

        [Header("Movement Feedback — 3.2 Departure Boost (Stage C)")]
        [Tooltip("작업 완료 후 출발 부스트 속도 배율 (+30% = 1.30)")]
        public float departureBoostMultiplier = 1.30f;

        [Tooltip("출발 부스트 전체 지속시간 (초)")]
        public float departureBoostDuration = 0.50f;

        [Tooltip("부스트 종료 전 완만 복귀 구간 (초)")]
        public float departureBoostFadeOutSeconds = 0.15f;

        [Tooltip("작업 완료 후 이동 시작 전 부스트 예약 유효시간 (초)")]
        public float departureBoostReserveTimeout = 5.0f;

        [Header("Movement Feedback — 3.3 Crate Stack Feedback")]
        [Tooltip("4~6개 이상 이동 시 상단 상자 최대 상하 탄성 진폭 (m)")]
        public float crateStackBounceMaxAmplitude = 0.035f;

        [Tooltip("7~9개 이상 방향 전환 시 상단 상자 최대 기울임 각도 (도)")]
        public float crateStackTurnTiltMaxDegrees = 4.0f;

        [Tooltip("정지 후 상자 더미 안정 복귀 시간 (초)")]
        public float crateStackSettleSeconds = 0.18f;

        [Tooltip("10개 최대 적재 완료음 볼륨 (0~1)")]
        [Range(0f, 1f)]
        public float maxCrateChimeVolume = 0.44f;

        [Header("Movement Feedback — 3.4 WorkPad Impact & Haptic")]
        [Tooltip("발판 진입 시 시각 모델 눌림 배율 (기본 0.95)")]
        public float workPadPressScale = 0.95f;

        [Tooltip("발판 눌림 및 복원 총시간 (초, unscaledDeltaTime)")]
        public float workPadPressDuration = 0.16f;

        [Tooltip("동일 발판 경계 연타 방지 최소 재생 간격 (초)")]
        public float workPadFeedbackCooldown = 0.35f;

        [Tooltip("지원 모바일 기기에서 발판 진입 시 약한 햅틱 1회 재생")]
        public bool enableWorkPadHaptic = true;

        [Tooltip("발판 진입 타격음 볼륨 (0~1)")]
        [Range(0f, 1f)]
        public float workPadAudioVolume = 0.40f;

        [Header("Phase 2 Movement & Sale Feedback — Independent Switches (Default OFF for A/B Comparison)")]
        [Tooltip("[P1] 상자 스택 감쇠 스프링 관성·탄성 강화 (실험용 기본 OFF, 비교 프리셋 ON)")]
        public bool enableEnhancedStackInertia = false;

        [Tooltip("[P2] 일반 작업 발판(광산/포지/상점) 고속 진입 시각 슬라이딩 및 충격파 (실험용 기본 OFF)")]
        public bool enablePadSlideFeedback = false;

        [Tooltip("[P3] 판매 시 상자 자동 투척, 코인 HUD 흡수, 연속 피치 판매음 및 방문 합계 팝업 (실험용 기본 OFF)")]
        public bool enableSaleFeedback = false;

        [Header("Phase 2 — P1 Enhanced Stack Inertia (Section 4)")]
        public float stackInertiaTier1To3Scale = 0.25f;
        public float stackInertiaTier4To6Scale = 0.50f;
        public float stackInertiaTier7To9Scale = 0.75f;
        public float stackInertiaTier10Scale = 1.00f;

        [Tooltip("10개 최대 적재 시 최상단 좌우/전후 총 변위 상한 (m)")]
        public float stackInertiaMaxDisplacement = 0.12f;

        [Tooltip("10개 최대 적재 시 최상단 기울기 상한 (도)")]
        public float stackInertiaMaxTiltDegrees = 9.0f;

        [Tooltip("최상단 수직 탄성 진폭 상한 (m)")]
        public float stackInertiaMaxVerticalBounce = 0.04f;

        [Tooltip("관성 스프링 고유 진동수 (높을수록 빠르게 복원 — 0.25~0.35초 목표)")]
        public float stackInertiaSpringFrequency = 11.5f;

        [Tooltip("관성 스프링 감쇠비 (0.6~0.8: 자연스러운 1회 오버슈트 후 안정)")]
        [Range(0.35f, 1.2f)]
        public float stackInertiaSpringDamping = 0.68f;

        [Header("Phase 2 — P2 Pad Slide Entry & Shockwave (Section 5)")]
        [Tooltip("슬라이딩 발동 최소 속도 비율 (현재 기본 이동속도 대비 60% 이상)")]
        [Range(0.2f, 1.0f)]
        public float padSlideMinSpeedRatio = 0.60f;

        [Tooltip("시각 슬라이딩 지속시간 (초, 0.15~0.22)")]
        public float padSlideDuration = 0.18f;

        [Tooltip("visualRoot 수평 시각 슬라이딩 오프셋 상한 (m)")]
        public float padSlideMaxVisualOffset = 0.08f;

        [Tooltip("슬라이딩 제동 시 시각 상체 기울임 최대 각도 (도)")]
        public float padSlideMaxLeanDegrees = 8.0f;

        [Tooltip("슬라이딩 진입 시 발판 눌림 배율 (기본 0.92, 기존 일반 진입 0.95)")]
        public float padSlidePressScale = 0.92f;

        [Tooltip("발판 원형 충격파 수명 (초, 0.20~0.30)")]
        public float padShockwaveLifetime = 0.25f;

        [Header("Phase 2 — P3 Auto-Throw & Continuous Sale Feedback (Section 6)")]
        [Tooltip("판매 상자 비행 시간 (초, 0.20~0.35)")]
        public float saleCrateFlightDuration = 0.25f;

        [Tooltip("판매 상자 포물선 최대 높이 (시작-종료 선분 기준 m)")]
        public float saleCrateArcHeight = 0.45f;

        [Tooltip("판매 상자 비행 중 최소/최대 회전각 (도)")]
        public float saleCrateSpinMinDegrees = 20f;
        public float saleCrateSpinMaxDegrees = 40f;

        [Tooltip("판매 1회당 시각 코인 개수 (실제 골드 수량과 독립)")]
        public int saleVisualCoinsMin = 1;
        public int saleVisualCoinsMax = 3;

        [Tooltip("시각 코인 HUD 골드 영역 흡수 시간 (초, 0.25~0.40)")]
        public float saleCoinHudFlyDuration = 0.32f;

        [Tooltip("연속 판매음 시작 피치 / 회당 증가 / 최대 피치")]
        public float saleAudioPitchStart = 1.00f;
        public float saleAudioPitchStep = 0.025f;
        public float saleAudioPitchMax = 1.20f;

        [Range(0f, 1f)]
        public float saleAudioVolume = 0.42f;

        [Tooltip("마지막 판매 합계(+150 G) 텍스트 표시 수명 (초, 0.65~0.85)")]
        public float saleTotalPopupLifetime = 0.75f;

        [Tooltip("HUD 골드 영역 팝 스케일 및 복귀 시간")]
        public float hudGoldPopScale = 1.12f;
        public float hudGoldPopDuration = 0.18f;

        [Tooltip("풀링 동시 비행 상한 (초과 시 시각 효과만 축약, 거래 정상 유지)")]
        public int saleMaxConcurrentProjectiles = 10;
        public int saleMaxConcurrentCoins = 24;

        [Header("Hand Cart Lv.1 (구루마 상시 장착 설정)")]
        [Tooltip("구루마 상시 장착 모드 (true: 대장장이가 항상 뒤에서 구루마를 끌고 다니며 광석/상자를 구루마에 적재)")]
        public bool useHandCartMode = true;

        [Tooltip("구루마 Lv01 목표 전체 길이 (m, 1.90m 대장장이가 손잡이 사이에 여유 있게 설 수 있도록 2.15m)")]
        [Range(1.5f, 2.8f)]
        public float cartLv01TargetLength = 2.15f;

        [Tooltip("구루마 가로폭 배율 (바퀴 원형 유지하며 두 손잡이 간격을 ±0.35m로 넓혀 대장장이가 손잡이 사이에 위치하도록 확보)")]
        [Range(0.9f, 2.2f)]
        public float cartLv01WidthMultiplier = 1.56f;

        [Tooltip("구루마 주행 시 손잡이 들림 각도 (도, 양수 = 앞손잡이를 위로 들어 자연스러운 허리·허벅지 옆 높이 ~0.74m에 맞춤, 바퀴는 지면 Y=0 유지)")]
        [Range(0f, 25f)]
        public float cartPullPitchUpDegrees = 11.5f;

        [Tooltip("구루마 손잡이 중심 기준점 오프셋 (대장장이 루트 로컬 좌표, Y는 지면 0 고정 — +Z로 설정해 캐릭터가 두 손잡이 사이에 서고 팔이 뒤로 젖혀지지 않도록 배치)")]
        public Vector3 cartHandleAnchorLocalOffset = new Vector3(0f, 0f, 0.08f);

        [Tooltip("급회전 시 구루마 최대 추종 꺾임각 (도, 손잡이 사이에 선 캐릭터와 간섭 없이 자연 추종하는 상한)")]
        [Range(0f, 35f)]
        public float cartMaxTrailYawDegrees = 10f;

        [Tooltip("구루마 추종 회전 복원 속도")]
        public float cartTrailFollowSpeed = 12f;

        [Tooltip("구루마 바퀴 회전 반경 (m, 0 이하이면 바퀴 메시 경계에서 자동 계산)")]
        public float cartWheelRadiusOverride = -1f;

        [Tooltip("손잡이 접촉 중심 대비 왼손/오른손 손목(Wrist) IK 위치 오프셋 (구루마 로컬 기준 — 손목 본 원점과 손바닥 파지 중심 분리)")]
        public Vector3 cartLeftWristLocalOffset = new Vector3(0.018f, 0.105f, -0.020f);
        public Vector3 cartRightWristLocalOffset = new Vector3(-0.018f, 0.105f, -0.020f);

        [Tooltip("구루마 손잡이 왼손/오른손 IK 목표 회전 오일러각 (구루마 로컬 기준 — 손바닥 안쪽 밀착, 손가락 아래로 감쌈, 엄지 손잡이 축 전방 정렬)")]
        public Vector3 cartLeftHandGripLocalEuler = new Vector3(78.5f, 0f, 92f);
        public Vector3 cartRightHandGripLocalEuler = new Vector3(78.5f, 0f, -92f);

        [Tooltip("구루마 손잡이 파지 시 좌/우 팔꿈치 힌트 위치 (대장장이 루트 로컬 좌표 — 몸통 옆 Z=0 부근으로 유도해 팔이 뒤로 젖혀지지 않게 유지)")]
        public Vector3 cartLeftElbowHintLocalPos = new Vector3(-0.42f, 0.94f, 0.00f);
        public Vector3 cartRightElbowHintLocalPos = new Vector3(0.42f, 0.94f, 0.00f);

        [Tooltip("구루마 양손 IK 위치 / 회전 / 팔꿈치 힌트 가중치 (캐릭터가 손잡이 사이에서 팔을 자연스럽게 내려 잡도록 유지)")]
        [Range(0f, 1f)]
        public float cartHandIkPositionWeight = 1.00f;
        [Range(0f, 1f)]
        public float cartHandIkRotationWeight = 0.92f;
        [Range(0f, 1f)]
        public float cartElbowHintWeight = 0.78f;

        [Tooltip("구루마 상체 파지 Avatar Mask 레이어 가중치 (Base Layer에서 CartPullIdle/Run 직접 재생 시 기본 0)")]
        [Range(0f, 1f)]
        public float cartUpperBodyLayerWeight = 0.0f;

        [Tooltip("구루마 CargoSocket 내 상자 스케일 및 층간 높이")]
        public float cartCrateScale = 0.50f;
        public float cartCrateStepY = 0.24f;

        [Tooltip("구루마 CargoSocket 내 광석 스케일")]
        public float cartOreScale = 0.44f;
    }
}
