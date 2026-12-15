using BlacksmithDream.Core;
using BlacksmithDream.Data;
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

        public WorkPad MiningPad => workPad;
        public FacilityUpgradePad UpgradePad => upgradePad;
        public FacilityVisualController VisualController => visualController;
        public GameObject IronOrePrefab => ironOrePrefab;

        public bool IsMining { get; private set; }
        public float TickProgress01 { get; private set; }
        public bool IsBagFullBlocked { get; private set; }

        private float _tickTimer;
        private BlacksmithController _occupant;
        private bool _subscribedMineLevel;
        private int _minedCountThisVisit;

        private void OnEnable()
        {
            if (workPad != null)
            {
                workPad.OnEntered += HandlePadEntered;
                workPad.OnExited += HandlePadExited;
            }
            TryBindMineLevel();
        }

        private void OnDisable()
        {
            if (workPad != null)
            {
                workPad.OnEntered -= HandlePadEntered;
                workPad.OnExited -= HandlePadExited;
            }
            UnbindMineLevel();
        }

        private void Start()
        {
            TryBindMineLevel();
            SyncVisualToCurrentMineLevel();
        }

        private void TryBindMineLevel()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.MineLevelData == null || _subscribedMineLevel)
                return;
            gm.MineLevelData.OnMineLevelChanged += HandleMineLevelChanged;
            _subscribedMineLevel = true;
        }

        private void UnbindMineLevel()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.MineLevelData == null || !_subscribedMineLevel)
                return;
            gm.MineLevelData.OnMineLevelChanged -= HandleMineLevelChanged;
            _subscribedMineLevel = false;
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

        private void HandlePadEntered(BlacksmithController player)
        {
            _occupant = player;
            _minedCountThisVisit = 0;
            var gm = GameManager.Instance;
            if (gm != null && gm.Config != null && gm.Config.resetTickOnPadExit)
                _tickTimer = 0f;
            if (gm != null && gm.Inventory != null && !gm.Inventory.IsOreBagFull)
            {
                IsBagFullBlocked = false;
                IsMining = true;
                if (_occupant != null)
                    _occupant.SetWorkState(WorkAnimState.Mining);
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

            if (GameManager.Instance != null && GameManager.Instance.Config.resetTickOnPadExit)
                _tickTimer = 0f;
        }

        private void Update()
        {
            if (!_subscribedMineLevel)
                TryBindMineLevel();

            // Defensive sync: if WorkPad became occupied before OnEnable subscribed (or across a reset), bind occupant immediately
            if (_occupant == null && workPad != null && workPad.IsOccupied && workPad.CurrentOccupant != null)
                HandlePadEntered(workPad.CurrentOccupant);

            var gm = GameManager.Instance;
            if (gm == null || _occupant == null || workPad == null || !workPad.IsOccupied)
            {
                IsMining = false;
                IsBagFullBlocked = false;
                TickProgress01 = 0f;
                return;
            }

            if (gm.Inventory.IsOreBagFull)
            {
                IsMining = false;
                IsBagFullBlocked = true;
                TickProgress01 = 0f;
                _tickTimer = 0f;
                _occupant.SetWorkState(WorkAnimState.Idle);
                return;
            }

            IsBagFullBlocked = false;
            IsMining = true;
            _occupant.SetWorkState(WorkAnimState.Mining);

            float tickDuration = Mathf.Max(0.05f, gm.GetEffectiveMiningTickSeconds());
            _tickTimer += Time.deltaTime;
            TickProgress01 = Mathf.Clamp01(_tickTimer / tickDuration);

            // Process completed ticks cleanly (carry small frame remainder only while still having bag room)
            while (_tickTimer >= tickDuration)
            {
                if (gm.Inventory.IsOreBagFull)
                {
                    _tickTimer = 0f;
                    TickProgress01 = 0f;
                    IsMining = false;
                    IsBagFullBlocked = true;
                    _occupant.SetWorkState(WorkAnimState.Idle);
                    break;
                }

                _tickTimer -= tickDuration;

                int levelGroupIdx = gm.MineLevelData != null ? gm.MineLevelData.CurrentLevelGroupIdx : gm.MineLevel;
                MiningRow drop = gm.DataRepo.RollMiningDrop(levelGroupIdx);
                if (drop != null && gm.Inventory.TryAddOre(drop.itemIdx, drop.cnt))
                {
                    _minedCountThisVisit++;
                    SpawnMinedOreVisual(drop.itemIdx, _occupant.OreSpawnPoint);
                }

                if (gm.Inventory.IsOreBagFull)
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
                    break;
                }
            }
        }

        private void SpawnMinedOreVisual(int oreItemIdx, Transform targetBagPoint)
        {
            var gm = GameManager.Instance;
            float arcHeight = gm != null && gm.Config != null ? gm.Config.minePickupArcHeight : 1.35f;
            float duration = gm != null && gm.Config != null ? gm.Config.minePickupDuration : 0.24f;

            Vector3 startPos = oreOriginPoint != null ? oreOriginPoint.position : transform.position + Vector3.up * 0.8f;
            Vector3 endPos = targetBagPoint != null ? targetBagPoint.position : startPos + Vector3.up;

            GameObject prefab = gm != null ? gm.GetItemVisualPrefab(oreItemIdx) : null;
            if (prefab == null)
                prefab = ironOrePrefab;

            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, startPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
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
