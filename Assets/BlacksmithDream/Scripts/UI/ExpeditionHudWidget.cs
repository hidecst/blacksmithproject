using BlacksmithDream.Core;
using BlacksmithDream.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    /// <summary>
    /// Bottom-right HUD expedition tracker matching Figma node 12:133 ("원정 현재 시간" 207x86 navy pill).
    /// Displays elapsed/total seconds ("3.0 / 5초") with golden bar during Running,
    /// pulses bright green when Ready ("결과 확인!"), and shows cooldown timer.
    /// </summary>
    public class ExpeditionHudWidget : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MercenaryOfficeStation station;
        [SerializeField] private GameObject widgetRoot;
        [SerializeField] private Image progressFillImage;
        [SerializeField] private RectTransform progressFillRect;
        [SerializeField] private UiVerticalGradient progressFillGradient;
        [SerializeField] private TMP_Text statusLabelText;

        private static readonly Color RunningTop = new Color(1f, 0.898f, 0.467f, 1f);        // #FFE577
        private static readonly Color RunningBottom = new Color(0.898f, 0.631f, 0.161f, 1f); // #E5A129
        private static readonly Color RunningText = new Color(1f, 0.898f, 0.651f, 1f);       // #FFE5A6

        private static readonly Color ReadyBright = new Color(0.427f, 0.945f, 0.467f, 1f);
        private static readonly Color ReadyDim = new Color(0.196f, 0.620f, 0.212f, 1f);

        private static readonly Color CooldownTop = new Color(0.56f, 0.64f, 0.74f, 1f);
        private static readonly Color CooldownBottom = new Color(0.32f, 0.39f, 0.48f, 1f);

        private bool _subscribed;
        private float _currentFill;

        public bool IsWidgetVisible => widgetRoot != null && widgetRoot.activeSelf;
        public float DisplayedFillAmount => _currentFill;
        public string StatusText => statusLabelText != null ? statusLabelText.text : string.Empty;

        private void OnEnable()
        {
            TryBindStation();
            UpdateVisual();
        }

        private void OnDisable()
        {
            UnbindStation();
        }

        private void Start()
        {
            TryBindStation();
            UpdateVisual();
        }

        private void TryBindStation()
        {
            if (station == null)
                station = FindAnyObjectByType<MercenaryOfficeStation>();
            if (station == null || _subscribed)
                return;

            station.OnPhaseChanged += HandlePhaseChanged;
            _subscribed = true;
        }

        private void UnbindStation()
        {
            if (station == null || !_subscribed)
                return;

            station.OnPhaseChanged -= HandlePhaseChanged;
            _subscribed = false;
        }

        private void HandlePhaseChanged(MercenaryPhase _) => UpdateVisual();

        private void Update()
        {
            if (!_subscribed)
                TryBindStation();
            UpdateVisual();
        }

        private void UpdateVisual()
        {
            if (widgetRoot == null)
                return;

            if (station == null)
            {
                if (widgetRoot.activeSelf)
                    widgetRoot.SetActive(false);
                return;
            }

            MercenaryPhase phase = station.Phase;
            bool shouldShow = phase == MercenaryPhase.Running
                           || phase == MercenaryPhase.Ready
                           || phase == MercenaryPhase.Cooldown;

            if (widgetRoot.activeSelf != shouldShow)
                widgetRoot.SetActive(shouldShow);

            if (!shouldShow)
                return;

            if (phase == MercenaryPhase.Running)
            {
                _currentFill = station.ExpeditionProgress01;
                ApplyFill(_currentFill, RunningTop, RunningBottom);
                if (statusLabelText != null)
                {
                    statusLabelText.text = $"{station.ExpeditionElapsed:F1} / {station.ExpeditionDuration:F0}초";
                    statusLabelText.color = RunningText;
                }
            }
            else if (phase == MercenaryPhase.Ready)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
                Color c = Color.Lerp(ReadyDim, ReadyBright, pulse);
                _currentFill = 1f;
                ApplyFill(1f, c, ReadyDim);
                if (statusLabelText != null)
                {
                    statusLabelText.text = "결과 확인!";
                    statusLabelText.color = ReadyBright;
                }
            }
            else if (phase == MercenaryPhase.Cooldown)
            {
                float coolTotal = Mathf.Max(0.1f, GameManager.Instance != null
                    ? GameManager.Instance.GetEffectiveExpeditionCooldownSeconds()
                    : 3f);
                float remain = station.CooldownRemainingSeconds;
                _currentFill = Mathf.Clamp01(1f - remain / coolTotal);
                ApplyFill(_currentFill, CooldownTop, CooldownBottom);
                if (statusLabelText != null)
                {
                    statusLabelText.text = $"재정비 {remain:F1}초";
                    statusLabelText.color = new Color(0.84f, 0.90f, 0.96f, 1f);
                }
            }
        }

        private void ApplyFill(float fill01, Color top, Color bottom)
        {
            if (progressFillGradient != null)
                progressFillGradient.SetGradient(top, bottom);

            float clamped = Mathf.Clamp01(fill01);
            if (progressFillRect != null)
            {
                bool show = clamped > 0.005f;
                if (progressFillRect.gameObject.activeSelf != show)
                    progressFillRect.gameObject.SetActive(show);
                progressFillRect.anchorMin = Vector2.zero;
                progressFillRect.anchorMax = new Vector2(Mathf.Max(0.05f, clamped), 1f);
                progressFillRect.offsetMin = Vector2.zero;
                progressFillRect.offsetMax = Vector2.zero;
            }
            else if (progressFillImage != null)
            {
                progressFillImage.fillAmount = clamped;
                progressFillImage.color = top;
            }
        }
    }
}
