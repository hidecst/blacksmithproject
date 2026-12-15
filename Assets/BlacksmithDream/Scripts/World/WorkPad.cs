using System;
using System.Collections.Generic;
using BlacksmithDream.Core;
using BlacksmithDream.Effects;
using BlacksmithDream.Player;
using UnityEngine;

namespace BlacksmithDream.World
{
    /// <summary>
    /// Common work pad shared by all buildings (Mine, Forge, Mercenary Office, Shop, UpgradePad).
    /// Uses horizontal distance check against the blacksmith for deterministic enter/exit behavior,
    /// and plays tactile entry feedback (3.4: visual-only 95% press/recover over 0.16s unscaled time,
    /// landing dust, thud SFX, light mobile haptic with 0.35s anti-spam cooldown).
    /// </summary>
    public class WorkPad : MonoBehaviour
    {
        [Header("Pad Settings")]
        [SerializeField] private string stationLabel = "WorkPad";
        [SerializeField] private float overrideRadius = -1f;
        [SerializeField] private BlacksmithController blacksmith;
        [SerializeField] private bool allowSlideEntryFeedback = true;

        [Header("Visual Feedback")]
        [SerializeField] private Renderer ringRenderer;
        [SerializeField] private Color idleRingColor = new Color(0.84f, 0.78f, 0.66f, 1f);
        [SerializeField] private Color activeRingColor = new Color(0.28f, 0.94f, 0.39f, 1f);
        [SerializeField] private Color activeEmissionColor = new Color(0.18f, 0.85f, 0.28f, 1f);

        public string StationLabel => stationLabel;
        public bool IsOccupied { get; private set; }
        public BlacksmithController CurrentOccupant => IsOccupied ? blacksmith : null;

        // Public inspectors for automated verification (3.4 + P2)
        public bool IsPressAnimating => _isPressAnimating;
        public float CurrentVisualScaleMultiplier => _currentVisualScaleMult;
        public int EntryFeedbackCount { get; private set; }
        public int SlideEntryCount { get; private set; }
        public bool AllowSlideEntryFeedback => allowSlideEntryFeedback;

        public event Action<BlacksmithController> OnEntered;
        public event Action<BlacksmithController> OnExited;
        public static event Action<WorkPad, BlacksmithController> OnAnyPadEntered;

        private MaterialPropertyBlock _propBlock;
        private bool _useCustomRingVisual;
        private Color _customRingColor;
        private Color _customEmissionColor;

        // 3.4 Visual-only press animation targets (excludes root transform & world-space Canvases)
        private readonly List<Transform> _visualChildren = new List<Transform>();
        private readonly List<Vector3> _visualChildBaseScales = new List<Vector3>();
        private bool _visualChildrenCached;
        private bool _isPressAnimating;
        private float _pressElapsedUnscaled;
        private float _pressDuration = 0.16f;
        private float _pressTargetScale = 0.95f;
        private float _currentVisualScaleMult = 1f;
        private float _lastFeedbackUnscaledTime = -10f;
        private bool _subscribedReset;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            if (blacksmith == null)
                blacksmith = FindAnyObjectByType<BlacksmithController>();

            CacheVisualChildren();
            ApplyRingVisual(false);
        }

        private void OnEnable()
        {
            CacheVisualChildren();
            TryBindReset();
        }

        private void OnDisable()
        {
            UnbindReset();
            RestoreVisualScaleImmediately();
        }

        private void Start()
        {
            TryBindReset();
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
            RestoreVisualScaleImmediately();
            _lastFeedbackUnscaledTime = -10f;
            EntryFeedbackCount = 0;
            SlideEntryCount = 0;
        }

        private void CacheVisualChildren()
        {
            if (_visualChildrenCached)
                return;

            _visualChildren.Clear();
            _visualChildBaseScales.Clear();

            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                // Scale only 3D visual meshes/rings, never world-space Canvas labels/gauges or the root collider/radius
                if (child.GetComponent<Canvas>() != null)
                    continue;
                _visualChildren.Add(child);
                _visualChildBaseScales.Add(child.localScale);
            }

            _visualChildrenCached = true;
        }

        private void Update()
        {
            if (!_subscribedReset)
                TryBindReset();

            // Always advance visual press recovery using unscaledDeltaTime so Time.timeScale == 0 modals never freeze it
            UpdatePressAnimationUnscaled();

            if (blacksmith == null)
            {
                blacksmith = FindAnyObjectByType<BlacksmithController>();
                if (blacksmith == null) return;
            }

            float radius = GetEffectiveRadius();
            Vector3 a = transform.position;
            Vector3 b = blacksmith.transform.position;
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            bool inside = (dx * dx + dz * dz) <= (radius * radius);

            if (inside && !IsOccupied)
            {
                IsOccupied = true;
                ApplyRingVisual(true);
                TriggerEntryImpactFeedback();
                OnAnyPadEntered?.Invoke(this, blacksmith);
                OnEntered?.Invoke(blacksmith);
            }
            else if (!inside && IsOccupied)
            {
                IsOccupied = false;
                ApplyRingVisual(false);
                OnExited?.Invoke(blacksmith);
            }
        }

        private void TriggerEntryImpactFeedback()
        {
            var gm = GameManager.Instance;
            var cfg = gm != null ? gm.Config : null;
            if (cfg != null && !cfg.enableWorkPadImpactFeedback)
                return;

            float cooldown = cfg != null ? Mathf.Max(0.05f, cfg.workPadFeedbackCooldown) : 0.35f;
            if (Time.unscaledTime - _lastFeedbackUnscaledTime < cooldown)
                return;

            _lastFeedbackUnscaledTime = Time.unscaledTime;
            EntryFeedbackCount++;

            // P2: Check high-speed slide entry on normal work pads (Mine/Forge/Shop — never on modal pads!)
            bool triggerSlide = false;
            if (cfg != null && cfg.enablePadSlideFeedback && allowSlideEntryFeedback && blacksmith != null)
            {
                float minSlideSpeed = Mathf.Max(0.5f, cfg.moveSpeed * Mathf.Clamp01(cfg.padSlideMinSpeedRatio));
                if (blacksmith.CurrentRealSpeed >= minSlideSpeed)
                    triggerSlide = true;
            }

            // 1) Visual-only press & recover (95% normal, 92% on P2 slide entry, 0.16s unscaled)
            float desiredPress = triggerSlide && cfg != null
                ? Mathf.Clamp(cfg.padSlidePressScale, 0.85f, 1.0f)
                : (cfg != null ? Mathf.Clamp(cfg.workPadPressScale, 0.85f, 1.0f) : 0.95f);
            _pressTargetScale = desiredPress;
            _pressDuration = cfg != null ? Mathf.Clamp(cfg.workPadPressDuration, 0.06f, 0.35f) : 0.16f;
            _pressElapsedUnscaled = 0f;
            _isPressAnimating = true;
            ApplyVisualScaleMultiplier(Mathf.Lerp(1f, _pressTargetScale, 0.5f));

            // 2) Short landing dust ring (+ expanding ground shockwave ring on P2 slide entry)
            var dustPool = MovementDustPool.GetOrCreate();
            dustPool.EmitPadLandingDust(transform.position, GetEffectiveRadius());
            if (triggerSlide)
            {
                SlideEntryCount++;
                dustPool.EmitPadShockwave(transform.position, GetEffectiveRadius(), cfg.padShockwaveLifetime);
                blacksmith.TriggerPadSlideEntry(blacksmith.CurrentHorizontalVelocity);
            }

            // 3) Crisp tactile thud SFX (single playback — never duplicated!)
            float vol = cfg != null ? cfg.workPadAudioVolume : 0.40f;
            MovementFeedbackAudio.GetOrCreate().PlayPadImpact(vol);

            // 4) Single light mobile haptic (safe no-op on Editor / unsupported hardware)
            bool hapticEnabled = cfg == null || cfg.enableWorkPadHaptic;
            MobileHapticHelper.TriggerLightImpact(hapticEnabled);
        }

        private void UpdatePressAnimationUnscaled()
        {
            if (!_isPressAnimating)
                return;

            _pressElapsedUnscaled += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_pressElapsedUnscaled / Mathf.Max(0.01f, _pressDuration));

            if (t >= 1f)
            {
                RestoreVisualScaleImmediately();
                return;
            }

            // Crisp down-press over first 35%, smooth recovery over remaining 65%
            const float downPortion = 0.35f;
            float scaleMult;
            if (t < downPortion)
            {
                float u = t / downPortion;
                scaleMult = Mathf.Lerp(1f, _pressTargetScale, Mathf.SmoothStep(0f, 1f, u));
            }
            else
            {
                float u = (t - downPortion) / (1f - downPortion);
                scaleMult = Mathf.Lerp(_pressTargetScale, 1f, Mathf.SmoothStep(0f, 1f, u));
            }

            ApplyVisualScaleMultiplier(scaleMult);
        }

        private void ApplyVisualScaleMultiplier(float mult)
        {
            _currentVisualScaleMult = mult;
            for (int i = 0; i < _visualChildren.Count; i++)
            {
                var child = _visualChildren[i];
                if (child == null) continue;
                Vector3 baseScale = _visualChildBaseScales[i];
                // Keep Y height crisp while compressing XZ footprint slightly so floor contact never shifts
                child.localScale = new Vector3(baseScale.x * mult, baseScale.y * Mathf.Lerp(1f, mult, 0.65f), baseScale.z * mult);
            }
        }

        public void RestoreVisualScaleImmediately()
        {
            _isPressAnimating = false;
            _pressElapsedUnscaled = 0f;
            _currentVisualScaleMult = 1f;
            for (int i = 0; i < _visualChildren.Count; i++)
            {
                var child = _visualChildren[i];
                if (child != null)
                    child.localScale = _visualChildBaseScales[i];
            }
        }

        public float GetEffectiveRadius()
        {
            if (overrideRadius > 0f) return overrideRadius;
            var cfg = GameManager.Instance != null ? GameManager.Instance.Config : null;
            return cfg != null ? cfg.workPadRadius : 1.45f;
        }

        public void SetCustomRingVisual(bool enabled, Color baseColor, Color emissionColor)
        {
            _useCustomRingVisual = enabled;
            _customRingColor = baseColor;
            _customEmissionColor = emissionColor;
            ApplyRingVisual(IsOccupied);
        }

        private void ApplyRingVisual(bool active)
        {
            if (ringRenderer == null) return;
            if (_propBlock == null) _propBlock = new MaterialPropertyBlock();

            ringRenderer.GetPropertyBlock(_propBlock);
            if (_useCustomRingVisual)
            {
                _propBlock.SetColor(BaseColorId, _customRingColor);
                _propBlock.SetColor(ColorId, _customRingColor);
                _propBlock.SetColor(EmissionColorId, _customEmissionColor);
            }
            else
            {
                Color c = active ? activeRingColor : idleRingColor;
                _propBlock.SetColor(BaseColorId, c);
                _propBlock.SetColor(ColorId, c);
                _propBlock.SetColor(EmissionColorId, active ? activeEmissionColor : Color.black);
            }
            ringRenderer.SetPropertyBlock(_propBlock);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = IsOccupied ? Color.green : Color.yellow;
            float r = overrideRadius > 0f ? overrideRadius : 1.45f;
            Gizmos.DrawWireSphere(transform.position, r);
        }
    }
}
