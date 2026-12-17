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
        public MineLevel MineLevelData { get; private set; }

        public int MineLevel => MineLevelData != null ? MineLevelData.CurrentLevel : 1;
        public bool IsStage1GoalReached => Inventory != null && Inventory.GetCount(ItemIds.IronCrate) >= config.stage1GoalIronCrateCount;
        public bool IsMercenaryModalOpen { get; private set; }
        public bool IsUpgradeModalOpen { get; private set; }
        public bool IsGameplayInputBlocked => IsMercenaryModalOpen || IsUpgradeModalOpen;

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
                    $"Item:{r.itemList.Count} | MineLevel:{r.mineLevelRows.Count} | MiningYield:{r.miningYieldRows.Count} | Mining:{r.miningRows.Count}(BaseTick {DataRepo.MiningTickSeconds}s) | " +
                    $"Craft:{r.craftRows.Count} | SellPrice:{r.sellPrices.Count} | DonateList:{r.donateList.Count}/Chance:{r.donateChances.Count}/Reward:{r.donateRewards.Count}";
                Debug.Log($"[GameManager] Loaded Drive TableData -> {loadedTablesSummary}");
            }

            var save = SaveSystem.Load(config.initialGold, config.initialMineLevel);
            _lastConfiguredInitialMineLevel = Mathf.Clamp(config.initialMineLevel, 1, 10);

            int restoredMineLevel = Mathf.Clamp(save.mineLevel, 1, 10);
            MineLevelData = new MineLevel(DataRepo, restoredMineLevel);

            Inventory = new InventoryManager(MineLevelData.CurrentOreCapacity, config.crateCapacity, save.gold);

            if (save.savedOres != null)
            {
                for (int i = 0; i < save.savedOres.Count; i++)
                {
                    var entry = save.savedOres[i];
                    if (entry != null && entry.count > 0)
                        Inventory.RestoreOreCountWithoutClamping(entry.itemIdx, entry.count, notify: false);
                }
            }

            Inventory.OnInventoryChanged += HandleInventoryChanged;
            Inventory.OnGoldChanged += _ => PersistState();
            MineLevelData.OnMineLevelChanged += _ => PersistState();

            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;

            OnInitialized?.Invoke();
        }

        private void Update()
        {
            // Allow live MineLevel testing via Inspector tweak of PrototypeConfig.initialMineLevel
            if (config != null && MineLevelData != null)
            {
                int cfgLevel = Mathf.Clamp(config.initialMineLevel, 1, MineLevelData.MaxLevel);
                if (cfgLevel != _lastConfiguredInitialMineLevel)
                {
                    _lastConfiguredInitialMineLevel = cfgLevel;
                    MineLevelData.SetLevel(cfgLevel, Inventory, notify: true);
                }
            }
        }

        private void HandleInventoryChanged()
        {
            PersistState();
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
            if (MineLevelData != null)
                return MineLevelData.CurrentTickSeconds;
            return DataRepo != null ? DataRepo.MiningTickSeconds : 1.0f;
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

        public void SetUpgradeModalOpen(bool open)
        {
            IsUpgradeModalOpen = open;
            RefreshModalTimeScale();
        }

        private void RefreshModalTimeScale()
        {
            bool shouldPause = (IsMercenaryModalOpen || IsUpgradeModalOpen)
                            && config != null
                            && config.pauseGameWhileMercenaryUiOpen;
            Time.timeScale = shouldPause ? 0f : 1f;
        }

        public bool TryUpgradeMine()
        {
            if (MineLevelData == null || Inventory == null)
                return false;

            bool upgraded = MineLevelData.TryUpgrade(Inventory);
            if (upgraded)
                PersistState();
            return upgraded;
        }

        public GameObject GetItemVisualPrefab(int itemIdx)
        {
            return visualCatalog != null ? visualCatalog.GetPrefab(itemIdx) : null;
        }

        public void SetMineLevelForTesting(int level)
        {
            MineLevelData?.SetLevel(level, Inventory, notify: true);
            PersistState();
        }

        public void PersistState()
        {
            if (Inventory == null || MineLevelData == null) return;

            SaveSystem.Save(new BlacksmithSaveData
            {
                gold = Inventory.Gold,
                mineLevel = MineLevelData.CurrentLevel,
                savedOres = Inventory.CreateSavedOreSnapshot()
            });
        }

        public void ResetAllProgressForTesting()
        {
            IsMercenaryModalOpen = false;
            IsUpgradeModalOpen = false;
            RefreshModalTimeScale();
            _stage1GoalNotified = false;
            SaveSystem.DeleteSave();

            int resetLevel = config != null ? Mathf.Clamp(config.initialMineLevel, 1, 10) : 1;
            int resetGold = config != null ? config.initialGold : 0;
            Inventory.ResetItemsForTesting(resetGold);
            MineLevelData.ResetLevel(resetLevel, Inventory);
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
