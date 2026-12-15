using BlacksmithDream.Core;
using UnityEngine;

namespace BlacksmithDream.Player
{
    /// <summary>
    /// Attached directly on the Humanoid Animator GameObject so Unity invokes OnAnimatorIK.
    /// 1) Stabilizes Humanoid pelvis/body height (bodyPosition.y) so generative run/carry clips
    ///    never sink downward below normal standing height.
    /// 2) When Hand Cart mode is active (default ON), continuously locks both hands onto the cart's
    ///    LeftHandHandle and RightHandHandle with rear-outward elbow hints throughout Idle, Run, Turn, and Stop.
    /// 3) When legacy chest-carry mode is active, keeps both hands locked onto the bottom crate handles.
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
        public float CurrentIkWeight => _currentWeight;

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
            bool cartMode = controller != null && controller.IsHandCartModeActive;
            bool carryingLegacy = !cartMode && controller != null && controller.IsCarryingCrates;
            bool needIk = cartMode || carryingLegacy;

            if (cartMode)
            {
                // Always gripping cart handles smoothly without initial detachment gap
                _currentWeight = Mathf.MoveTowards(_currentWeight, 1f, Mathf.Max(blendInSpeed, 24f) * Time.deltaTime);
                if (_currentWeight < 0.01f)
                    _currentWeight = 1f;
            }
            else
            {
                float targetWeight = needIk ? 1f : 0f;
                float speed = needIk ? blendInSpeed : blendOutSpeed;
                _currentWeight = Mathf.MoveTowards(_currentWeight, targetWeight, speed * Time.deltaTime);
            }
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (_animator == null)
                return;

            var cfg = GameManager.Instance != null ? GameManager.Instance.Config : null;
            bool cartMode = controller != null && controller.IsHandCartModeActive;

            // 1. Calibrate upright Idle pelvis height and prevent Y-axis sinking during Run / CarryRun / CartPull
            Vector3 bodyPos = _animator.bodyPosition;
            currentRawBodyY = bodyPos.y;

            bool isIdleStanding = controller != null && controller.MoveInput.sqrMagnitude < 0.01f;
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

            // 2. Two-Hand IK (Cart Handles when cart mode is active, else legacy chest-crate handles)
            float activeWeight = cartMode ? 1f : _currentWeight;
            if (activeWeight <= 0.001f)
                return;

            if (cartMode)
            {
                var cart = controller.ActiveCart;
                if (cart == null || cart.LeftHandHandle == null || cart.RightHandHandle == null)
                    return;

                float posWeight = activeWeight * (cfg != null ? Mathf.Clamp01(cfg.carryHandIkPositionWeight) : 1f);
                float rotWeight = activeWeight * (cfg != null ? Mathf.Clamp01(cfg.carryHandIkRotationWeight) : 0.90f);
                float elbowWeight = activeWeight * 0.55f;

                Quaternion leftRot = cart.transform.rotation * Quaternion.Euler(cfg != null ? cfg.cartLeftHandGripLocalEuler : new Vector3(0f, 90f, 90f));
                Quaternion rightRot = cart.transform.rotation * Quaternion.Euler(cfg != null ? cfg.cartRightHandGripLocalEuler : new Vector3(0f, -90f, -90f));

                _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, posWeight);
                _animator.SetIKPosition(AvatarIKGoal.LeftHand, cart.LeftHandHandle.position);
                _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, rotWeight);
                _animator.SetIKRotation(AvatarIKGoal.LeftHand, leftRot);

                _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, posWeight);
                _animator.SetIKPosition(AvatarIKGoal.RightHand, cart.RightHandHandle.position);
                _animator.SetIKRotationWeight(AvatarIKGoal.RightHand, rotWeight);
                _animator.SetIKRotation(AvatarIKGoal.RightHand, rightRot);

                Vector3 lHintWorld = controller.transform.TransformPoint(cfg != null ? cfg.cartLeftElbowHintLocalPos : new Vector3(-0.62f, 0.96f, -0.28f));
                Vector3 rHintWorld = controller.transform.TransformPoint(cfg != null ? cfg.cartRightElbowHintLocalPos : new Vector3(0.62f, 0.96f, -0.28f));

                _animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, elbowWeight);
                _animator.SetIKHintPosition(AvatarIKHint.LeftElbow, lHintWorld);
                _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, elbowWeight);
                _animator.SetIKHintPosition(AvatarIKHint.RightElbow, rHintWorld);
                return;
            }

            // Legacy chest-crate Two-Hand IK
            float legPosWeight = activeWeight * (cfg != null ? Mathf.Clamp01(cfg.carryHandIkPositionWeight) : 1f);
            float legRotWeight = activeWeight * (cfg != null ? Mathf.Clamp01(cfg.carryHandIkRotationWeight) : 0.90f);
            float legElbowWeight = activeWeight * 0.45f;

            if (leftHandHandle != null)
            {
                _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, legPosWeight);
                _animator.SetIKPosition(AvatarIKGoal.LeftHand, leftHandHandle.position);
                _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, legRotWeight);
                _animator.SetIKRotation(AvatarIKGoal.LeftHand, leftHandHandle.rotation);
            }

            if (rightHandHandle != null)
            {
                _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, legPosWeight);
                _animator.SetIKPosition(AvatarIKGoal.RightHand, rightHandHandle.position);
                _animator.SetIKRotationWeight(AvatarIKGoal.RightHand, legRotWeight);
                _animator.SetIKRotation(AvatarIKGoal.RightHand, rightHandHandle.rotation);
            }

            if (leftElbowHint != null)
            {
                _animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, legElbowWeight);
                _animator.SetIKHintPosition(AvatarIKHint.LeftElbow, leftElbowHint.position);
            }

            if (rightElbowHint != null)
            {
                _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, legElbowWeight);
                _animator.SetIKHintPosition(AvatarIKHint.RightElbow, rightElbowHint.position);
            }
        }
    }
}
