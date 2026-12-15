using BlacksmithDream.Core;
using BlacksmithDream.Data;
using UnityEngine;

namespace BlacksmithDream.Player
{
    /// <summary>
    /// Attached directly on the Humanoid Animator GameObject so Unity invokes OnAnimatorIK.
    /// 1) Stabilizes Humanoid pelvis/body height (bodyPosition.y) on Base Layer so generative run/carry clips
    ///    never sink downward below normal standing height.
    /// 2) When Hand Cart mode is active (default ON), continuously locks both hands onto the cart's
    ///    LeftHandHandle and RightHandHandle using a dedicated wrist-to-palm offset, mirrored palm-inward
    ///    grip orientation, natural shoulder-referenced elbow hints, and an anatomical reach safety clamp.
    ///    Applies on the CartGripUpperBody AvatarMask layer when present (falling back cleanly to Base Layer).
    /// 3) When legacy chest-carry mode is active, keeps both hands locked onto the bottom crate handles.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class BlacksmithCarryHandIK : MonoBehaviour
    {
        public const string CartUpperBodyLayerName = "CartGripUpperBody";

        [SerializeField] private BlacksmithController controller;
        [SerializeField] private Transform leftHandHandle;
        [SerializeField] private Transform rightHandHandle;
        [SerializeField] private Transform leftElbowHint;
        [SerializeField] private Transform rightElbowHint;

        [Header("IK Blending")]
        [SerializeField] private float blendInSpeed = 16f;
        [SerializeField] private float blendOutSpeed = 12f;

        [Header("Scene View Debug Gizmos")]
        [SerializeField] private bool drawGripGizmos = true;

        [Header("Debug Readout (Read-Only)")]
        [SerializeField] private float calibratedIdleBodyY;
        [SerializeField] private float currentRawBodyY;
        [SerializeField] private float currentClampedBodyY;
        [SerializeField] private int cartUpperBodyLayerIndex = -1;

        public Transform LeftHandHandle => leftHandHandle;
        public Transform RightHandHandle => rightHandHandle;
        public float CurrentIkWeight => _currentWeight;
        public int CartUpperBodyLayerIndex => cartUpperBodyLayerIndex;

        private Animator _animator;
        private float _currentWeight;
        private bool _bodyYCalibrated;
        private int _idleCalibFrames;

        // Cached bone references for anatomical arm-reach safety check & Gizmos (never modifies bone scale)
        private Transform _leftUpperArm;
        private Transform _leftLowerArm;
        private Transform _leftHandBone;
        private Transform _rightUpperArm;
        private Transform _rightLowerArm;
        private Transform _rightHandBone;
        private float _leftMaxReach;
        private float _rightMaxReach;
        private bool _armReachCached;

        // Same-frame cached IK targets for Scene View Gizmos
        private Vector3 _lastLeftWristTarget;
        private Vector3 _lastRightWristTarget;
        private Quaternion _lastLeftWristRot = Quaternion.identity;
        private Quaternion _lastRightWristRot = Quaternion.identity;
        private Vector3 _lastLeftElbowHint;
        private Vector3 _lastRightElbowHint;
        private bool _hasLastCartIk;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (controller == null)
                controller = GetComponentInParent<BlacksmithController>();

            CacheAnimatorLayerAndArmBones();
        }

        private void OnEnable()
        {
            if (_animator == null)
                _animator = GetComponent<Animator>();
            CacheAnimatorLayerAndArmBones();
        }

        private void CacheAnimatorLayerAndArmBones()
        {
            if (_animator == null)
                return;

            cartUpperBodyLayerIndex = _animator.GetLayerIndex(CartUpperBodyLayerName);

            if (!_animator.isHuman)
                return;

            _leftUpperArm = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _leftLowerArm = _animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            _leftHandBone = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
            _rightUpperArm = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _rightLowerArm = _animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            _rightHandBone = _animator.GetBoneTransform(HumanBodyBones.RightHand);

            if (_leftUpperArm != null && _leftLowerArm != null && _leftHandBone != null)
            {
                _leftMaxReach = Vector3.Distance(_leftUpperArm.position, _leftLowerArm.position)
                              + Vector3.Distance(_leftLowerArm.position, _leftHandBone.position);
            }
            if (_rightUpperArm != null && _rightLowerArm != null && _rightHandBone != null)
            {
                _rightMaxReach = Vector3.Distance(_rightUpperArm.position, _rightLowerArm.position)
                               + Vector3.Distance(_rightLowerArm.position, _rightHandBone.position);
            }

            _armReachCached = _leftMaxReach > 0.1f && _rightMaxReach > 0.1f;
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

            // 1. Calibrate upright Idle pelvis height and prevent Y-axis sinking on Base Layer (layerIndex == 0)
            if (layerIndex == 0)
            {
                StabilizePelvisHeight(cfg);
            }

            // 2. Determine which Animator layer should execute Two-Hand IK:
            //    - In Hand Cart mode: run on CartGripUpperBody layer (when active with weight > 0) so IK runs AFTER
            //      the masked upper-body grip pose and cannot be overwritten; fall back to Base Layer (0) if absent.
            //    - In Legacy chest-carry mode: always run on Base Layer (0).
            bool useUpperBodyLayerForCart = cartMode
                && cartUpperBodyLayerIndex > 0
                && cartUpperBodyLayerIndex < _animator.layerCount
                && _animator.GetLayerWeight(cartUpperBodyLayerIndex) > 0.01f;

            if (cartMode)
            {
                // While Cart V2 is active, skip legacy cart wrist/elbow IK completely so V1 IK never overlaps V2.
                if (controller.IsHandCartV2Active)
                {
                    _hasLastCartIk = false;
                    if (layerIndex == 0)
                    {
                        _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
                        _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
                        _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
                        _animator.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
                        _animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
                        _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f);
                    }
                    return;
                }

                int targetCartIkLayer = useUpperBodyLayerForCart ? cartUpperBodyLayerIndex : 0;
                if (layerIndex != targetCartIkLayer)
                    return;

                ApplyHandCartGripIK(cfg);
                return;
            }

            // Legacy chest-carry Two-Hand IK only runs on Base Layer
            if (layerIndex != 0)
                return;

            _hasLastCartIk = false;
            ApplyLegacyChestCarryIK(cfg);
        }

        private void StabilizePelvisHeight(PrototypeConfig cfg)
        {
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
        }

        private void ApplyHandCartGripIK(PrototypeConfig cfg)
        {
            var cart = controller != null ? controller.ActiveCart : null;
            if (cart == null || cart.LeftHandHandle == null || cart.RightHandHandle == null)
            {
                _hasLastCartIk = false;
                return;
            }

            if (!_armReachCached)
                CacheAnimatorLayerAndArmBones();

            float posWeight = cfg != null ? Mathf.Clamp01(cfg.cartHandIkPositionWeight) : 1.00f;
            float rotWeight = cfg != null ? Mathf.Clamp01(cfg.cartHandIkRotationWeight) : 0.92f;
            float elbowWeight = cfg != null ? Mathf.Clamp01(cfg.cartElbowHintWeight) : 0.78f;

            // Compute both handles in the exact same frame using Cart's unscaled root rotation (never raw FBX scale)
            Quaternion cartRot = cart.transform.rotation;
            Vector3 leftHandlePos = cart.LeftHandHandle.position;
            Vector3 rightHandlePos = cart.RightHandHandle.position;

            // Separate wrist bone origin from geometric palm contact center so the chunky fist wraps the cylinder
            // instead of impaling the wrist/forearm on the shaft.
            Vector3 leftWristOffset = cfg != null ? cfg.cartLeftWristLocalOffset : new Vector3(0.018f, 0.105f, -0.020f);
            Vector3 rightWristOffset = cfg != null ? cfg.cartRightWristLocalOffset : new Vector3(-0.018f, 0.105f, -0.020f);

            Vector3 leftWristTarget = leftHandlePos + cartRot * leftWristOffset;
            Vector3 rightWristTarget = rightHandlePos + cartRot * rightWristOffset;

            // Anatomical reach guard: prevent hyperextension/popping without altering bone scales
            if (_armReachCached)
            {
                if (_leftUpperArm != null)
                    leftWristTarget = ClampToComfortableArmReach(_leftUpperArm.position, leftWristTarget, _leftMaxReach * 0.97f);
                if (_rightUpperArm != null)
                    rightWristTarget = ClampToComfortableArmReach(_rightUpperArm.position, rightWristTarget, _rightMaxReach * 0.97f);
            }

            // Mirrored palm-inward, fingers-down, thumb-along-shaft hand rotations in cart local frame
            Vector3 leftEuler = cfg != null ? cfg.cartLeftHandGripLocalEuler : new Vector3(78.5f, 0f, 92f);
            Vector3 rightEuler = cfg != null ? cfg.cartRightHandGripLocalEuler : new Vector3(78.5f, 0f, -92f);
            Quaternion leftRot = cartRot * Quaternion.Euler(leftEuler);
            Quaternion rightRot = cartRot * Quaternion.Euler(rightEuler);

            _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, posWeight);
            _animator.SetIKPosition(AvatarIKGoal.LeftHand, leftWristTarget);
            _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, rotWeight);
            _animator.SetIKRotation(AvatarIKGoal.LeftHand, leftRot);

            _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, posWeight);
            _animator.SetIKPosition(AvatarIKGoal.RightHand, rightWristTarget);
            _animator.SetIKRotationWeight(AvatarIKGoal.RightHand, rotWeight);
            _animator.SetIKRotation(AvatarIKGoal.RightHand, rightRot);

            // Place elbow hints beside the torso (Z ≈ 0) so arms hang naturally down/slightly forward onto
            // the widened handles instead of bending backward behind the waist.
            Transform hintSpace = controller.transform;
            Vector3 lHintLocal = cfg != null ? cfg.cartLeftElbowHintLocalPos : new Vector3(-0.42f, 0.94f, 0.00f);
            Vector3 rHintLocal = cfg != null ? cfg.cartRightElbowHintLocalPos : new Vector3(0.42f, 0.94f, 0.00f);
            Vector3 slideOffset = controller.CurrentVisualSlideOffsetWorld;
            Vector3 lHintWorld = hintSpace.TransformPoint(lHintLocal) + slideOffset;
            Vector3 rHintWorld = hintSpace.TransformPoint(rHintLocal) + slideOffset;

            _animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, elbowWeight);
            _animator.SetIKHintPosition(AvatarIKHint.LeftElbow, lHintWorld);
            _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, elbowWeight);
            _animator.SetIKHintPosition(AvatarIKHint.RightElbow, rHintWorld);

            _lastLeftWristTarget = leftWristTarget;
            _lastRightWristTarget = rightWristTarget;
            _lastLeftWristRot = leftRot;
            _lastRightWristRot = rightRot;
            _lastLeftElbowHint = lHintWorld;
            _lastRightElbowHint = rHintWorld;
            _hasLastCartIk = true;
        }

        private void ApplyLegacyChestCarryIK(PrototypeConfig cfg)
        {
            float activeWeight = _currentWeight;
            if (activeWeight <= 0.001f)
                return;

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

        private static Vector3 ClampToComfortableArmReach(Vector3 shoulderPos, Vector3 wristTarget, float maxAllowedReach)
        {
            if (maxAllowedReach <= 0.05f)
                return wristTarget;

            Vector3 delta = wristTarget - shoulderPos;
            float dist = delta.magnitude;
            if (dist > maxAllowedReach && dist > 0.0001f)
                return shoulderPos + delta * (maxAllowedReach / dist);

            return wristTarget;
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawGripGizmos)
                return;

            if (_animator == null)
                _animator = GetComponent<Animator>();
            if (controller == null)
                controller = GetComponentInParent<BlacksmithController>();

            var cart = controller != null ? controller.ActiveCart : null;
            if (cart != null && cart.LeftHandHandle != null && cart.RightHandHandle != null)
            {
                DrawAxisGizmo(cart.LeftHandHandle.position, cart.LeftHandHandle.rotation, 0.12f, Color.cyan);
                DrawAxisGizmo(cart.RightHandHandle.position, cart.RightHandHandle.rotation, 0.12f, Color.cyan);

                if (_hasLastCartIk)
                {
                    DrawAxisGizmo(_lastLeftWristTarget, _lastLeftWristRot, 0.10f, Color.yellow);
                    DrawAxisGizmo(_lastRightWristTarget, _lastRightWristRot, 0.10f, Color.yellow);

                    Gizmos.color = Color.magenta;
                    Gizmos.DrawWireSphere(_lastLeftElbowHint, 0.045f);
                    Gizmos.DrawWireSphere(_lastRightElbowHint, 0.045f);
                    Gizmos.DrawLine(cart.LeftHandHandle.position, _lastLeftWristTarget);
                    Gizmos.DrawLine(cart.RightHandHandle.position, _lastRightWristTarget);
                }
            }

            if (_animator != null && _animator.isHuman)
            {
                var lHand = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
                var rHand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
                if (lHand != null) DrawAxisGizmo(lHand.position, lHand.rotation, 0.09f, Color.green);
                if (rHand != null) DrawAxisGizmo(rHand.position, rHand.rotation, 0.09f, Color.green);
            }
        }

        private static void DrawAxisGizmo(Vector3 pos, Quaternion rot, float len, Color markerColor)
        {
            Gizmos.color = markerColor;
            Gizmos.DrawWireSphere(pos, 0.028f);
            Gizmos.color = Color.red;
            Gizmos.DrawRay(pos, rot * Vector3.right * len);
            Gizmos.color = Color.green;
            Gizmos.DrawRay(pos, rot * Vector3.up * len);
            Gizmos.color = Color.blue;
            Gizmos.DrawRay(pos, rot * Vector3.forward * len);
        }
    }
}
