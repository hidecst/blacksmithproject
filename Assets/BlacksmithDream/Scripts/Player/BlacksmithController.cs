using BlacksmithDream.Core;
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
        [Header("Visual References")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform rightArmPivot;
        [SerializeField] private Transform oreSpawnPoint;

        public Transform OreSpawnPoint => oreSpawnPoint != null ? oreSpawnPoint : transform;

        public bool IsDragging { get; private set; }
        public Vector2 DragOriginScreen { get; private set; }
        public Vector2 DragCurrentScreen { get; private set; }
        public Vector2 MoveInput { get; private set; }
        public WorkAnimState CurrentWorkState { get; private set; } = WorkAnimState.Idle;

        private bool _pointerDownLastFrame;
        private float _animTimer;
        private Vector3 _visualBaseLocalPos;

        private void Awake()
        {
            if (visualRoot != null)
                _visualBaseLocalPos = visualRoot.localPosition;
        }

        public void SetWorkState(WorkAnimState state)
        {
            CurrentWorkState = state;
        }

        private void Update()
        {
            ReadInput();
            ApplyMovement();
            UpdatePlaceholderAnimation();
        }

        private void ReadInput()
        {
            var cfg = GameManager.Instance != null ? GameManager.Instance.Config : null;
            float maxRadius = cfg != null ? cfg.dragJoystickRadius : 110f;
            float deadZone = cfg != null ? cfg.dragDeadZone : 0.08f;

            Vector2 dragMove = Vector2.zero;
            bool pointerPressed = false;
            Vector2 pointerPos = Vector2.zero;

            // Touch input takes priority on mobile devices; Mouse/Pointer works in Editor & desktop.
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
                    float scaleFactor = Mathf.Max(0.5f, Screen.width / 1080f);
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

            // Optional keyboard fallback for fast Editor playtesting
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

            MoveInput = dragMove.sqrMagnitude > 0.0001f ? dragMove : keyMove;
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

        private void UpdatePlaceholderAnimation()
        {
            _animTimer += Time.deltaTime;
            bool isMoving = MoveInput.sqrMagnitude > 0.01f;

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
