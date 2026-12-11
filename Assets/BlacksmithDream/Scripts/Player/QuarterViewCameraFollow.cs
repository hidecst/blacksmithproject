using BlacksmithDream.Core;
using UnityEngine;

namespace BlacksmithDream.Player
{
    public class QuarterViewCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 fallbackOffset = new Vector3(0f, 12.5f, -9.2f);
        [SerializeField] private Vector3 fallbackLookOffset = new Vector3(0f, 0.7f, 0.6f);
        [SerializeField] private float fallbackSmooth = 8f;

        public void SetTarget(Transform followTarget)
        {
            target = followTarget;
            SnapToTarget();
        }

        private void Start()
        {
            SnapToTarget();
        }

        private void LateUpdate()
        {
            if (target == null) return;

            var cfg = GameManager.Instance != null ? GameManager.Instance.Config : null;
            Vector3 offset = cfg != null ? cfg.cameraOffset : fallbackOffset;
            Vector3 lookOffset = cfg != null ? cfg.cameraLookOffset : fallbackLookOffset;
            float smooth = cfg != null ? cfg.cameraFollowSmooth : fallbackSmooth;

            Vector3 desiredPos = target.position + offset;
            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-smooth * Time.deltaTime));
            transform.LookAt(target.position + lookOffset, Vector3.up);
        }

        public void SnapToTarget()
        {
            if (target == null) return;

            var cfg = GameManager.Instance != null ? GameManager.Instance.Config : null;
            Vector3 offset = cfg != null ? cfg.cameraOffset : fallbackOffset;
            Vector3 lookOffset = cfg != null ? cfg.cameraLookOffset : fallbackLookOffset;

            transform.position = target.position + offset;
            transform.LookAt(target.position + lookOffset, Vector3.up);
        }
    }
}
