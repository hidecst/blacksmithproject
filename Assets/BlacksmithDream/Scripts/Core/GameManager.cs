using System;
using BlacksmithDream.Data;
using UnityEngine;

namespace BlacksmithDream.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Configuration")]
        [SerializeField] private PrototypeConfig config;
        [SerializeField] private ItemVisualCatalog visualCatalog;

        [Header("Loaded Table Summary (Read-Only)")]
        [SerializeField] private string loadedTablesSummary;

        public PrototypeConfig Config => config;
        public ItemVisualCatalog VisualCatalog => visualCatalog;
        public GameDataRepository DataRepo { get; private set; }
        public InventoryManager Inventory { get; private set; }
        public ProgressionManager Progression { get; private set; }

        public int MineLevel { get; private set; } = 1;
        public bool IsStage1GoalReached => Inventory != null && Inventory.GetCount(ItemIds.IronCrate) >= config.stage1GoalIronCrateCount;

        public event Action OnInitialized;
        public event Action OnStage1GoalReached;

        private bool _stage1GoalNotified;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (config == null)
            {
                config = Resources.Load<PrototypeConfig>("PrototypeConfig");
                if (config == null)
                    config = ScriptableObject.CreateInstance<PrototypeConfig>();
            }

            if (visualCatalog == null)
                visualCatalog = Resources.Load<ItemVisualCatalog>("ItemVisualCatalog");

            DataRepo = new GameDataRepository();
            if (DataRepo.Load())
            {
                var r = DataRepo.Root;
                loadedTablesSummary =
                    $"Item:{r.itemList.Count} | Mining:{r.miningRows.Count}(Tick {DataRepo.MiningTickSeconds}s) | " +
                    $"Level:{r.levelRows.Count} | Action:{r.actionConfigs.Count} | Craft:{r.craftRows.Count} | " +
                    $"SellPrice:{r.sellPrices.Count} | DonateList:{r.donateList.Count}/Chance:{r.donateChances.Count}/Reward:{r.donateRewards.Count}";
                Debug.Log($"[GameManager] Loaded Drive TableData -> {loadedTablesSummary}");
            }

            var save = SaveSystem.Load(config.initialGold, config.initialMineLevel);
            MineLevel = Math.Max(1, save.mineLevel);

            Inventory = new InventoryManager(config.initialOreBagCapacity, config.crateCapacity, save.gold);
            Progression = new ProgressionManager(DataRepo, save.totalExp);

            Inventory.OnInventoryChanged += HandleInventoryChanged;
            Inventory.OnGoldChanged += _ => PersistState();
            Progression.OnProgressionChanged += PersistState;

            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;

            OnInitialized?.Invoke();
        }

        private void HandleInventoryChanged()
        {
            if (!_stage1GoalNotified && IsStage1GoalReached)
            {
                _stage1GoalNotified = true;
                OnStage1GoalReached?.Invoke();
            }
        }

        public float GetEffectiveMiningTickSeconds()
        {
            if (config != null && config.overrideMiningTickSeconds > 0f)
                return config.overrideMiningTickSeconds;
            return DataRepo != null ? DataRepo.MiningTickSeconds : 0.3f;
        }

        public float GetEffectiveCraftTickSeconds()
        {
            return config != null && config.craftTickSeconds > 0f ? config.craftTickSeconds : 0.3f;
        }

        public float GetEffectiveSellStartDelaySeconds()
        {
            return config != null && config.sellStartDelaySeconds > 0f ? config.sellStartDelaySeconds : 0f;
        }

        public float GetEffectiveSellTickSeconds()
        {
            return config != null && config.sellTickSeconds > 0f ? config.sellTickSeconds : 0.35f;
        }

        public GameObject GetItemVisualPrefab(int itemIdx)
        {
            return visualCatalog != null ? visualCatalog.GetPrefab(itemIdx) : null;
        }

        public void SetMineLevelForTesting(int level)
        {
            MineLevel = Mathf.Clamp(level, 1, 10);
            PersistState();
        }

        public void PersistState()
        {
            if (Inventory == null || Progression == null) return;

            SaveSystem.Save(new BlacksmithSaveData
            {
                totalExp = Progression.TotalExp,
                gold = Inventory.Gold,
                mineLevel = MineLevel
            });
        }

        public void ResetAllProgressForTesting()
        {
            _stage1GoalNotified = false;
            SaveSystem.DeleteSave();
            MineLevel = config.initialMineLevel;
            Inventory.ResetItemsForTesting(config.initialGold);
            Progression.ResetExp();
            PersistState();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
                PersistState();
        }

        private void OnApplicationQuit()
        {
            PersistState();
        }
    }
}
