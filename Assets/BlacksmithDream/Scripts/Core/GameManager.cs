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

        public PrototypeConfig Config => config;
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

            DataRepo = new GameDataRepository();
            DataRepo.Load();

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
