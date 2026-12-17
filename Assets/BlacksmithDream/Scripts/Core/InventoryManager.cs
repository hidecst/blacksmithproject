using System;
using System.Collections.Generic;
using BlacksmithDream.Data;
using BlacksmithDream.MiningV2;

namespace BlacksmithDream.Core
{
    public class InventoryManager
    {
        private readonly Dictionary<int, int> _itemCounts = new Dictionary<int, int>();
        private readonly List<int> _carriedCrateOrder = new List<int>();

        public int OreBagCapacity { get; private set; }
        public int CrateCapacity { get; private set; }
        public int Gold { get; private set; }
        public IReadOnlyList<int> CarriedCrateOrder => _carriedCrateOrder;

        public event Action OnInventoryChanged;
        public event Action<int> OnGoldChanged;

        public InventoryManager(int oreBagCapacity, int crateCapacity, int initialGold)
        {
            OreBagCapacity = Math.Max(1, oreBagCapacity);
            CrateCapacity = crateCapacity;
            Gold = Math.Max(0, initialGold);
        }

        public int GetCount(int itemIdx)
        {
            return _itemCounts.TryGetValue(itemIdx, out int count) ? count : 0;
        }

        public int GetTotalOreCount()
        {
            int sum = 0;
            foreach (var kv in _itemCounts)
            {
                if (ItemIds.IsOre(kv.Key))
                    sum += kv.Value;
            }
            return sum;
        }

        public int GetTotalCrateCount()
        {
            int sum = 0;
            foreach (var kv in _itemCounts)
            {
                if (ItemIds.IsCrate(kv.Key))
                    sum += kv.Value;
            }
            return sum;
        }

        public bool IsOreBagFull => GetTotalOreCount() >= OreBagCapacity;

        public bool CanAddCrate(int amount = 1)
        {
            if (amount <= 0) return false;
            if (CrateCapacity <= 0) return true;
            return GetTotalCrateCount() + amount <= CrateCapacity;
        }

        public bool TryAddOre(int oreItemIdx, int amount)
        {
            if (!ItemIds.IsOre(oreItemIdx) || amount <= 0)
                return false;

            if (GetTotalOreCount() + amount > OreBagCapacity)
                return false;

            _itemCounts[oreItemIdx] = GetCount(oreItemIdx) + amount;
            OnInventoryChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Atomic Mining V2 ore credit: checks CanMine (totalOre &lt; capacity) immediately before adding
        /// and credits the full rolled amount in one step so the final valid hit can overflow capacity
        /// (e.g. 29/30 + 4 -> 33/30) without relaxing non-mining bag limits.
        /// </summary>
        public bool TryAddMinedOreAllowingFinalOverflow(int oreItemIdx, int amount, MiningYieldRow yieldRow = null)
        {
            if (!ItemIds.IsOre(oreItemIdx) || amount <= 0)
                return false;

            int totalOre = GetTotalOreCount();
            bool canMine = yieldRow != null
                ? yieldRow.CanMine(totalOre)
                : totalOre >= 0 && totalOre < OreBagCapacity;
            if (!canMine)
                return false;

            _itemCounts[oreItemIdx] = GetCount(oreItemIdx) + amount;
            OnInventoryChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Restores saved ore counts without clamping overflow amounts above OreBagCapacity.
        /// </summary>
        public void RestoreOreCountWithoutClamping(int oreItemIdx, int count, bool notify = false)
        {
            if (!ItemIds.IsOre(oreItemIdx) || count <= 0)
                return;

            _itemCounts[oreItemIdx] = count;
            if (notify)
                OnInventoryChanged?.Invoke();
        }

        public List<SavedItemCount> CreateSavedOreSnapshot()
        {
            var list = new List<SavedItemCount>();
            foreach (var kv in _itemCounts)
            {
                if (ItemIds.IsOre(kv.Key) && kv.Value > 0)
                    list.Add(new SavedItemCount { itemIdx = kv.Key, count = kv.Value });
            }
            return list;
        }

        /// <summary>
        /// Finds the next available craftable recipe based on owned ores (does not mix different ore types).
        /// </summary>
        public CraftRow FindNextCraftableRecipe(IReadOnlyList<CraftRow> craftRows)
        {
            if (craftRows == null) return null;

            for (int i = 0; i < craftRows.Count; i++)
            {
                var row = craftRows[i];
                if (GetCount(row.needItemIdx) >= row.needItemCnt && CanAddCrate(row.resultItemCnt))
                    return row;
            }
            return null;
        }

        /// <summary>
        /// Atomically deducts required ore and produces the matching equipment crate.
        /// Guarantees zero ore loss or duplicate crate creation even on rapid pad exit/re-entry.
        /// </summary>
        public bool TryConsumeAndCraft(CraftRow recipe)
        {
            if (recipe == null)
                return false;

            int owned = GetCount(recipe.needItemIdx);
            if (owned < recipe.needItemCnt)
                return false;

            if (!CanAddCrate(recipe.resultItemCnt))
                return false;

            _itemCounts[recipe.needItemIdx] = owned - recipe.needItemCnt;
            _itemCounts[recipe.resultItemIdx] = GetCount(recipe.resultItemIdx) + recipe.resultItemCnt;
            if (ItemIds.IsCrate(recipe.resultItemIdx))
            {
                for (int i = 0; i < recipe.resultItemCnt; i++)
                    _carriedCrateOrder.Add(recipe.resultItemIdx);
            }
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool TryConsumeItem(int itemIdx, int amount)
        {
            if (amount <= 0) return false;
            int owned = GetCount(itemIdx);
            if (owned < amount) return false;

            _itemCounts[itemIdx] = owned - amount;
            if (ItemIds.IsCrate(itemIdx))
            {
                int toRemove = amount;
                for (int i = _carriedCrateOrder.Count - 1; i >= 0 && toRemove > 0; i--)
                {
                    if (_carriedCrateOrder[i] == itemIdx)
                    {
                        _carriedCrateOrder.RemoveAt(i);
                        toRemove--;
                    }
                }
            }
            OnInventoryChanged?.Invoke();
            return true;
        }

        public void SetOreBagCapacity(int newCapacity)
        {
            int clamped = Math.Max(1, newCapacity);
            if (OreBagCapacity == clamped)
                return;

            OreBagCapacity = clamped;
            OnInventoryChanged?.Invoke();
        }

        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            Gold += amount;
            OnGoldChanged?.Invoke(Gold);
        }

        public bool TrySpendGold(int amount)
        {
            if (amount < 0) return false;
            if (amount == 0) return true;
            if (Gold < amount) return false;

            Gold -= amount;
            OnGoldChanged?.Invoke(Gold);
            return true;
        }

        public void ResetItemsForTesting(int initialGold)
        {
            _itemCounts.Clear();
            _carriedCrateOrder.Clear();
            Gold = Math.Max(0, initialGold);
            OnInventoryChanged?.Invoke();
            OnGoldChanged?.Invoke(Gold);
        }
    }
}
