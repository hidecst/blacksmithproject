using BlacksmithDream.World;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    public class ForgeProgressBarUI : MonoBehaviour
    {
        [SerializeField] private ForgeStation forgeStation;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private RectTransform barRoot;
        [SerializeField] private Image fillImage;
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, 3.3f, 0f);

        private void Awake()
        {
            if (forgeStation == null)
                forgeStation = FindAnyObjectByType<ForgeStation>();

            if (barRoot != null)
                barRoot.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (forgeStation == null || barRoot == null || canvasRect == null)
                return;

            bool show = forgeStation.IsCrafting;
            if (barRoot.gameObject.activeSelf != show)
                barRoot.gameObject.SetActive(show);

            if (!show)
                return;

            if (fillImage != null)
                fillImage.fillAmount = forgeStation.TickProgress01;

            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 worldPos = forgeStation.ProgressBarAnchor.position + worldOffset;
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            if (screenPos.z < 0f)
            {
                barRoot.gameObject.SetActive(false);
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect, screenPos, null, out Vector2 localPos))
            {
                barRoot.anchoredPosition = localPos;
            }
        }
    }
}
