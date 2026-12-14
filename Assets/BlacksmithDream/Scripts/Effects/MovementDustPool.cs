using BlacksmithDream.Core;
using BlacksmithDream.Data;
using UnityEngine;

namespace BlacksmithDream.Effects
{
    /// <summary>
    /// Pooled zero-allocation URP cartoon dust & golden glint particle manager for movement feedback:
    /// - 3.1 Footstep cartoon dust (surface-tinted for Grass / Dirt / StonePlaza)
    /// - 3.2 Start/Brake puffs & Stage C boost trail puffs
    /// - 3.3 10-crate full-stack top sparkle
    /// - 3.4 WorkPad landing rim dust
    /// </summary>
    public class MovementDustPool : MonoBehaviour
    {
        public static MovementDustPool Instance { get; private set; }

        private ParticleSystem _dustPs;
        private ParticleSystem _sparklePs;
        private Material _dustMat;
        private Material _sparkleMat;
        private Texture2D _softCircleTex;

        public int FootstepDustBurstCount { get; private set; }
        public int BrakeDustBurstCount { get; private set; }
        public int PadLandingDustBurstCount { get; private set; }
        public int MaxCrateSparkleCount { get; private set; }
        public int BoostStreakCount { get; private set; }

        private static readonly Color DirtDustColor = new Color(0.98f, 0.87f, 0.64f, 0.96f);
        private static readonly Color StoneDustColor = new Color(0.99f, 0.97f, 0.90f, 0.92f);
        private static readonly Color GrassDustColor = new Color(0.94f, 0.92f, 0.72f, 0.90f);
        private static readonly Color PadDustColor = new Color(1.0f, 0.93f, 0.74f, 0.95f);
        private static readonly Color SparkleGoldColor = new Color(1.0f, 0.92f, 0.32f, 1.0f);
        private static readonly Color BoostTrailColor = new Color(1.0f, 0.96f, 0.72f, 0.94f);

        public static MovementDustPool GetOrCreate()
        {
            if (Instance != null)
                return Instance;

            var existing = FindAnyObjectByType<MovementDustPool>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            var go = new GameObject("MovementDustPool");
            Instance = go.AddComponent<MovementDustPool>();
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
            EnsureParticleSystems();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            if (_dustMat != null) Destroy(_dustMat);
            if (_sparkleMat != null) Destroy(_sparkleMat);
            if (_softCircleTex != null) Destroy(_softCircleTex);
        }

        public void ResetCounters()
        {
            FootstepDustBurstCount = 0;
            BrakeDustBurstCount = 0;
            PadLandingDustBurstCount = 0;
            MaxCrateSparkleCount = 0;
            BoostStreakCount = 0;
            if (_dustPs != null) _dustPs.Clear();
            if (_sparklePs != null) _sparklePs.Clear();
        }

        public static GroundSurfaceType SampleGroundSurface(Vector3 worldPos, PrototypeConfig cfg)
        {
            Vector2 p = new Vector2(worldPos.x, worldPos.z);

            // Central cobblestone plaza (matches BlacksmithSceneBuilder.CreateOrUpdateGroundSplatMap radius ~3.35m)
            if (p.magnitude <= 3.35f)
                return GroundSurfaceType.StonePlaza;

            Vector2 minePad = cfg != null ? new Vector2(cfg.minePadPosition.x, cfg.minePadPosition.z) : new Vector2(-1.75f, 6.5f);
            Vector2 mineUpPad = cfg != null ? new Vector2(cfg.mineUpgradePadPosition.x, cfg.mineUpgradePadPosition.z) : new Vector2(1.75f, 6.5f);
            Vector2 mineCenter = (minePad + mineUpPad) * 0.5f;
            Vector2 forgePad = cfg != null ? new Vector2(cfg.forgePadPosition.x, cfg.forgePadPosition.z) : new Vector2(-6.5f, 0f);
            Vector2 shopPad = cfg != null ? new Vector2(cfg.shopPadPosition.x, cfg.shopPadPosition.z) : new Vector2(0f, -8.4f);
            Vector2 mercPad = cfg != null ? new Vector2(cfg.mercenaryPadPosition.x, cfg.mercenaryPadPosition.z) : new Vector2(6.5f, 0f);

            if (p.magnitude <= 4.1f ||
                DistToSegment(p, Vector2.zero, mineCenter) <= 1.55f ||
                DistToSegment(p, minePad, mineUpPad) <= 1.90f ||
                DistToSegment(p, Vector2.zero, forgePad) <= 1.50f ||
                DistToSegment(p, Vector2.zero, mercPad) <= 1.50f ||
                DistToSegment(p, new Vector2(0f, -3.2f), new Vector2(-2.65f, shopPad.y + 2.55f)) <= 1.30f ||
                DistToSegment(p, new Vector2(-2.65f, shopPad.y + 2.55f), shopPad) <= 1.35f ||
                DistToSegment(p, new Vector2(0f, -3.2f), new Vector2(2.65f, shopPad.y + 2.55f)) <= 1.30f ||
                DistToSegment(p, new Vector2(2.65f, shopPad.y + 2.55f), shopPad) <= 1.35f ||
                Vector2.Distance(p, minePad) <= 2.15f ||
                Vector2.Distance(p, mineUpPad) <= 2.15f ||
                Vector2.Distance(p, forgePad) <= 2.15f ||
                Vector2.Distance(p, shopPad) <= 2.15f ||
                Vector2.Distance(p, mercPad) <= 2.15f)
            {
                return GroundSurfaceType.Dirt;
            }

            return GroundSurfaceType.Grass;
        }

        public void EmitFootstepDust(Vector3 footPos, Vector3 moveDir, GroundSurfaceType surface, int minCount, int maxCount, float minLife, float maxLife)
        {
            EnsureParticleSystems();
            if (_dustPs == null) return;

            int count = Random.Range(Mathf.Max(1, minCount), Mathf.Max(minCount, maxCount) + 1);
            Color baseColor;
            float sizeScale;
            switch (surface)
            {
                case GroundSurfaceType.StonePlaza:
                    baseColor = StoneDustColor;
                    sizeScale = 0.85f;
                    break;
                case GroundSurfaceType.Grass:
                    baseColor = GrassDustColor;
                    sizeScale = 0.78f;
                    break;
                default:
                    baseColor = DirtDustColor;
                    sizeScale = 1.0f;
                    break;
            }

            Vector3 backDir = moveDir.sqrMagnitude > 0.001f ? -moveDir.normalized : -Vector3.forward;

            for (int i = 0; i < count; i++)
            {
                Vector3 jitter = new Vector3(Random.Range(-0.14f, 0.14f), Random.Range(0.02f, 0.08f), Random.Range(-0.14f, 0.14f));
                Vector3 vel = backDir * Random.Range(0.35f, 0.85f) + new Vector3(Random.Range(-0.32f, 0.32f), Random.Range(0.45f, 0.95f), Random.Range(-0.32f, 0.32f));

                var ep = new ParticleSystem.EmitParams
                {
                    position = footPos + jitter + Vector3.up * 0.08f,
                    velocity = vel,
                    startSize = Random.Range(0.36f, 0.54f) * sizeScale,
                    startLifetime = Random.Range(minLife, maxLife),
                    startColor = baseColor
                };
                _dustPs.Emit(ep, 1);
            }

            FootstepDustBurstCount++;
        }

        public void EmitBrakeDust(Vector3 worldPos, Vector3 prevMoveDir, GroundSurfaceType surface)
        {
            EnsureParticleSystems();
            if (_dustPs == null) return;

            Color c = surface == GroundSurfaceType.StonePlaza ? StoneDustColor : (surface == GroundSurfaceType.Grass ? GrassDustColor : DirtDustColor);
            Vector3 fwd = prevMoveDir.sqrMagnitude > 0.001f ? prevMoveDir.normalized : Vector3.forward;

            for (int i = 0; i < 4; i++)
            {
                Vector3 lateral = Vector3.Cross(Vector3.up, fwd) * Random.Range(-0.28f, 0.28f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = worldPos + fwd * 0.24f + lateral + Vector3.up * 0.12f,
                    velocity = fwd * Random.Range(0.45f, 1.05f) + lateral * 1.1f + Vector3.up * Random.Range(0.45f, 0.95f),
                    startSize = Random.Range(0.42f, 0.60f),
                    startLifetime = Random.Range(0.28f, 0.44f),
                    startColor = c
                };
                _dustPs.Emit(ep, 1);
            }

            BrakeDustBurstCount++;
        }

        public void EmitPadLandingDust(Vector3 padCenter, float padRadius)
        {
            EnsureParticleSystems();
            if (_dustPs == null) return;

            const int puffCount = 6;
            float ringR = Mathf.Clamp(padRadius * 0.62f, 0.5f, 1.15f);
            for (int i = 0; i < puffCount; i++)
            {
                float angle = (i / (float)puffCount) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var ep = new ParticleSystem.EmitParams
                {
                    position = padCenter + radial * ringR + Vector3.up * 0.16f,
                    velocity = radial * Random.Range(0.65f, 1.15f) + Vector3.up * Random.Range(0.40f, 0.80f),
                    startSize = Random.Range(0.38f, 0.56f),
                    startLifetime = Random.Range(0.26f, 0.40f),
                    startColor = PadDustColor
                };
                _dustPs.Emit(ep, 1);
            }

            PadLandingDustBurstCount++;
        }

        public void EmitMaxCrateSparkle(Vector3 topCrateWorldPos)
        {
            EnsureParticleSystems();
            if (_sparklePs == null) return;

            const int sparkleCount = 10;
            for (int i = 0; i < sparkleCount; i++)
            {
                float angle = (i / (float)sparkleCount) * Mathf.PI * 2f;
                Vector3 radial = new Vector3(Mathf.Cos(angle), Random.Range(0.25f, 0.95f), Mathf.Sin(angle)).normalized;
                var ep = new ParticleSystem.EmitParams
                {
                    position = topCrateWorldPos + Vector3.up * 0.22f + radial * 0.14f,
                    velocity = radial * Random.Range(1.2f, 2.2f),
                    startSize = Random.Range(0.32f, 0.48f),
                    startLifetime = Random.Range(0.30f, 0.46f),
                    startColor = SparkleGoldColor
                };
                _sparklePs.Emit(ep, 1);
            }

            MaxCrateSparkleCount++;
        }

        public void EmitBoostStreak(Vector3 worldPos, Vector3 moveDir)
        {
            EnsureParticleSystems();
            if (_dustPs == null) return;

            Vector3 back = moveDir.sqrMagnitude > 0.001f ? -moveDir.normalized : -Vector3.forward;
            for (int i = 0; i < 2; i++)
            {
                Vector3 jitter = new Vector3(Random.Range(-0.24f, 0.24f), Random.Range(0.18f, 0.55f), Random.Range(-0.24f, 0.24f));
                var ep = new ParticleSystem.EmitParams
                {
                    position = worldPos + jitter,
                    velocity = back * Random.Range(1.2f, 2.1f) + Vector3.up * Random.Range(0.18f, 0.50f),
                    startSize = Random.Range(0.36f, 0.54f),
                    startLifetime = Random.Range(0.22f, 0.34f),
                    startColor = BoostTrailColor
                };
                _dustPs.Emit(ep, 1);
            }

            BoostStreakCount++;
        }

        private void EnsureParticleSystems()
        {
            if (_softCircleTex == null)
                _softCircleTex = CreateCartoonPuffTexture();

            if (_dustMat == null)
                _dustMat = CreateParticleMaterial(_softCircleTex, additive: false);

            if (_sparkleMat == null)
                _sparkleMat = CreateParticleMaterial(_softCircleTex, additive: true);

            if (_dustPs == null)
                _dustPs = CreatePooledSystem("CartoonDustSystem", _dustMat, maxParticles: 96, useUnscaledTime: true);

            if (_sparklePs == null)
                _sparklePs = CreatePooledSystem("GoldenSparkleSystem", _sparkleMat, maxParticles: 48, useUnscaledTime: true);
        }

        private ParticleSystem CreatePooledSystem(string childName, Material mat, int maxParticles, bool useUnscaledTime)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.useUnscaledTime = useUnscaledTime;
            main.gravityModifier = 0f;

            var emission = ps.emission;
            emission.enabled = false;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            var sizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.65f),
                new Keyframe(0.25f, 1.0f),
                new Keyframe(1f, 0.05f));
            sol.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.82f, 0.55f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psr.receiveShadows = false;
            psr.renderMode = ParticleSystemRenderMode.Billboard;

            ps.Play();
            return ps;
        }

        private static Texture2D CreateCartoonPuffTexture()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) * 0.5f;
            float r = size * 0.44f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / r;
                    // Soft cartoon circle with crisp-yet-fluffy rim
                    float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.55f, 1.0f, d));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        private static Material CreateParticleMaterial(Texture2D tex, bool additive)
        {
            // Sprites/Default reliably renders vertex-colored alpha-blended cartoon billboards in URP without shader-keyword stripping
            Shader shader = Shader.Find("Sprites/Default")
                         ?? Shader.Find("Universal Render Pipeline/Particles/Unlit")
                         ?? Shader.Find("Particles/Standard Unlit");

            var mat = new Material(shader);
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            mat.renderQueue = 3000;
            return mat;
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
