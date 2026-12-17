using System;
using System.Collections.Generic;
using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.MiningV2;
using BlacksmithDream.Player;
using UnityEngine;

namespace BlacksmithDream.World
{
    public class MineStation : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WorkPad workPad;
        [SerializeField] private FacilityUpgradePad upgradePad;
        [SerializeField] private FacilityVisualController visualController;
        [SerializeField] private Transform oreOriginPoint;
        [SerializeField] private GameObject ironOrePrefab;
        [SerializeField] private Material oreChunkMaterial;

        [Header("Mining V2 Pickaxe & Hit Feedback")]
        [SerializeField] private MiningPickaxeVisual pickaxeVisual;
        [SerializeField] private Transform miningHitAnchor;
        [SerializeField] private MiningHitFeedback miningHitFeedback;

        public WorkPad MiningPad => workPad;
        public FacilityUpgradePad UpgradePad => upgradePad;
        public FacilityVisualController VisualController => visualController;
        public GameObject IronOrePrefab => ironOrePrefab;
        public MiningPickaxeVisual PickaxeVisual => pickaxeVisual;
        public Transform MiningHitAnchor => miningHitAnchor;
        public MiningHitFeedback HitFeedback => miningHitFeedback;

        public bool IsMining { get; private set; }
        public float TickProgress01 { get; private set; }
        public bool IsBagFullBlocked { get; private set; }
        public int LastGrantedOreItemIdx { get; private set; }
        public int LastGrantedOreCount { get; private set; }
        public int TotalMiningHitsCount { get; private set; }

        public event Action<int, int> OnMiningHitGranted;

        private const float FinalImpactLingerSeconds = 0.12f;

        private float _tickTimer;
        private float _finalImpactHoldTimer;
        private BlacksmithController _occupant;
        private bool _subscribedMineLevel;
        private bool _subscribedReset;
        private int _minedCountThisVisit;
        private readonly Queue<int> _forcedYieldCountsForTesting = new Queue<int>();

        public void EnqueueForcedYieldCountsForTesting(params int[] counts)
        {
            if (counts == null) return;
            for (int i = 0; i < counts.Length; i++)
            {
                if (counts[i] >= 1 && counts[i] <= 4)
                    _forcedYieldCountsForTesting.Enqueue(counts[i]);
            }
        }

        public void ClearForcedYieldCountsForTesting()
        {
            _forcedYieldCountsForTesting.Clear();
        }

        public void SetHitFeedback(MiningHitFeedback feedback)
        {
            miningHitFeedback = feedback;
        }

        private void OnEnable()
        {
            if (workPad != null)
            {
                workPad.OnEntered += HandlePadEntered;
                workPad.OnExited += HandlePadExited;
            }
            TryBindGameManagerEvents();
        }

        private void OnDisable()
        {
            if (workPad != null)
            {
                workPad.OnEntered -= HandlePadEntered;
                workPad.OnExited -= HandlePadExited;
            }
            UnbindGameManagerEvents();
            StopPickaxeImmediate();
        }

        private void Start()
        {
            TryBindGameManagerEvents();
            SyncVisualToCurrentMineLevel();
            if (miningHitFeedback == null)
                miningHitFeedback = FindAnyObjectByType<MiningHitFeedback>();
            StopPickaxeImmediate();
        }

        private void TryBindGameManagerEvents()
        {
            var gm = GameManager.Instance;
            if (gm == null)
                return;

            if (gm.MineLevelData != null && !_subscribedMineLevel)
            {
                gm.MineLevelData.OnMineLevelChanged += HandleMineLevelChanged;
                _subscribedMineLevel = true;
            }

            if (!_subscribedReset)
            {
                gm.OnResetForTesting += HandleResetForTesting;
                _subscribedReset = true;
            }
        }

        private void UnbindGameManagerEvents()
        {
            var gm = GameManager.Instance;
            if (gm == null)
                return;

            if (gm.MineLevelData != null && _subscribedMineLevel)
            {
                gm.MineLevelData.OnMineLevelChanged -= HandleMineLevelChanged;
                _subscribedMineLevel = false;
            }

            if (_subscribedReset)
            {
                gm.OnResetForTesting -= HandleResetForTesting;
                _subscribedReset = false;
            }
        }

        private void HandleResetForTesting()
        {
            _tickTimer = 0f;
            _finalImpactHoldTimer = 0f;
            _minedCountThisVisit = 0;
            LastGrantedOreItemIdx = 0;
            LastGrantedOreCount = 0;
            TotalMiningHitsCount = 0;
            IsMining = false;
            IsBagFullBlocked = false;
            TickProgress01 = 0f;
            _forcedYieldCountsForTesting.Clear();
            StopPickaxeImmediate();
        }

        private void HandleMineLevelChanged(int newLevel)
        {
            SyncVisualToCurrentMineLevel();
        }

        private void SyncVisualToCurrentMineLevel()
        {
            if (visualController == null)
                visualController = GetComponent<FacilityVisualController>();
            var gm = GameManager.Instance;
            if (visualController != null && gm != null)
                visualController.SetVisualLevel(gm.MineLevel);
        }

        private bool CanMineNow(GameManager gm, out MiningYieldRow yieldRow)
        {
            yieldRow = null;
            if (gm == null || gm.Inventory == null)
                return false;

            if (gm.MineLevelData != null)
                yieldRow = gm.MineLevelData.CurrentYieldRow;
            if (yieldRow == null && gm.DataRepo != null)
                yieldRow = gm.DataRepo.GetMiningYieldRow(gm.MineLevel);

            int totalOre = gm.Inventory.GetTotalOreCount();
            return yieldRow != null
                ? yieldRow.CanMine(totalOre)
                : !gm.Inventory.IsOreBagFull;
        }

        private void StopPickaxeImmediate()
        {
            _finalImpactHoldTimer = 0f;
            if (pickaxeVisual != null)
                pickaxeVisual.Hide();
        }

        private void HandlePadEntered(BlacksmithController player)
        {
            _occupant = player;
            _minedCountThisVisit = 0;
            _tickTimer = 0f;
            TickProgress01 = 0f;
            StopPickaxeImmediate();

            var gm = GameManager.Instance;
            if (CanMineNow(gm, out _))
            {
                IsBagFullBlocked = false;
                IsMining = true;
                if (_occupant != null)
                    _occupant.SetWorkState(WorkAnimState.Mining);
                if (pickaxeVisual != null)
                    pickaxeVisual.SetProgress(0f);
            }
            else
            {
                IsMining = false;
                IsBagFullBlocked = gm != null && gm.Inventory != null && gm.Inventory.IsOreBagFull;
            }
        }

        private void HandlePadExited(BlacksmithController player)
        {
            if (_occupant != null)
                _occupant.SetWorkState(WorkAnimState.Idle);

            _occupant = null;
            _minedCountThisVisit = 0;
            IsMining = false;
            IsBagFullBlocked = false;
            TickProgress01 = 0f;
            _tickTimer = 0f;
            StopPickaxeImmediate();
        }

        private void Update()
        {
            if (!_subscribedMineLevel || !_subscribedReset)
                TryBindGameManagerEvents();

            // Defensive sync: if WorkPad became occupied before OnEnable subscribed (or across a reset), bind occupant immediately
            if (_occupant == null && workPad != null && workPad.IsOccupied && workPad.CurrentOccupant != null)
                HandlePadEntered(workPad.CurrentOccupant);

            var gm = GameManager.Instance;
            if (gm == null || _occupant == null || workPad == null || !workPad.IsOccupied)
            {
                IsMining = false;
                IsBagFullBlocked = false;
                TickProgress01 = 0f;
                _tickTimer = 0f;
                StopPickaxeImmediate();
                return;
            }

            if (_finalImpactHoldTimer > 0f)
            {
                _finalImpactHoldTimer -= Time.deltaTime;
                if (_finalImpactHoldTimer <= 0f)
                    StopPickaxeImmediate();
            }

            if (!CanMineNow(gm, out _))
            {
                IsMining = false;
                IsBagFullBlocked = true;
                TickProgress01 = 0f;
                _tickTimer = 0f;
                _occupant.SetWorkState(WorkAnimState.Idle);
                if (_finalImpactHoldTimer <= 0f && pickaxeVisual != null)
                    pickaxeVisual.Hide();
                return;
            }

            IsBagFullBlocked = false;
            IsMining = true;
            _occupant.SetWorkState(WorkAnimState.Mining);

            float tickDuration = Mathf.Max(0.05f, gm.GetEffectiveMiningTickSeconds());
            _tickTimer += Time.deltaTime;
            TickProgress01 = Mathf.Clamp01(_tickTimer / tickDuration);

            // Process completed ticks cleanly (re-checking pad occupancy & CanMine right before every grant)
            bool hitTriggeredThisFrame = false;
            while (_tickTimer >= tickDuration)
            {
                if (_occupant == null || workPad == null || !workPad.IsOccupied || !CanMineNow(gm, out var activeYieldRow))
                {
                    _tickTimer = 0f;
                    TickProgress01 = 0f;
                    IsMining = false;
                    IsBagFullBlocked = gm.Inventory != null && gm.Inventory.IsOreBagFull;
                    if (_occupant != null)
                        _occupant.SetWorkState(WorkAnimState.Idle);
                    if (!hitTriggeredThisFrame)
                        StopPickaxeImmediate();
                    break;
                }

                _tickTimer -= tickDuration;

                int levelGroupIdx = gm.MineLevelData != null ? gm.MineLevelData.CurrentLevelGroupIdx : gm.MineLevel;
                MiningRow drop = gm.DataRepo.RollMiningDrop(levelGroupIdx);
                int rolledCount = ResolveYieldCount(gm);

                if (drop != null && gm.Inventory.TryAddMinedOreAllowingFinalOverflow(drop.itemIdx, rolledCount, activeYieldRow))
                {
                    hitTriggeredThisFrame = true;
                    _minedCountThisVisit += rolledCount;
                    LastGrantedOreItemIdx = drop.itemIdx;
                    LastGrantedOreCount = rolledCount;
                    TotalMiningHitsCount++;

                    if (pickaxeVisual != null)
                        pickaxeVisual.SetProgress(1f);

                    if (miningHitFeedback == null)
                        miningHitFeedback = FindAnyObjectByType<MiningHitFeedback>();
                    if (miningHitFeedback != null)
                        miningHitFeedback.Play(rolledCount, ResolveHitAnchor(), ResolveCartGainAnchor());

                    OnMiningHitGranted?.Invoke(drop.itemIdx, rolledCount);
                    SpawnMinedOreVisuals(drop.itemIdx, rolledCount, _occupant.OreSpawnPoint);
                }

                // After a valid hit, if capacity is now reached or exceeded (e.g., 29/30 + 4 -> 33/30),
                // finish the current impact visual cleanly and stop without starting a new swing.
                if (!CanMineNow(gm, out _))
                {
                    if (_minedCountThisVisit > 0)
                    {
                        _occupant.ReserveDepartureBoost(workPad);
                        _minedCountThisVisit = 0;
                    }
                    _tickTimer = 0f;
                    TickProgress01 = 0f;
                    IsMining = false;
                    IsBagFullBlocked = true;
                    _occupant.SetWorkState(WorkAnimState.Idle);
                    _finalImpactHoldTimer = FinalImpactLingerSeconds;
                    break;
                }
            }

            if (IsMining && pickaxeVisual != null)
            {
                TickProgress01 = Mathf.Clamp01(_tickTimer / tickDuration);
                pickaxeVisual.SetProgress(hitTriggeredThisFrame ? 1f : TickProgress01);
            }
        }

        private int ResolveYieldCount(GameManager gm)
        {
            if (_forcedYieldCountsForTesting.Count > 0)
                return Mathf.Clamp(_forcedYieldCountsForTesting.Dequeue(), 1, 4);

            return gm != null && gm.DataRepo != null
                ? gm.DataRepo.RollMiningYieldCount(gm.MineLevel)
                : 1;
        }

        private Transform ResolveHitAnchor()
        {
            if (miningHitAnchor != null)
                return miningHitAnchor;
            if (pickaxeVisual != null)
                return pickaxeVisual.transform;
            return oreOriginPoint != null ? oreOriginPoint : transform;
        }

        private Transform ResolveCartGainAnchor()
        {
            if (_occupant != null)
            {
                if (_occupant.IsHandCartModeActive && _occupant.ActiveCart != null && _occupant.ActiveCart.OreGainFxAnchor != null)
                    return _occupant.ActiveCart.OreGainFxAnchor;
                if (_occupant.OreSpawnPoint != null)
                    return _occupant.OreSpawnPoint;
                return _occupant.transform;
            }
            return null;
        }

        private void SpawnMinedOreVisuals(int oreItemIdx, int count, Transform targetBagPoint)
        {
            int visualCount = Mathf.Clamp(count, 1, 4);
            for (int i = 0; i < visualCount; i++)
            {
                float spreadX = visualCount == 1 ? 0f : (i - (visualCount - 1) * 0.5f) * 0.24f;
                float extraArc = i * 0.14f;
                SpawnMinedOreVisual(oreItemIdx, targetBagPoint, new Vector3(spreadX, 0f, 0f), extraArc);
            }
        }

        private void SpawnMinedOreVisual(int oreItemIdx, Transform targetBagPoint, Vector3 startOffset, float extraArcHeight)
        {
            var gm = GameManager.Instance;
            float arcHeight = (gm != null && gm.Config != null ? gm.Config.minePickupArcHeight : 1.35f) + extraArcHeight;
            float duration = gm != null && gm.Config != null ? gm.Config.minePickupDuration : 0.24f;

            Vector3 startPos = (oreOriginPoint != null ? oreOriginPoint.position : transform.position + Vector3.up * 0.8f) + startOffset;
            Vector3 endPos = targetBagPoint != null ? targetBagPoint.position : startPos + Vector3.up;

            GameObject prefab = gm != null ? gm.GetItemVisualPrefab(oreItemIdx) : null;
            if (prefab == null)
                prefab = ironOrePrefab;

            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, startPos, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
                go.name = $"MinedOre_{oreItemIdx}_Pickup";
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "MinedOreFly_Fallback";
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
                go.transform.localScale = Vector3.one * 0.35f;
                var renderer = go.GetComponent<MeshRenderer>();
                if (renderer != null && oreChunkMaterial != null)
                    renderer.sharedMaterial = oreChunkMaterial;
            }

            var proj = go.AddComponent<ParabolicProjectile>();
            proj.Launch(startPos, endPos, arcHeight, duration, dynamicEndTarget: targetBagPoint, endScaleFactor: 0.52f);
        }
    }
}
