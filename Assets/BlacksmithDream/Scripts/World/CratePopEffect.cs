using UnityEngine;

namespace BlacksmithDream.World
{
    public class CratePopEffect : MonoBehaviour
    {
        private Vector3 _start;
        private Vector3 _end;
        private Vector3 _targetScale;
        private float _duration;
        private float _elapsed;
        private bool _playing;

        public void Play(Vector3 startPos, Vector3 endPos, Vector3 targetScale, float duration)
        {
            _start = startPos;
            _end = endPos;
            _targetScale = targetScale;
            _duration = Mathf.Max(0.08f, duration);
            _elapsed = 0f;
            _playing = true;
            transform.position = _start;
            transform.localScale = Vector3.one * 0.05f;
        }

        private void Update()
        {
            if (!_playing) return;

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);

            // Bubble pop scale curve with overshoot
            float overshoot = 1f + Mathf.Sin(t * Mathf.PI) * 0.35f;
            float scaleT = Mathf.SmoothStep(0f, 1f, t) * overshoot;
            transform.localScale = _targetScale * Mathf.Min(1.25f, scaleT);

            Vector3 pos = Vector3.Lerp(_start, _end, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * 0.9f;
            transform.position = pos;

            if (t >= 1f)
            {
                transform.position = _end;
                transform.localScale = _targetScale;
                _playing = false;
            }
        }
    }
}
