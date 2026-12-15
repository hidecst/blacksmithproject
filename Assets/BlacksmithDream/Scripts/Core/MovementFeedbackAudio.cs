using UnityEngine;

namespace BlacksmithDream.Core
{
    public enum GroundSurfaceType
    {
        Grass,
        Dirt,
        StonePlaza
    }

    /// <summary>
    /// Lightweight self-authored procedural SFX synthesizer & pooled AudioSource manager
    /// for movement feedback (footsteps, WorkPad impact, 10-crate full chime, Stage C boost whoosh).
    /// Zero external audio asset dependencies and zero per-step allocation.
    /// </summary>
    public class MovementFeedbackAudio : MonoBehaviour
    {
        public static MovementFeedbackAudio Instance { get; private set; }

        private const int SampleRate = 22050;
        private const int PoolSize = 4;
        private const float MinFootstepInterval = 0.085f;

        private AudioSource[] _sources;
        private int _nextSourceIdx;

        private AudioClip _footstepDirtClip;
        private AudioClip _footstepStoneClip;
        private AudioClip _footstepGrassClip;
        private AudioClip _padImpactClip;
        private AudioClip _maxCrateChimeClip;
        private AudioClip _boostWhooshClip;
        private AudioClip _saleTickClip;
        private AudioClip _saleCompleteClip;

        private float _lastFootstepUnscaledTime = -10f;

        public int FootstepPlayCount { get; private set; }
        public int PadImpactPlayCount { get; private set; }
        public int MaxCrateChimePlayCount { get; private set; }
        public int BoostWhooshPlayCount { get; private set; }
        public int SaleTickPlayCount { get; private set; }
        public int SaleCompletePlayCount { get; private set; }
        public float LastSaleTickPitch { get; private set; }

        public static MovementFeedbackAudio GetOrCreate()
        {
            if (Instance != null)
                return Instance;

            var existing = FindAnyObjectByType<MovementFeedbackAudio>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            var go = new GameObject("MovementFeedbackAudio");
            Instance = go.AddComponent<MovementFeedbackAudio>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializePoolAndClips();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            DestroyClipSafe(_footstepDirtClip);
            DestroyClipSafe(_footstepStoneClip);
            DestroyClipSafe(_footstepGrassClip);
            DestroyClipSafe(_padImpactClip);
            DestroyClipSafe(_maxCrateChimeClip);
            DestroyClipSafe(_boostWhooshClip);
            DestroyClipSafe(_saleTickClip);
            DestroyClipSafe(_saleCompleteClip);
        }

        public void ResetCounters()
        {
            FootstepPlayCount = 0;
            PadImpactPlayCount = 0;
            MaxCrateChimePlayCount = 0;
            BoostWhooshPlayCount = 0;
            SaleTickPlayCount = 0;
            SaleCompletePlayCount = 0;
            LastSaleTickPitch = 1f;
            _lastFootstepUnscaledTime = -10f;
        }

        private void InitializePoolAndClips()
        {
            if (_sources == null || _sources.Length != PoolSize)
            {
                _sources = new AudioSource[PoolSize];
                for (int i = 0; i < PoolSize; i++)
                {
                    var src = gameObject.AddComponent<AudioSource>();
                    src.playOnAwake = false;
                    src.loop = false;
                    src.spatialBlend = 0f; // crisp consistent 2D mobile casual feedback
                    _sources[i] = src;
                }
            }

            if (_footstepDirtClip == null)
                _footstepDirtClip = SynthesizeFootstep("SFX_Footstep_Dirt", duration: 0.068f, baseFreq: 165f, noiseMix: 0.62f, decay: 46f, seed: 101);
            if (_footstepStoneClip == null)
                _footstepStoneClip = SynthesizeFootstep("SFX_Footstep_Stone", duration: 0.056f, baseFreq: 265f, noiseMix: 0.45f, decay: 64f, seed: 202);
            if (_footstepGrassClip == null)
                _footstepGrassClip = SynthesizeFootstep("SFX_Footstep_Grass", duration: 0.072f, baseFreq: 130f, noiseMix: 0.72f, decay: 40f, seed: 303);
            if (_padImpactClip == null)
                _padImpactClip = SynthesizePadImpact("SFX_WorkPad_Impact");
            if (_maxCrateChimeClip == null)
                _maxCrateChimeClip = SynthesizeMaxCrateChime("SFX_MaxCrate_Chime");
            if (_boostWhooshClip == null)
                _boostWhooshClip = SynthesizeBoostWhoosh("SFX_Boost_Whoosh");
            if (_saleTickClip == null)
                _saleTickClip = SynthesizeSaleTick("SFX_Sale_Tick");
            if (_saleCompleteClip == null)
                _saleCompleteClip = SynthesizeSaleComplete("SFX_Sale_Complete");
        }

        public void PlayFootstep(GroundSurfaceType surface, float volume, float pitchMin, float pitchMax)
        {
            if (Time.unscaledTime - _lastFootstepUnscaledTime < MinFootstepInterval)
                return;

            _lastFootstepUnscaledTime = Time.unscaledTime;
            InitializePoolAndClips();

            AudioClip clip;
            float surfaceGain;
            switch (surface)
            {
                case GroundSurfaceType.StonePlaza:
                    clip = _footstepStoneClip;
                    surfaceGain = 1.05f;
                    break;
                case GroundSurfaceType.Grass:
                    clip = _footstepGrassClip;
                    surfaceGain = 0.82f;
                    break;
                default:
                    clip = _footstepDirtClip;
                    surfaceGain = 1.0f;
                    break;
            }

            float pitch = Random.Range(Mathf.Min(pitchMin, pitchMax), Mathf.Max(pitchMin, pitchMax));
            PlayOnPool(clip, Mathf.Clamp01(volume * surfaceGain), pitch);
            FootstepPlayCount++;
        }

        public void PlayPadImpact(float volume)
        {
            InitializePoolAndClips();
            float pitch = Random.Range(0.97f, 1.03f);
            PlayOnPool(_padImpactClip, Mathf.Clamp01(volume), pitch);
            PadImpactPlayCount++;
        }

        public void PlayMaxCrateChime(float volume)
        {
            InitializePoolAndClips();
            PlayOnPool(_maxCrateChimeClip, Mathf.Clamp01(volume), 1.0f);
            MaxCrateChimePlayCount++;
        }

        public void PlayBoostWhoosh(float volume)
        {
            InitializePoolAndClips();
            PlayOnPool(_boostWhooshClip, Mathf.Clamp01(volume), Random.Range(0.98f, 1.06f));
            BoostWhooshPlayCount++;
        }

        public void PlaySaleTick(int saleIndexZeroBased, float startPitch, float pitchStep, float maxPitch, float volume)
        {
            InitializePoolAndClips();
            float pitch = Mathf.Clamp(startPitch + Mathf.Max(0, saleIndexZeroBased) * pitchStep, 0.8f, Mathf.Max(startPitch, maxPitch));
            LastSaleTickPitch = pitch;
            PlayOnPool(_saleTickClip, Mathf.Clamp01(volume), pitch);
            SaleTickPlayCount++;
        }

        public void PlaySaleComplete(float volume)
        {
            InitializePoolAndClips();
            PlayOnPool(_saleCompleteClip, Mathf.Clamp01(volume), 1.0f);
            SaleCompletePlayCount++;
        }

        private void PlayOnPool(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || _sources == null || _sources.Length == 0 || volume <= 0.001f)
                return;

            AudioSource src = _sources[_nextSourceIdx];
            _nextSourceIdx = (_nextSourceIdx + 1) % _sources.Length;
            src.Stop();
            src.clip = clip;
            src.pitch = pitch;
            src.volume = volume;
            src.Play();
        }

        private static AudioClip SynthesizeFootstep(string clipName, float duration, float baseFreq, float noiseMix, float decay, int seed)
        {
            int samples = Mathf.Max(256, Mathf.RoundToInt(SampleRate * duration));
            var data = new float[samples];
            var rng = new System.Random(seed);
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * decay) * Mathf.Clamp01(t * 260f);
                float toneFreq = baseFreq * Mathf.Exp(-t * 14f);
                float thud = Mathf.Sin(2f * Mathf.PI * toneFreq * t);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Simple dry one-pole filter to shape short gritty dust/boot crunch
                lp = Mathf.Lerp(lp, white, 0.42f);
                float sample = (thud * (1f - noiseMix) + lp * noiseMix) * env * 0.65f;
                data[i] = Mathf.Clamp(sample, -1f, 1f);
            }

            var clip = AudioClip.Create(clipName, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizePadImpact(string clipName)
        {
            const float duration = 0.115f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[samples];
            var rng = new System.Random(404);
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float attack = Mathf.Clamp01(t * 360f);
                float lowEnv = Mathf.Exp(-t * 28f) * attack;
                float clickEnv = Mathf.Exp(-t * 95f) * attack;

                float lowBody = Mathf.Sin(2f * Mathf.PI * (145f * Mathf.Exp(-t * 9f)) * t);
                float warmMid = Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.35f;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, white, 0.55f);

                float sample = (lowBody * 0.65f + warmMid) * lowEnv + lp * 0.25f * clickEnv;
                data[i] = Mathf.Clamp(sample * 0.72f, -1f, 1f);
            }

            var clip = AudioClip.Create(clipName, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeMaxCrateChime(string clipName)
        {
            const float duration = 0.28f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                // Bright 2-note ascending forge chime (A5 -> E6)
                float note1Env = Mathf.Exp(-t * 14f) * Mathf.Clamp01(t * 220f);
                float note1 = (Mathf.Sin(2f * Mathf.PI * 880f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * 1760f * t)) * note1Env;

                float t2 = t - 0.065f;
                float note2 = 0f;
                if (t2 > 0f)
                {
                    float note2Env = Mathf.Exp(-t2 * 11f) * Mathf.Clamp01(t2 * 220f);
                    note2 = (Mathf.Sin(2f * Mathf.PI * 1318.5f * t2) + 0.30f * Mathf.Sin(2f * Mathf.PI * 2637f * t2)) * note2Env;
                }

                data[i] = Mathf.Clamp((note1 * 0.42f + note2 * 0.48f), -1f, 1f);
            }

            var clip = AudioClip.Create(clipName, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeBoostWhoosh(string clipName)
        {
            const float duration = 0.22f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[samples];
            var rng = new System.Random(505);
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float norm = t / duration;
                float env = Mathf.Sin(norm * Mathf.PI) * Mathf.Exp(-t * 4f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float cutoff = Mathf.Lerp(0.18f, 0.55f, norm);
                lp = Mathf.Lerp(lp, white, cutoff);
                float tone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(260f, 520f, norm) * t) * 0.25f;
                data[i] = Mathf.Clamp((lp * 0.55f + tone) * env * 0.65f, -1f, 1f);
            }

            var clip = AudioClip.Create(clipName, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeSaleTick(string clipName)
        {
            const float duration = 0.12f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 28f) * Mathf.Clamp01(t * 320f);
                // Crisp light coin clink (E6 + B6 overtone)
                float tone = Mathf.Sin(2f * Mathf.PI * 1318.5f * t) * 0.55f
                           + Mathf.Sin(2f * Mathf.PI * 1975.5f * t) * 0.30f;
                data[i] = Mathf.Clamp(tone * env * 0.72f, -1f, 1f);
            }

            var clip = AudioClip.Create(clipName, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeSaleComplete(string clipName)
        {
            const float duration = 0.34f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float n1 = Mathf.Sin(2f * Mathf.PI * 1046.5f * t) * Mathf.Exp(-t * 14f) * Mathf.Clamp01(t * 240f);
                float t2 = t - 0.055f;
                float n2 = t2 > 0f ? Mathf.Sin(2f * Mathf.PI * 1318.5f * t2) * Mathf.Exp(-t2 * 13f) * Mathf.Clamp01(t2 * 240f) : 0f;
                float t3 = t - 0.11f;
                float n3 = t3 > 0f ? (Mathf.Sin(2f * Mathf.PI * 1568.0f * t3) + 0.35f * Mathf.Sin(2f * Mathf.PI * 3136.0f * t3)) * Mathf.Exp(-t3 * 10f) * Mathf.Clamp01(t3 * 240f) : 0f;
                data[i] = Mathf.Clamp((n1 * 0.34f + n2 * 0.36f + n3 * 0.44f), -1f, 1f);
            }

            var clip = AudioClip.Create(clipName, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static void DestroyClipSafe(AudioClip clip)
        {
            if (clip != null)
                Destroy(clip);
        }
    }
}
