using BlacksmithDream.Core;
using BlacksmithDream.Player;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    public class DragJoystickUI : MonoBehaviour
    {
        [SerializeField] private BlacksmithController blacksmith;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private RectTransform ringTransform;
        [SerializeField] private RectTransform knobTransform;
        [SerializeField] private CanvasGroup canvasGroup;

        private void Awake()
        {
            if (blacksmith == null)
                blacksmith = FindAnyObjectByType<BlacksmithController>();

            if (canvasGroup != null)
                canvasGroup.alpha = 0f;
        }

        private void LateUpdate()
        {
            if (blacksmith == null || ringTransform == null || knobTransform == null || canvasRect == null)
                return;

            if (!blacksmith.IsDragging)
            {
                if (canvasGroup != null)
                    canvasGroup.alpha = 0f;
                return;
            }

            if (canvasGroup != null)
                canvasGroup.alpha = 0.85f;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect, blacksmith.DragOriginScreen, null, out Vector2 originLocal))
            {
                ringTransform.anchoredPosition = originLocal;
            }

            float maxVisualRadius = 75f;
            if (GameManager.Instance != null && GameManager.Instance.Config != null)
                maxVisualRadius = Mathf.Clamp(GameManager.Instance.Config.dragJoystickRadius * 0.72f, 45f, 110f);

            knobTransform.anchoredPosition = blacksmith.MoveInput * maxVisualRadius;
        }
    }
}
