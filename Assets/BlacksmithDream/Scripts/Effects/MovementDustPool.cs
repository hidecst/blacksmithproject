using System.Collections.Generic;
using BlacksmithDream.Core;
using BlacksmithDream.Data;
using UnityEngine;

namespace BlacksmithDream.Effects
{
    /// <summary>
    /// Pooled zero-allocation URP cartoon dust, high-contrast ground shockwave ring,
    /// golden sparkle, and sale-arrival pop manager for Stage B + Phase 2 feedback.
    /// </summary>
    public class MovementDustPool : MonoBehaviour
    {
        public static MovementDustPool Instance { get; private set; }

        private struct ActiveShockwave
        {
            public Transform Transform;
            public MeshRenderer Renderer;
            public MaterialPropertyBlock PropBlock;
            public float Elapsed;
            public float Duration;
            public float StartScale;
            public float EndScale;
            public Color BaseColor;
            public bool Active;
        }

        private const int ShockwavePoolSize = 4;

        private ParticleSystem _dustPs;
        private ParticleSystem _sparklePs;
        private Material _dustMat;
        private Material _sparkleMat;
        private Material _shockwaveMat;
        private Texture2D _cartoonPuffTex;
        private Texture2D _shockwaveRingTex;
        private Mesh _quadMesh;
        private readonly List<ActiveShockwave> _shockwaves = new List<ActiveShockwave>();

        public int FootstepDustBurstCount { get; private set; }
        public int BrakeDustBurstCount { get; private set; }
        public int PadLandingDustBurstCount { get; private set; }
        public int PadShockwaveCount { get; private set; }
        public int MaxCrateSparkleCount { get; private set; }
        public int BoostStreakCount { get; private set; }
        public int SaleArrivalPopCount { get; private set; }

        private static readonly Color DirtDustColor = new Color(1.0f, 0.96f, 0.86f, 0.98f);
        private static readonly Color StoneDustColor = new Color(1.0f, 0.99f, 0.94f, 0.95f);
        private static readonly Color GrassDustColor = new Color(0.98f, 0.97f, 0.84f, 0.92f);
        private static readonly Color PadDustColor = new Color(1.0f, 0.97f, 0.86f, 0.98f);
        private static readonly Color SparkleGoldColor = new Color(1.0f, 0.92f, 0.32f, 1.0f);
        private static readonly Color BoostTrailColor = new Color(1.0f, 0.95f, 0.58f, 0.96f);
        private static readonly Color ShockwaveColor = new Color(1.0f, 0.98f, 0.88f, 0.88f);
        private static readonly int ColorId = Shader.PropertyToID("_Color");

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
            EnsureShockwavePool();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _shockwaves.Count; i++)
            {
                var sw = _shockwaves[i];
                if (!sw.Active || sw.Transform == null) continue;

                sw.Elapsed += dt;
                float t = Mathf.Clamp01(sw.Elapsed / Mathf.Max(0.02f, sw.Duration));
                if (t >= 1f)
                {
                    sw.Active = false;
                    sw.Transform.gameObject.SetActive(false);
                }
                else
                {
                    float eased = 1f - (1f - t) * (1f - t);
                    float scale = Mathf.Lerp(sw.StartScale, sw.EndScale, eased);
                    sw.Transform.localScale = new Vector3(scale, scale, 1f);

                    Color c = sw.BaseColor;
                    c.a = sw.BaseColor.a * (1f - t);
                    sw.Renderer.GetPropertyBlock(sw.PropBlock);
                    sw.PropBlock.SetColor(ColorId, c);
                    sw.Renderer.SetPropertyBlock(sw.PropBlock);
                }
                _shockwaves[i] = sw;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            if (_dustMat != null) Destroy(_dustMat);
            if (_sparkleMat != null) Destroy(_sparkleMat);
            if (_shockwaveMat != null) Destroy(_shockwaveMat);
            if (_cartoonPuffTex != null) Destroy(_cartoonPuffTex);
            if (_shockwaveRingTex != null) Destroy(_shockwaveRingTex);
            if (_quadMesh != null) Destroy(_quadMesh);
        }

        public void ResetCounters()
        {
            FootstepDustBurstCount = 0;
            BrakeDustBurstCount = 0;
            PadLandingDustBurstCount = 0;
            PadShockwaveCount = 0;
            MaxCrateSparkleCount = 0;
            BoostStreakCount = 0;
            SaleArrivalPopCount = 0;
            if (_dustPs != null) _dustPs.Clear();
            if (_sparklePs != null) _sparklePs.Clear();
            ClearActiveShockwaves();
        }

        public void ClearActiveShockwaves()
        {
            for (int i = 0; i < _shockwaves.Count; i++)
            {
                var sw = _shockwaves[i];
                sw.Active = false;
                if (sw.Transform != null)
                    sw.Transform.gameObject.SetActive(false);
                _shockwaves[i] = sw;
            }
        }

        public static GroundSurfaceType SampleGroundSurface(Vector3 worldPos, PrototypeConfig cfg)
        {
            Vector2 p = new Vector2(worldPos.x, worldPos.z);

            if (p.magnitude <= 3.35f)
                return GroundSurfaceType.StonePlaza;

            Vector2 minePad = cfg != null ? new Vector2(cfg.minePadPosition.x, cfg.minePadPosition.z) : new Vector2(-1.75f, 6.5f);
            Vector2 mineUpPad = cfg != null ? new Vector2(cfg.mineUpgradePadPosition.x, cfg.mineUpgradePadPosition.z) : new Vector2(1.75f, 6.5f);
            Vector2 mineCenter = (minePad + mineUpPad) * 0.5f;
            Vector2 forgePad = cfg != null ? new Vector2(cfg.forgePadPosition.x, cfg.forgePadPosition.z) : new Vector2(-6.5f, 0f);
            Vector2 shopPad = cfg != null ? new Vector2(cfg.shopPadPosition.x, cfg.shopPadPosition.z) : new Vector2(0f, -6.2f);
            Vector2 mercPad = cfg != null ? new Vector2(cfg.mercenaryPadPosition.x, cfg.mercenaryPadPosition.z) : new Vector2(6.5f, 0f);

            if (p.magnitude <= 4.1f ||
                DistToSegment(p, Vector2.zero, mineCenter) <= 1.55f ||
                DistToSegment(p, minePad, mineUpPad) <= 1.90f ||
                DistToSegment(p, Vector2.zero, forgePad) <= 1.50f ||
                DistToSegment(p, Vector2.zero, mercPad) <= 1.50f ||
                DistToSegment(p, Vector2.zero, shopPad) <= 1.50f ||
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
                    sizeScale = 0.88f;
                    break;
                case GroundSurfaceType.Grass:
                    baseColor = GrassDustColor;
                    sizeScale = 0.82f;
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
                Vector3 vel = backDir * Random.Range(0.38f, 0.90f) + new Vector3(Random.Range(-0.30f, 0.30f), Random.Range(0.45f, 0.95f), Random.Range(-0.30f, 0.30f));

                var ep = new ParticleSystem.EmitParams
                {
                    position = footPos + jitter + Vector3.up * 0.08f,
                    velocity = vel,
                    startSize = Random.Range(0.38f, 0.56f) * sizeScale,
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

            for (int i = 0; i < 5; i++)
            {
                Vector3 lateral = Vector3.Cross(Vector3.up, fwd) * Random.Range(-0.30f, 0.30f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = worldPos + fwd * 0.24f + lateral + Vector3.up * 0.12f,
                    velocity = fwd * Random.Range(0.55f, 1.15f) + lateral * 1.15f + Vector3.up * Random.Range(0.45f, 0.95f),
                    startSize = Random.Range(0.42f, 0.62f),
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
                    velocity = radial * Random.Range(0.75f, 1.30f) + Vector3.up * Random.Range(0.40f, 0.80f),
                    startSize = Random.Range(0.40f, 0.58f),
                    startLifetime = Random.Range(0.26f, 0.40f),
                    startColor = PadDustColor
                };
                _dustPs.Emit(ep, 1);
            }

            PadLandingDustBurstCount++;
        }

        /// <summary>
        /// P2: Thin expanding circular cartoon shockwave ring on high-speed WorkPad slide entry.
        /// Uses pooled flat quads driven by unscaled time so modal pauses never leave frozen rings.
        /// </summary>
        public void EmitPadShockwave(Vector3 padCenter, float padRadius, float lifetime)
        {
            EnsureShockwavePool();
            int slot = -1;
            for (int i = 0; i < _shockwaves.Count; i++)
            {
                if (!_shockwaves[i].Active)
                {
                    slot = i;
                    break;
                }
            }
            if (slot < 0)
                slot = 0; // Recycle oldest

            var sw = _shockwaves[slot];
            sw.Elapsed = 0f;
            sw.Duration = Mathf.Clamp(lifetime, 0.15f, 0.40f);
            sw.StartScale = padRadius * 1.10f;
            sw.EndScale = padRadius * 2.45f;
            sw.BaseColor = ShockwaveColor;
            sw.Active = true;

            sw.Transform.position = new Vector3(padCenter.x, 0.16f, padCenter.z);
            sw.Transform.localScale = new Vector3(sw.StartScale, sw.StartScale, 1f);
            sw.Transform.gameObject.SetActive(true);
            sw.Renderer.GetPropertyBlock(sw.PropBlock);
            sw.PropBlock.SetColor(ColorId, sw.BaseColor);
            sw.Renderer.SetPropertyBlock(sw.PropBlock);
            _shockwaves[slot] = sw;

            PadShockwaveCount++;
        }

        public void EmitSaleArrivalPop(Vector3 counterPos)
        {
            EnsureParticleSystems();
            if (_dustPs != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    float a = (i / 4f) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
                    Vector3 dir = new Vector3(Mathf.Cos(a), Random.Range(0.4f, 0.9f), Mathf.Sin(a)).normalized;
                    var ep = new ParticleSystem.EmitParams
                    {
                        position = counterPos + Vector3.up * 0.12f,
                        velocity = dir * Random.Range(0.9f, 1.5f),
                        startSize = Random.Range(0.30f, 0.46f),
                        startLifetime = Random.Range(0.20f, 0.32f),
                        startColor = PadDustColor
                    };
                    _dustPs.Emit(ep, 1);
                }
            }

            if (_sparklePs != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector3 dir = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.7f, 1.2f), Random.Range(-0.7f, 0.7f)).normalized;
                    var ep = new ParticleSystem.EmitParams
                    {
                        position = counterPos + Vector3.up * 0.16f,
                        velocity = dir * Random.Range(1.2f, 2.0f),
                        startSize = Random.Range(0.24f, 0.36f),
                        startLifetime = Random.Range(0.22f, 0.34f),
                        startColor = SparkleGoldColor
                    };
                    _sparklePs.Emit(ep, 1);
                }
            }

            SaleArrivalPopCount++;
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
            for (int i = 0; i < 3; i++)
            {
                Vector3 jitter = new Vector3(Random.Range(-0.26f, 0.26f), Random.Range(0.18f, 0.62f), Random.Range(-0.26f, 0.26f));
                var ep = new ParticleSystem.EmitParams
                {
                    position = worldPos + jitter,
                    velocity = back * Random.Range(1.4f, 2.4f) + Vector3.up * Random.Range(0.18f, 0.52f),
                    startSize = Random.Range(0.40f, 0.60f),
                    startLifetime = Random.Range(0.24f, 0.36f),
                    startColor = BoostTrailColor
                };
                _dustPs.Emit(ep, 1);
            }

            BoostStreakCount++;
        }

        private void EnsureParticleSystems()
        {
            if (_cartoonPuffTex == null)
                _cartoonPuffTex = CreateCartoonPuffWithRimTexture();

            if (_dustMat == null)
                _dustMat = CreateParticleMaterial(_cartoonPuffTex);

            if (_sparkleMat == null)
                _sparkleMat = CreateParticleMaterial(_cartoonPuffTex);

            if (_dustPs == null)
                _dustPs = CreatePooledSystem("CartoonDustSystem", _dustMat, maxParticles: 128, useUnscaledTime: true);

            if (_sparklePs == null)
                _sparklePs = CreatePooledSystem("GoldenSparkleSystem", _sparkleMat, maxParticles: 64, useUnscaledTime: true);
        }

        private void EnsureShockwavePool()
        {
            if (_shockwaves.Count > 0)
                return;

            if (_shockwaveRingTex == null)
                _shockwaveRingTex = CreateShockwaveRingTexture();
            if (_shockwaveMat == null)
                _shockwaveMat = CreateParticleMaterial(_shockwaveRingTex);
            if (_quadMesh == null)
                _quadMesh = CreateUnitQuadMesh();

            for (int i = 0; i < ShockwavePoolSize; i++)
            {
                var go = new GameObject($"PadShockwave_{i}");
                go.transform.SetParent(transform, false);
                go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = _quadMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _shockwaveMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.SetActive(false);

                _shockwaves.Add(new ActiveShockwave
                {
                    Transform = go.transform,
                    Renderer = mr,
                    PropBlock = new MaterialPropertyBlock(),
                    Active = false
                });
            }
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
                new Keyframe(0f, 0.68f),
                new Keyframe(0.24f, 1.0f),
                new Keyframe(1f, 0.06f));
            sol.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.96f, 0f), new GradientAlphaKey(0.84f, 0.55f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psr.receiveShadows = false;
            psr.renderMode = ParticleSystemRenderMode.Billboard;

            ps.Play();
            return ps;
        }

        /// <summary>
        /// High-contrast stylized cartoon cloud puff: bright warm-white core with subtle warm-brown outer rim
        /// so puffs remain crisp against yellow dirt roads, pale stone plazas, and green grass.
        /// </summary>
        private static Texture2D CreateCartoonPuffWithRimTexture()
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
                    float alpha = Mathf.Clamp01(1f - Mathf.SmoothStep(0.76f, 1.0f, d));
                    // Subtle warm-brown cartoon outline rim between d=0.64..0.88 for high readability on yellow dirt
                    float rimT = Mathf.Clamp01((d - 0.62f) / 0.24f);
                    float brightness = Mathf.Lerp(1.0f, 0.66f, rimT);
                    Color px = new Color(brightness, brightness * 0.94f, brightness * 0.84f, alpha);
                    tex.SetPixel(x, y, px);
                }
            }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        private static Texture2D CreateShockwaveRingTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) * 0.5f;
            float r = size * 0.46f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / r;
                    float outer = Mathf.Clamp01(1f - Mathf.SmoothStep(0.90f, 1.0f, d));
                    float inner = Mathf.Clamp01(Mathf.SmoothStep(0.74f, 0.84f, d));
                    float a = outer * inner;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        private static Mesh CreateUnitQuadMesh()
        {
            var mesh = new Mesh { name = "ShockwaveQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f)
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Material CreateParticleMaterial(Texture2D tex)
        {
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
