using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlacksmithDream.Data
{
    public class GameDataRepository
    {
        private const string ResourcePath = "TableData/GameTables";

        public GameTablesRoot Root { get; private set; }

        private readonly Dictionary<int, ItemRow> _itemsById = new Dictionary<int, ItemRow>();
        private readonly Dictionary<int, List<MiningRow>> _miningByLevel = new Dictionary<int, List<MiningRow>>();
        private readonly Dictionary<int, LevelRow> _levelsById = new Dictionary<int, LevelRow>();
        private readonly Dictionary<string, int> _actionExp = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, CraftRow> _craftByNeedItem = new Dictionary<int, CraftRow>();
        private readonly Dictionary<int, int> _sellPriceByItem = new Dictionary<int, int>();

        public float MiningTickSeconds => Root?.miningConfig != null && Root.miningConfig.tickCnt > 0f
            ? Root.miningConfig.tickCnt
            : 0.3f;

        public bool Load()
        {
            var textAsset = Resources.Load<TextAsset>(ResourcePath);
            if (textAsset == null)
            {
                Debug.LogError($"[GameDataRepository] Missing table asset at Resources/{ResourcePath}.json");
                return false;
            }

            Root = JsonUtility.FromJson<GameTablesRoot>(textAsset.text);
            if (Root == null)
            {
                Debug.LogError("[GameDataRepository] Failed to parse GameTables.json");
                return false;
            }

            BuildIndexes();
            return true;
        }

        private void BuildIndexes()
        {
            _itemsById.Clear();
            foreach (var row in Root.itemList)
                _itemsById[row.itemIdx] = row;

            _miningByLevel.Clear();
            foreach (var row in Root.miningRows)
            {
                if (!_miningByLevel.TryGetValue(row.levelGroupIdx, out var list))
                {
                    list = new List<MiningRow>();
                    _miningByLevel[row.levelGroupIdx] = list;
                }
                list.Add(row);
            }

            _levelsById.Clear();
            foreach (var row in Root.levelRows)
                _levelsById[row.levelIdx] = row;

            _actionExp.Clear();
            foreach (var row in Root.actionConfigs)
                _actionExp[row.key] = row.expCnt;

            _craftByNeedItem.Clear();
            foreach (var row in Root.craftRows)
                _craftByNeedItem[row.needItemIdx] = row;

            _sellPriceByItem.Clear();
            foreach (var row in Root.sellPrices)
                _sellPriceByItem[row.itemIdx] = row.goldCnt;
        }

        public ItemRow GetItem(int itemIdx)
        {
            _itemsById.TryGetValue(itemIdx, out var row);
            return row;
        }

        public string GetItemName(int itemIdx)
        {
            return _itemsById.TryGetValue(itemIdx, out var row) ? row.itemName : $"Item({itemIdx})";
        }

        public int GetActionExp(string actionKey)
        {
            return _actionExp.TryGetValue(actionKey, out var exp) ? exp : 0;
        }

        public LevelRow GetLevelRow(int levelIdx)
        {
            _levelsById.TryGetValue(levelIdx, out var row);
            return row;
        }

        public IReadOnlyList<LevelRow> GetAllLevels() => Root.levelRows;

        public CraftRow GetCraftByOre(int oreItemIdx)
        {
            _craftByNeedItem.TryGetValue(oreItemIdx, out var row);
            return row;
        }

        public IReadOnlyList<CraftRow> GetAllCraftRows() => Root.craftRows;

        public int GetSellPrice(int crateItemIdx)
        {
            return _sellPriceByItem.TryGetValue(crateItemIdx, out var price) ? price : 0;
        }

        public MiningRow RollMiningDrop(int mineLevel)
        {
            if (!_miningByLevel.TryGetValue(mineLevel, out var rows) || rows.Count == 0)
            {
                Debug.LogWarning($"[GameDataRepository] Unknown mine level {mineLevel}, falling back to level 1.");
                if (!_miningByLevel.TryGetValue(1, out rows) || rows.Count == 0)
                    return null;
            }

            int totalWeight = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].chance > 0)
                    totalWeight += rows[i].chance;
            }

            if (totalWeight <= 0)
                return rows[0];

            int roll = UnityEngine.Random.Range(0, totalWeight);
            int acc = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].chance <= 0)
                    continue;

                acc += rows[i].chance;
                if (roll < acc)
                    return rows[i];
            }

            return rows[rows.Count - 1];
        }
    }
}
