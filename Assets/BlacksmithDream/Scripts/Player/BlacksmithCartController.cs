using System.Collections.Generic;
using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.Effects;
using BlacksmithDream.SideGrip;
using UnityEngine;

namespace BlacksmithDream.Player
{
    /// <summary>
    /// Independent trailing Hand Cart (구루마) controller placed behind the Blacksmith.
    /// - Preserves player root/collider/input/camera without parenting to Animator bones.
    /// - Pivots around its handle grip anchor with bounded trailer yaw (+-18 deg) so both hands
    ///   never detach from LeftHandHandle/RightHandHandle during sharp turns or abrupt stops.
    /// - Spins WheelLeft/WheelRight deterministically from distance / wheelRadius (no Rigidbody physics).
    /// - Displays real inventory Ores (5 types) and Equipment Crates (5 types) in non-overlapping zones
    ///   under CargoSocket, supporting Stage B & P1 upper-stack inertia + 10-crate celebration.
    /// - Supports Lv.1~Lv.10 CartVisual prefab swapping via levelVisualPrefabs[10].
    /// </summary>
    public class BlacksmithCartController : MonoBehaviour
    {
        [Header("Owner Reference")]
        [SerializeField] private BlacksmithController blacksmith;

        [Header("Upgradeable Visual Mount (Lv.1 ~ Lv.10)")]
        [SerializeField] private Transform visualMount;
        [SerializeField] private GameObject[] levelVisualPrefabs = new GameObject[10];
        [SerializeField] private int currentVisualLevel = 1;

        [Header("Active Visual Contract Anchors (Auto-Bound)")]
        [SerializeField] private Transform wheelLeft;
        [SerializeField] private Transform wheelRight;
        [SerializeField] private Transform leftHandHandle;
        [SerializeField] private Transform rightHandHandle;
        [SerializeField] private Transform cargoSocket;
        [SerializeField] private Transform oreGainFxAnchor;
        [SerializeField] private Vector3 wheelSpinLocalAxis = Vector3.right;
        [SerializeField] private float measuredWheelRadius = 0.34f;
        [SerializeField] private Vector3 handleMidpointLocalXZ = new Vector3(0f, 0f, 0.98f);
        [SerializeField] private float bakedTargetLength = 2.15f;
        [SerializeField] private float bakedWidthMultiplier = 1.56f;

        [Header("Fallback Prefabs")]
        [SerializeField] private GameObject fallbackOrePrefab;
        [SerializeField] private GameObject fallbackCratePrefab;

        public Transform VisualMount => visualMount;
        public GameObject[] LevelVisualPrefabs => levelVisualPrefabs;
        public int CurrentVisualLevel => currentVisualLevel;
        public Transform WheelLeft => wheelLeft;
        public Transform WheelRight => wheelRight;
        public Transform LeftHandHandle => leftHandHandle;
        public Transform RightHandHandle => rightHandHandle;
        public Transform CargoSocket => cargoSocket;
        public Transform OreZoneTransform => _oreZoneRoot != null ? _oreZoneRoot : cargoSocket;
        public Transform CrateZoneTransform => _crateZoneRoot != null ? _crateZoneRoot : cargoSocket;
        public Transform OreGainFxAnchor => EnsureOreGainFxAnchor();

        // Public read-only inspectors for PlayMode verification
        public bool IsCartActive => gameObject.activeInHierarchy && visualMount != null && visualMount.gameObject.activeSelf;
        public CartV2DistanceDriver ActiveV2Driver => _v2Driver;
        public bool IsV2VisualActive => _v2Driver != null && _v2Driver.isActiveAndEnabled && IsCartActive;
        public int VisibleCrateCount => _crateVisuals.Count;
        public int VisibleOreCount => _oreVisuals.Count;
        public float AccumulatedWheelDegrees => _accumulatedWheelDegrees;
        public float CurrentTrailYawOffsetDegrees => _currentTrailYawOffset;
        public float CurrentTopCrateHorizOffset { get; private set; }
        public float CurrentTopCrateTiltDegrees { get; private set; }
        public float CurrentTopCratePitchDegrees { get; private set; }
        public int MaxCrateCelebrationCount { get; private set; }

        private static readonly int[] OrderedOreIds =
        {
            ItemIds.IronOre,
            ItemIds.CopperOre,
            ItemIds.SilverOre,
            ItemIds.GoldOre,
            ItemIds.MythrilOre
        };

        private Transform _oreZoneRoot;
        private Transform _crateZoneRoot;
        private CartV2DistanceDriver _v2Driver;
        private Transform _bakedModelTransform;
        private Vector3 _bakedModelLocalPos;
        private Vector3 _bakedModelLocalScale;
        private Vector3 _bakedLeftHandleLocalPos;
        private Vector3 _bakedRightHandleLocalPos;
        private Vector3 _bakedCargoLocalPos;
        private bool _bakedVisualCaptured;
        private float _appliedLength = -1f;
        private float _appliedWidthMult = -1f;

        private readonly List<Transform> _crateVisuals = new List<Transform>();
        private readonly List<int> _crateVisualItemIds = new List<int>();
        private readonly List<float> _cratePopTimers = new List<float>();

        private readonly List<Transform> _oreVisuals = new List<Transform>();
        private readonly List<int> _oreVisualItemIds = new List<int>();

        private float _cartWorldYaw;
        private float _currentTrailYawOffset;
        private Vector3 _prevCartWorldPos;
        private bool _poseInitialized;
        private float _accumulatedWheelDegrees;
        private float _swayPhase;
        private int _prevCrateCount;
        private bool _maxCrateCelebratedThisCycle;
        private float _maxCratePulseTimer;
        private bool _subscribedReset;

        private void Awake()
        {
            if (blacksmith == null)
                blacksmith = FindAnyObjectByType<BlacksmithController>();

            BindAnchorsFromActiveVisual();
            EnsureCargoZones();
        }

        private void OnEnable()
        {
            TryBindReset();
            if (_poseInitialized)
                EnsureV2Binding(IsHandCartConfigEnabled());
        }

        private void OnDisable()
        {
            if (_v2Driver != null)
                _v2Driver.Unbind();
            UnbindReset();
        }

        private void Start()
        {
            if (blacksmith == null)
                blacksmith = FindAnyObjectByType<BlacksmithController>();
            TryBindReset();
            BindAnchorsFromActiveVisual();
            EnsureCargoZones();
            SnapBehindBlacksmith();
            EnsureV2Binding(IsHandCartConfigEnabled());
        }

        private bool IsHandCartConfigEnabled()
        {
            var gm = GameManager.Instance;
            var cfg = gm != null ? gm.Config : null;
            return cfg == null || cfg.useHandCartMode;
        }

        private void EnsureV2Binding(bool cartEnabled)
        {
            if (_v2Driver == null)
                return;

            if (cartEnabled && _v2Driver.Ready && blacksmith != null)
            {
                var origBody = blacksmith.OriginalBodyRenderer;
                if (origBody != null)
                    _v2Driver.Bind(blacksmith.transform, origBody);
            }
            else if (!cartEnabled)
            {
                _v2Driver.Unbind();
            }
        }

        private void TryBindReset()
        {
            var gm = GameManager.Instance;
            if (gm == null || _subscribedReset)
                return;
            gm.OnResetForTesting += HandleResetForTesting;
            _subscribedReset = true;
        }

        private void UnbindReset()
        {
            var gm = GameManager.Instance;
            if (gm == null || !_subscribedReset)
                return;
            gm.OnResetForTesting -= HandleResetForTesting;
            _subscribedReset = false;
        }

        private void HandleResetForTesting()
        {
            _accumulatedWheelDegrees = 0f;
            _currentTrailYawOffset = 0f;
            _prevCrateCount = 0;
            _maxCrateCelebratedThisCycle = false;
            _maxCratePulseTimer = 0f;
            MaxCrateCelebrationCount = 0;
            CurrentTopCrateHorizOffset = 0f;
            CurrentTopCrateTiltDegrees = 0f;
            CurrentTopCratePitchDegrees = 0f;
            SnapBehindBlacksmith();
            if (_v2Driver != null)
                _v2Driver.ResetDistance();
            ClearAllCargoVisuals();
        }

        public void SetOwner(BlacksmithController owner)
        {
            blacksmith = owner;
            SnapBehindBlacksmith();
        }

        /// <summary>
        /// Swaps the cart visual model under visualMount for Lv.1..10 while preserving the CartRoot contract.
        /// Falls back gracefully to the highest assigned lower-level prefab when higher levels aren't authored yet.
        /// </summary>
        public bool SetVisualLevel(int level)
        {
            if (visualMount == null || levelVisualPrefabs == null || levelVisualPrefabs.Length == 0)
                return false;

            int clamped = Mathf.Clamp(level, 1, levelVisualPrefabs.Length);
            GameObject prefab = ResolvePrefabForLevel(clamped);
            if (prefab == null)
                return false;

            currentVisualLevel = clamped;

            if (_v2Driver != null)
            {
                _v2Driver.Unbind();
                _v2Driver = null;
            }

            for (int i = visualMount.childCount - 1; i >= 0; i--)
            {
                var child = visualMount.GetChild(i).gameObject;
                // Detach and deactivate immediately so deferred Destroy() in Play Mode never leaves old V2 anchors/driver under visualMount.
                child.transform.SetParent(null, false);
                child.SetActive(false);
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }

            var inst = Instantiate(prefab, visualMount);
            inst.name = prefab.name;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            _oreZoneRoot = null;
            _crateZoneRoot = null;
            oreGainFxAnchor = null;
            _bakedVisualCaptured = false;
            _appliedLength = -1f;
            _appliedWidthMult = -1f;
            _crateVisuals.Clear();
            _crateVisualItemIds.Clear();
            _cratePopTimers.Clear();
            _oreVisuals.Clear();
            _oreVisualItemIds.Clear();

            BindAnchorsFromActiveVisual();
            EnsureCargoZones();
            SnapBehindBlacksmith();
            EnsureV2Binding(IsHandCartConfigEnabled());
            return true;
        }

        public GameObject ResolvePrefabForLevel(int level)
        {
            if (levelVisualPrefabs == null || levelVisualPrefabs.Length == 0)
                return null;
            int idx = Mathf.Clamp(level - 1, 0, levelVisualPrefabs.Length - 1);
            for (int i = idx; i >= 0; i--)
            {
                if (levelVisualPrefabs[i] != null)
                    return levelVisualPrefabs[i];
            }
            return null;
        }

        public void BindAnchorsFromActiveVisual()
        {
            if (visualMount == null)
                return;

            _v2Driver = visualMount.GetComponentInChildren<CartV2DistanceDriver>(true);
            wheelLeft = FindChildRecursive(visualMount, "WheelLeft") ?? wheelLeft;
            wheelRight = FindChildRecursive(visualMount, "WheelRight") ?? wheelRight;
            leftHandHandle = FindChildRecursive(visualMount, "LeftHandHandle") ?? leftHandHandle;
            rightHandHandle = FindChildRecursive(visualMount, "RightHandHandle") ?? rightHandHandle;
            cargoSocket = FindChildRecursive(visualMount, "CargoSocket") ?? cargoSocket;
            oreGainFxAnchor = FindChildRecursive(visualMount, "OreGainFxAnchor");

            if (_v2Driver != null)
            {
                // V2 ships pre-scaled and pre-aligned: never apply V1 live dimension scaling or non-uniform scale.
                transform.localScale = Vector3.one;
                visualMount.localScale = Vector3.one;
                _bakedVisualCaptured = false;
            }
            else if (!_bakedVisualCaptured)
            {
                _bakedModelTransform = FindChildRecursive(visualMount, "Model");
                if (_bakedModelTransform != null)
                {
                    _bakedModelLocalPos = _bakedModelTransform.localPosition;
                    _bakedModelLocalScale = _bakedModelTransform.localScale;
                }
                if (leftHandHandle != null) _bakedLeftHandleLocalPos = leftHandHandle.localPosition;
                if (rightHandHandle != null) _bakedRightHandleLocalPos = rightHandHandle.localPosition;
                if (cargoSocket != null) _bakedCargoLocalPos = cargoSocket.localPosition;
                _bakedVisualCaptured = _bakedModelTransform != null;
                _appliedLength = bakedTargetLength > 0.5f ? bakedTargetLength : 2.15f;
                _appliedWidthMult = bakedWidthMultiplier > 0.5f ? bakedWidthMultiplier : 1.56f;
            }

            if (leftHandHandle != null && rightHandHandle != null)
            {
                Vector3 lLocal = transform.InverseTransformPoint(leftHandHandle.position);
                Vector3 rLocal = transform.InverseTransformPoint(rightHandHandle.position);
                Vector3 mid = (lLocal + rLocal) * 0.5f;
                handleMidpointLocalXZ = new Vector3(mid.x, 0f, mid.z);
            }

            if (wheelLeft != null)
            {
                Vector3 localRight = wheelLeft.InverseTransformDirection(transform.right);
                if (Mathf.Abs(localRight.x) >= Mathf.Abs(localRight.y) && Mathf.Abs(localRight.x) >= Mathf.Abs(localRight.z))
                    wheelSpinLocalAxis = localRight.x >= 0f ? Vector3.right : Vector3.left;
                else if (Mathf.Abs(localRight.y) >= Mathf.Abs(localRight.z))
                    wheelSpinLocalAxis = localRight.y >= 0f ? Vector3.up : Vector3.down;
                else
                    wheelSpinLocalAxis = localRight.z >= 0f ? Vector3.forward : Vector3.back;

                var mr = wheelLeft.GetComponentInChildren<MeshRenderer>(true);
                if (mr != null && mr.bounds.size.y > 0.05f)
                    measuredWheelRadius = mr.bounds.size.y * 0.5f;
            }
        }

        private void ApplyLiveConfigDimensionsIfChanged(PrototypeConfig cfg)
        {
            if (_v2Driver != null || cfg == null || !_bakedVisualCaptured || _bakedModelTransform == null)
                return;

            float targetLen = Mathf.Clamp(cfg.cartLv01TargetLength, 1.2f, 3.0f);
            float targetWidth = Mathf.Clamp(cfg.cartLv01WidthMultiplier, 0.8f, 2.4f);
            if (Mathf.Abs(targetLen - _appliedLength) < 0.002f && Mathf.Abs(targetWidth - _appliedWidthMult) < 0.002f)
                return;

            float baseLen = bakedTargetLength > 0.5f ? bakedTargetLength : 2.15f;
            float baseWidth = bakedWidthMultiplier > 0.5f ? bakedWidthMultiplier : 1.56f;
            float sL = targetLen / baseLen;
            float sX = sL * (targetWidth / baseWidth);

            _bakedModelTransform.localScale = new Vector3(
                _bakedModelLocalScale.x * sX,
                _bakedModelLocalScale.y * sL,
                _bakedModelLocalScale.z * sL);
            _bakedModelTransform.localPosition = new Vector3(
                _bakedModelLocalPos.x * sX,
                _bakedModelLocalPos.y * sL,
                _bakedModelLocalPos.z * sL);

            if (leftHandHandle != null)
                leftHandHandle.localPosition = new Vector3(_bakedLeftHandleLocalPos.x * sX, _bakedLeftHandleLocalPos.y * sL, _bakedLeftHandleLocalPos.z * sL);
            if (rightHandHandle != null)
                rightHandHandle.localPosition = new Vector3(_bakedRightHandleLocalPos.x * sX, _bakedRightHandleLocalPos.y * sL, _bakedRightHandleLocalPos.z * sL);
            if (cargoSocket != null)
                cargoSocket.localPosition = new Vector3(_bakedCargoLocalPos.x * sX, _bakedCargoLocalPos.y * sL, _bakedCargoLocalPos.z * sL);

            _appliedLength = targetLen;
            _appliedWidthMult = targetWidth;

            if (leftHandHandle != null && rightHandHandle != null)
            {
                Vector3 lLocal = transform.InverseTransformPoint(leftHandHandle.position);
                Vector3 rLocal = transform.InverseTransformPoint(rightHandHandle.position);
                Vector3 mid = (lLocal + rLocal) * 0.5f;
                handleMidpointLocalXZ = new Vector3(mid.x, 0f, mid.z);
            }

            if (wheelLeft != null)
            {
                var mr = wheelLeft.GetComponentInChildren<MeshRenderer>(true);
                if (mr != null && mr.bounds.size.y > 0.05f)
                    measuredWheelRadius = mr.bounds.size.y * 0.5f;
            }
        }

        private void EnsureCargoZones()
        {
            if (cargoSocket == null)
                return;

            // Safety: if a future Lv.2..10 visual prefab has a scaled CargoSocket (e.g. cm FBX scale),
            // parent zones under unscaled visualMount at cargoSocket's local offset so items stay 1:1 meters.
            bool useUnscaledParent = visualMount != null && cargoSocket.lossyScale.x > 1.5f;
            Transform zoneParent = useUnscaledParent ? visualMount : cargoSocket;
            Vector3 baseLocalPos = useUnscaledParent ? visualMount.InverseTransformPoint(cargoSocket.position) : Vector3.zero;

            if (_oreZoneRoot == null)
            {
                var existing = zoneParent.Find("OreCargoZone");
                if (existing != null)
                {
                    _oreZoneRoot = existing;
                }
                else
                {
                    var go = new GameObject("OreCargoZone");
                    go.transform.SetParent(zoneParent, false);
                    // Front half of cart bed (+Z) dedicated to Mined Ores so ores & crates NEVER overlap
                    go.transform.localPosition = baseLocalPos + new Vector3(0f, 0.04f, 0.24f);
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = Vector3.one;
                    _oreZoneRoot = go.transform;
                }
            }

            if (_crateZoneRoot == null)
            {
                var existing = zoneParent.Find("CrateCargoZone");
                if (existing != null)
                {
                    _crateZoneRoot = existing;
                }
                else
                {
                    var go = new GameObject("CrateCargoZone");
                    go.transform.SetParent(zoneParent, false);
                    // Rear half of cart bed (-Z) dedicated to Equipment Crates (clean separation from Ore zone)
                    go.transform.localPosition = baseLocalPos + new Vector3(0f, 0.02f, -0.18f);
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = Vector3.one;
                    _crateZoneRoot = go.transform;
                }
            }

            EnsureOreGainFxAnchor();
        }

        private Transform EnsureOreGainFxAnchor()
        {
            if (oreGainFxAnchor != null && visualMount != null && oreGainFxAnchor.IsChildOf(visualMount))
                return oreGainFxAnchor;

            if (cargoSocket == null)
                BindAnchorsFromActiveVisual();
            if (cargoSocket == null)
                return visualMount != null ? visualMount : transform;

            bool useUnscaledParent = visualMount != null && cargoSocket.lossyScale.x > 1.5f;
            Transform zoneParent = useUnscaledParent ? visualMount : cargoSocket;
            Vector3 baseLocalPos = useUnscaledParent ? visualMount.InverseTransformPoint(cargoSocket.position) : Vector3.zero;

            var existing = FindChildRecursive(visualMount != null ? visualMount : zoneParent, "OreGainFxAnchor");
            if (existing != null)
            {
                oreGainFxAnchor = existing;
                return oreGainFxAnchor;
            }

            var go = new GameObject("OreGainFxAnchor");
            go.transform.SetParent(zoneParent, false);
            // Mounted above the cart cargo bed (moves with bed, never wheels), slightly toward rear/camera-near side for clean quarter-view separation from Mine bubble
            go.transform.localPosition = baseLocalPos + new Vector3(0f, 0.72f, -0.05f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            oreGainFxAnchor = go.transform;
            return oreGainFxAnchor;
        }

        public void SnapBehindBlacksmith()
        {
            if (blacksmith == null)
                return;

            var cfg = GameManager.Instance != null ? GameManager.Instance.Config : null;
            bool isV2 = _v2Driver != null;
            if (!isV2)
                ApplyLiveConfigDimensionsIfChanged(cfg);

            // V2 uses exact RiderOrigin(0,0,1.05) vs HandleMidpoint(0,0,1.07) -> +0.020m player-local offset; never double-offset V1 values.
            Vector3 anchorOffset = isV2
                ? new Vector3(0f, 0f, 0.020f)
                : (cfg != null ? cfg.cartHandleAnchorLocalOffset : new Vector3(0f, 0f, 0.08f));

            _cartWorldYaw = blacksmith.transform.eulerAngles.y;
            _currentTrailYawOffset = 0f;
            Quaternion rot = Quaternion.Euler(0f, _cartWorldYaw, 0f);
            Vector3 anchorWorld = blacksmith.transform.TransformPoint(new Vector3(anchorOffset.x, 0f, anchorOffset.z))
                                + blacksmith.CurrentVisualSlideOffsetWorld;
            anchorWorld.y = 0f;

            Vector3 targetRootPos = anchorWorld - (rot * handleMidpointLocalXZ);
            targetRootPos.y = 0f;

            transform.SetPositionAndRotation(targetRootPos, rot);
            _prevCartWorldPos = targetRootPos;
            _poseInitialized = true;
        }

        /// <summary>
        /// Updates trailing kinematics, wheel spin, and cargo visuals right after BlacksmithController moves
        /// (called in Update right before Animator evaluation so handles are fresh before OnAnimatorIK).
        /// </summary>
        public void SyncCartTransformAndCargo(Vector2 stackSpringPos, float turnRateDegPerSec, bool isMoving)
        {
            if (!_subscribedReset)
                TryBindReset();

            var gm = GameManager.Instance;
            var cfg = gm != null ? gm.Config : null;
            bool cartEnabled = cfg == null || cfg.useHandCartMode;

            if (!cartEnabled && _v2Driver != null)
                _v2Driver.Unbind();

            if (visualMount != null && visualMount.gameObject.activeSelf != cartEnabled)
                visualMount.gameObject.SetActive(cartEnabled);

            if (!cartEnabled || blacksmith == null)
                return;

            if (!_poseInitialized)
                SnapBehindBlacksmith();

            EnsureV2Binding(true);

            if (_v2Driver == null)
                ApplyLiveConfigDimensionsIfChanged(cfg);
            UpdateTrailingPoseAndWheels(cfg, isMoving);
            UpdateCargoVisuals(gm, cfg, stackSpringPos, turnRateDegPerSec, isMoving);
        }

        private void UpdateTrailingPoseAndWheels(PrototypeConfig cfg, bool isMoving)
        {
            float dt = Time.deltaTime;
            bool isV2 = _v2Driver != null;
            Vector3 anchorOffset = isV2
                ? new Vector3(0f, 0f, 0.020f)
                : (cfg != null ? cfg.cartHandleAnchorLocalOffset : new Vector3(0f, 0f, 0.08f));
            float maxTrailYaw = cfg != null ? Mathf.Clamp(cfg.cartMaxTrailYawDegrees, 0f, 35f) : 10f;
            float followSpeed = cfg != null ? Mathf.Clamp(cfg.cartTrailFollowSpeed, 2f, 25f) : 12f;

            // Apply horizontal brake slide offset ONCE to player feet so RiderOrigin matches player position + slide cleanly.
            Vector3 anchorWorld = blacksmith.transform.TransformPoint(new Vector3(anchorOffset.x, 0f, anchorOffset.z))
                                + blacksmith.CurrentVisualSlideOffsetWorld;
            anchorWorld.y = 0f;

            float bsYaw = blacksmith.transform.eulerAngles.y;

            // Detect large teleport jump (> 3.5m) -> snap cleanly, reset V2 gait distance & do NOT accumulate wheel spin
            float jumpDist = Vector3.Distance(new Vector3(anchorWorld.x, 0f, anchorWorld.z), new Vector3(transform.position.x, 0f, transform.position.z));
            if (jumpDist > 3.5f)
            {
                SnapBehindBlacksmith();
                if (_v2Driver != null)
                    _v2Driver.ResetDistance();
                return;
            }

            if (isV2)
            {
                // V2 matches player horizontal yaw directly and clears residual trailer yaw so the rider stays locked between shafts.
                _cartWorldYaw = bsYaw;
                _currentTrailYawOffset = 0f;
            }
            else if (dt > 0.00001f)
            {
                // V1: Compute natural trailer yaw toward anchor from previous cart rear position, clamped strictly within +-maxTrailYaw of Blacksmith
                Vector3 toAnchor = anchorWorld - transform.position;
                toAnchor.y = 0f;
                float desiredYaw = bsYaw;
                if (isMoving && toAnchor.sqrMagnitude > 0.04f)
                {
                    float trailerYaw = Mathf.Atan2(toAnchor.x, toAnchor.z) * Mathf.Rad2Deg;
                    float deltaFromBs = Mathf.DeltaAngle(bsYaw, trailerYaw);
                    desiredYaw = bsYaw + Mathf.Clamp(deltaFromBs, -maxTrailYaw, maxTrailYaw);
                }

                float blend = 1f - Mathf.Exp(-followSpeed * dt);
                _cartWorldYaw = Mathf.LerpAngle(_cartWorldYaw, desiredYaw, blend);

                // Strictly enforce max angle relative to Blacksmith so handles NEVER pull out of arm reach
                float clampedOffset = Mathf.Clamp(Mathf.DeltaAngle(bsYaw, _cartWorldYaw), -maxTrailYaw, maxTrailYaw);
                _currentTrailYawOffset = clampedOffset;
                _cartWorldYaw = bsYaw + clampedOffset;
            }

            Quaternion cartRot = Quaternion.Euler(0f, _cartWorldYaw, 0f);
            Vector3 cartPos = anchorWorld - (cartRot * handleMidpointLocalXZ);
            cartPos.y = 0f;

            Vector3 frameMove = cartPos - _prevCartWorldPos;
            frameMove.y = 0f;
            float frameDist = frameMove.magnitude;

            transform.SetPositionAndRotation(cartPos, cartRot);

            // Deterministic wheel spin from signed distance / wheelRadius (0 when stopped, reverse when backing up, reset on teleport)
            if (frameDist > 0.0002f && frameDist < 2.0f && Time.timeScale > 0.001f)
            {
                float signedDist = Vector3.Dot(frameMove, transform.forward);
                float radius = (cfg != null && cfg.cartWheelRadiusOverride > 0.05f)
                    ? cfg.cartWheelRadiusOverride
                    : Mathf.Max(0.12f, measuredWheelRadius);
                float spinDeg = (signedDist / radius) * Mathf.Rad2Deg;
                _accumulatedWheelDegrees += spinDeg;

                if (wheelLeft != null)
                    wheelLeft.Rotate(wheelSpinLocalAxis, spinDeg, Space.Self);
                if (wheelRight != null)
                    wheelRight.Rotate(wheelSpinLocalAxis, spinDeg, Space.Self);
            }

            _prevCartWorldPos = cartPos;
        }

        private void UpdateCargoVisuals(GameManager gm, PrototypeConfig cfg, Vector2 stackSpringPos, float turnRateDegPerSec, bool isMoving)
        {
            if (gm == null || gm.Inventory == null)
                return;

            EnsureCargoZones();
            UpdateOreCargoVisuals(gm, cfg);
            UpdateCrateCargoVisuals(gm, cfg, stackSpringPos, turnRateDegPerSec, isMoving);
        }

        private const int MaxCartOreVisualSlots = 12;

        private void UpdateOreCargoVisuals(GameManager gm, PrototypeConfig cfg)
        {
            if (_oreZoneRoot == null)
                return;

            // Separate real inventory ore count (up to Lv.10 overflow 33/30) from visual cart bed pile slots (max 12 neat chunks).
            // Up to 12 total ores display 1:1; above 12, abbreviate proportionally across held ore types without altering inventory.
            var desiredOres = new List<int>(MaxCartOreVisualSlots);
            int totalOres = gm.Inventory.GetTotalOreCount();
            if (totalOres <= MaxCartOreVisualSlots)
            {
                for (int g = 0; g < OrderedOreIds.Length; g++)
                {
                    int oreId = OrderedOreIds[g];
                    int count = gm.Inventory.GetCount(oreId);
                    for (int k = 0; k < count && desiredOres.Count < MaxCartOreVisualSlots; k++)
                        desiredOres.Add(oreId);
                }
            }
            else
            {
                int remainingSlots = MaxCartOreVisualSlots;
                int[] ownedCounts = new int[OrderedOreIds.Length];
                int[] visualCounts = new int[OrderedOreIds.Length];

                // Ensure every currently owned ore type gets at least 1 visible chunk
                for (int g = 0; g < OrderedOreIds.Length; g++)
                {
                    ownedCounts[g] = gm.Inventory.GetCount(OrderedOreIds[g]);
                    if (ownedCounts[g] > 0 && remainingSlots > 0)
                    {
                        visualCounts[g] = 1;
                        remainingSlots--;
                    }
                }

                // Distribute remaining visual slots proportionally to real counts
                if (remainingSlots > 0)
                {
                    int extraTotal = 0;
                    for (int g = 0; g < OrderedOreIds.Length; g++)
                        extraTotal += Mathf.Max(0, ownedCounts[g] - visualCounts[g]);

                    if (extraTotal > 0)
                    {
                        int assigned = 0;
                        for (int g = 0; g < OrderedOreIds.Length; g++)
                        {
                            int extraOwned = Mathf.Max(0, ownedCounts[g] - visualCounts[g]);
                            if (extraOwned <= 0) continue;
                            int add = Mathf.FloorToInt(remainingSlots * (extraOwned / (float)extraTotal));
                            visualCounts[g] += add;
                            assigned += add;
                        }

                        // Fill any rounding remainder into the most abundant ore type
                        while (assigned < remainingSlots)
                        {
                            int bestIdx = -1;
                            int bestExcess = -1;
                            for (int g = 0; g < OrderedOreIds.Length; g++)
                            {
                                int excess = ownedCounts[g] - visualCounts[g];
                                if (excess > bestExcess)
                                {
                                    bestExcess = excess;
                                    bestIdx = g;
                                }
                            }
                            if (bestIdx < 0) break;
                            visualCounts[bestIdx]++;
                            assigned++;
                        }
                    }
                }

                for (int g = 0; g < OrderedOreIds.Length; g++)
                {
                    for (int k = 0; k < visualCounts[g] && desiredOres.Count < MaxCartOreVisualSlots; k++)
                        desiredOres.Add(OrderedOreIds[g]);
                }
            }

            float oreScale = cfg != null ? Mathf.Clamp(cfg.cartOreScale, 0.2f, 0.9f) : 0.44f;

            // Remove excess ore visuals
            while (_oreVisuals.Count > desiredOres.Count)
            {
                int last = _oreVisuals.Count - 1;
                if (_oreVisuals[last] != null)
                    Destroy(_oreVisuals[last].gameObject);
                _oreVisuals.RemoveAt(last);
                _oreVisualItemIds.RemoveAt(last);
            }

            // Replace mismatched grade slots
            for (int i = 0; i < _oreVisuals.Count; i++)
            {
                if (_oreVisualItemIds[i] != desiredOres[i])
                {
                    if (_oreVisuals[i] != null)
                        Destroy(_oreVisuals[i].gameObject);
                    _oreVisuals[i] = SpawnOreVisual(gm, desiredOres[i], i, oreScale);
                    _oreVisualItemIds[i] = desiredOres[i];
                }
            }

            // Spawn new ore chunks neatly piled in the front bed zone (3x2 grid layers)
            while (_oreVisuals.Count < desiredOres.Count)
            {
                int idx = _oreVisuals.Count;
                int oreId = desiredOres[idx];
                _oreVisuals.Add(SpawnOreVisual(gm, oreId, idx, oreScale));
                _oreVisualItemIds.Add(oreId);
            }
        }

        private Transform SpawnOreVisual(GameManager gm, int oreItemIdx, int slotIndex, float scale)
        {
            GameObject prefab = gm != null ? gm.GetItemVisualPrefab(oreItemIdx) : null;
            if (prefab == null)
                prefab = fallbackOrePrefab;

            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, _oreZoneRoot);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.transform.SetParent(_oreZoneRoot, false);
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }

            go.name = $"CartOre_{slotIndex + 1}_{oreItemIdx}";
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                Destroy(col);

            // Compact 3-wide x 2-deep layered pile inside the front half of the wooden cart bed
            int layer = slotIndex / 6;
            int inLayer = slotIndex % 6;
            int colIdx = inLayer % 3; // 0, 1, 2 -> -0.20, 0, +0.20
            int rowIdx = inLayer / 3; // 0, 1 -> -0.09, +0.09
            float x = (colIdx - 1) * 0.21f + (layer % 2 == 1 ? 0.04f : 0f);
            float z = (rowIdx - 0.5f) * 0.17f;
            float y = 0.08f + layer * 0.16f;

            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localRotation = Quaternion.Euler(0f, (slotIndex * 53f) % 360f, 0f);
            go.transform.localScale = Vector3.one * scale;
            return go.transform;
        }

        private void UpdateCrateCargoVisuals(GameManager gm, PrototypeConfig cfg, Vector2 stackSpringPos, float turnRateDegPerSec, bool isMoving)
        {
            if (_crateZoneRoot == null)
                return;

            int totalCrates = gm.Inventory.GetTotalCrateCount();
            int maxStack = cfg != null && cfg.carriedCrateMaxVisualStack > 0 ? cfg.carriedCrateMaxVisualStack : 10;
            int desiredCount = Mathf.Clamp(totalCrates, 0, maxStack);
            float crateScale = cfg != null ? Mathf.Clamp(cfg.cartCrateScale, 0.25f, 0.9f) : 0.56f;
            float stepY = cfg != null ? Mathf.Clamp(cfg.cartCrateStepY, 0.18f, 0.50f) : 0.31f;

            var crateOrder = gm.Inventory.CarriedCrateOrder;

            while (_crateVisuals.Count > desiredCount)
            {
                int last = _crateVisuals.Count - 1;
                if (_crateVisuals[last] != null)
                    Destroy(_crateVisuals[last].gameObject);
                _crateVisuals.RemoveAt(last);
                _crateVisualItemIds.RemoveAt(last);
                _cratePopTimers.RemoveAt(last);
            }

            for (int i = 0; i < _crateVisuals.Count; i++)
            {
                int desiredItemIdx = (crateOrder != null && i < crateOrder.Count) ? crateOrder[i] : ItemIds.IronCrate;
                if (_crateVisualItemIds[i] != desiredItemIdx)
                {
                    if (_crateVisuals[i] != null)
                        Destroy(_crateVisuals[i].gameObject);
                    _crateVisuals[i] = SpawnCrateVisual(gm, desiredItemIdx, i, stepY, crateScale, startFull: true);
                    _crateVisualItemIds[i] = desiredItemIdx;
                    _cratePopTimers[i] = 1f;
                }
            }

            while (_crateVisuals.Count < desiredCount)
            {
                int layerIdx = _crateVisuals.Count;
                int desiredItemIdx = (crateOrder != null && layerIdx < crateOrder.Count) ? crateOrder[layerIdx] : ItemIds.IronCrate;
                _crateVisuals.Add(SpawnCrateVisual(gm, desiredItemIdx, layerIdx, stepY, crateScale, startFull: false));
                _crateVisualItemIds.Add(desiredItemIdx);
                _cratePopTimers.Add(0f);
            }

            // 10/10 Full Stack 1-time celebration on cart
            bool stageBStackOn = cfg == null || cfg.enableCrateStackFeedback;
            if (totalCrates < maxStack)
            {
                _maxCrateCelebratedThisCycle = false;
            }
            else if (stageBStackOn && _prevCrateCount < maxStack && !_maxCrateCelebratedThisCycle)
            {
                _maxCrateCelebratedThisCycle = true;
                _maxCratePulseTimer = 0.28f;
                MaxCrateCelebrationCount++;
                MovementDustPool.GetOrCreate().EmitMaxCrateSparkle(GetTopCrateWorldPos());
                float chimeVol = cfg != null ? cfg.maxCrateChimeVolume : 0.44f;
                MovementFeedbackAudio.GetOrCreate().PlayMaxCrateChime(chimeVol);
            }
            _prevCrateCount = totalCrates;

            float dt = Time.deltaTime;
            if (_maxCratePulseTimer > 0f)
                _maxCratePulseTimer = Mathf.Max(0f, _maxCratePulseTimer - dt);

            if (isMoving)
                _swayPhase += dt * 11f;

            bool enhancedInertiaOn = cfg != null && cfg.enableEnhancedStackInertia;
            float p1TierScale = 0f;
            if (enhancedInertiaOn && desiredCount >= 2)
            {
                if (desiredCount <= 3) p1TierScale = cfg.stackInertiaTier1To3Scale;
                else if (desiredCount <= 6) p1TierScale = cfg.stackInertiaTier4To6Scale;
                else if (desiredCount <= 9) p1TierScale = cfg.stackInertiaTier7To9Scale;
                else p1TierScale = cfg.stackInertiaTier10Scale;
            }

            CurrentTopCrateHorizOffset = 0f;
            CurrentTopCrateTiltDegrees = 0f;
            CurrentTopCratePitchDegrees = 0f;

            for (int i = 0; i < _crateVisuals.Count; i++)
            {
                var tr = _crateVisuals[i];
                if (tr == null) continue;

                float popT = Mathf.Clamp01(_cratePopTimers[i] + dt * 6.8f);
                _cratePopTimers[i] = popT;
                float punch = popT < 1f ? (1f + Mathf.Sin(popT * Mathf.PI) * 0.24f) : 1f;
                float popHopY = popT < 1f ? Mathf.Sin(popT * Mathf.PI) * 0.08f : 0f;
                float maxPulse = (i == _crateVisuals.Count - 1 && _maxCratePulseTimer > 0f)
                    ? (1f + Mathf.Sin((_maxCratePulseTimer / 0.28f) * Mathf.PI) * 0.14f)
                    : 1f;

                tr.localScale = Vector3.one * (crateScale * Mathf.Lerp(0.35f, 1f, popT) * punch * maxPulse);

                if (i == 0)
                {
                    // Base crate firmly seated on the wooden cart bed
                    tr.localPosition = Vector3.zero;
                    tr.localRotation = Quaternion.identity;
                    continue;
                }

                float u = (float)i / Mathf.Max(1, desiredCount - 1);
                if (enhancedInertiaOn)
                {
                    float w = u * u;
                    float maxDisp = Mathf.Clamp(cfg.stackInertiaMaxDisplacement, 0f, 0.20f) * p1TierScale;
                    float maxTilt = Mathf.Clamp(cfg.stackInertiaMaxTiltDegrees, 0f, 14f) * p1TierScale;
                    float maxBounce = Mathf.Clamp(cfg.stackInertiaMaxVerticalBounce, 0f, 0.05f);

                    float offX = stackSpringPos.x * maxDisp * w;
                    float offZ = stackSpringPos.y * maxDisp * w;
                    float elasticY = isMoving ? Mathf.Sin(_swayPhase - i * 0.45f) * maxBounce * p1TierScale * w : 0f;
                    float pitchX = stackSpringPos.y * maxTilt * w;
                    float rollZ = -stackSpringPos.x * maxTilt * w;

                    tr.localPosition = new Vector3(offX, i * stepY + elasticY + popHopY, offZ);
                    tr.localRotation = Quaternion.Euler(pitchX, 0f, rollZ);

                    if (i == _crateVisuals.Count - 1)
                    {
                        CurrentTopCrateHorizOffset = Mathf.Sqrt(offX * offX + offZ * offZ);
                        CurrentTopCrateTiltDegrees = rollZ;
                        CurrentTopCratePitchDegrees = pitchX;
                    }
                }
                else
                {
                    float tierBounce = desiredCount <= 3 ? 0.18f : (desiredCount <= 6 ? 0.72f : 1.0f);
                    float maxBounce = cfg != null ? Mathf.Clamp(cfg.crateStackBounceMaxAmplitude, 0f, 0.045f) : 0.035f;
                    float elasticY = (stageBStackOn && isMoving) ? Mathf.Sin(_swayPhase - i * 0.42f) * maxBounce * u * tierBounce : 0f;
                    float tiltZ = (stageBStackOn && isMoving && desiredCount >= 7)
                        ? Mathf.Clamp(turnRateDegPerSec / 240f, -1f, 1f) * (cfg != null ? cfg.crateStackTurnTiltMaxDegrees : 4f) * u
                        : 0f;

                    Vector3 targetPos = new Vector3(0f, i * stepY + elasticY + popHopY, 0f);
                    tr.localPosition = Vector3.Lerp(tr.localPosition, targetPos, 1f - Mathf.Exp(-18f * dt));
                    tr.localRotation = Quaternion.Slerp(tr.localRotation, Quaternion.Euler(0f, 0f, tiltZ), 1f - Mathf.Exp(-18f * dt));

                    if (i == _crateVisuals.Count - 1)
                    {
                        CurrentTopCrateHorizOffset = Mathf.Abs(tr.localPosition.x);
                        CurrentTopCrateTiltDegrees = tiltZ;
                        CurrentTopCratePitchDegrees = 0f;
                    }
                }
            }
        }

        private Transform SpawnCrateVisual(GameManager gm, int crateItemIdx, int layerIdx, float stepY, float scale, bool startFull)
        {
            GameObject prefab = gm != null ? gm.GetItemVisualPrefab(crateItemIdx) : null;
            if (prefab == null)
                prefab = fallbackCratePrefab;

            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, _crateZoneRoot);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.SetParent(_crateZoneRoot, false);
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }

            go.name = $"CartCrate_{layerIdx + 1}_{crateItemIdx}";
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                Destroy(col);

            go.transform.localPosition = new Vector3(0f, layerIdx * stepY, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * (startFull ? scale : scale * 0.25f);
            return go.transform;
        }

        public Vector3 GetTopCrateWorldPos()
        {
            if (_crateVisuals.Count > 0 && _crateVisuals[_crateVisuals.Count - 1] != null)
                return _crateVisuals[_crateVisuals.Count - 1].position;

            if (_crateZoneRoot != null)
                return _crateZoneRoot.position + Vector3.up * 0.18f;

            return cargoSocket != null ? cargoSocket.position : transform.position + Vector3.up * 0.6f;
        }

        public Quaternion GetTopCrateWorldRot()
        {
            if (_crateVisuals.Count > 0 && _crateVisuals[_crateVisuals.Count - 1] != null)
                return _crateVisuals[_crateVisuals.Count - 1].rotation;

            return _crateZoneRoot != null ? _crateZoneRoot.rotation : transform.rotation;
        }

        public Vector3 GetOreZoneWorldPos()
        {
            if (_oreZoneRoot != null)
                return _oreZoneRoot.position + Vector3.up * 0.22f;
            return cargoSocket != null ? cargoSocket.position : transform.position + Vector3.up * 0.55f;
        }

        public void ClearAllCargoVisuals()
        {
            for (int i = 0; i < _crateVisuals.Count; i++)
                if (_crateVisuals[i] != null) Destroy(_crateVisuals[i].gameObject);
            _crateVisuals.Clear();
            _crateVisualItemIds.Clear();
            _cratePopTimers.Clear();

            for (int i = 0; i < _oreVisuals.Count; i++)
                if (_oreVisuals[i] != null) Destroy(_oreVisuals[i].gameObject);
            _oreVisuals.Clear();
            _oreVisualItemIds.Clear();
        }

        private static Transform FindChildRecursive(Transform root, string exactName)
        {
            if (root == null) return null;
            if (root.name == exactName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChildRecursive(root.GetChild(i), exactName);
                if (found != null) return found;
            }
            return null;
        }

        private void OnDrawGizmosSelected()
        {
            if (leftHandHandle != null) DrawAnchorGizmo(leftHandHandle.position, transform.rotation, 0.14f, Color.cyan);
            if (rightHandHandle != null) DrawAnchorGizmo(rightHandHandle.position, transform.rotation, 0.14f, Color.cyan);
            if (cargoSocket != null) DrawAnchorGizmo(cargoSocket.position, cargoSocket.rotation, 0.16f, Color.yellow);
            if (_oreZoneRoot != null)
            {
                Gizmos.color = new Color(0.95f, 0.55f, 0.15f, 0.9f);
                Gizmos.DrawWireCube(_oreZoneRoot.position + Vector3.up * 0.12f, new Vector3(0.55f, 0.24f, 0.34f));
            }
            if (_crateZoneRoot != null)
            {
                Gizmos.color = new Color(0.25f, 0.85f, 0.95f, 0.9f);
                Gizmos.DrawWireCube(_crateZoneRoot.position + Vector3.up * 0.14f, new Vector3(0.45f, 0.28f, 0.36f));
            }
        }

        private static void DrawAnchorGizmo(Vector3 pos, Quaternion rot, float axisLen, Color sphereColor)
        {
            Gizmos.color = sphereColor;
            Gizmos.DrawWireSphere(pos, 0.032f);
            Gizmos.color = Color.red;
            Gizmos.DrawRay(pos, rot * Vector3.right * axisLen);
            Gizmos.color = Color.green;
            Gizmos.DrawRay(pos, rot * Vector3.up * axisLen);
            Gizmos.color = Color.blue;
            Gizmos.DrawRay(pos, rot * Vector3.forward * axisLen);
        }
    }
}
