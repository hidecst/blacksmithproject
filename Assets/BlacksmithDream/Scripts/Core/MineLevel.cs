using System;
using BlacksmithDream.Data;
using BlacksmithDream.MiningV2;

namespace BlacksmithDream.Core
{
    /// <summary>
    /// Independent Mine facility level manager backed by the Mining.MineLevel table (Lv.1..10, MAX at NextLevel == -1).
    /// Controls mining tick speed, ore bag capacity, ore drop probability group, upgrade gold cost, and persistence.
    /// Replaces the deprecated blacksmith character level/EXP system per 2026-12-14 GEMINI_HANDOFF.md.
    /// </summary>
    public class MineLevel
    {
        public const int MinLevel = 1;
        public const int DefaultMaxLevel = 10;

        private readonly GameDataRepository _repo;

        public int CurrentLevel { get; private set; } = MinLevel;
        public int MaxLevel { get; private set; } = DefaultMaxLevel;
        public MineLevelRow CurrentRow { get; private set; }
        public MineLevelRow NextRow { get; private set; }
        public MiningYieldRow CurrentYieldRow { get; private set; }
        public MiningYieldRow NextYieldRow { get; private set; }

        public bool IsMaxLevel => CurrentRow == null || CurrentRow.nextLevel == -1 || NextRow == null;
        public int UpgradeCostGold => IsMaxLevel ? 0 : Math.Max(0, NextRow.needGold);
        public float CurrentTickSeconds => _repo != null
            ? _repo.MiningTickSeconds
            : (CurrentRow != null && CurrentRow.tickCnt > 0f ? CurrentRow.tickCnt : 0.5f);
        public int CurrentOreCapacity => CurrentYieldRow != null && CurrentYieldRow.OreCapacity > 0
            ? CurrentYieldRow.OreCapacity
            : (CurrentRow != null && CurrentRow.oreCapacity > 0 ? CurrentRow.oreCapacity : 10);
        public int CurrentLevelGroupIdx => CurrentRow != null && CurrentRow.levelGroupIdx > 0
            ? CurrentRow.levelGroupIdx
            : CurrentLevel;

        public event Action<int> OnMineLevelChanged;

        public MineLevel(GameDataRepository repo, int initialLevel)
        {
            _repo = repo;
            ComputeMaxLevel();
            ApplyLevelInternal(initialLevel, notify: false);
        }

        private void ComputeMaxLevel()
        {
            MaxLevel = DefaultMaxLevel;
            var all = _repo != null ? _repo.GetAllMineLevels() : null;
            if (all == null || all.Count == 0)
                return;

            int highest = MinLevel;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].levelIdx > highest)
                    highest = all[i].levelIdx;
            }
            MaxLevel = highest;
        }

        public bool CanUpgrade(InventoryManager inventory)
        {
            if (IsMaxLevel || NextRow == null || inventory == null)
                return false;
            return inventory.Gold >= UpgradeCostGold;
        }

        /// <summary>
        /// Atomically deducts gold for NextRow.needGold exactly once, advances Mine level,
        /// updates ore bag capacity immediately, and fires OnMineLevelChanged.
        /// </summary>
        public bool TryUpgrade(InventoryManager inventory)
        {
            if (!CanUpgrade(inventory))
                return false;

            int cost = UpgradeCostGold;
            int targetLevel = NextRow.levelIdx;

            if (!inventory.TrySpendGold(cost))
                return false;

            ApplyLevelInternal(targetLevel, notify: true);
            inventory.SetOreBagCapacity(CurrentOreCapacity);
            return true;
        }

        public void SetLevel(int level, InventoryManager inventory, bool notify = true)
        {
            ApplyLevelInternal(level, notify);
            inventory?.SetOreBagCapacity(CurrentOreCapacity);
        }

        public void ResetLevel(int initialLevel, InventoryManager inventory)
        {
            ApplyLevelInternal(initialLevel, notify: true);
            inventory?.SetOreBagCapacity(CurrentOreCapacity);
        }

        private void ApplyLevelInternal(int level, bool notify)
        {
            int clamped = Math.Max(MinLevel, Math.Min(MaxLevel, level));
            CurrentLevel = clamped;

            if (_repo != null)
            {
                CurrentRow = _repo.GetMineLevelRow(CurrentLevel) ?? _repo.GetMineLevelRow(MinLevel);
                NextRow = (CurrentRow != null && CurrentRow.nextLevel > 0)
                    ? _repo.GetMineLevelRow(CurrentRow.nextLevel)
                    : null;
                CurrentYieldRow = _repo.GetMiningYieldRow(CurrentLevel) ?? _repo.GetMiningYieldRow(MinLevel);
                NextYieldRow = NextRow != null
                    ? _repo.GetMiningYieldRow(NextRow.levelIdx)
                    : null;
            }
            else
            {
                CurrentRow = new MineLevelRow
                {
                    key = clamped,
                    levelIdx = clamped,
                    nextLevel = clamped >= MaxLevel ? -1 : clamped + 1,
                    needGold = clamped <= 1 ? 0 : (clamped - 1) * 300,
                    tickCnt = 0.5f,
                    oreCapacity = 10 + (clamped - 1) * 2,
                    levelGroupIdx = clamped
                };
                NextRow = clamped >= MaxLevel
                    ? null
                    : new MineLevelRow
                    {
                        key = clamped + 1,
                        levelIdx = clamped + 1,
                        nextLevel = (clamped + 1) >= MaxLevel ? -1 : clamped + 2,
                        needGold = clamped * 300,
                        tickCnt = 0.5f,
                        oreCapacity = 10 + clamped * 2,
                        levelGroupIdx = clamped + 1
                    };
                CurrentYieldRow = null;
                NextYieldRow = null;
            }

            if (notify)
                OnMineLevelChanged?.Invoke(CurrentLevel);
        }
    }
}
