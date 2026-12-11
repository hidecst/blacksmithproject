using BlacksmithDream.World;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    public class ShopProgressBarUI : MonoBehaviour
    {
        [SerializeField] private ShopStation shopStation;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private RectTransform barRoot;
        [SerializeField] private Image fillImage;
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, 2.4f, 0f);

        private void Awake()
        {
            if (shopStation == null)
                shopStation = FindAnyObjectByType<ShopStation>();

            if (barRoot != null)
                barRoot.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (shopStation == null || barRoot == null || canvasRect == null)
                return;

            bool show = shopStation.IsSelling;
            if (barRoot.gameObject.activeSelf != show)
                barRoot.gameObject.SetActive(show);

            if (!show)
                return;

            if (fillImage != null)
                fillImage.fillAmount = shopStation.TickProgress01;

            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 worldPos = shopStation.ProgressBarAnchor.position + worldOffset;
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
