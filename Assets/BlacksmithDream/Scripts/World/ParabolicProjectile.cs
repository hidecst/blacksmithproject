using UnityEngine;

namespace BlacksmithDream.World
{
    public class ParabolicProjectile : MonoBehaviour
    {
        private Vector3 _start;
        private Vector3 _end;
        private float _arcHeight;
        private float _duration;
        private float _elapsed;
        private bool _active;

        public void Launch(Vector3 startPos, Vector3 endPos, float arcHeight, float duration)
        {
            _start = startPos;
            _end = endPos;
            _arcHeight = arcHeight;
            _duration = Mathf.Max(0.05f, duration);
            _elapsed = 0f;
            _active = true;
            transform.position = _start;
        }

        private void Update()
        {
            if (!_active) return;

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);

            Vector3 pos = Vector3.Lerp(_start, _end, t);
            pos.y += 4f * _arcHeight * t * (1f - t);
            transform.position = pos;
            transform.Rotate(240f * Time.deltaTime, 360f * Time.deltaTime, 0f);

            if (t >= 1f)
            {
                _active = false;
                Destroy(gameObject);
            }
        }
    }
}
