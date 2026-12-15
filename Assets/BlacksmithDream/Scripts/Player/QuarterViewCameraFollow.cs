using System;
using BlacksmithDream.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlacksmithDream.Player
{
    public class QuarterViewCameraFollow : MonoBehaviour
    {
        /// <summary>100% = current default camera distance (1.0x, maximum magnification).</summary>
        public const float MaxZoomPercent = 100f;
        /// <summary>20% = 5.0x zoom-out distance (100 / 20 = 5.0).</summary>
        public const float MinZoomPercent = 20f;

        [SerializeField] private Transform target;
        [SerializeField] private Vector3 fallbackOffset = new Vector3(0f, 12.5f, -9.2f);
        [SerializeField] private Vector3 fallbackLookOffset = new Vector3(0f, 0.7f, 0.6f);
        [SerializeField] private float fallbackSmooth = 8f;

        [Header("Camera Zoom (100% = 1.0x Max, 20% = 5.0x Zoom-Out)")]
        [SerializeField] [Range(MinZoomPercent, MaxZoomPercent)] private float zoomPercent = MaxZoomPercent;
        [SerializeField] private float zoomSmooth = 12f;
        [SerializeField] private bool enableMouseWheelZoom = true;
        [SerializeField] private float mouseWheelStepPercent = 8f;

        public float ZoomPercent => zoomPercent;
        public int ZoomPercentInt => Mathf.RoundToInt(zoomPercent);
        public float ZoomNormalized01 => Mathf.InverseLerp(MinZoomPercent, MaxZoomPercent, zoomPercent);
        public float TargetDistanceMultiplier => 100f / Mathf.Clamp(zoomPercent, MinZoomPercent, MaxZoomPercent);
        public float CurrentDistanceMultiplier => _currentDistanceMultiplier;

        public event Action<float> OnZoomPercentChanged;

        private Camera _camera;
        private float _currentDistanceMultiplier = 1f;
        private float _baseFogStart;
        private float _baseFogEnd;
        private float _baseFarClip = 100f;
        private bool _envCached;
        private bool _subscribedReset;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            CacheBaseEnvironment();
            zoomPercent = Mathf.Clamp(zoomPercent, MinZoomPercent, MaxZoomPercent);
            _currentDistanceMultiplier = TargetDistanceMultiplier;
        }

        private void OnEnable()
        {
            TryBindReset();
        }

        private void OnDisable()
        {
            UnbindReset();
        }

        private void Start()
        {
            CacheBaseEnvironment();
            TryBindReset();
            SnapToTarget();
        }

        private void CacheBaseEnvironment()
        {
            if (_envCached)
                return;
            _baseFogStart = RenderSettings.fogStartDistance;
            _baseFogEnd = RenderSettings.fogEndDistance;
            if (_camera != null)
                _baseFarClip = Mathf.Max(100f, _camera.farClipPlane);
            _envCached = true;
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
            ResetZoom(immediate: true);
        }

        public void SetTarget(Transform followTarget)
        {
            target = followTarget;
            SnapToTarget();
        }

        public void SetZoomPercent(float percent, bool immediate = false)
        {
            float clamped = Mathf.Clamp(percent, MinZoomPercent, MaxZoomPercent);
            bool changed = Mathf.Abs(clamped - zoomPercent) > 0.001f;
            zoomPercent = clamped;

            if (immediate)
            {
                _currentDistanceMultiplier = TargetDistanceMultiplier;
                SnapToTarget();
            }

            if (changed || immediate)
                OnZoomPercentChanged?.Invoke(zoomPercent);
        }

        public void SetZoomNormalized(float normalized01, bool immediate = false)
        {
            float pct = Mathf.Lerp(MinZoomPercent, MaxZoomPercent, Mathf.Clamp01(normalized01));
            SetZoomPercent(pct, immediate);
        }

        public void ResetZoom(bool immediate = false)
        {
            SetZoomPercent(MaxZoomPercent, immediate);
        }

        private void Update()
        {
            if (!_subscribedReset)
                TryBindReset();

            if (!enableMouseWheelZoom)
                return;

            var gm = GameManager.Instance;
            if (gm != null && gm.IsGameplayInputBlocked)
                return;

            var mouse = Mouse.current;
            if (mouse == null)
                return;

            float scrollY = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                float delta = Mathf.Sign(scrollY) * mouseWheelStepPercent;
                SetZoomPercent(zoomPercent + delta);
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            var cfg = GameManager.Instance != null ? GameManager.Instance.Config : null;
            Vector3 baseOffset = cfg != null ? cfg.cameraOffset : fallbackOffset;
            Vector3 lookOffset = cfg != null ? cfg.cameraLookOffset : fallbackLookOffset;
            float smooth = cfg != null ? cfg.cameraFollowSmooth : fallbackSmooth;

            float dt = Time.unscaledDeltaTime > 0f ? Time.unscaledDeltaTime : Time.deltaTime;
            float targetMult = TargetDistanceMultiplier;
            _currentDistanceMultiplier = Mathf.Lerp(_currentDistanceMultiplier, targetMult, 1f - Mathf.Exp(-Mathf.Max(2f, zoomSmooth) * dt));

            Vector3 scaledOffset = baseOffset * _currentDistanceMultiplier;
            Vector3 desiredPos = target.position + scaledOffset;
            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-smooth * Time.deltaTime));
            transform.LookAt(target.position + lookOffset, Vector3.up);

            UpdateVisibilityRanges(baseOffset, scaledOffset);
        }

        public void SnapToTarget()
        {
            if (target == null) return;

            var cfg = GameManager.Instance != null ? GameManager.Instance.Config : null;
            Vector3 baseOffset = cfg != null ? cfg.cameraOffset : fallbackOffset;
            Vector3 lookOffset = cfg != null ? cfg.cameraLookOffset : fallbackLookOffset;

            _currentDistanceMultiplier = TargetDistanceMultiplier;
            Vector3 scaledOffset = baseOffset * _currentDistanceMultiplier;
            transform.position = target.position + scaledOffset;
            transform.LookAt(target.position + lookOffset, Vector3.up);

            UpdateVisibilityRanges(baseOffset, scaledOffset);
        }

        private void UpdateVisibilityRanges(Vector3 baseOffset, Vector3 scaledOffset)
        {
            if (!_envCached)
                CacheBaseEnvironment();

            float extraDist = Mathf.Max(0f, scaledOffset.magnitude - baseOffset.magnitude);
            if (RenderSettings.fog)
            {
                RenderSettings.fogStartDistance = _baseFogStart + extraDist;
                RenderSettings.fogEndDistance = _baseFogEnd + extraDist * 1.35f;
            }

            if (_camera != null)
            {
                _camera.farClipPlane = Mathf.Max(_baseFarClip, scaledOffset.magnitude + 150f);
            }
        }
    }
}
