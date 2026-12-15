using System;
using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.Player;
using UnityEngine;

namespace BlacksmithDream.World
{
    public struct CrateSaleCommitEvent
    {
        public int CrateItemIdx;
        public int GoldPaid;
        public int VisitTotalGold;
        public int SaleIndexInVisit; // 0-based within current pad visit
        public bool IsFinalSale;
        public Vector3 CrateStartPos;
        public Quaternion CrateStartRot;
        public Vector3 CounterTargetPos;
        public Vector3 PlayerWorldPos;
    }

    /// <summary>
    /// 6 o'clock Equipment Shop (판매소).
    /// Automatically sells held equipment crates using BlackSmith.SellPrice table data
    /// on an independent tunable sell interval. Grants immediate gold and 0 EXP.
    /// Single source of truth for sale transactions; emits OnCrateSaleCommitted for P3 visual/audio feedback.
    /// </summary>
    public class ShopStation : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WorkPad workPad;
        [SerializeField] private Transform counterReceivePoint;
        [SerializeField] private Transform progressBarAnchor;
        [SerializeField] private GameObject ironCratePrefab;
        [SerializeField] private Material goldCoinMaterial;

        public WorkPad Pad => workPad;
        public Transform CounterReceivePoint => counterReceivePoint;
        public GameObject IronCratePrefab => ironCratePrefab;
        public Transform ProgressBarAnchor => progressBarAnchor != null ? progressBarAnchor : transform;
        public bool IsSelling { get; private set; }
        public float TickProgress01 { get; private set; }
        public int LastSoldGold { get; private set; }
        public int CurrentVisitTotalSoldGold => _visitTotalSoldGold;

        public event Action<CrateSaleCommitEvent> OnCrateSaleCommitted;

        private BlacksmithController _occupant;
        private SellPriceRow _activeSellRow;
        private float _entryDelayTimer;
        private float _tickTimer;
        private GameObject _activeInFlightCrate;
        private int _soldCountThisVisit;
        private int _visitTotalSoldGold;
        private bool _subscribedReset;

        private void OnEnable()
        {
            if (workPad != null)
            {
                workPad.OnEntered += HandlePadEntered;
                workPad.OnExited += HandlePadExited;
            }
            TryBindReset();
        }

        private void OnDisable()
        {
            if (workPad != null)
            {
                workPad.OnEntered -= HandlePadEntered;
                workPad.OnExited -= HandlePadExited;
            }
            UnbindReset();
        }

        private void Start()
        {
            TryBindReset();
        }

        private void TryBindReset()
        {
            var gm = GameManager.Instance;
            if (gm == null || _subscribedReset)
                return;
            gm.OnResetForTesting += HandleReset;
            _subscribedReset = true;
        }

        private void UnbindReset()
        {
            var gm = GameManager.Instance;
            if (gm == null || !_subscribedReset)
                return;
            gm.OnResetForTesting -= HandleReset;
            _subscribedReset = false;
        }

        private void HandleReset()
        {
            _soldCountThisVisit = 0;
            _visitTotalSoldGold = 0;
            LastSoldGold = 0;
            CancelInProgressSale();
        }

        private void HandlePadEntered(BlacksmithController player)
        {
            _occupant = player;
            _soldCountThisVisit = 0;
            _visitTotalSoldGold = 0;
            _entryDelayTimer = GameManager.Instance != null
                ? GameManager.Instance.GetEffectiveSellStartDelaySeconds()
                : 0f;

            if (GameManager.Instance != null && GameManager.Instance.Config.resetTickOnPadExit)
                CancelInProgressSale();
        }

        private void HandlePadExited(BlacksmithController player)
        {
            _occupant = null;
            _soldCountThisVisit = 0;
            _visitTotalSoldGold = 0;
            _entryDelayTimer = 0f;
            CancelInProgressSale();
        }

        private void CancelInProgressSale()
        {
            IsSelling = false;
            TickProgress01 = 0f;
            _tickTimer = 0f;
            _activeSellRow = null;

            if (_activeInFlightCrate != null)
            {
                Destroy(_activeInFlightCrate);
                _activeInFlightCrate = null;
            }
        }

        private void Update()
        {
            if (!_subscribedReset)
                TryBindReset();

            if (_occupant == null && workPad != null && workPad.IsOccupied && workPad.CurrentOccupant != null)
                HandlePadEntered(workPad.CurrentOccupant);

            var gm = GameManager.Instance;
            if (gm == null || gm.IsGameplayInputBlocked || Time.timeScale <= 0.001f || _occupant == null || workPad == null || !workPad.IsOccupied)
            {
                if (IsSelling && (gm == null || _occupant == null || workPad == null || !workPad.IsOccupied))
                    CancelInProgressSale();
                return;
            }

            if (_entryDelayTimer > 0f)
            {
                _entryDelayTimer -= Time.deltaTime;
                IsSelling = false;
                TickProgress01 = 0f;
                return;
            }

            bool usePhase2SaleFeedback = gm.Config != null && gm.Config.enableSaleFeedback;

            if (_activeSellRow == null)
            {
                _activeSellRow = FindNextSellableCrate(gm);
                if (_activeSellRow == null)
                {
                    IsSelling = false;
                    TickProgress01 = 0f;
                    _tickTimer = 0f;
                    return;
                }

                // Legacy pre-launch visual runs only when P3 SaleFeedback is OFF
                if (!usePhase2SaleFeedback)
                    StartSellTickVisual(gm, _activeSellRow.itemIdx);
            }

            // Verify crate is still owned
            if (gm.Inventory.GetCount(_activeSellRow.itemIdx) < 1)
            {
                CancelInProgressSale();
                return;
            }

            IsSelling = true;
            float sellTick = Mathf.Max(0.05f, gm.GetEffectiveSellTickSeconds());
            _tickTimer += Time.deltaTime;
            TickProgress01 = Mathf.Clamp01(_tickTimer / sellTick);

            if (_tickTimer >= sellTick)
            {
                float remainder = _tickTimer - sellTick;

                // Capture visual origin right BEFORE consuming the crate from inventory
                int soldCrateIdx = _activeSellRow.itemIdx;
                int goldPaid = _activeSellRow.goldCnt;
                Vector3 crateStartPos = _occupant.GetTopCarriedCrateWorldPos();
                Quaternion crateStartRot = _occupant.GetTopCarriedCrateWorldRot();
                Vector3 counterTargetPos = counterReceivePoint != null
                    ? counterReceivePoint.position
                    : transform.position + Vector3.up * 1.0f;
                Vector3 playerWorldPos = _occupant.transform.position;

                // Atomic commit: consume 1 crate -> pay SellPrice.GoldCnt -> 0 EXP (exact same economy!)
                bool committed = false;
                if (gm.Inventory.TryConsumeItem(soldCrateIdx, 1))
                {
                    committed = true;
                    int saleIndexZeroBased = _soldCountThisVisit;
                    _soldCountThisVisit++;

                    if (goldPaid > 0)
                    {
                        gm.Inventory.AddGold(goldPaid);
                        LastSoldGold = goldPaid;
                        _visitTotalSoldGold += goldPaid;
                        if (!usePhase2SaleFeedback)
                            SpawnGoldCoinVisual(_occupant.OreSpawnPoint);
                    }

                    var nextSellAfterCommit = FindNextSellableCrate(gm);
                    bool isFinalSale = nextSellAfterCommit == null;

                    if (usePhase2SaleFeedback)
                    {
                        OnCrateSaleCommitted?.Invoke(new CrateSaleCommitEvent
                        {
                            CrateItemIdx = soldCrateIdx,
                            GoldPaid = goldPaid,
                            VisitTotalGold = _visitTotalSoldGold,
                            SaleIndexInVisit = saleIndexZeroBased,
                            IsFinalSale = isFinalSale,
                            CrateStartPos = crateStartPos,
                            CrateStartRot = crateStartRot,
                            CounterTargetPos = counterTargetPos,
                            PlayerWorldPos = playerWorldPos
                        });
                    }
                }

                _activeSellRow = null;
                _activeInFlightCrate = null;

                var nextSell = FindNextSellableCrate(gm);
                if (nextSell != null)
                {
                    _activeSellRow = nextSell;
                    _tickTimer = Mathf.Min(remainder, sellTick * 0.5f);
                    TickProgress01 = Mathf.Clamp01(_tickTimer / sellTick);
                    if (!usePhase2SaleFeedback)
                        StartSellTickVisual(gm, _activeSellRow.itemIdx);
                }
                else
                {
                    if (committed && _soldCountThisVisit > 0)
                    {
                        _occupant.ReserveDepartureBoost(workPad);
                        _soldCountThisVisit = 0;
                    }
                    _tickTimer = 0f;
                    TickProgress01 = 0f;
                    IsSelling = false;
                }
            }
        }

        private SellPriceRow FindNextSellableCrate(GameManager gm)
        {
            var prices = gm.DataRepo.GetAllSellPrices();
            if (prices == null) return null;

            for (int i = 0; i < prices.Count; i++)
            {
                var row = prices[i];
                if (gm.Inventory.GetCount(row.itemIdx) > 0)
                    return row;
            }
            return null;
        }

        private void StartSellTickVisual(GameManager gm, int crateItemIdx)
        {
            if (_occupant == null) return;

            float sellTick = Mathf.Max(0.05f, gm.GetEffectiveSellTickSeconds());
            float flightDuration = Mathf.Clamp(sellTick * 0.65f, 0.10f, 0.28f);
            float arcHeight = gm.Config != null ? gm.Config.sellCrateArcHeight : 1.6f;

            Vector3 startPos = _occupant.GetTopCarriedCrateWorldPos();
            Vector3 endPos = counterReceivePoint != null
                ? counterReceivePoint.position
                : transform.position + Vector3.up * 1.0f;

            GameObject prefab = gm != null ? gm.GetItemVisualPrefab(crateItemIdx) : null;
            if (prefab == null)
                prefab = ironCratePrefab;

            GameObject crateGo;
            if (prefab != null)
            {
                crateGo = Instantiate(prefab, startPos, Quaternion.identity);
                crateGo.name = $"Crate_{crateItemIdx}_ToShopArc";
                float crateScale = gm.Config != null ? Mathf.Max(0.1f, gm.Config.carriedCrateScale) : 0.68f;
                crateGo.transform.localScale = Vector3.one * crateScale;
            }
            else
            {
                crateGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                crateGo.name = "CrateToShop_Fallback";
                var col = crateGo.GetComponent<Collider>();
                if (col != null) Destroy(col);
                crateGo.transform.localScale = Vector3.one * 0.45f;
            }

            var proj = crateGo.AddComponent<ParabolicProjectile>();
            proj.Launch(startPos, endPos, arcHeight, flightDuration, dynamicEndTarget: null, endScaleFactor: 0.55f);
            _activeInFlightCrate = crateGo;
        }

        private void SpawnGoldCoinVisual(Transform playerTarget)
        {
            Vector3 startPos = counterReceivePoint != null
                ? counterReceivePoint.position + Vector3.up * 0.25f
                : transform.position + Vector3.up * 1.1f;
            Vector3 endPos = playerTarget != null ? playerTarget.position : startPos + Vector3.up;

            var coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coin.name = "SoldGoldCoinPop";
            var col = coin.GetComponent<Collider>();
            if (col != null) Destroy(col);

            coin.transform.localScale = new Vector3(0.34f, 0.06f, 0.34f);
            coin.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            if (goldCoinMaterial != null)
                coin.GetComponent<MeshRenderer>().sharedMaterial = goldCoinMaterial;

            var proj = coin.AddComponent<ParabolicProjectile>();
            proj.Launch(startPos, endPos, 1.4f, 0.26f, dynamicEndTarget: playerTarget, endScaleFactor: 0.45f);
        }
    }
}
