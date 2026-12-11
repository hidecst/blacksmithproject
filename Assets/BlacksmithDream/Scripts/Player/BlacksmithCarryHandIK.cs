using BlacksmithDream.Core;
using UnityEngine;

namespace BlacksmithDream.Player
{
    /// <summary>
    /// Attached directly on the Humanoid Animator GameObject so Unity invokes OnAnimatorIK.
    /// 1) Stabilizes Humanoid pelvis/body height (bodyPosition.y) so generative run/carry clips
    ///    never sink downward below normal standing height.
    /// 2) Keeps both hands locked onto the bottom-left and bottom-right handle points of the carried crate
    ///    throughout CarryRun, CarryIdle, and Run->Idle transitions without detaching.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class BlacksmithCarryHandIK : MonoBehaviour
    {
        [SerializeField] private BlacksmithController controller;
        [SerializeField] private Transform leftHandHandle;
        [SerializeField] private Transform rightHandHandle;
        [SerializeField] private Transform leftElbowHint;
        [SerializeField] private Transform rightElbowHint;

        [Header("IK Blending")]
        [SerializeField] private float blendInSpeed = 16f;
        [SerializeField] private float blendOutSpeed = 12f;

        [Header("Debug Readout (Read-Only)")]
        [SerializeField] private float calibratedIdleBodyY;
        [SerializeField] private float currentRawBodyY;
        [SerializeField] private float currentClampedBodyY;

        public Transform LeftHandHandle => leftHandHandle;
        public Transform RightHandHandle => rightHandHandle;

        private Animator _animator;
        private float _currentWeight;
        private bool _bodyYCalibrated;
        private int _idleCalibFrames;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (controller == null)
                controller = GetComponentInParent<BlacksmithController>();
        }

        private void Update()
        {
            bool carrying = controller != null && controller.IsCarryingCrates;
            float targetWeight = carrying ? 1f : 0f;
            float speed = carrying ? blendInSpeed : blendOutSpeed;
            _currentWeight = Mathf.MoveTowards(_currentWeight, targetWeight, speed * Time.deltaTime);
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (_animator == null)
                return;

            var cfg = GameManager.Instance != null ? GameManager.Instance.Config : null;

            // 1. Calibrate upright Idle pelvis height and prevent Y-axis sinking during Run / CarryRun
            Vector3 bodyPos = _animator.bodyPosition;
            currentRawBodyY = bodyPos.y;

            bool isIdleStanding = controller != null && !controller.IsCarryingCrates && controller.MoveInput.sqrMagnitude < 0.01f;
            if (!_bodyYCalibrated)
            {
                if (isIdleStanding && bodyPos.y > 0.25f)
                {
                    _idleCalibFrames++;
                    calibratedIdleBodyY = _idleCalibFrames == 1
                        ? bodyPos.y
                        : Mathf.Lerp(calibratedIdleBodyY, bodyPos.y, 0.35f);
                    if (_idleCalibFrames >= 3)
                        _bodyYCalibrated = true;
                }
            }
            else if (cfg == null || cfg.lockBodyHeightDuringMotion)
            {
                float maxDip = cfg != null ? Mathf.Max(0f, cfg.maxAllowedBodyDipY) : 0.04f;
                float maxRise = cfg != null ? Mathf.Max(0.05f, cfg.maxAllowedBodyRiseY) : 0.14f;
                float rootY = controller != null ? controller.transform.position.y : 0f;
                float minY = rootY + calibratedIdleBodyY - maxDip;
                float maxY = rootY + calibratedIdleBodyY + maxRise;

                if (bodyPos.y < minY || bodyPos.y > maxY)
                {
                    bodyPos.y = Mathf.Clamp(bodyPos.y, minY, maxY);
                    _animator.bodyPosition = bodyPos;
                }
            }

            currentClampedBodyY = _animator.bodyPosition.y;

            // 2. Two-Hand Crate Carry IK
            if (_currentWeight <= 0.001f)
                return;

            float posWeight = _currentWeight * (cfg != null ? Mathf.Clamp01(cfg.carryHandIkPositionWeight) : 1f);
            float rotWeight = _currentWeight * (cfg != null ? Mathf.Clamp01(cfg.carryHandIkRotationWeight) : 0.90f);
            float elbowWeight = _currentWeight * 0.45f;

            if (leftHandHandle != null)
            {
                _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, posWeight);
                _animator.SetIKPosition(AvatarIKGoal.LeftHand, leftHandHandle.position);
                _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, rotWeight);
                _animator.SetIKRotation(AvatarIKGoal.LeftHand, leftHandHandle.rotation);
            }

            if (rightHandHandle != null)
            {
                _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, posWeight);
                _animator.SetIKPosition(AvatarIKGoal.RightHand, rightHandHandle.position);
                _animator.SetIKRotationWeight(AvatarIKGoal.RightHand, rotWeight);
                _animator.SetIKRotation(AvatarIKGoal.RightHand, rightHandHandle.rotation);
            }

            if (leftElbowHint != null)
            {
                _animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, elbowWeight);
                _animator.SetIKHintPosition(AvatarIKHint.LeftElbow, leftElbowHint.position);
            }

            if (rightElbowHint != null)
            {
                _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, elbowWeight);
                _animator.SetIKHintPosition(AvatarIKHint.RightElbow, rightElbowHint.position);
            }
        }
    }
}
