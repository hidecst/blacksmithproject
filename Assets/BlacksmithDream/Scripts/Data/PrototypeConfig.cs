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

        [Tooltip("6시 장비 상점(판매소) 발판 위치 (임시 배치값)")]
        public Vector3 shopPadPosition = new Vector3(0f, 0f, -8.4f);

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

        [Tooltip("각 시설 Lv01 모델 Y 회전 보정각 (도) — 모든 시설이 각 발판의 12시(+Z)에 서서 남쪽(-Z, 카메라 정면)을 향함")]
        public float mineLv01Yaw = 180f;
        public float forgeLv01Yaw = 180f;
        public float shopLv01Yaw = 180f;
        public float mercenaryLv01Yaw = 180f;
    }
}
