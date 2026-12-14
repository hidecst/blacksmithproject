using System;
using BlacksmithDream.Core;
using BlacksmithDream.Player;
using UnityEngine;

namespace BlacksmithDream.World
{
    /// <summary>
    /// Common work pad shared by all buildings (Mine, Forge, Mercenary Office, Shop).
    /// Uses horizontal distance check against the blacksmith for deterministic enter/exit behavior.
    /// </summary>
    public class WorkPad : MonoBehaviour
    {
        [Header("Pad Settings")]
        [SerializeField] private string stationLabel = "WorkPad";
        [SerializeField] private float overrideRadius = -1f;
        [SerializeField] private BlacksmithController blacksmith;

        [Header("Visual Feedback")]
        [SerializeField] private Renderer ringRenderer;
        [SerializeField] private Color idleRingColor = new Color(0.84f, 0.78f, 0.66f, 1f);
        [SerializeField] private Color activeRingColor = new Color(0.28f, 0.94f, 0.39f, 1f);
        [SerializeField] private Color activeEmissionColor = new Color(0.18f, 0.85f, 0.28f, 1f);

        public string StationLabel => stationLabel;
        public bool IsOccupied { get; private set; }
        public BlacksmithController CurrentOccupant => IsOccupied ? blacksmith : null;

        public event Action<BlacksmithController> OnEntered;
        public event Action<BlacksmithController> OnExited;

        private MaterialPropertyBlock _propBlock;
        private bool _useCustomRingVisual;
        private Color _customRingColor;
        private Color _customEmissionColor;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            if (blacksmith == null)
                blacksmith = FindAnyObjectByType<BlacksmithController>();

            ApplyRingVisual(false);
        }

        private void Update()
        {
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
                OnEntered?.Invoke(blacksmith);
            }
            else if (!inside && IsOccupied)
            {
                IsOccupied = false;
                ApplyRingVisual(false);
                OnExited?.Invoke(blacksmith);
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
