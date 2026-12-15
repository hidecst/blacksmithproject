using System.Collections.Generic;
using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.Effects;
using BlacksmithDream.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    /// <summary>
    /// P3 Continuous Sale Feedback Controller:
    /// Subscribes strictly to ShopStation.OnCrateSaleCommitted (single source of truth for economy).
    /// Manages pooled visual-only crate throws (quadratic Bezier + spin + arrival pop),
    /// pooled HUD-absorbing gold coin badges, rising-pitch sale audio, HUD gold scale pop,
    /// and a 1-shot visit-total floating summary ("+150 G") on final crate sold.
    /// Zero economy/inventory side effects.
    /// </summary>
    public class SaleFeedbackController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ShopStation shopStation;
        [SerializeField] private GameHudController hudController;
        [SerializeField] private Canvas hudCanvas;
        [SerializeField] private RectTransform hudCanvasRect;
        [SerializeField] private Sprite coinCircleSprite;

        private struct FlyingCrate
        {
            public int ItemIdx;
            public GameObject Go;
            public Vector3 P0;
            public Vector3 P1;
            public Vector3 P2;
            public Quaternion StartRot;
            public Vector3 SpinAxis;
            public float SpinTotalDeg;
            public float BaseScale;
            public float Elapsed;
            public float Duration;
        }

        private struct FlyingUiCoin
        {
            public RectTransform Rect;
            public Vector2 StartAnchored;
            public Vector2 ControlAnchored;
            public Vector2 TargetAnchored;
            public float Elapsed;
            public float Duration;
        }

        private struct FloatingSummary
        {
            public RectTransform Rect;
            public TMP_Text Text;
            public Vector2 StartAnchored;
            public float Elapsed;
            public float Duration;
        }

        private readonly Dictionary<int, Stack<GameObject>> _cratePools = new Dictionary<int, Stack<GameObject>>();
        private readonly List<FlyingCrate> _activeCrates = new List<FlyingCrate>();

        private readonly Stack<RectTransform> _coinPool = new Stack<RectTransform>();
        private readonly List<FlyingUiCoin> _activeCoins = new List<FlyingUiCoin>();

        private readonly Stack<FloatingSummary> _summaryPool = new Stack<FloatingSummary>();
        private readonly List<FloatingSummary> _activeSummaries = new List<FloatingSummary>();

        private Transform _worldPoolRoot;
        private RectTransform _fxCanvasRoot;
        private UiStylePalette _palette;
        private bool _subscribedShop;
        private bool _subscribedReset;

        // Public read-only inspectors for automated PlayMode verification
        public int CommittedVisualThrows { get; private set; }
        public int ActiveVisualThrows => _activeCrates.Count;
        public int ActiveFlyingCoins => _activeCoins.Count;
        public int FinalSummaryPopupCount { get; private set; }
        public string LastSummaryText { get; private set; } = string.Empty;
        public int LastSummaryGold { get; private set; }

        private void Awake()
        {
            EnsureRootsAndReferences();
        }

        private void OnEnable()
        {
            EnsureRootsAndReferences();
            TryBind();
        }

        private void OnDisable()
        {
            Unbind();
            ClearAllActiveVisuals();
        }

        private void Start()
        {
            EnsureRootsAndReferences();
            TryBind();
        }

        private void EnsureRootsAndReferences()
        {
            if (shopStation == null)
                shopStation = FindAnyObjectByType<ShopStation>();
            if (hudController == null)
                hudController = FindAnyObjectByType<GameHudController>();
            if (hudCanvas == null)
                hudCanvas = GetComponent<Canvas>() ?? FindAnyObjectByType<Canvas>();
            if (hudCanvasRect == null && hudCanvas != null)
                hudCanvasRect = hudCanvas.GetComponent<RectTransform>();
            if (_palette == null)
                _palette = Resources.Load<UiStylePalette>("UiStylePalette");

            if (_worldPoolRoot == null)
            {
                var poolGo = new GameObject("SaleVisualCratePool");
                _worldPoolRoot = poolGo.transform;
            }

            if (_fxCanvasRoot == null && hudCanvasRect != null)
            {
                var fxGo = new GameObject("SaleFeedbackFxLayer");
                fxGo.transform.SetParent(hudCanvasRect, false);
                _fxCanvasRoot = fxGo.AddComponent<RectTransform>();
                _fxCanvasRoot.anchorMin = Vector2.zero;
                _fxCanvasRoot.anchorMax = Vector2.one;
                _fxCanvasRoot.offsetMin = Vector2.zero;
                _fxCanvasRoot.offsetMax = Vector2.zero;
                // Keep FX above HUD counters but below fullscreen dimmed modals
                _fxCanvasRoot.SetSiblingIndex(Mathf.Max(0, hudCanvasRect.childCount - 3));
            }
        }

        private void TryBind()
        {
            if (shopStation != null && !_subscribedShop)
            {
                shopStation.OnCrateSaleCommitted += HandleCrateSaleCommitted;
                _subscribedShop = true;
            }

            var gm = GameManager.Instance;
            if (gm != null && !_subscribedReset)
            {
                gm.OnResetForTesting += HandleReset;
                _subscribedReset = true;
            }
        }

        private void Unbind()
        {
            if (shopStation != null && _subscribedShop)
            {
                shopStation.OnCrateSaleCommitted -= HandleCrateSaleCommitted;
                _subscribedShop = false;
            }

            var gm = GameManager.Instance;
            if (gm != null && _subscribedReset)
            {
                gm.OnResetForTesting -= HandleReset;
                _subscribedReset = false;
            }
        }

        private void HandleReset()
        {
            ClearAllActiveVisuals();
            CommittedVisualThrows = 0;
            FinalSummaryPopupCount = 0;
            LastSummaryText = string.Empty;
            LastSummaryGold = 0;
        }

        public void ClearAllActiveVisuals()
        {
            for (int i = _activeCrates.Count - 1; i >= 0; i--)
                ReturnCrateToPool(_activeCrates[i].ItemIdx, _activeCrates[i].Go);
            _activeCrates.Clear();

            for (int i = _activeCoins.Count - 1; i >= 0; i--)
                ReturnCoinToPool(_activeCoins[i].Rect);
            _activeCoins.Clear();

            for (int i = _activeSummaries.Count - 1; i >= 0; i--)
                ReturnSummaryToPool(_activeSummaries[i]);
            _activeSummaries.Clear();
        }

        private void HandleCrateSaleCommitted(CrateSaleCommitEvent ev)
        {
            var gm = GameManager.Instance;
            var cfg = gm != null ? gm.Config : null;
            if (cfg == null || !cfg.enableSaleFeedback)
                return;
            if (gm.IsGameplayInputBlocked || Time.timeScale <= 0.001f)
                return;

            EnsureRootsAndReferences();

            // 1) Pooled 3D crate throw (quadratic Bezier arc + 20~40 deg spin, strict cap)
            int maxCrates = Mathf.Max(1, cfg.saleMaxConcurrentProjectiles);
            if (_activeCrates.Count < maxCrates)
            {
                LaunchPooledCrateThrow(gm, cfg, ev);
            }
            else
            {
                // Cap exceeded: abbreviate to arrival pop so economy is unaffected
                MovementDustPool.GetOrCreate().EmitSaleArrivalPop(ev.CounterTargetPos);
            }
            CommittedVisualThrows++;

            // 2) Rising-pitch coin clink audio (1.0 -> 1.2)
            MovementFeedbackAudio.GetOrCreate().PlaySaleTick(
                ev.SaleIndexInVisit,
                cfg.saleAudioPitchStart,
                cfg.saleAudioPitchStep,
                cfg.saleAudioPitchMax,
                cfg.saleAudioVolume);

            // 3) Pooled HUD-absorbing visual coin icons (1~3 coins per sold crate, independent of gold value)
            int coinMin = Mathf.Clamp(cfg.saleVisualCoinsMin, 1, 3);
            int coinMax = Mathf.Clamp(cfg.saleVisualCoinsMax, coinMin, 4);
            int coinCount = Random.Range(coinMin, coinMax + 1);
            int maxCoins = Mathf.Max(4, cfg.saleMaxConcurrentCoins);
            for (int c = 0; c < coinCount && _activeCoins.Count < maxCoins; c++)
                SpawnPooledHudCoin(cfg, ev.CounterTargetPos);

            // 4) Final crate sold in this visit: 1-shot visit-total floating summary ("+150 G"), HUD pop, completion chord
            if (ev.IsFinalSale && ev.VisitTotalGold > 0)
            {
                FinalSummaryPopupCount++;
                LastSummaryGold = ev.VisitTotalGold;
                LastSummaryText = $"+{ev.VisitTotalGold:N0} G";

                SpawnFloatingSummary(cfg, ev.PlayerWorldPos + Vector3.up * 2.15f, LastSummaryText);
                hudController?.TriggerGoldPop(cfg.hudGoldPopScale, cfg.hudGoldPopDuration);
                MovementFeedbackAudio.GetOrCreate().PlaySaleComplete(cfg.saleAudioVolume);
            }
        }

        private void Update()
        {
            if (!_subscribedShop || !_subscribedReset)
                TryBind();

            // Advance visual throws & HUD feedback cleanly (use unscaledDeltaTime for HUD animations so modals never leave floating artifacts)
            float worldDt = Time.deltaTime;
            float uiDt = Time.unscaledDeltaTime;

            // 1) Update active 3D Bezier crate throws
            for (int i = _activeCrates.Count - 1; i >= 0; i--)
            {
                var fc = _activeCrates[i];
                if (fc.Go == null)
                {
                    _activeCrates.RemoveAt(i);
                    continue;
                }

                fc.Elapsed += (Time.timeScale <= 0.001f ? uiDt : worldDt);
                float t = Mathf.Clamp01(fc.Elapsed / Mathf.Max(0.05f, fc.Duration));
                if (t >= 1f)
                {
                    MovementDustPool.GetOrCreate().EmitSaleArrivalPop(fc.P2);
                    ReturnCrateToPool(fc.ItemIdx, fc.Go);
                    _activeCrates.RemoveAt(i);
                }
                else
                {
                    float inv = 1f - t;
                    Vector3 pos = inv * inv * fc.P0 + 2f * inv * t * fc.P1 + t * t * fc.P2;
                    fc.Go.transform.position = pos;
                    fc.Go.transform.rotation = fc.StartRot * Quaternion.AngleAxis(fc.SpinTotalDeg * t, fc.SpinAxis);
                    float scaleFactor = Mathf.Lerp(1.0f, 0.72f, t * t);
                    fc.Go.transform.localScale = Vector3.one * (fc.BaseScale * scaleFactor);
                    _activeCrates[i] = fc;
                }
            }

            // 2) Update HUD-absorbing visual coin badges
            for (int i = _activeCoins.Count - 1; i >= 0; i--)
            {
                var coin = _activeCoins[i];
                if (coin.Rect == null)
                {
                    _activeCoins.RemoveAt(i);
                    continue;
                }

                coin.Elapsed += uiDt;
                float t = Mathf.Clamp01(coin.Elapsed / Mathf.Max(0.08f, coin.Duration));
                if (t >= 1f)
                {
                    ReturnCoinToPool(coin.Rect);
                    _activeCoins.RemoveAt(i);
                    // Gentle micro-bump on HUD gold panel as coins arrive
                    if (hudController != null)
                        hudController.TriggerGoldPop(1.06f, 0.11f);
                }
                else
                {
                    float eased = t * t * (3f - 2f * t);
                    float inv = 1f - eased;
                    Vector2 p = inv * inv * coin.StartAnchored + 2f * inv * eased * coin.ControlAnchored + eased * eased * coin.TargetAnchored;
                    coin.Rect.anchoredPosition = p;
                    float s = Mathf.Lerp(1.05f, 0.65f, eased);
                    coin.Rect.localScale = new Vector3(s, s, 1f);
                    _activeCoins[i] = coin;
                }
            }

            // 3) Update floating visit-total summary text ("+150 G")
            for (int i = _activeSummaries.Count - 1; i >= 0; i--)
            {
                var sum = _activeSummaries[i];
                if (sum.Rect == null || sum.Text == null)
                {
                    _activeSummaries.RemoveAt(i);
                    continue;
                }

                sum.Elapsed += uiDt;
                float t = Mathf.Clamp01(sum.Elapsed / Mathf.Max(0.20f, sum.Duration));
                if (t >= 1f)
                {
                    ReturnSummaryToPool(sum);
                    _activeSummaries.RemoveAt(i);
                }
                else
                {
                    float rise = Mathf.Lerp(0f, 74f, 1f - (1f - t) * (1f - t));
                    sum.Rect.anchoredPosition = sum.StartAnchored + new Vector2(0f, rise);

                    float scale = t < 0.18f
                        ? Mathf.Lerp(0.65f, 1.16f, t / 0.18f)
                        : (t < 0.32f ? Mathf.Lerp(1.16f, 1.0f, (t - 0.18f) / 0.14f) : 1.0f);
                    sum.Rect.localScale = new Vector3(scale, scale, 1f);

                    Color c = sum.Text.color;
                    c.a = t < 0.65f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.65f) / 0.35f);
                    sum.Text.color = c;
                    _activeSummaries[i] = sum;
                }
            }
        }

        private void LaunchPooledCrateThrow(GameManager gm, PrototypeConfig cfg, CrateSaleCommitEvent ev)
        {
            GameObject go = RentCrateFromPool(gm, ev.CrateItemIdx);
            if (go == null) return;

            float baseScale = Mathf.Max(0.1f, cfg.carriedCrateScale);
            go.transform.SetParent(null, false);
            go.transform.position = ev.CrateStartPos;
            go.transform.rotation = ev.CrateStartRot;
            go.transform.localScale = Vector3.one * baseScale;
            go.SetActive(true);

            Vector3 p0 = ev.CrateStartPos;
            Vector3 p2 = ev.CounterTargetPos;
            float arcHeight = Mathf.Clamp(cfg.saleCrateArcHeight, 0.20f, 1.6f);
            // Quadratic Bezier control point P1 so curve peak rises arcHeight above the midpoint of P0-P2
            Vector3 p1 = (p0 + p2) * 0.5f + Vector3.up * (arcHeight * 2.0f);

            float spinDeg = Random.Range(cfg.saleCrateSpinMinDegrees, Mathf.Max(cfg.saleCrateSpinMinDegrees, cfg.saleCrateSpinMaxDegrees))
                          * (Random.value > 0.5f ? 1f : -1f);
            Vector3 spinAxis = new Vector3(Random.Range(-0.4f, 0.4f), 1f, Random.Range(-0.4f, 0.4f)).normalized;

            _activeCrates.Add(new FlyingCrate
            {
                ItemIdx = ev.CrateItemIdx,
                Go = go,
                P0 = p0,
                P1 = p1,
                P2 = p2,
                StartRot = ev.CrateStartRot,
                SpinAxis = spinAxis,
                SpinTotalDeg = spinDeg,
                BaseScale = baseScale,
                Elapsed = 0f,
                Duration = Mathf.Clamp(cfg.saleCrateFlightDuration, 0.15f, 0.45f)
            });
        }

        private GameObject RentCrateFromPool(GameManager gm, int itemIdx)
        {
            if (_cratePools.TryGetValue(itemIdx, out var stack) && stack.Count > 0)
            {
                while (stack.Count > 0)
                {
                    var pooled = stack.Pop();
                    if (pooled != null)
                        return pooled;
                }
            }

            GameObject prefab = gm != null ? gm.GetItemVisualPrefab(itemIdx) : null;
            if (prefab == null && shopStation != null)
                prefab = shopStation.IronCratePrefab;

            GameObject created;
            if (prefab != null)
            {
                created = Instantiate(prefab);
            }
            else
            {
                created = GameObject.CreatePrimitive(PrimitiveType.Cube);
                created.transform.localScale = Vector3.one * 0.42f;
            }

            created.name = $"PooledSaleCrate_{itemIdx}";
            foreach (var col in created.GetComponentsInChildren<Collider>(true))
                Destroy(col);
            return created;
        }

        private void ReturnCrateToPool(int itemIdx, GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            if (_worldPoolRoot != null)
                go.transform.SetParent(_worldPoolRoot, false);

            if (!_cratePools.TryGetValue(itemIdx, out var stack))
            {
                stack = new Stack<GameObject>();
                _cratePools[itemIdx] = stack;
            }
            stack.Push(go);
        }

        private void SpawnPooledHudCoin(PrototypeConfig cfg, Vector3 worldOrigin)
        {
            if (_fxCanvasRoot == null || hudCanvas == null)
                return;

            if (!TryWorldToCanvasAnchored(worldOrigin + Vector3.up * 0.30f, out Vector2 startAnchored))
                return;

            Vector2 targetAnchored = new Vector2(230f, 540f);
            if (hudController != null && hudController.GoldPanelRect != null)
            {
                Vector3 worldCorner = hudController.GoldPanelRect.position;
                Vector2 screenPt = hudCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? (Vector2)worldCorner
                    : RectTransformUtility.WorldToScreenPoint(hudCanvas.worldCamera, worldCorner);
                Camera uiCam = hudCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : hudCanvas.worldCamera;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_fxCanvasRoot, screenPt, uiCam, out Vector2 localGold))
                    targetAnchored = localGold;
            }

            Vector2 startJitter = new Vector2(Random.Range(-34f, 34f), Random.Range(-18f, 24f));
            Vector2 p0 = startAnchored + startJitter;
            Vector2 mid = (p0 + targetAnchored) * 0.5f;
            Vector2 ctrl = mid + new Vector2(Random.Range(-110f, 110f), Random.Range(45f, 115f));

            RectTransform coinRt = RentCoinFromPool();
            coinRt.anchoredPosition = p0;
            coinRt.localScale = Vector3.one;
            coinRt.gameObject.SetActive(true);

            float baseDur = Mathf.Clamp(cfg.saleCoinHudFlyDuration, 0.22f, 0.45f);
            _activeCoins.Add(new FlyingUiCoin
            {
                Rect = coinRt,
                StartAnchored = p0,
                ControlAnchored = ctrl,
                TargetAnchored = targetAnchored,
                Elapsed = 0f,
                Duration = baseDur * Random.Range(0.88f, 1.14f)
            });
        }

        private RectTransform RentCoinFromPool()
        {
            while (_coinPool.Count > 0)
            {
                var rt = _coinPool.Pop();
                if (rt != null) return rt;
            }

            var go = new GameObject("PooledHudCoin");
            go.transform.SetParent(_fxCanvasRoot, false);
            var rtNew = go.AddComponent<RectTransform>();
            rtNew.anchorMin = new Vector2(0.5f, 0.5f);
            rtNew.anchorMax = new Vector2(0.5f, 0.5f);
            rtNew.pivot = new Vector2(0.5f, 0.5f);
            rtNew.sizeDelta = new Vector2(36f, 36f);

            var rimImg = go.AddComponent<Image>();
            rimImg.sprite = coinCircleSprite;
            rimImg.color = new Color(0.58f, 0.34f, 0.04f, 1f);
            rimImg.raycastTarget = false;

            var innerGo = new GameObject("InnerGold");
            innerGo.transform.SetParent(rtNew, false);
            var innerRt = innerGo.AddComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(3f, 3f);
            innerRt.offsetMax = new Vector2(-3f, -3f);
            var innerImg = innerGo.AddComponent<Image>();
            innerImg.sprite = coinCircleSprite;
            innerImg.color = new Color(1.0f, 0.84f, 0.24f, 1f);
            innerImg.raycastTarget = false;

            var labelGo = new GameObject("G");
            labelGo.transform.SetParent(innerRt, false);
            var lblRt = labelGo.AddComponent<RectTransform>();
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = Vector2.zero;
            lblRt.offsetMax = Vector2.zero;
            var tmp = labelGo.AddComponent<TextMeshProUGUI>();
            if (_palette != null && _palette.fontBold != null) tmp.font = _palette.fontBold;
            if (_palette != null && _palette.tmpOutlineConfirmDark != null) tmp.fontSharedMaterial = _palette.tmpOutlineConfirmDark;
            tmp.text = "G";
            tmp.fontSize = 19f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.32f, 0.17f, 0.02f, 1f);
            tmp.raycastTarget = false;

            return rtNew;
        }

        private void ReturnCoinToPool(RectTransform rt)
        {
            if (rt == null) return;
            rt.gameObject.SetActive(false);
            _coinPool.Push(rt);
        }

        private void SpawnFloatingSummary(PrototypeConfig cfg, Vector3 worldPos, string text)
        {
            if (_fxCanvasRoot == null || hudCanvas == null)
                return;

            if (!TryWorldToCanvasAnchored(worldPos, out Vector2 anchored))
                anchored = new Vector2(0f, -80f);

            var sum = RentSummaryFromPool();
            sum.StartAnchored = anchored;
            sum.Elapsed = 0f;
            sum.Duration = Mathf.Clamp(cfg.saleTotalPopupLifetime, 0.55f, 1.0f);
            sum.Rect.anchoredPosition = anchored;
            sum.Rect.localScale = Vector3.one;
            sum.Text.text = text;
            sum.Text.color = new Color(1.0f, 0.90f, 0.36f, 1f);
            sum.Rect.gameObject.SetActive(true);
            _activeSummaries.Add(sum);
        }

        private FloatingSummary RentSummaryFromPool()
        {
            while (_summaryPool.Count > 0)
            {
                var s = _summaryPool.Pop();
                if (s.Rect != null && s.Text != null)
                    return s;
            }

            var go = new GameObject("PooledSaleTotalPopup");
            go.transform.SetParent(_fxCanvasRoot, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(280f, 64f);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_palette != null && _palette.fontBold != null) tmp.font = _palette.fontBold;
            if (_palette != null && _palette.tmpOutlineLargeLight != null) tmp.fontSharedMaterial = _palette.tmpOutlineLargeLight;
            tmp.fontSize = 42f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1.0f, 0.90f, 0.36f, 1f);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;

            return new FloatingSummary { Rect = rt, Text = tmp };
        }

        private void ReturnSummaryToPool(FloatingSummary s)
        {
            if (s.Rect == null) return;
            s.Rect.gameObject.SetActive(false);
            _summaryPool.Push(s);
        }

        private bool TryWorldToCanvasAnchored(Vector3 worldPos, out Vector2 anchored)
        {
            anchored = Vector2.zero;
            var cam = Camera.main;
            if (cam == null || _fxCanvasRoot == null || hudCanvas == null)
                return false;

            Vector3 sp = cam.WorldToScreenPoint(worldPos);
            if (sp.z < 0.01f)
                return false;

            Camera uiCam = hudCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : hudCanvas.worldCamera;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_fxCanvasRoot, new Vector2(sp.x, sp.y), uiCam, out anchored);
        }
    }
}
