using BlacksmithDream.Core;
using BlacksmithDream.World;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    /// <summary>
    /// Bottom-right HUD expedition tracker that mirrors the 3 o'clock Mercenary Office timer.
    /// Hidden while Idle; displays red expedition icon + filling progress bar during Running,
    /// pulses bright green when Ready (directing player back to 3 o'clock), and shows cooldown timer.
    /// </summary>
    public class ExpeditionHudWidget : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MercenaryOfficeStation station;
        [SerializeField] private GameObject widgetRoot;
        [SerializeField] private Image badgeCircleImage;
        [SerializeField] private Text badgeIconText;
        [SerializeField] private Image progressFillImage;
        [SerializeField] private Text statusLabelText;

        [Header("Colors")]
        [SerializeField] private Color runningBadgeColor = new Color(0.80f, 0.22f, 0.20f, 1f);
        [SerializeField] private Color runningBarColor = new Color(0.91f, 0.74f, 0.29f, 1f);
        [SerializeField] private Color readyBrightColor = new Color(0.42f, 1.0f, 0.46f, 1f);
        [SerializeField] private Color readyDimColor = new Color(0.18f, 0.62f, 0.24f, 1f);
        [SerializeField] private Color cooldownColor = new Color(0.46f, 0.50f, 0.56f, 1f);

        private bool _subscribed;

        public bool IsWidgetVisible => widgetRoot != null && widgetRoot.activeSelf;
        public float DisplayedFillAmount => progressFillImage != null ? progressFillImage.fillAmount : 0f;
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

        private void HandlePhaseChanged(MercenaryPhase _)
        {
            UpdateVisual();
        }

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
                if (badgeCircleImage != null) badgeCircleImage.color = runningBadgeColor;
                if (badgeIconText != null) badgeIconText.text = "원정";
                if (progressFillImage != null)
                {
                    progressFillImage.fillAmount = station.ExpeditionProgress01;
                    progressFillImage.color = runningBarColor;
                }
                if (statusLabelText != null)
                {
                    statusLabelText.text = $"원정 {station.ExpeditionRemainingSeconds:F1}초";
                    statusLabelText.color = Color.white;
                }
            }
            else if (phase == MercenaryPhase.Ready)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
                Color c = Color.Lerp(readyDimColor, readyBrightColor, pulse);
                if (badgeCircleImage != null) badgeCircleImage.color = c;
                if (badgeIconText != null) badgeIconText.text = "완료";
                if (progressFillImage != null)
                {
                    progressFillImage.fillAmount = 1f;
                    progressFillImage.color = c;
                }
                if (statusLabelText != null)
                {
                    statusLabelText.text = "원정 완료! (3시)";
                    statusLabelText.color = readyBrightColor;
                }
            }
            else if (phase == MercenaryPhase.Cooldown)
            {
                float coolTotal = Mathf.Max(0.1f, GameManager.Instance != null
                    ? GameManager.Instance.GetEffectiveExpeditionCooldownSeconds()
                    : 3f);
                float remain = station.CooldownRemainingSeconds;
                float fill = Mathf.Clamp01(1f - remain / coolTotal);

                if (badgeCircleImage != null) badgeCircleImage.color = cooldownColor;
                if (badgeIconText != null) badgeIconText.text = "대기";
                if (progressFillImage != null)
                {
                    progressFillImage.fillAmount = fill;
                    progressFillImage.color = cooldownColor;
                }
                if (statusLabelText != null)
                {
                    statusLabelText.text = $"재정비 {remain:F1}초";
                    statusLabelText.color = new Color(0.84f, 0.87f, 0.90f, 1f);
                }
            }
        }
    }
}
