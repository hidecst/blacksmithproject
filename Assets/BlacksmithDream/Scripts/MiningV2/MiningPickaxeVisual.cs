using UnityEngine;

namespace BlacksmithDream.MiningV2
{
    public sealed class MiningPickaxeVisual : MonoBehaviour
    {
        [SerializeField] private Transform swingPivot;
        [SerializeField] private Vector3 localSwingAxis = Vector3.right;
        [SerializeField, Range(-120f, 120f)] private float liftAngle = -65f;

        private Quaternion impactRotation;
        private Vector3 axis;

        private void Awake()
        {
            if (swingPivot == null) return;
            impactRotation = swingPivot.localRotation;
            axis = localSwingAxis.sqrMagnitude > 0f ? localSwingAxis.normalized : Vector3.right;
            Hide();
        }

        public void SetProgress(float normalizedTick)
        {
            if (swingPivot == null) return;
            float phase = Mathf.Clamp01(normalizedTick);
            const float peak = 0.64f;
            float lift = phase <= peak
                ? Mathf.SmoothStep(0f, 1f, phase / peak)
                : 1f - Mathf.Pow((phase - peak) / (1f - peak), 2f);
            swingPivot.localRotation = impactRotation * Quaternion.AngleAxis(liftAngle * lift, axis);
            swingPivot.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (swingPivot == null) return;
            swingPivot.localRotation = impactRotation;
            swingPivot.gameObject.SetActive(false);
        }
    }
}
