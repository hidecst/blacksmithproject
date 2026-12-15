using BlacksmithDream.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    /// <summary>
    /// Bottom-right vertical camera zoom scroll/slider widget.
    /// - 100% (top): default camera distance (1.0x, maximum magnification)
    /// - 20% (bottom): 5.0x zoom-out distance
    /// Synchronizes bidirectionally with QuarterViewCameraFollow (UI drag + mouse wheel scroll).
    /// </summary>
    public class CameraZoomUiWidget : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private QuarterViewCameraFollow cameraFollow;
        [SerializeField] private Slider zoomSlider;
        [SerializeField] private TMP_Text percentText;

        public Slider ZoomSlider => zoomSlider;
        public string PercentLabelText => percentText != null ? percentText.text : string.Empty;
        public float DisplayedZoomPercent => zoomSlider != null ? zoomSlider.value : QuarterViewCameraFollow.MaxZoomPercent;

        private bool _subscribedCamera;
        private bool _subscribedSlider;

        private void OnEnable()
        {
            TryBind();
            SyncFromCamera();
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void Start()
        {
            TryBind();
            SyncFromCamera();
        }

        private void TryBind()
        {
            if (cameraFollow == null)
                cameraFollow = FindAnyObjectByType<QuarterViewCameraFollow>();

            if (zoomSlider != null)
            {
                zoomSlider.minValue = QuarterViewCameraFollow.MinZoomPercent;
                zoomSlider.maxValue = QuarterViewCameraFollow.MaxZoomPercent;
                zoomSlider.wholeNumbers = true;

                if (!_subscribedSlider)
                {
                    zoomSlider.onValueChanged.AddListener(HandleSliderValueChanged);
                    _subscribedSlider = true;
                }
            }

            if (cameraFollow != null && !_subscribedCamera)
            {
                cameraFollow.OnZoomPercentChanged += HandleCameraZoomChanged;
                _subscribedCamera = true;
            }
        }

        private void Unbind()
        {
            if (zoomSlider != null && _subscribedSlider)
            {
                zoomSlider.onValueChanged.RemoveListener(HandleSliderValueChanged);
                _subscribedSlider = false;
            }

            if (cameraFollow != null && _subscribedCamera)
            {
                cameraFollow.OnZoomPercentChanged -= HandleCameraZoomChanged;
                _subscribedCamera = false;
            }
        }

        private void HandleSliderValueChanged(float value)
        {
            if (cameraFollow == null)
                cameraFollow = FindAnyObjectByType<QuarterViewCameraFollow>();

            if (cameraFollow != null)
                cameraFollow.SetZoomPercent(value);

            UpdateLabel(value);
        }

        private void HandleCameraZoomChanged(float percent)
        {
            float clamped = Mathf.Clamp(percent, QuarterViewCameraFollow.MinZoomPercent, QuarterViewCameraFollow.MaxZoomPercent);
            if (zoomSlider != null)
                zoomSlider.SetValueWithoutNotify(Mathf.Round(clamped));
            UpdateLabel(clamped);
        }

        private void SyncFromCamera()
        {
            float pct = cameraFollow != null ? cameraFollow.ZoomPercent : QuarterViewCameraFollow.MaxZoomPercent;
            HandleCameraZoomChanged(pct);
        }

        private void UpdateLabel(float percent)
        {
            if (percentText != null)
                percentText.text = $"{Mathf.RoundToInt(Mathf.Clamp(percent, QuarterViewCameraFollow.MinZoomPercent, QuarterViewCameraFollow.MaxZoomPercent))}%";
        }
    }
}
