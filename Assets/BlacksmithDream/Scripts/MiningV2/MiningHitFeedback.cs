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
        [Header("Cart quantity sprites")]
        [SerializeField] private Image cartLabel;
        [SerializeField] private Sprite cartPlusOne;
        [SerializeField] private Sprite cartPlusTwo;
        [SerializeField] private Sprite cartPlusThree;
        [SerializeField] private Sprite cartPlusFour;
        [SerializeField, Min(1f)] private float cartHeight = 44f;
        [Header("Canvas reference units")]
        [SerializeField, Min(1f)] private float baseHeight = 46f;
        [SerializeField, Min(0.05f)] private float duration = 0.46f;
        [SerializeField, Min(0f)] private float rise = 34f;

        private Transform origin;
        private RectTransform parent;
        private Transform cartOrigin;
        private RectTransform cartParent;
        private float elapsed;
        private const float CartDelay = 0.055f;
        private const float CartDuration = 0.38f;
        private int activeOreCount;

        private void Awake()
        {
            parent = PrepareImage(label);
            cartParent = PrepareImage(cartLabel);
        }

        private static RectTransform PrepareImage(Image image)
        {
            if (image == null) return null;
            image.raycastTarget = false;
            image.enabled = false;
            return image.rectTransform.parent as RectTransform;
        }

        public void Play(int oreCount, Transform worldOrigin)
        {
            Play(oreCount, worldOrigin, null);
        }

        public void Play(int oreCount, Transform mineAnchor, Transform cartAnchor)
        {
            if (canvas == null || worldCamera == null || oreCount < 1 || oreCount > 4)
                return;

            activeOreCount = oreCount;
            elapsed = 0f;
            if (label != null) label.enabled = false;
            if (cartLabel != null) cartLabel.enabled = false;
            origin = SetSprite(label, parent, SelectSprite(oreCount, hit, good, great, perfect),
                baseHeight * (1f + 0.25f * (oreCount - 1))) ? mineAnchor : null;
            cartOrigin = SetSprite(cartLabel, cartParent,
                SelectSprite(oreCount, cartPlusOne, cartPlusTwo, cartPlusThree, cartPlusFour),
                cartHeight) ? cartAnchor : null;
            DrawFeedback();
        }

        private static Sprite SelectSprite(int count, Sprite one, Sprite two, Sprite three, Sprite four)
        {
            switch (count)
            {
                case 1: return one;
                case 2: return two;
                case 3: return three;
                default: return four;
            }
        }

        private static bool SetSprite(Image image, RectTransform container, Sprite sprite, float height)
        {
            if (image == null || container == null || sprite == null) return false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = container.pivot;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(height * sprite.rect.width / sprite.rect.height, height);
            image.sprite = sprite;
            return true;
        }

        private void LateUpdate()
        {
            if (origin == null && cartOrigin == null)
            {
                if (label != null) label.enabled = false;
                if (cartLabel != null) cartLabel.enabled = false;
                return;
            }

            elapsed += Time.deltaTime;
            DrawFeedback();
        }

        private void DrawFeedback()
        {
            if (elapsed >= duration) origin = null;
            if (elapsed >= CartDelay + CartDuration) cartOrigin = null;

            if (label != null)
            {
                label.enabled = false;
                if (origin != null && TryProject(origin, parent, out Vector2 mineCenter))
                {
                    float phase = Mathf.Clamp01(elapsed / duration);
                    Vector2 offset, scale;
                    float alpha;
                    float angle = 0f;
                    if (activeOreCount == 4)
                        SampleStamp(phase, out offset, out scale, out alpha);
                    else
                        SampleBubble(phase, out offset, out scale, out angle, out alpha);
                    DrawImage(label, mineCenter + offset, scale, angle, alpha);
                }
            }

            if (cartLabel != null)
            {
                cartLabel.enabled = false;
                if (elapsed >= CartDelay && cartOrigin != null &&
                    TryProject(cartOrigin, cartParent, out Vector2 cartCenter))
                {
                    float phase = Mathf.Clamp01((elapsed - CartDelay) / CartDuration);
                    float pop = phase < 0.22f
                        ? Mathf.SmoothStep(0.60f, 1.22f, phase / 0.22f)
                        : Mathf.SmoothStep(1.22f, 1f, (phase - 0.22f) / 0.26f);
                    float up = 24f * (1f - (1f - phase) * (1f - phase));
                    float alpha = 1f - Mathf.SmoothStep(0f, 1f, (phase - 0.52f) / 0.48f);
                    DrawImage(cartLabel, cartCenter + Vector2.up * up, Vector2.one * pop, 0f, alpha);
                }
            }
        }

        private bool TryProject(Transform anchor, RectTransform container, out Vector2 center)
        {
            center = Vector2.zero;
            if (worldCamera == null || canvas == null || container == null) return false;
            Vector3 screen = worldCamera.WorldToScreenPoint(anchor.position);
            if (screen.z <= 0f) return false;
            Canvas root = canvas.rootCanvas;
            Camera uiCamera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                container, new Vector2(screen.x, screen.y), uiCamera, out center);
        }

        private static void DrawImage(Image image, Vector2 position, Vector2 scale, float angle, float opacity)
        {
            RectTransform rect = image.rectTransform;
            rect.anchoredPosition = position;
            rect.localScale = new Vector3(scale.x, scale.y, 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            image.color = new Color(1f, 1f, 1f, opacity);
            image.enabled = true;
        }

        private void SampleBubble(float phase, out Vector2 offset, out Vector2 scale,
            out float angle, out float opacity)
        {
            float peak = activeOreCount == 1 ? 1.22f : activeOreCount == 2 ? 1.27f : 1.32f;
            float pop;
            if (phase < 0.17f)
                pop = Mathf.Lerp(0.38f, peak, 1f - Mathf.Pow(1f - phase / 0.17f, 3f));
            else if (phase < 0.32f)
                pop = Mathf.SmoothStep(peak, 0.93f, (phase - 0.17f) / 0.15f);
            else
                pop = Mathf.SmoothStep(0.93f, 1f, (phase - 0.32f) / 0.19f);
            float squash = 0.32f * (1f - Mathf.SmoothStep(0f, 1f, phase / 0.20f));
            scale = new Vector2(pop * (1f + squash), pop * (1f - squash));
            offset = Vector2.up * (rise * (1f - (1f - phase) * (1f - phase)));
            angle = 0f;
            opacity = 1f - Mathf.SmoothStep(0f, 1f, (phase - 0.52f) / 0.48f);

            if (activeOreCount == 1) return;

            float shakePhase = Mathf.Clamp01((phase - 0.10f) / 0.44f);
            float remaining = 1f - shakePhase;
            float wiggle = Mathf.Sin(4f * Mathf.PI * shakePhase) * remaining * remaining;
            offset.x = wiggle * (activeOreCount == 2 ? 7f : 14f);
            angle = wiggle * (activeOreCount == 2 ? 3.2f : 7f);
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
                offset = Vector2.up * Mathf.Lerp(50f, 0f, drop);
                scale = new Vector2(
                    Mathf.Lerp(1.68f, 1.25f, drop),
                    Mathf.Lerp(1.68f, 0.65f, drop));
            }
            else if (phase < Rebound)
            {
                float rebound = (phase - Impact) / (Rebound - Impact);
                offset = Vector2.up * Mathf.SmoothStep(0f, 7f, rebound);
                scale = new Vector2(
                    Mathf.SmoothStep(1.25f, 0.94f, rebound),
                    Mathf.SmoothStep(0.65f, 1.13f, rebound));
            }
            else
            {
                float settle = (phase - Rebound) / (Settle - Rebound);
                offset = Vector2.up * Mathf.SmoothStep(7f, 0f, settle);
                scale = new Vector2(
                    Mathf.SmoothStep(0.94f, 1f, settle),
                    Mathf.SmoothStep(1.13f, 1f, settle));
            }

            opacity = 1f - Mathf.SmoothStep(0f, 1f, (phase - 0.70f) / 0.30f);
        }

        private void OnDisable()
        {
            origin = cartOrigin = null;
            if (cartLabel != null) cartLabel.enabled = false;
            if (label != null) label.enabled = false;
        }
    }
}
