using System.Collections.Generic;
using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.Effects;
using BlacksmithDream.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BlacksmithDream.Player
{
    public enum WorkAnimState
    {
        Idle,
        Mining,
        Crafting
    }

    public class BlacksmithController : MonoBehaviour
    {
        [Header("Rigged Character Animator")]
        [SerializeField] private Animator animator;
        [SerializeField] private Transform carryCrateSocket;
        [SerializeField] private Transform leftHandHandle;
        [SerializeField] private Transform rightHandHandle;
        [SerializeField] private GameObject ironCratePrefab;

        [Header("Visual References")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform rightArmPivot;
        [SerializeField] private Transform oreSpawnPoint;
        [SerializeField] private BlacksmithCartController activeCart;

        public Animator CharacterAnimator => animator;
        public Transform CarryCrateSocket => carryCrateSocket;
        public GameObject IronCratePrefab => ironCratePrefab;
        public BlacksmithCartController ActiveCart => activeCart;
        public bool IsHandCartModeActive => activeCart != null && (GameManager.Instance == null || GameManager.Instance.Config == null || GameManager.Instance.Config.useHandCartMode);
        public bool IsHandCartV2Active => IsHandCartModeActive && activeCart.IsV2VisualActive;
        public Renderer OriginalBodyRenderer => _originalBodyRenderer != null ? _originalBodyRenderer : (_originalBodyRenderer = FindOriginalBodyRenderer());
        public Transform OreSpawnPoint => (IsHandCartModeActive && activeCart.OreZoneTransform != null)
            ? activeCart.OreZoneTransform
            : (oreSpawnPoint != null ? oreSpawnPoint : transform);

        public bool IsDragging { get; private set; }
        public Vector2 DragOriginScreen { get; private set; }
        public Vector2 DragCurrentScreen { get; private set; }
        public Vector2 MoveInput { get; private set; }
        public WorkAnimState CurrentWorkState { get; private set; } = WorkAnimState.Idle;
        public bool IsCarryingCrates { get; private set; }
        public int VisibleCarriedCrateCount => IsHandCartModeActive ? activeCart.VisibleCrateCount : _carriedStack.Count;

        // Stage B + Stage C + Phase 2 read-only inspectors for testing & telemetry
        public float CurrentRealSpeed { get; private set; }
        public Vector3 CurrentHorizontalVelocity { get; private set; }
        public float CurrentSpeedMultiplier { get; private set; } = 1f;
        public bool IsDepartureBoostReserved => _boostReserved;
        public bool IsDepartureBoostActive => _boostActiveTimer > 0f;
        public float CurrentLeanPitchDegrees => _currentLeanPitch;
        public float CurrentLeanRollDegrees => _currentLeanRoll;
        public float CurrentTopCrateTiltDegrees => IsHandCartModeActive ? activeCart.CurrentTopCrateTiltDegrees : _currentTopCrateTiltDeg;
        public float CurrentTopCratePitchDegrees => IsHandCartModeActive ? activeCart.CurrentTopCratePitchDegrees : _currentTopCratePitchDeg;
        public float CurrentTopCrateHorizontalOffset => IsHandCartModeActive ? activeCart.CurrentTopCrateHorizOffset : _currentTopCrateHorizOffset;
        public int MaxCrateCelebrationCount => IsHandCartModeActive ? activeCart.MaxCrateCelebrationCount : _legacyMaxCrateCelebrationCount;
        public bool IsPadSlideAnimating => _padSlideTimer > 0f;
        public int PadSlideTriggerCount { get; private set; }
        public Vector3 CurrentVisualSlideOffsetWorld => transform.TransformDirection(new Vector3(_padSlideVisualOffsetXZ.x, 0f, _padSlideVisualOffsetXZ.z));

        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int IsCarryingHash = Animator.StringToHash("IsCarrying");
        private static readonly int IsCartModeHash = Animator.StringToHash("IsCartMode");
        private static readonly int PickupHash = Animator.StringToHash("Pickup");

        private readonly List<Transform> _carriedStack = new List<Transform>();
        private readonly List<int> _carriedStackItemIds = new List<int>();
        private readonly List<float> _cratePopTimers = new List<float>();

        private bool _pointerDownLastFrame;
        private bool _hasSimulatedInput;
        private Vector2 _simulatedInput;
        private float _animTimer;
        private float _runBobPhase;
        private float _currentBobY;
        private float _swayPhase;
        private Vector3 _visualBaseLocalPos;
        private Quaternion _visualBaseLocalRot = Quaternion.identity;

        // 3.1 Footstep & Dust state
        private Vector3 _prevFramePos;
        private Vector3 _prevHorizVel;
        private float _footstepDistanceAccum;
        private bool _leftFootNext = true;

        // 3.2B Motion visual lean & brake feedback state
        private bool _wasMovingLastFrame;
        private float _continuousMoveTime;
        private Vector3 _lastMoveDir = Vector3.forward;
        private float _startLeanTimer;
        private float _brakeTimer;
        private float _currentLeanPitch;
        private float _currentLeanRoll;
        private float _targetTurnRateDegPerSec;

        // P2 Visual-only WorkPad slide entry state (never alters root position or IK sockets)
        private float _padSlideTimer;
        private float _padSlideDuration = 0.18f;
        private Vector3 _padSlideLocalDir = Vector3.forward;
        private Vector3 _padSlideVisualOffsetXZ = Vector3.zero;
        private float _padSlideLeanDeg;

        // 3.2C Stage C Departure Boost state (off by default unless config.enableCompletionDepartureBoost == true)
        private bool _boostReserved;
        private WorkPad _boostSourcePad;
        private float _boostReserveTimer;
        private bool _wasMovingWhenBoostReserved;
        private float _boostActiveTimer;
        private float _boostTrailCooldown;

        // 3.3 + P1 Unified Crate Stack Feedback & Damped Spring Inertia state
        private int _prevCrateCount;
        private bool _maxCrateCelebratedThisCycle;
        private float _maxCratePulseTimer;
        private int _legacyMaxCrateCelebrationCount;
        private float _crateTurnTiltDeg;
        private float _currentTopCrateTiltDeg;
        private float _currentTopCratePitchDeg;
        private float _currentTopCrateHorizOffset;
        private Vector2 _stackSpringPos; // normalized X (right), Y -> local Z (forward)
        private Vector2 _stackSpringVel;

        private int _cartUpperBodyLayerIndex = -1;
        private Renderer _originalBodyRenderer;
        private bool _subscribedGameManager;

        private void Awake()
        {
            if (visualRoot != null)
            {
                _visualBaseLocalPos = visualRoot.localPosition;
                _visualBaseLocalRot = visualRoot.localRotation;
            }

            if (animator != null)
            {
                animator.applyRootMotion = false;
                _cartUpperBodyLayerIndex = animator.GetLayerIndex(BlacksmithCarryHandIK.CartUpperBodyLayerName);
            }

            _originalBodyRenderer = FindOriginalBodyRenderer();
            _prevFramePos = transform.position;
        }

        private Renderer FindOriginalBodyRenderer()
        {
            Transform searchRoot = visualRoot != null ? visualRoot : transform;
            var skinned = searchRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skinned.Length; i++)
            {
                if (skinned[i] != null && (activeCart == null || !skinned[i].transform.IsChildOf(activeCart.transform)))
                    return skinned[i];
            }
            return null;
        }

        private void OnEnable()
        {
            WorkPad.OnAnyPadEntered += HandleAnyWorkPadEntered;
            TryBindGameManager();
        }

        private void OnDisable()
        {
            WorkPad.OnAnyPadEntered -= HandleAnyWorkPadEntered;
            UnbindGameManager();
        }

        private void Start()
        {
            if (activeCart == null)
                activeCart = FindAnyObjectByType<BlacksmithCartController>();
            TryBindGameManager();
            _prevFramePos = transform.position;
        }

        private void TryBindGameManager()
        {
            var gm = GameManager.Instance;
            if (gm == null || _subscribedGameManager)
                return;

            gm.OnResetForTesting += HandleResetForTesting;
            _subscribedGameManager = true;
        }

        private void UnbindGameManager()
        {
            var gm = GameManager.Instance;
            if (gm == null || !_subscribedGameManager)
                return;

            gm.OnResetForTesting -= HandleResetForTesting;
            _subscribedGameManager = false;
        }

        private void HandleResetForTesting()
        {
            ClearDepartureBoost(clearReservation: true);
            CancelPadSlideImmediately();
            ResetStackSpring();
            _footstepDistanceAccum = 0f;
            _wasMovingLastFrame = false;
            _continuousMoveTime = 0f;
            _startLeanTimer = 0f;
            _brakeTimer = 0f;
            _currentLeanPitch = 0f;
            _currentLeanRoll = 0f;
            _targetTurnRateDegPerSec = 0f;
            _crateTurnTiltDeg = 0f;
            _currentTopCrateTiltDeg = 0f;
            _currentTopCratePitchDeg = 0f;
            _currentTopCrateHorizOffset = 0f;
            _prevCrateCount = 0;
            _maxCrateCelebratedThisCycle = false;
            _maxCratePulseTimer = 0f;
            _legacyMaxCrateCelebrationCount = 0;
            PadSlideTriggerCount = 0;
            CurrentRealSpeed = 0f;
            CurrentHorizontalVelocity = Vector3.zero;
            _prevHorizVel = Vector3.zero;
            CurrentSpeedMultiplier = 1f;
            _prevFramePos = transform.position;

            if (visualRoot != null)
            {
                visualRoot.localPosition = _visualBaseLocalPos;
                visualRoot.localRotation = _visualBaseLocalRot;
            }
        }

        private void HandleAnyWorkPadEntered(WorkPad pad, BlacksmithController occupant)
        {
            if (occupant != this)
                return;

            if (pad != _boostSourcePad)
            {
                if (_boostActiveTimer > 0f)
                    _boostActiveTimer = 0f;
                if (_boostReserved)
                {
                    _boostReserved = false;
                    _boostSourcePad = null;
                    _boostReserveTimer = 0f;
                }
            }
        }

        /// <summary>
        /// P2: Visual-only short brake/slide effect on visualRoot when running onto Mine/Forge/Shop pads.
        /// Never moves character root, collider, or IK sockets, and never delays work or locks input.
        /// </summary>
        public void TriggerPadSlideEntry(Vector3 worldEntryDir)
        {
            var gm = GameManager.Instance;
            var cfg = gm != null ? gm.Config : null;
            if (cfg == null || !cfg.enablePadSlideFeedback)
                return;
            if (gm != null && gm.IsGameplayInputBlocked)
                return;

            Vector3 flatDir = worldEntryDir;
            flatDir.y = 0f;
            if (flatDir.sqrMagnitude < 0.001f)
                flatDir = transform.forward;
            flatDir.Normalize();

            _padSlideDuration = Mathf.Clamp(cfg.padSlideDuration, 0.12f, 0.28f);
            _padSlideTimer = _padSlideDuration;
            _padSlideLocalDir = transform.InverseTransformDirection(flatDir);
            _padSlideLocalDir.y = 0f;
            if (_padSlideLocalDir.sqrMagnitude < 0.001f)
                _padSlideLocalDir = Vector3.forward;
            else
                _padSlideLocalDir.Normalize();

            PadSlideTriggerCount++;

            // Also impart a crisp forward braking jolt to the upper carried crates
            TriggerBrakeStackImpulse(flatDir, 0.85f);
        }

        /// <summary>
        /// P1: Adds a controlled braking impulse to the carried crate spring without moving layer 0 or hand handles.
        /// </summary>
        public void TriggerBrakeStackImpulse(Vector3 worldDirection, float strength = 0.75f)
        {
            var cfg = GameManager.Instance != null ? GameManager.Instance.Config : null;
            if (cfg == null || !cfg.enableEnhancedStackInertia || VisibleCarriedCrateCount <= 1)
                return;

            Vector3 localDir = transform.InverseTransformDirection(worldDirection);
            Vector2 impulse = new Vector2(localDir.x, localDir.z);
            if (impulse.sqrMagnitude > 0.001f)
            {
                impulse.Normalize();
                _stackSpringVel += impulse * (Mathf.Clamp(strength, 0f, 1.2f) * 9.5f);
            }
        }

        public void CancelPadSlideImmediately()
        {
            _padSlideTimer = 0f;
            _padSlideVisualOffsetXZ = Vector3.zero;
            _padSlideLeanDeg = 0f;
        }

        private void ResetStackSpring()
        {
            _stackSpringPos = Vector2.zero;
            _stackSpringVel = Vector2.zero;
        }

        /// <summary>
        /// Called by MineStation / ForgeStation / ShopStation strictly on a valid work completion
        /// (real quantity delta occurred). Only reserves a 1-shot Stage C departure boost when enabled in config.
        /// </summary>
        public void ReserveDepartureBoost(WorkPad sourcePad)
        {
            var gm = GameManager.Instance;
            var cfg = gm != null ? gm.Config : null;
            if (cfg == null || !cfg.enableCompletionDepartureBoost)
                return;

            if (gm != null && gm.IsGameplayInputBlocked)
                return;

            _boostReserved = true;
            _boostSourcePad = sourcePad;
            _boostReserveTimer = Mathf.Max(0.1f, cfg.departureBoostReserveTimeout);
            _wasMovingWhenBoostReserved = MoveInput.sqrMagnitude > 0.01f;
        }

        public void ClearDepartureBoost(bool clearReservation)
        {
            _boostActiveTimer = 0f;
            _boostTrailCooldown = 0f;
            if (clearReservation)
            {
                _boostReserved = false;
                _boostSourcePad = null;
                _boostReserveTimer = 0f;
                _wasMovingWhenBoostReserved = false;
            }
            CurrentSpeedMultiplier = 1f;
        }

        public void SetWorkState(WorkAnimState state)
        {
            CurrentWorkState = state;
        }

        public void SetSimulatedMoveInput(Vector2? input)
        {
            if (input.HasValue)
            {
                _hasSimulatedInput = true;
                _simulatedInput = input.Value;
            }
            else
            {
                _hasSimulatedInput = false;
                _simulatedInput = Vector2.zero;
            }
        }

        public void TriggerPickupAnimation()
        {
            if (animator != null && animator.runtimeAnimatorController != null)
                animator.SetTrigger(PickupHash);
        }

        public Vector3 GetTopCarriedCrateWorldPos()
        {
            if (IsHandCartModeActive)
                return activeCart.GetTopCrateWorldPos();

            if (_carriedStack.Count > 0 && _carriedStack[_carriedStack.Count - 1] != null)
                return _carriedStack[_carriedStack.Count - 1].position;

            if (carryCrateSocket == null)
                return OreSpawnPoint.position;

            var cfg = GameManager.Instance != null ? GameManager.Instance.Config : null;
            float stepY = cfg != null ? cfg.carriedCrateStackStepY : 0.36f;
            int idx = Mathf.Max(0, _carriedStack.Count - 1);
            return carryCrateSocket.TransformPoint(new Vector3(0f, idx * stepY + 0.15f, 0f));
        }

        public Quaternion GetTopCarriedCrateWorldRot()
        {
            if (IsHandCartModeActive)
                return activeCart.GetTopCrateWorldRot();

            if (_carriedStack.Count > 0 && _carriedStack[_carriedStack.Count - 1] != null)
                return _carriedStack[_carriedStack.Count - 1].rotation;

            return carryCrateSocket != null ? carryCrateSocket.rotation : transform.rotation;
        }

        private void Update()
        {
            if (!_subscribedGameManager)
                TryBindGameManager();

            var gm = GameManager.Instance;
            var cfg = gm != null ? gm.Config : null;

            ReadInput();
            UpdateDepartureBoost(gm, cfg);
            Vector3 desiredMoveDir = ApplyMovement(cfg);
            UpdateMovementVisualAndAudioFeedback(gm, cfg, desiredMoveDir);
            PreventFootSinkingBelowGround();
            UpdateCarryingStackAndAnimator();
        }

        private void LateUpdate()
        {
            PreventFootSinkingBelowGround();
        }

        private void PreventFootSinkingBelowGround()
        {
            // Keep visualRoot Y strictly locked to calibrated ground base; P2 slide applies horizontal XZ offset only (<= 0.08m)
            if (visualRoot != null)
            {
                visualRoot.localPosition = new Vector3(
                    _visualBaseLocalPos.x + _padSlideVisualOffsetXZ.x,
                    _visualBaseLocalPos.y,
                    _visualBaseLocalPos.z + _padSlideVisualOffsetXZ.z);
            }
        }

        private void ReadInput()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.IsGameplayInputBlocked)
            {
                IsDragging = false;
                MoveInput = Vector2.zero;
                _pointerDownLastFrame = false;
                return;
            }

            var cfg = gm != null ? gm.Config : null;
            float maxRadius = cfg != null ? cfg.dragJoystickRadius : 110f;
            float deadZone = cfg != null ? cfg.dragDeadZone : 0.08f;

            Vector2 dragMove = Vector2.zero;
            bool pointerPressed = false;
            Vector2 pointerPos = Vector2.zero;

            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            {
                pointerPressed = true;
                pointerPos = touch.primaryTouch.position.ReadValue();
            }
            else if (Pointer.current != null && Pointer.current.press.isPressed)
            {
                pointerPressed = true;
                pointerPos = Pointer.current.position.ReadValue();
            }

            if (pointerPressed)
            {
                if (!_pointerDownLastFrame)
                {
                    if (!IsPointerOverUI())
                    {
                        IsDragging = true;
                        DragOriginScreen = pointerPos;
                        DragCurrentScreen = pointerPos;
                    }
                }
                else if (IsDragging)
                {
                    DragCurrentScreen = pointerPos;
                    Vector2 delta = DragCurrentScreen - DragOriginScreen;
                    float scaleFactor = Mathf.Max(0.5f, Screen.width / 720f);
                    float scaledRadius = Mathf.Max(20f, maxRadius * scaleFactor);
                    Vector2 norm = delta / scaledRadius;
                    if (norm.magnitude > 1f)
                        norm.Normalize();

                    if (norm.magnitude >= deadZone)
                        dragMove = norm;
                }
            }
            else
            {
                IsDragging = false;
            }

            _pointerDownLastFrame = pointerPressed;

            Vector2 keyMove = Vector2.zero;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) keyMove.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) keyMove.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) keyMove.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) keyMove.x -= 1f;
                if (keyMove.sqrMagnitude > 1f) keyMove.Normalize();
            }

            MoveInput = _hasSimulatedInput
                ? _simulatedInput
                : (dragMove.sqrMagnitude > 0.0001f ? dragMove : keyMove);
        }

        private bool IsPointerOverUI()
        {
            if (EventSystem.current == null)
                return false;

            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                int touchId = Touchscreen.current.primaryTouch.touchId.ReadValue();
                return EventSystem.current.IsPointerOverGameObject(touchId);
            }

            return EventSystem.current.IsPointerOverGameObject();
        }

        private void UpdateDepartureBoost(GameManager gm, PrototypeConfig cfg)
        {
            if (cfg == null || !cfg.enableCompletionDepartureBoost)
            {
                if (_boostReserved || _boostActiveTimer > 0f)
                    ClearDepartureBoost(clearReservation: true);
                CurrentSpeedMultiplier = 1f;
                return;
            }

            if (gm != null && gm.IsGameplayInputBlocked)
            {
                ClearDepartureBoost(clearReservation: true);
                return;
            }

            float dt = Time.deltaTime;
            bool hasMoveInput = MoveInput.sqrMagnitude > 0.01f;

            if (_boostReserved)
            {
                _boostReserveTimer -= dt;
                if (_boostReserveTimer <= 0f)
                {
                    _boostReserved = false;
                    _boostSourcePad = null;
                    _boostReserveTimer = 0f;
                }
                else if (hasMoveInput)
                {
                    bool exitedSourcePad = _boostSourcePad == null || !_boostSourcePad.IsOccupied;
                    if (!_wasMovingWhenBoostReserved || exitedSourcePad)
                    {
                        _boostReserved = false;
                        _boostReserveTimer = 0f;
                        _boostActiveTimer = Mathf.Max(0.05f, cfg.departureBoostDuration);
                        _boostTrailCooldown = 0f;
                        MovementFeedbackAudio.GetOrCreate().PlayBoostWhoosh(0.28f);
                    }
                }
            }

            if (_boostActiveTimer > 0f)
            {
                if (!hasMoveInput)
                {
                    _boostActiveTimer = 0f;
                }
                else
                {
                    _boostActiveTimer = Mathf.Max(0f, _boostActiveTimer - dt);
                    _boostTrailCooldown -= dt;
                    if (_boostTrailCooldown <= 0f)
                    {
                        _boostTrailCooldown = 0.065f;
                        MovementDustPool.GetOrCreate().EmitBoostStreak(transform.position, _lastMoveDir);
                    }
                }
            }

            CurrentSpeedMultiplier = ComputeEffectiveSpeedMultiplier(cfg);
        }

        private float ComputeEffectiveSpeedMultiplier(PrototypeConfig cfg)
        {
            if (cfg == null || !cfg.enableCompletionDepartureBoost || _boostActiveTimer <= 0f)
                return 1f;

            float peak = Mathf.Max(1f, cfg.departureBoostMultiplier);
            float fadeOut = Mathf.Clamp(cfg.departureBoostFadeOutSeconds, 0f, Mathf.Max(0.01f, cfg.departureBoostDuration));
            float departureMult = (fadeOut > 0.001f && _boostActiveTimer < fadeOut)
                ? Mathf.Lerp(1f, peak, _boostActiveTimer / fadeOut)
                : peak;

            return Mathf.Max(1f, departureMult);
        }

        private Vector3 ApplyMovement(PrototypeConfig cfg)
        {
            if (MoveInput.sqrMagnitude <= 0.0001f)
                return Vector3.zero;

            float baseSpeed = cfg != null ? cfg.moveSpeed : 5.2f;
            float speed = baseSpeed * CurrentSpeedMultiplier;
            float turnSpeed = cfg != null ? cfg.turnSpeed : 14f;
            float bounds = cfg != null ? cfg.arenaBoundsHalfExtent : 8.5f;

            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;
            if (Camera.main != null)
            {
                forward = Camera.main.transform.forward;
                forward.y = 0f;
                forward.Normalize();
                right = Camera.main.transform.right;
                right.y = 0f;
                right.Normalize();
            }

            Vector3 moveDir = (right * MoveInput.x + forward * MoveInput.y);
            if (moveDir.sqrMagnitude > 1f)
                moveDir.Normalize();

            Vector3 nextPos = transform.position + moveDir * (speed * Time.deltaTime);
            nextPos.x = Mathf.Clamp(nextPos.x, -bounds, bounds);
            nextPos.z = Mathf.Clamp(nextPos.z, -bounds, bounds);
            nextPos.y = 0f;
            transform.position = nextPos;

            if (moveDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
            }

            return moveDir;
        }

        private void UpdateMovementVisualAndAudioFeedback(GameManager gm, PrototypeConfig cfg, Vector3 moveDir)
        {
            float dt = Time.deltaTime;
            bool blockedOrPaused = (gm != null && gm.IsGameplayInputBlocked) || Time.timeScale <= 0.001f || dt <= 0.00001f;

            Vector3 curPos = transform.position;
            Vector3 delta = curPos - _prevFramePos;
            delta.y = 0f;
            _prevFramePos = curPos;

            float horizDist = blockedOrPaused ? 0f : delta.magnitude;
            // Filter out single-frame test teleports (> 2.5m jump in one frame) from real speed & inertia impulses
            bool isTeleportJump = horizDist > 2.5f;
            Vector3 horizVel = (!blockedOrPaused && !isTeleportJump && dt > 0.00001f) ? (delta / dt) : Vector3.zero;
            CurrentHorizontalVelocity = horizVel;
            CurrentRealSpeed = horizVel.magnitude;

            bool hasInput = !blockedOrPaused && MoveInput.sqrMagnitude > 0.01f;
            float minRealSpeed = cfg != null ? Mathf.Max(0.05f, cfg.footstepMinRealSpeed) : 0.20f;
            bool isActuallyMoving = hasInput && CurrentRealSpeed >= minRealSpeed;

            if (blockedOrPaused)
            {
                CancelPadSlideImmediately();
                ResetStackSpring();
                _prevHorizVel = Vector3.zero;
                _footstepDistanceAccum = 0f;
                _wasMovingLastFrame = false;
                _continuousMoveTime = 0f;
                _startLeanTimer = 0f;
                _brakeTimer = 0f;
                _targetTurnRateDegPerSec = 0f;
                _currentLeanPitch = 0f;
                _currentLeanRoll = 0f;
                if (visualRoot != null)
                {
                    visualRoot.localPosition = _visualBaseLocalPos;
                    visualRoot.localRotation = _visualBaseLocalRot;
                }
                return;
            }

            // P1: Feed clamped horizontal acceleration into damped stack spring (frame-rate independent)
            int activeCrateCount = gm != null && gm.Inventory != null ? gm.Inventory.GetTotalCrateCount() : 0;
            if (cfg != null && cfg.enableEnhancedStackInertia && activeCrateCount > 1)
            {
                UpdateStackInertiaSpring(cfg, horizVel, dt, isTeleportJump);
            }
            else
            {
                ResetStackSpring();
            }
            _prevHorizVel = horizVel;

            GroundSurfaceType surface = MovementDustPool.SampleGroundSurface(curPos, cfg);

            // 1) 3.1 Distance-based Footstep Dust & Dry Procedural Audio
            bool dustAudioOn = cfg == null || cfg.enableFootstepDustAndAudio;
            if (dustAudioOn && isActuallyMoving)
            {
                float stepDist = cfg != null ? Mathf.Max(0.25f, cfg.footstepDistanceInterval) : 1.0f;
                _footstepDistanceAccum += horizDist;

                int safetySteps = 0;
                while (_footstepDistanceAccum >= stepDist && safetySteps < 2)
                {
                    _footstepDistanceAccum -= stepDist;
                    safetySteps++;

                    float sideOffset = _leftFootNext ? -0.17f : 0.17f;
                    _leftFootNext = !_leftFootNext;
                    Vector3 footPos = curPos + transform.right * sideOffset - transform.forward * 0.12f + Vector3.up * 0.04f;

                    int minPuffs = cfg != null ? cfg.footstepDustMinCount : 2;
                    int maxPuffs = cfg != null ? cfg.footstepDustMaxCount : 4;
                    float minLife = cfg != null ? cfg.footstepDustLifetimeMin : 0.25f;
                    float maxLife = cfg != null ? cfg.footstepDustLifetimeMax : 0.45f;
                    MovementDustPool.GetOrCreate().EmitFootstepDust(footPos, delta, surface, minPuffs, maxPuffs, minLife, maxLife);

                    float vol = cfg != null ? cfg.footstepAudioVolume : 0.34f;
                    float pMin = cfg != null ? cfg.footstepPitchMin : 0.95f;
                    float pMax = cfg != null ? cfg.footstepPitchMax : 1.05f;
                    MovementFeedbackAudio.GetOrCreate().PlayFootstep(surface, vol, pMin, pMax);
                }
            }
            else if (!hasInput)
            {
                _footstepDistanceAccum = 0f;
            }

            // 2) P2 Visual Pad Slide Entry update (cancels immediately on new directional departure input)
            UpdatePadSlideVisual(cfg, hasInput, moveDir, dt);

            // 3) 3.2B Visual Start Lean, Turn Banking & Short Brake Feedback
            bool tiltOn = cfg == null || cfg.enableMotionTiltFeedback;
            float recoverySec = cfg != null ? Mathf.Clamp(cfg.leanRecoverySeconds, 0.08f, 0.30f) : 0.16f;
            float brakeDur = cfg != null ? Mathf.Clamp(cfg.brakeFeedbackDuration, 0.06f, 0.25f) : 0.12f;
            float maxFwdLean = cfg != null ? Mathf.Clamp(cfg.startForwardLeanMaxDegrees, 0f, 6f) : 4.0f;
            float maxBank = cfg != null ? Mathf.Clamp(cfg.turnBankMaxDegrees, 0f, 7f) : 5.0f;

            if (hasInput && moveDir.sqrMagnitude > 0.001f)
            {
                Vector3 normDir = moveDir.normalized;
                if (!_wasMovingLastFrame)
                {
                    _startLeanTimer = recoverySec;
                    _brakeTimer = 0f;
                    _continuousMoveTime = 0f;
                    if (dustAudioOn)
                    {
                        MovementDustPool.GetOrCreate().EmitFootstepDust(
                            curPos - normDir * 0.15f + Vector3.up * 0.04f,
                            normDir, surface, 2, 3, 0.24f, 0.36f);
                    }
                }
                else
                {
                    float signedAngle = Vector3.SignedAngle(_lastMoveDir, normDir, Vector3.up);
                    _targetTurnRateDegPerSec = Mathf.Clamp(signedAngle / Mathf.Max(0.005f, dt), -540f, 540f);
                }

                _continuousMoveTime += dt;
                _lastMoveDir = normDir;
            }
            else
            {
                if (_wasMovingLastFrame && _continuousMoveTime >= 0.14f)
                {
                    _brakeTimer = brakeDur;
                    if (dustAudioOn)
                        MovementDustPool.GetOrCreate().EmitBrakeDust(curPos, _lastMoveDir, surface);
                }

                _continuousMoveTime = 0f;
                _targetTurnRateDegPerSec = Mathf.Lerp(_targetTurnRateDegPerSec, 0f, 1f - Mathf.Exp(-dt * 18f));
            }

            _wasMovingLastFrame = hasInput;

            if (_startLeanTimer > 0f)
                _startLeanTimer = Mathf.Max(0f, _startLeanTimer - dt);
            if (_brakeTimer > 0f)
                _brakeTimer = Mathf.Max(0f, _brakeTimer - dt);

            float targetPitch = 0f;
            float targetRoll = 0f;

            if (tiltOn)
            {
                if (hasInput)
                {
                    float startBurst01 = recoverySec > 0.001f ? (_startLeanTimer / recoverySec) : 0f;
                    float boostBonus = _boostActiveTimer > 0f ? 1.0f : 0f;
                    targetPitch = Mathf.Clamp(1.4f + startBurst01 * (maxFwdLean - 1.4f) + boostBonus, 0f, maxFwdLean);

                    float bankNorm = Mathf.Clamp(_targetTurnRateDegPerSec / 260f, -1f, 1f);
                    targetRoll = bankNorm * maxBank;
                }
                else if (_brakeTimer > 0f)
                {
                    float brake01 = brakeDur > 0.001f ? (_brakeTimer / brakeDur) : 0f;
                    targetPitch = -Mathf.Sin(brake01 * Mathf.PI) * Mathf.Min(2.4f, maxFwdLean * 0.6f);
                    targetRoll = 0f;
                }
            }

            // Combine P2 pad-slide brake lean cleanly (never stacks past 8 deg)
            if (_padSlideTimer > 0f)
                targetPitch = Mathf.Clamp(targetPitch + _padSlideLeanDeg, -8.5f, 8.5f);

            float dampRate = 3.2f / Mathf.Max(0.05f, recoverySec);
            float dampT = 1f - Mathf.Exp(-dampRate * dt);
            _currentLeanPitch = Mathf.Lerp(_currentLeanPitch, targetPitch, dampT);
            _currentLeanRoll = Mathf.Lerp(_currentLeanRoll, targetRoll, dampT);

            if (!hasInput && _brakeTimer <= 0f && _padSlideTimer <= 0f)
            {
                if (Mathf.Abs(_currentLeanPitch) < 0.02f) _currentLeanPitch = 0f;
                if (Mathf.Abs(_currentLeanRoll) < 0.02f) _currentLeanRoll = 0f;
            }

            if (visualRoot != null)
            {
                bool applyRot = tiltOn || _padSlideTimer > 0f;
                visualRoot.localRotation = applyRot
                    ? _visualBaseLocalRot * Quaternion.Euler(_currentLeanPitch, 0f, _currentLeanRoll)
                    : _visualBaseLocalRot;
            }
        }

        private void UpdatePadSlideVisual(PrototypeConfig cfg, bool hasInput, Vector3 moveDir, float dt)
        {
            if (_padSlideTimer <= 0f)
            {
                _padSlideVisualOffsetXZ = Vector3.Lerp(_padSlideVisualOffsetXZ, Vector3.zero, 1f - Mathf.Exp(-dt * 26f));
                if (_padSlideVisualOffsetXZ.sqrMagnitude < 0.00001f)
                    _padSlideVisualOffsetXZ = Vector3.zero;
                _padSlideLeanDeg = 0f;
                return;
            }

            // Immediately abort visual slide if player actively steers away from the entry direction
            if (hasInput && moveDir.sqrMagnitude > 0.01f)
            {
                Vector3 worldSlideDir = transform.TransformDirection(_padSlideLocalDir);
                if (Vector3.Dot(moveDir.normalized, worldSlideDir.normalized) < 0.35f)
                {
                    CancelPadSlideImmediately();
                    return;
                }
            }

            _padSlideTimer = Mathf.Max(0f, _padSlideTimer - dt);
            float u = 1f - (_padSlideTimer / Mathf.Max(0.01f, _padSlideDuration));
            // Quick crisp forward skid peaking early (u ~ 0.30) then smoothly easing back to 0
            float envelope = Mathf.Sin(Mathf.Pow(u, 0.72f) * Mathf.PI);

            float maxOffset = cfg != null ? Mathf.Clamp(cfg.padSlideMaxVisualOffset, 0f, 0.12f) : 0.08f;
            float maxLean = cfg != null ? Mathf.Clamp(cfg.padSlideMaxLeanDegrees, 0f, 10f) : 8.0f;

            _padSlideVisualOffsetXZ = _padSlideLocalDir * (envelope * maxOffset);
            _padSlideLeanDeg = -envelope * maxLean;

            if (_padSlideTimer <= 0f)
            {
                _padSlideVisualOffsetXZ = Vector3.zero;
                _padSlideLeanDeg = 0f;
            }
        }

        private void UpdateStackInertiaSpring(PrototypeConfig cfg, Vector3 curHorizVel, float dt, bool isTeleportJump)
        {
            if (isTeleportJump)
            {
                _prevHorizVel = Vector3.zero;
                return;
            }

            float clampedDt = Mathf.Min(dt, 0.05f);
            Vector3 worldAccel = (curHorizVel - _prevHorizVel) / Mathf.Max(0.004f, clampedDt);
            worldAccel.y = 0f;
            const float maxAccel = 36f;
            if (worldAccel.magnitude > maxAccel)
                worldAccel = worldAccel.normalized * maxAccel;

            // Convert world acceleration to character local space:
            // accelerating forward (+Z) lags upper stack backward (-Z); stopping (-Z accel) whips top forward (+Z);
            // turning right (+X centripetal accel) swings top outward (-X)!
            Vector3 localAccel = transform.InverseTransformDirection(worldAccel);
            Vector2 targetForce = new Vector2(-localAccel.x, -localAccel.z) / 14f;

            // Subtle steady trailing drag while running so top visually trails behind motion
            Vector3 localVel = transform.InverseTransformDirection(curHorizVel);
            Vector2 steadyLag = new Vector2(-localVel.x, -localVel.z) * 0.045f;

            float omega = Mathf.Clamp(cfg.stackInertiaSpringFrequency, 6f, 20f);
            float zeta = Mathf.Clamp(cfg.stackInertiaSpringDamping, 0.4f, 1.2f);
            float k = omega * omega;
            float c = 2f * zeta * omega;

            // Frame-rate independent sub-stepping (identical feel at 30fps and 60fps!)
            const float maxStep = 1f / 60f;
            float remaining = clampedDt;
            while (remaining > 0.0001f)
            {
                float step = Mathf.Min(remaining, maxStep);
                remaining -= step;

                Vector2 disp = _stackSpringPos - steadyLag;
                Vector2 springAccel = -k * disp - c * _stackSpringVel + targetForce * (omega * 1.45f);
                _stackSpringVel += springAccel * step;
                _stackSpringPos += _stackSpringVel * step;

                if (_stackSpringPos.magnitude > 1.0f)
                {
                    _stackSpringPos = _stackSpringPos.normalized;
                    _stackSpringVel *= 0.65f;
                }
            }

            if (curHorizVel.sqrMagnitude < 0.01f && _stackSpringPos.magnitude < 0.005f && _stackSpringVel.magnitude < 0.02f)
            {
                _stackSpringPos = Vector2.zero;
                _stackSpringVel = Vector2.zero;
            }
        }

        private void UpdateCarryingStackAndAnimator()
        {
            bool isMoving = MoveInput.sqrMagnitude > 0.01f;
            var gm = GameManager.Instance;
            int totalCrates = gm != null && gm.Inventory != null ? gm.Inventory.GetTotalCrateCount() : 0;
            bool hasCrates = totalCrates > 0;
            IsCarryingCrates = hasCrates;

            if (IsHandCartModeActive)
            {
                // In Hand Cart mode, clear any legacy chest-front crates and sync the trailing cart + cargo zones
                if (_carriedStack.Count > 0)
                {
                    for (int i = _carriedStack.Count - 1; i >= 0; i--)
                        if (_carriedStack[i] != null) Destroy(_carriedStack[i].gameObject);
                    _carriedStack.Clear();
                    _carriedStackItemIds.Clear();
                    _cratePopTimers.Clear();
                }

                activeCart.SyncCartTransformAndCargo(_stackSpringPos, _targetTurnRateDegPerSec, isMoving);

                if (animator != null && animator.runtimeAnimatorController != null)
                {
                    animator.applyRootMotion = false;
                    animator.SetBool(IsCartModeHash, true);
                    animator.SetBool(IsMovingHash, isMoving);
                    animator.SetBool(IsCarryingHash, false);
                    // While Cart V2 is active, force legacy CartGripUpperBody layer weight to 0 so V1 upper-body lock never overlaps V2.
                    float upperWeight = IsHandCartV2Active
                        ? 0f
                        : (gm != null && gm.Config != null ? Mathf.Clamp01(gm.Config.cartUpperBodyLayerWeight) : 0f);
                    SetCartUpperBodyLayerWeight(upperWeight);
                    return;
                }
            }
            else
            {
                if (activeCart != null)
                    activeCart.SyncCartTransformAndCargo(Vector2.zero, 0f, false);

                UpdateCarriedCrateStackVisuals(gm, totalCrates, isMoving);

                if (animator != null && animator.runtimeAnimatorController != null)
                {
                    animator.applyRootMotion = false;
                    animator.SetBool(IsCartModeHash, false);
                    animator.SetBool(IsMovingHash, isMoving);
                    animator.SetBool(IsCarryingHash, hasCrates);
                    SetCartUpperBodyLayerWeight(0f);
                    return;
                }
            }

            UpdatePlaceholderAnimation(isMoving);
        }

        private void SetCartUpperBodyLayerWeight(float weight)
        {
            if (animator == null)
                return;

            if (_cartUpperBodyLayerIndex < 0)
                _cartUpperBodyLayerIndex = animator.GetLayerIndex(BlacksmithCarryHandIK.CartUpperBodyLayerName);

            if (_cartUpperBodyLayerIndex > 0 && _cartUpperBodyLayerIndex < animator.layerCount)
                animator.SetLayerWeight(_cartUpperBodyLayerIndex, Mathf.Clamp01(weight));
        }

        private void UpdateCarriedCrateStackVisuals(GameManager gm, int totalCrates, bool isMoving)
        {
            if (carryCrateSocket == null) return;

            var cfg = gm != null ? gm.Config : null;
            int maxStack = cfg != null && cfg.carriedCrateMaxVisualStack > 0 ? cfg.carriedCrateMaxVisualStack : 10;
            float crateScale = cfg != null ? Mathf.Max(0.1f, cfg.carriedCrateScale) : 0.68f;
            float stepY = cfg != null ? Mathf.Max(0.1f, cfg.carriedCrateStackStepY) : 0.40f;
            float bobAmp = cfg != null ? Mathf.Max(0f, cfg.carriedCrateRunBobAmplitude) : 0.035f;
            float bobSpeed = cfg != null ? Mathf.Max(1f, cfg.carriedCrateRunBobSpeed) : 12f;

            bool stageBStackOn = cfg == null || cfg.enableCrateStackFeedback;
            bool enhancedInertiaOn = cfg != null && cfg.enableEnhancedStackInertia;

            float maxUpperBounce = enhancedInertiaOn
                ? Mathf.Clamp(cfg.stackInertiaMaxVerticalBounce, 0f, 0.05f)
                : (cfg != null ? Mathf.Clamp(cfg.crateStackBounceMaxAmplitude, 0f, 0.045f) : 0.035f);
            float maxUpperTilt = cfg != null ? Mathf.Clamp(cfg.crateStackTurnTiltMaxDegrees, 0f, 6f) : 4.0f;
            float settleSec = cfg != null ? Mathf.Clamp(cfg.crateStackSettleSeconds, 0.08f, 0.25f) : 0.18f;

            // Keep socket attached at fixed chest-front anchor under root, fixed yaw, small vertical-only bob when running
            Vector3 baseOffset = cfg != null ? cfg.carriedCrateLocalOffset : new Vector3(0f, 0.78f, 0.42f);
            if (isMoving && totalCrates > 0)
            {
                _runBobPhase += Time.deltaTime * bobSpeed;
                float targetBob = Mathf.Abs(Mathf.Sin(_runBobPhase)) * bobAmp;
                _currentBobY = Mathf.Lerp(_currentBobY, targetBob, 18f * Time.deltaTime);
            }
            else
            {
                _currentBobY = Mathf.Lerp(_currentBobY, 0f, (4.5f / settleSec) * Time.deltaTime);
            }

            carryCrateSocket.localPosition = baseOffset + new Vector3(0f, _currentBobY, 0f);
            carryCrateSocket.localRotation = Quaternion.identity;

            // Keep both bottom-side hand handle points & palm-up rotations synced with tunable config
            if (cfg != null)
            {
                if (leftHandHandle != null)
                {
                    leftHandHandle.localPosition = cfg.leftHandHandleLocalOffset;
                    leftHandHandle.localRotation = Quaternion.Euler(cfg.leftHandHandleLocalEuler);
                }
                if (rightHandHandle != null)
                {
                    rightHandHandle.localPosition = cfg.rightHandHandleLocalOffset;
                    rightHandHandle.localRotation = Quaternion.Euler(cfg.rightHandHandleLocalEuler);
                }
            }

            int desiredCount = Mathf.Clamp(totalCrates, 0, maxStack);
            var crateOrder = gm != null && gm.Inventory != null ? gm.Inventory.CarriedCrateOrder : null;

            while (_carriedStack.Count > desiredCount)
            {
                int last = _carriedStack.Count - 1;
                if (_carriedStack[last] != null)
                    Destroy(_carriedStack[last].gameObject);
                _carriedStack.RemoveAt(last);
                _carriedStackItemIds.RemoveAt(last);
                _cratePopTimers.RemoveAt(last);
            }

            for (int i = 0; i < _carriedStack.Count; i++)
            {
                int desiredItemIdx = (crateOrder != null && i < crateOrder.Count) ? crateOrder[i] : ItemIds.IronCrate;
                if (_carriedStackItemIds[i] != desiredItemIdx)
                {
                    if (_carriedStack[i] != null)
                        Destroy(_carriedStack[i].gameObject);

                    var replacement = SpawnCarriedCrateVisual(gm, desiredItemIdx, i, stepY, crateScale, startFullScale: true);
                    _carriedStack[i] = replacement;
                    _carriedStackItemIds[i] = desiredItemIdx;
                    _cratePopTimers[i] = 1f;
                }
            }

            while (_carriedStack.Count < desiredCount)
            {
                int layerIndex = _carriedStack.Count;
                int desiredItemIdx = (crateOrder != null && layerIndex < crateOrder.Count) ? crateOrder[layerIndex] : ItemIds.IronCrate;
                var spawned = SpawnCarriedCrateVisual(gm, desiredItemIdx, layerIndex, stepY, crateScale, startFullScale: false);

                _carriedStack.Add(spawned);
                _carriedStackItemIds.Add(desiredItemIdx);
                _cratePopTimers.Add(0f);
            }

            if (desiredCount <= 1)
                ResetStackSpring();

            // 3.3 Edge-triggered 10/10 Full Stack celebration (fires ONCE only on <=9 -> 10 transition)
            if (totalCrates < maxStack)
            {
                _maxCrateCelebratedThisCycle = false;
            }
            else if (stageBStackOn && _prevCrateCount < maxStack && !_maxCrateCelebratedThisCycle)
            {
                _maxCrateCelebratedThisCycle = true;
                _maxCratePulseTimer = 0.28f;
                _legacyMaxCrateCelebrationCount++;

                MovementDustPool.GetOrCreate().EmitMaxCrateSparkle(GetTopCarriedCrateWorldPos());
                float chimeVol = cfg != null ? cfg.maxCrateChimeVolume : 0.44f;
                MovementFeedbackAudio.GetOrCreate().PlayMaxCrateChime(chimeVol);
            }
            _prevCrateCount = totalCrates;

            if (_maxCratePulseTimer > 0f)
                _maxCratePulseTimer = Mathf.Max(0f, _maxCratePulseTimer - Time.deltaTime);

            // Unified single calculation path for crate stack motion (Stage B OR Phase 2 P1 Enhanced Inertia — never double-applied!)
            if (isMoving)
                _swayPhase += Time.deltaTime * 11f;

            float dt = Time.deltaTime;
            float settleRate = 4.2f / Mathf.Max(0.06f, settleSec);

            // Stage B baseline turn tilt (used only when P1 enhanced inertia is OFF)
            float targetTurnTilt = (!enhancedInertiaOn && stageBStackOn && isMoving && desiredCount >= 7)
                ? Mathf.Clamp(_targetTurnRateDegPerSec / 240f, -1f, 1f) * maxUpperTilt
                : 0f;
            _crateTurnTiltDeg = Mathf.Lerp(_crateTurnTiltDeg, targetTurnTilt, 1f - Mathf.Exp(-settleRate * dt));
            if (!isMoving && Mathf.Abs(_crateTurnTiltDeg) < 0.02f)
                _crateTurnTiltDeg = 0f;

            float stageBBounceTier = 0f;
            float stageBTiltTier = 0f;
            if (stageBStackOn && desiredCount >= 2)
            {
                if (desiredCount <= 3) { stageBBounceTier = 0.18f; stageBTiltTier = 0f; }
                else if (desiredCount <= 6) { stageBBounceTier = 0.72f; stageBTiltTier = 0.15f; }
                else { stageBBounceTier = 1.0f; stageBTiltTier = 1.0f; }
            }

            float p1TierScale = 0f;
            if (enhancedInertiaOn && desiredCount >= 2)
            {
                if (desiredCount <= 3) p1TierScale = cfg.stackInertiaTier1To3Scale;
                else if (desiredCount <= 6) p1TierScale = cfg.stackInertiaTier4To6Scale;
                else if (desiredCount <= 9) p1TierScale = cfg.stackInertiaTier7To9Scale;
                else p1TierScale = cfg.stackInertiaTier10Scale;
            }

            _currentTopCrateTiltDeg = 0f;
            _currentTopCratePitchDeg = 0f;
            _currentTopCrateHorizOffset = 0f;

            for (int i = 0; i < _carriedStack.Count; i++)
            {
                var tr = _carriedStack[i];
                if (tr == null) continue;

                float popT = Mathf.Clamp01(_cratePopTimers[i] + dt * 6.8f);
                _cratePopTimers[i] = popT;

                float punch = popT < 1f ? (1f + Mathf.Sin(popT * Mathf.PI) * 0.24f) : 1f;
                float popHopY = popT < 1f ? Mathf.Sin(popT * Mathf.PI) * 0.09f : 0f;
                float maxPulse = (i == _carriedStack.Count - 1 && _maxCratePulseTimer > 0f)
                    ? (1f + Mathf.Sin((_maxCratePulseTimer / 0.28f) * Mathf.PI) * 0.14f)
                    : 1f;

                tr.localScale = Vector3.one * (crateScale * Mathf.Lerp(0.35f, 1f, popT) * punch * maxPulse);

                if (i == 0)
                {
                    // Bottom crate stays strictly locked at socket origin so Left/Right hand IK never detaches
                    tr.localPosition = Vector3.zero;
                    tr.localRotation = Quaternion.identity;
                    continue;
                }

                float u = (float)i / Mathf.Max(1, desiredCount - 1);

                if (enhancedInertiaOn)
                {
                    // P1 Curvature w = u^2: bottom rigid, upper crates trail/whip smoothly within top cap (<= 0.12m, <= 9 deg)
                    float w = u * u;
                    float maxDisp = Mathf.Clamp(cfg.stackInertiaMaxDisplacement, 0f, 0.20f) * p1TierScale;
                    float maxTilt = Mathf.Clamp(cfg.stackInertiaMaxTiltDegrees, 0f, 14f) * p1TierScale;

                    float offX = _stackSpringPos.x * maxDisp * w;
                    float offZ = _stackSpringPos.y * maxDisp * w;
                    float elasticY = isMoving ? Mathf.Sin(_swayPhase - i * 0.45f) * maxUpperBounce * p1TierScale * w : 0f;

                    float pitchX = _stackSpringPos.y * maxTilt * w;
                    float rollZ = -_stackSpringPos.x * maxTilt * w;

                    tr.localPosition = new Vector3(offX, i * stepY + elasticY + popHopY, offZ);
                    tr.localRotation = Quaternion.Euler(pitchX, 0f, rollZ);

                    if (i == _carriedStack.Count - 1)
                    {
                        _currentTopCrateTiltDeg = rollZ;
                        _currentTopCratePitchDeg = pitchX;
                        _currentTopCrateHorizOffset = Mathf.Sqrt(offX * offX + offZ * offZ);
                    }
                }
                else
                {
                    float elasticY = (stageBStackOn && isMoving)
                        ? Mathf.Sin(_swayPhase - i * 0.42f) * maxUpperBounce * u * stageBBounceTier
                        : 0f;

                    float layerTiltZ = stageBStackOn ? (_crateTurnTiltDeg * u * stageBTiltTier) : 0f;
                    float swayX = stageBStackOn && isMoving
                        ? (-Mathf.Sin(layerTiltZ * Mathf.Deg2Rad) * (i * stepY * 0.22f) + Mathf.Sin(_swayPhase * 0.85f) * 0.012f * u * stageBBounceTier)
                        : 0f;

                    Vector3 targetPos = new Vector3(swayX, i * stepY + elasticY + popHopY, 0f);
                    tr.localPosition = Vector3.Lerp(tr.localPosition, targetPos, 1f - Mathf.Exp(-settleRate * dt));
                    tr.localRotation = Quaternion.Slerp(tr.localRotation, Quaternion.Euler(0f, 0f, layerTiltZ), 1f - Mathf.Exp(-settleRate * dt));

                    if (i == _carriedStack.Count - 1)
                    {
                        _currentTopCrateTiltDeg = layerTiltZ;
                        _currentTopCratePitchDeg = 0f;
                        _currentTopCrateHorizOffset = Mathf.Abs(tr.localPosition.x);
                    }
                }
            }
        }

        private Transform SpawnCarriedCrateVisual(GameManager gm, int crateItemIdx, int layerIndex, float stepY, float crateScale, bool startFullScale)
        {
            GameObject prefab = gm != null ? gm.GetItemVisualPrefab(crateItemIdx) : null;
            if (prefab == null)
                prefab = ironCratePrefab;

            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, carryCrateSocket);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.SetParent(carryCrateSocket, false);
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }

            go.name = $"CarriedCrate_{layerIndex + 1}_{crateItemIdx}";
            go.transform.localPosition = new Vector3(0f, layerIndex * stepY, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * (startFullScale ? crateScale : crateScale * 0.25f);
            return go.transform;
        }

        private void UpdatePlaceholderAnimation(bool isMoving)
        {
            _animTimer += Time.deltaTime;

            if (visualRoot != null)
            {
                float bob = isMoving ? Mathf.Abs(Mathf.Sin(_animTimer * 12f)) * 0.12f : Mathf.Sin(_animTimer * 2.5f) * 0.02f;
                visualRoot.localPosition = _visualBaseLocalPos + new Vector3(0f, bob, 0f);
            }

            if (rightArmPivot != null)
            {
                if (!isMoving && (CurrentWorkState == WorkAnimState.Mining || CurrentWorkState == WorkAnimState.Crafting))
                {
                    float swing = Mathf.Sin(_animTimer * 18f) * 48f - 20f;
                    rightArmPivot.localRotation = Quaternion.Euler(swing, 0f, 0f);
                }
                else if (isMoving)
                {
                    float walkSwing = Mathf.Sin(_animTimer * 12f) * 20f;
                    rightArmPivot.localRotation = Quaternion.Euler(walkSwing, 0f, 0f);
                }
                else
                {
                    rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, Quaternion.identity, 10f * Time.deltaTime);
                }
            }
        }
    }
}
