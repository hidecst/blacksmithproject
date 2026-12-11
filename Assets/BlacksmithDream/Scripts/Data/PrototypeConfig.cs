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

        [Tooltip("화면 드래그 반경 (픽셀, 1080x1920 기준)")]
        public float dragJoystickRadius = 110f;

        [Tooltip("드래그 데드존 비율 (0~1)")]
        [Range(0.02f, 0.3f)]
        public float dragDeadZone = 0.08f;

        [Tooltip("이동 가능한 플레이 영역 반경 (m)")]
        public float arenaBoundsHalfExtent = 8.5f;

        [Header("Camera (3D Quarter-View Follow)")]
        public Vector3 cameraOffset = new Vector3(0f, 12.5f, -9.2f);
        public Vector3 cameraLookOffset = new Vector3(0f, 0.7f, 0.6f);
        public float cameraFollowSmooth = 8f;

        [Header("Mining & Crafting Rules")]
        [Tooltip("초기 광산 레벨 (대장장이 레벨과 별도)")]
        public int initialMineLevel = 1;

        [Tooltip("초기 광석 주머니 총 한도 (확정: 10개)")]
        public int initialOreBagCapacity = 10;

        [Tooltip("0보다 크면 테이블(MiningConfig.TickCnt=0.3초) 대신 이 값 사용")]
        public float overrideMiningTickSeconds = -1f;

        [Tooltip("제작 1개당 기본 소요 시간 (투입+제작 합산 0.3초 유지)")]
        public float craftTickSeconds = 0.3f;

        [Tooltip("발판 이탈 시 진행 중인 미완성 틱을 0초로 초기화할지 여부 (미정 가안: true)")]
        public bool resetTickOnPadExit = true;

        [Tooltip("상자 보관 한도 (0 이하 = 무제한, 미정 임시값)")]
        public int crateCapacity = 0;

        [Header("Shop / Auto-Sell Rules (Independent from 0.3s Mining/Craft)")]
        [Tooltip("6시 판매소 발판 진입 후 첫 판매 시작 지연 시간 (초, 미정 임시값)")]
        public float sellStartDelaySeconds = 0.0f;

        [Tooltip("장비 상자 1개당 자동 판매 간격 (초, 채광/제작 0.3초와 별도 조절)")]
        public float sellTickSeconds = 0.35f;

        [Tooltip("판매 시 상자가 상점 카운터로 날아가는 포물선 높이 (m)")]
        public float sellCrateArcHeight = 1.6f;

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

        [Tooltip("운반 중 가슴 앞 대표 상자 소켓 위치 (대장장이 로컬 좌표)")]
        public Vector3 carriedCrateLocalOffset = new Vector3(0f, 0.88f, 0.56f);

        [Tooltip("운반 중 가슴 앞 대표 상자 스케일 배율")]
        public float carriedCrateScale = 0.82f;

        [Tooltip("채광 직후 대장장이에게 주워 담기는 광석 포물선 최고 높이 (m)")]
        public float minePickupArcHeight = 1.35f;

        [Tooltip("채광 직후 주워 담는 연출 시간 (초)")]
        public float minePickupDuration = 0.24f;

        [Tooltip("포지로 날아가는 광석 포물선 최고 높이 (m)")]
        public float oreArcHeight = 2.0f;

        [Tooltip("완성 상자 버블 팝 연출 시간 (초)")]
        public float cratePopDuration = 0.28f;

        [Header("Station Layout (Temporary Distances)")]
        [Tooltip("12시 광산 발판 위치 (임시 배치값)")]
        public Vector3 minePadPosition = new Vector3(0f, 0f, 4.6f);

        [Tooltip("9시 대장간 발판 위치 (임시 배치값)")]
        public Vector3 forgePadPosition = new Vector3(-4.2f, 0f, 0f);

        [Tooltip("6시 장비 상점(판매소) 발판 위치 (임시 배치값)")]
        public Vector3 shopPadPosition = new Vector3(0f, 0f, -4.6f);

        [Tooltip("공통 작업 발판 반경 (m)")]
        public float workPadRadius = 1.45f;
    }
}
