using System.Collections.Generic;
using BlacksmithDream.Core;
using BlacksmithDream.Data;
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

        public Animator CharacterAnimator => animator;
        public Transform CarryCrateSocket => carryCrateSocket;
        public GameObject IronCratePrefab => ironCratePrefab;
        public Transform OreSpawnPoint => oreSpawnPoint != null ? oreSpawnPoint : transform;

        public bool IsDragging { get; private set; }
        public Vector2 DragOriginScreen { get; private set; }
        public Vector2 DragCurrentScreen { get; private set; }
        public Vector2 MoveInput { get; private set; }
        public WorkAnimState CurrentWorkState { get; private set; } = WorkAnimState.Idle;
        public bool IsCarryingCrates { get; private set; }
        public int VisibleCarriedCrateCount => _carriedStack.Count;

        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int IsCarryingHash = Animator.StringToHash("IsCarrying");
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

        // Runtime ground-floor guard using rendered mesh bounds so boots never sink below Y=0
        private Renderer[] _characterRenderers;
        private float _currentFootLiftY;

        private void Awake()
        {
            if (visualRoot != null)
            {
                _visualBaseLocalPos = visualRoot.localPosition;
                _characterRenderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            }

            if (animator != null)
                animator.applyRootMotion = false;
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

        /// <summary>
        /// Plays the one-shot Pickup animation clip when gathering crates from a warehouse/stack.
        /// </summary>
        public void TriggerPickupAnimation()
        {
            if (animator != null && animator.runtimeAnimatorController != null)
                animator.SetTrigger(PickupHash);
        }

        /// <summary>
        /// Returns world position of the top slot of the blacksmith's carried crate tower
        /// so ForgeStation pops new crates onto it and ShopStation sells from the top.
        /// </summary>
        public Vector3 GetTopCarriedCrateWorldPos()
        {
            if (carryCrateSocket == null)
                return OreSpawnPoint.position;

            var cfg = GameManager.Instance != null ? GameManager.Instance.Config : null;
            float stepY = cfg != null ? cfg.carriedCrateStackStepY : 0.40f;
            int idx = Mathf.Max(0, _carriedStack.Count - 1);
            return carryCrateSocket.TransformPoint(new Vector3(0f, idx * stepY + 0.15f, 0f));
        }

        private void Update()
        {
            ReadInput();
            ApplyMovement();
            UpdateCarryingStackAndAnimator();
        }

        private void LateUpdate()
        {
            PreventFootSinkingBelowGround();
        }

        private void PreventFootSinkingBelowGround()
        {
            // Keep visualRoot strictly anchored at its calibrated ground base position
            // (Humanoid heightFromFeet + OnAnimatorIK bodyPosition.y clamp handle vertical height cleanly without SMR bounds drift)
            if (visualRoot != null)
            {
                visualRoot.localPosition = _visualBaseLocalPos;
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

        private void ApplyMovement()
        {
            if (MoveInput.sqrMagnitude <= 0.0001f)
                return;

            var cfg = GameManager.Instance != null ? GameManager.Instance.Config : null;
            float speed = cfg != null ? cfg.moveSpeed : 5.2f;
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
        }

        private void UpdateCarryingStackAndAnimator()
        {
            bool isMoving = MoveInput.sqrMagnitude > 0.01f;
            var gm = GameManager.Instance;
            int totalCrates = gm != null && gm.Inventory != null ? gm.Inventory.GetTotalCrateCount() : 0;
            bool hasCrates = totalCrates > 0;
            IsCarryingCrates = hasCrates;

            UpdateCarriedCrateStackVisuals(gm, totalCrates, isMoving);

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.applyRootMotion = false;
                animator.SetBool(IsMovingHash, isMoving);
                animator.SetBool(IsCarryingHash, hasCrates);
                return;
            }

            UpdatePlaceholderAnimation(isMoving);
        }

        private void UpdateCarriedCrateStackVisuals(GameManager gm, int totalCrates, bool isMoving)
        {
            if (carryCrateSocket == null) return;

            var cfg = gm != null ? gm.Config : null;
            int maxStack = cfg != null && cfg.carriedCrateMaxVisualStack > 0 ? cfg.carriedCrateMaxVisualStack : 10;
            float crateScale = cfg != null ? Mathf.Max(0.1f, cfg.carriedCrateScale) : 0.68f;
            float stepY = cfg != null ? Mathf.Max(0.1f, cfg.carriedCrateStackStepY) : 0.40f;
            float bobAmp = cfg != null ? Mathf.Max(0f, cfg.carriedCrateRunBobAmplitude) : 0.045f;
            float bobSpeed = cfg != null ? Mathf.Max(1f, cfg.carriedCrateRunBobSpeed) : 12f;
            float swayAmp = cfg != null ? Mathf.Max(0f, cfg.carriedCrateStackSway) : 0.03f;

            // Keep socket attached at fixed chest-front anchor under root, fixed yaw, small vertical-only bob when running
            Vector3 baseOffset = cfg != null ? cfg.carriedCrateLocalOffset : new Vector3(0f, 0.84f, 0.54f);
            if (isMoving && totalCrates > 0)
            {
                _runBobPhase += Time.deltaTime * bobSpeed;
                float targetBob = Mathf.Abs(Mathf.Sin(_runBobPhase)) * bobAmp;
                _currentBobY = Mathf.Lerp(_currentBobY, targetBob, 18f * Time.deltaTime);
            }
            else
            {
                _currentBobY = Mathf.Lerp(_currentBobY, 0f, 14f * Time.deltaTime);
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

            // Pop off excess crates from the top when sold/donated/reset
            while (_carriedStack.Count > desiredCount)
            {
                int last = _carriedStack.Count - 1;
                if (_carriedStack[last] != null)
                    Destroy(_carriedStack[last].gameObject);
                _carriedStack.RemoveAt(last);
                _carriedStackItemIds.RemoveAt(last);
                _cratePopTimers.RemoveAt(last);
            }

            // Ensure each existing layer matches the exact grade ItemIdx in CarriedCrateOrder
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

            // Spawn newly added crates onto the top of the carried stack with their exact grade prefab
            while (_carriedStack.Count < desiredCount)
            {
                int layerIndex = _carriedStack.Count;
                int desiredItemIdx = (crateOrder != null && layerIndex < crateOrder.Count) ? crateOrder[layerIndex] : ItemIds.IronCrate;
                var spawned = SpawnCarriedCrateVisual(gm, desiredItemIdx, layerIndex, stepY, crateScale, startFullScale: false);

                _carriedStack.Add(spawned);
                _carriedStackItemIds.Add(desiredItemIdx);
                _cratePopTimers.Add(0f);
            }

            // Animate pop-in bounce + keep layer 0 locked to hand handles + preserve upper-stack sway when running
            if (isMoving)
                _swayPhase += Time.deltaTime * 10f;

            for (int i = 0; i < _carriedStack.Count; i++)
            {
                var tr = _carriedStack[i];
                if (tr == null) continue;

                float popT = Mathf.Clamp01(_cratePopTimers[i] + Time.deltaTime * 6.5f);
                _cratePopTimers[i] = popT;

                float punch = popT < 1f ? (1f + Mathf.Sin(popT * Mathf.PI) * 0.22f) : 1f;
                tr.localScale = Vector3.one * (crateScale * Mathf.Lerp(0.35f, 1f, popT) * punch);
                tr.localRotation = Quaternion.identity; // Keep yaw/horizontal rotation strictly fixed

                if (i == 0)
                {
                    // Bottom crate stays locked at socket origin so Left/Right hand IK never detaches
                    tr.localPosition = Vector3.zero;
                }
                else
                {
                    float heightFactor = i * i * 0.08f; // Upper crates sway smoothly while moving
                    float swayX = isMoving ? Mathf.Sin(_swayPhase) * swayAmp * heightFactor : 0f;
                    float swayZ = isMoving ? -Mathf.Abs(swayAmp) * heightFactor * 0.65f : 0f;

                    Vector3 targetPos = new Vector3(swayX, i * stepY, swayZ);
                    tr.localPosition = Vector3.Lerp(tr.localPosition, targetPos, 14f * Time.deltaTime);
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
