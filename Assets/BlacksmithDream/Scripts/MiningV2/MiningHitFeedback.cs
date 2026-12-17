using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.MiningV2
{
    [DisallowMultipleComponent]
    public sealed class MiningHitFeedback : MonoBehaviour
    {
        [Header("Canvas and projection")]
        [SerializeField] private Image label;
        [SerializeField] private Canvas canvas;
        [SerializeField] private Camera worldCamera;
        [Header("Sprites in order from one to four ore")]
        [SerializeField] private Sprite hit;
        [SerializeField] private Sprite good;
        [SerializeField] private Sprite great;
        [SerializeField] private Sprite perfect;
        [Header("Canvas reference units")]
        [SerializeField, Min(1f)] private float baseHeight = 46f;
        [SerializeField, Min(0.05f)] private float duration = 0.46f;
        [SerializeField, Min(0f)] private float rise = 34f;

        private Transform origin;
        private RectTransform parent;
        private float elapsed;
        private int activeOreCount;

        private void Awake()
        {
            if (label == null) return;
            parent = label.rectTransform.parent as RectTransform;
            label.raycastTarget = false;
            label.enabled = false;
        }

        public void Play(int oreCount, Transform worldOrigin)
        {
            if (label == null || canvas == null || worldCamera == null ||
                parent == null || worldOrigin == null || oreCount < 1 || oreCount > 4)
                return;

            Sprite sprite = oreCount == 1 ? hit : oreCount == 2 ? good : oreCount == 3 ? great : perfect;
            if (sprite == null) return;

            float height = baseHeight * (1f + 0.25f * (oreCount - 1));
            RectTransform rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = parent.pivot;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(height * sprite.rect.width / sprite.rect.height, height);
            label.sprite = sprite;
            activeOreCount = oreCount;
            origin = worldOrigin;
            elapsed = 0f;
            Draw();
        }

        private void LateUpdate()
        {
            if (origin == null)
            {
                if (label != null && label.enabled) label.enabled = false;
                return;
            }

            elapsed += Time.deltaTime;
            if (elapsed >= duration)
            {
                origin = null;
                label.enabled = false;
                return;
            }

            Draw();
        }

        private void Draw()
        {
            Vector3 screen = worldCamera.WorldToScreenPoint(origin.position);
            Camera uiCamera = canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null : canvas.rootCanvas.worldCamera;

            if (screen.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parent, new Vector2(screen.x, screen.y), uiCamera, out Vector2 center))
            {
                label.enabled = false;
                return;
            }

            float phase = Mathf.Clamp01(elapsed / duration);
            float opacity;
            Vector2 offset, scale;
            float angle;
            if (activeOreCount == 4)
            {
                SampleStamp(phase, out offset, out scale, out opacity);
                angle = 0f;
            }
            else
            {
                SampleBubble(phase, out offset, out scale, out angle, out opacity);
            }

            RectTransform rect = label.rectTransform;
            rect.anchoredPosition = center + offset;
            rect.localScale = new Vector3(scale.x, scale.y, 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            label.color = new Color(1f, 1f, 1f, opacity);
            label.enabled = true;
        }

        private void SampleBubble(float phase, out Vector2 offset, out Vector2 scale,
            out float angle, out float opacity)
        {
            float pop = phase < 0.19f
                ? Mathf.SmoothStep(0.58f, 1.11f, phase / 0.19f)
                : Mathf.SmoothStep(1.11f, 1f, (phase - 0.19f) / 0.27f);
            float squash = 0.18f * (1f - Mathf.SmoothStep(0f, 1f, phase / 0.33f));
            scale = new Vector2(pop * (1f + squash), pop * (1f - squash));
            offset = Vector2.up * (rise * (1f - (1f - phase) * (1f - phase)));
            angle = 0f;
            opacity = 1f - Mathf.SmoothStep(0f, 1f, (phase - 0.52f) / 0.48f);

            if (activeOreCount == 1) return;

            float shakePhase = Mathf.Clamp01((phase - 0.10f) / 0.44f);
            float remaining = 1f - shakePhase;
            float wiggle = Mathf.Sin(4f * Mathf.PI * shakePhase) * remaining * remaining;
            offset.x = wiggle * (activeOreCount == 2 ? 4f : 9f);
            angle = wiggle * (activeOreCount == 2 ? 2f : 5f);
        }

        private static void SampleStamp(float phase, out Vector2 offset, out Vector2 scale,
            out float opacity)
        {
            const float Impact = 0.19f;
            const float Rebound = 0.36f;
            const float Settle = 0.56f;
            if (phase < Impact)
            {
                float approach = phase / Impact;
                float drop = approach * approach;
                offset = Vector2.up * Mathf.Lerp(34f, 0f, drop);
                scale = new Vector2(
                    Mathf.Lerp(1.54f, 1.17f, drop),
                    Mathf.Lerp(1.54f, 0.78f, drop));
            }
            else if (phase < Rebound)
            {
                float rebound = (phase - Impact) / (Rebound - Impact);
                offset = Vector2.up * Mathf.SmoothStep(0f, 4f, rebound);
                scale = new Vector2(
                    Mathf.SmoothStep(1.17f, 0.96f, rebound),
                    Mathf.SmoothStep(0.78f, 1.06f, rebound));
            }
            else
            {
                float settle = (phase - Rebound) / (Settle - Rebound);
                offset = Vector2.up * Mathf.SmoothStep(4f, 0f, settle);
                scale = new Vector2(
                    Mathf.SmoothStep(0.96f, 1f, settle),
                    Mathf.SmoothStep(1.06f, 1f, settle));
            }

            opacity = 1f - Mathf.SmoothStep(0f, 1f, (phase - 0.70f) / 0.30f);
        }

        private void OnDisable()
        {
            origin = null;
            if (label != null) label.enabled = false;
        }
    }
}
