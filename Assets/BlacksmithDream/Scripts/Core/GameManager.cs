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
        public bool IsMercenaryModalOpen { get; private set; }
        public bool IsLevelUpModalOpen { get; private set; }
        public bool IsGameplayInputBlocked => IsMercenaryModalOpen || IsLevelUpModalOpen;

        public event Action OnInitialized;
        public event Action OnStage1GoalReached;
        public event Action OnResetForTesting;

        private bool _stage1GoalNotified;
        private int _lastConfiguredInitialMineLevel;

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
            _lastConfiguredInitialMineLevel = Mathf.Clamp(config.initialMineLevel, 1, 10);
            // Respect PrototypeConfig.initialMineLevel when testing higher mine levels in Editor
            MineLevel = _lastConfiguredInitialMineLevel;

            Inventory = new InventoryManager(config.initialOreBagCapacity, config.crateCapacity, save.gold);
            Progression = new ProgressionManager(DataRepo, save.totalExp);

            Inventory.OnInventoryChanged += HandleInventoryChanged;
            Inventory.OnGoldChanged += _ => PersistState();
            Progression.OnProgressionChanged += PersistState;

            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;

            OnInitialized?.Invoke();
        }

        private void Update()
        {
            if (config != null)
            {
                int cfgLevel = Mathf.Clamp(config.initialMineLevel, 1, 10);
                if (cfgLevel != _lastConfiguredInitialMineLevel)
                {
                    _lastConfiguredInitialMineLevel = cfgLevel;
                    MineLevel = cfgLevel;
                }
            }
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

        public float GetEffectiveExpeditionSeconds()
        {
            if (config != null && config.overrideExpeditionSeconds > 0f)
                return config.overrideExpeditionSeconds;
            return DataRepo != null && DataRepo.DonateConfig != null && DataRepo.DonateConfig.comeBackTime > 0
                ? DataRepo.DonateConfig.comeBackTime
                : 5f;
        }

        public float GetEffectiveExpeditionCooldownSeconds()
        {
            if (config != null && config.overrideExpeditionCooldownSeconds > 0f)
                return config.overrideExpeditionCooldownSeconds;
            return DataRepo != null && DataRepo.DonateConfig != null && DataRepo.DonateConfig.coolTime > 0
                ? DataRepo.DonateConfig.coolTime
                : 3f;
        }

        public float GetEffectiveRevealShakeSeconds()
        {
            return config != null && config.mercenaryRevealShakeSeconds > 0f
                ? config.mercenaryRevealShakeSeconds
                : 3f;
        }

        public void SetModalUiOpen(bool open)
        {
            IsMercenaryModalOpen = open;
            RefreshModalTimeScale();
        }

        /// <summary>
        /// Blocks character drag movement while Level-Up popup is open, while keeping Time.timeScale = 1
        /// so running expeditions continue smoothly per LevelUp-UI.md.
        /// </summary>
        public void SetLevelUpModalOpen(bool open)
        {
            IsLevelUpModalOpen = open;
            RefreshModalTimeScale();
        }

        private void RefreshModalTimeScale()
        {
            if (IsMercenaryModalOpen && config != null && config.pauseGameWhileMercenaryUiOpen)
                Time.timeScale = 0f;
            else
                Time.timeScale = 1f;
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
            IsMercenaryModalOpen = false;
            IsLevelUpModalOpen = false;
            RefreshModalTimeScale();
            _stage1GoalNotified = false;
            SaveSystem.DeleteSave();
            MineLevel = config.initialMineLevel;
            Inventory.ResetItemsForTesting(config.initialGold);
            Progression.ResetExp();
            PersistState();
            OnResetForTesting?.Invoke();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Time.timeScale = 1f;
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
