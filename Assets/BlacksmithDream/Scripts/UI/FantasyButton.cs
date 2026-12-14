using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    /// <summary>
    /// Reusable Casual Fantasy 3D-lipped button component matching Figma Button/Primary, Secondary, Confirm.
    /// Uses Time.unscaledDeltaTime for press depression so touch feedback stays responsive while Time.timeScale == 0.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class FantasyButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Header("References")]
        [SerializeField] private Button button;
        [SerializeField] private RectTransform faceRect;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Press Feedback")]
        [SerializeField] private float pressOffsetY = -5f;
        [SerializeField] private float pressScale = 0.985f;
        [SerializeField] private float pressLerpSpeed = 28f;
        [SerializeField] private float disabledAlpha = 0.48f;

        public Button Button => button != null ? button : (button = GetComponent<Button>());
        public TMP_Text Label => labelText;

        private Vector2 _baseFacePos;
        private bool _baseCaptured;
        private bool _isPressed;
        private float _pressBlend;

        private void Awake()
        {
            if (button == null)
                button = GetComponent<Button>();
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
            CaptureBaseFacePos();
            ApplyInteractableVisual();
        }

        private void OnEnable()
        {
            _isPressed = false;
            _pressBlend = 0f;
            CaptureBaseFacePos();
            ApplyPressTransform(0f);
            ApplyInteractableVisual();
        }

        private void CaptureBaseFacePos()
        {
            if (!_baseCaptured && faceRect != null)
            {
                _baseFacePos = faceRect.anchoredPosition;
                _baseCaptured = true;
            }
        }

        public void SetLabel(string text)
        {
            if (labelText != null)
                labelText.text = text;
        }

        public void SetInteractable(bool interactable)
        {
            if (Button != null)
                Button.interactable = interactable;
            if (!interactable)
                _isPressed = false;
            ApplyInteractableVisual();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Button != null && Button.interactable)
                _isPressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isPressed = false;
        }

        private void Update()
        {
            ApplyInteractableVisual();

            float target = (_isPressed && Button != null && Button.interactable) ? 1f : 0f;
            if (!Mathf.Approximately(_pressBlend, target))
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                _pressBlend = Mathf.MoveTowards(_pressBlend, target, dt * pressLerpSpeed);
                ApplyPressTransform(_pressBlend);
            }
        }

        private void ApplyPressTransform(float blend)
        {
            if (faceRect != null && _baseCaptured)
            {
                faceRect.anchoredPosition = _baseFacePos + new Vector2(0f, pressOffsetY * blend);
            }
            float s = Mathf.Lerp(1f, pressScale, blend);
            transform.localScale = new Vector3(s, s, 1f);
        }

        private void ApplyInteractableVisual()
        {
            if (canvasGroup != null && Button != null)
            {
                float targetAlpha = Button.interactable ? 1f : disabledAlpha;
                if (!Mathf.Approximately(canvasGroup.alpha, targetAlpha))
                    canvasGroup.alpha = targetAlpha;
            }
        }
    }
}
