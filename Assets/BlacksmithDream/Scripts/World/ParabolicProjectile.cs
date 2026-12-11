using UnityEngine;

namespace BlacksmithDream.World
{
    public class ParabolicProjectile : MonoBehaviour
    {
        private Vector3 _start;
        private Vector3 _end;
        private Vector3 _baseScale;
        private Transform _dynamicEndTarget;
        private float _arcHeight;
        private float _duration;
        private float _endScaleFactor;
        private float _elapsed;
        private bool _active;

        public void Launch(
            Vector3 startPos,
            Vector3 endPos,
            float arcHeight,
            float duration,
            Transform dynamicEndTarget = null,
            float endScaleFactor = 0.6f)
        {
            _start = startPos;
            _end = endPos;
            _dynamicEndTarget = dynamicEndTarget;
            _baseScale = transform.localScale;
            _arcHeight = arcHeight;
            _duration = Mathf.Max(0.05f, duration);
            _endScaleFactor = Mathf.Clamp(endScaleFactor, 0.2f, 1.2f);
            _elapsed = 0f;
            _active = true;
            transform.position = _start;
        }

        private void Update()
        {
            if (!_active) return;

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);

            Vector3 targetEnd = _dynamicEndTarget != null ? _dynamicEndTarget.position : _end;
            Vector3 pos = Vector3.Lerp(_start, targetEnd, t);
            pos.y += 4f * _arcHeight * t * (1f - t);
            transform.position = pos;

            // Subtle pop at mid-air and tuck scale at arrival so the ore chunk reads clearly in quarter-view
            float scaleMul = t < 0.7f
                ? Mathf.Lerp(0.88f, 1.08f, Mathf.Sin((t / 0.7f) * Mathf.PI * 0.5f))
                : Mathf.Lerp(1.08f, _endScaleFactor, (t - 0.7f) / 0.3f);
            transform.localScale = _baseScale * scaleMul;

            transform.Rotate(200f * Time.deltaTime, 300f * Time.deltaTime, 0f, Space.Self);

            if (t >= 1f)
            {
                _active = false;
                Destroy(gameObject);
            }
        }
    }
}
