using System;
using System.Collections.Generic;
using BlacksmithDream.MiningV2;
using UnityEngine;

namespace BlacksmithDream.Data
{
    public struct DonateOutcome
    {
        public int SuccessType; // 1: 실패, 2: 소박, 3: 중박, 4: 대박
        public int RewardGroupIdx;
        public int RewardItemIdx;
        public int RewardItemCnt;
        public bool IsSuccess => SuccessType >= 2;
    }

    public class GameDataRepository
    {
        private const string ResourcePath = "TableData/GameTables";

        public GameTablesRoot Root { get; private set; }

        private readonly Dictionary<int, ItemRow> _itemsById = new Dictionary<int, ItemRow>();
        private readonly Dictionary<int, MineLevelRow> _mineLevelsById = new Dictionary<int, MineLevelRow>();
        private readonly Dictionary<int, MiningYieldRow> _miningYieldByLevel = new Dictionary<int, MiningYieldRow>();
        private readonly Dictionary<int, List<MiningRow>> _miningByLevel = new Dictionary<int, List<MiningRow>>();
        private readonly Dictionary<int, CraftRow> _craftByNeedItem = new Dictionary<int, CraftRow>();
        private readonly Dictionary<int, SellPriceRow> _sellPriceByItem = new Dictionary<int, SellPriceRow>();
        private readonly Dictionary<int, List<DonateChanceRow>> _donateChancesByGroup = new Dictionary<int, List<DonateChanceRow>>();
        private readonly Dictionary<int, DonateRewardRow> _donateRewardByGroup = new Dictionary<int, DonateRewardRow>();

        public float MiningTickSeconds => Root?.miningConfig != null && Root.miningConfig.tickCnt > 0f
            ? Root.miningConfig.tickCnt
            : 0.5f;

        public DonateConfigRow DonateConfig => Root?.donateConfig ?? new DonateConfigRow();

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
            if (!ValidateMiningYieldRows())
                return false;
            return true;
        }

        private bool ValidateMiningYieldRows()
        {
            if (_miningYieldByLevel.Count == 0)
            {
                Debug.LogError("[GameDataRepository] Missing MiningYield rows in GameTables.json");
                return false;
            }

            for (int lv = 1; lv <= 10; lv++)
            {
                if (!_miningYieldByLevel.TryGetValue(lv, out var row) || row == null)
                {
                    Debug.LogError($"[GameDataRepository] Missing MiningYield row for mine level {lv}.");
                    return false;
                }

                try
                {
                    row.Validate();
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[GameDataRepository] {ex.Message}");
                    return false;
                }
            }

            return true;
        }

        private void BuildIndexes()
        {
            _itemsById.Clear();
            foreach (var row in Root.itemList)
                _itemsById[row.itemIdx] = row;

            _mineLevelsById.Clear();
            if (Root.mineLevelRows != null)
            {
                foreach (var row in Root.mineLevelRows)
                    _mineLevelsById[row.levelIdx] = row;
            }

            _miningYieldByLevel.Clear();
            if (Root.miningYieldRows != null)
            {
                foreach (var row in Root.miningYieldRows)
                {
                    if (row != null)
                        _miningYieldByLevel[row.LevelIdx] = row;
                }
            }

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

            _craftByNeedItem.Clear();
            foreach (var row in Root.craftRows)
                _craftByNeedItem[row.needItemIdx] = row;

            _sellPriceByItem.Clear();
            foreach (var row in Root.sellPrices)
                _sellPriceByItem[row.itemIdx] = row;

            _donateChancesByGroup.Clear();
            foreach (var row in Root.donateChances)
            {
                if (!_donateChancesByGroup.TryGetValue(row.mercenaryGroupIdx, out var list))
                {
                    list = new List<DonateChanceRow>();
                    _donateChancesByGroup[row.mercenaryGroupIdx] = list;
                }
                list.Add(row);
            }

            _donateRewardByGroup.Clear();
            foreach (var row in Root.donateRewards)
                _donateRewardByGroup[row.donateRewardGroupIdx] = row;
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

        public MineLevelRow GetMineLevelRow(int levelIdx)
        {
            _mineLevelsById.TryGetValue(levelIdx, out var row);
            return row;
        }

        public IReadOnlyList<MineLevelRow> GetAllMineLevels() => Root.mineLevelRows;

        public MiningYieldRow GetMiningYieldRow(int mineLevel)
        {
            _miningYieldByLevel.TryGetValue(mineLevel, out var row);
            return row;
        }

        public IReadOnlyList<MiningYieldRow> GetAllMiningYields() => Root.miningYieldRows;

        public int RollMiningYieldCount(int mineLevel)
        {
            var row = GetMiningYieldRow(mineLevel) ?? GetMiningYieldRow(1);
            if (row == null)
                return 1;

            int roll = UnityEngine.Random.Range(0, MiningYieldRow.ChanceTotal);
            return row.ResolveOreCount(roll);
        }

        public IReadOnlyList<MiningRow> GetMiningRowsByGroup(int levelGroupIdx)
        {
            return _miningByLevel.TryGetValue(levelGroupIdx, out var list) ? list : null;
        }

        public float GetOreDropPercent(int levelGroupIdx, int oreItemIdx)
        {
            if (!_miningByLevel.TryGetValue(levelGroupIdx, out var rows) || rows.Count == 0)
                return 0f;

            int total = 0;
            int oreChance = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].chance > 0)
                    total += rows[i].chance;
                if (rows[i].itemIdx == oreItemIdx)
                    oreChance = rows[i].chance;
            }
            return total > 0 ? (oreChance * 100f / total) : 0f;
        }

        public CraftRow GetCraftByOre(int oreItemIdx)
        {
            _craftByNeedItem.TryGetValue(oreItemIdx, out var row);
            return row;
        }

        public IReadOnlyList<CraftRow> GetAllCraftRows() => Root.craftRows;

        public int GetSellPrice(int crateItemIdx)
        {
            return _sellPriceByItem.TryGetValue(crateItemIdx, out var row) ? row.goldCnt : 0;
        }

        public IReadOnlyList<SellPriceRow> GetAllSellPrices() => Root.sellPrices;

        public IReadOnlyList<DonateListRow> GetDonateList() => Root.donateList;

        public IReadOnlyList<DonateChanceRow> GetDonateChances(int mercenaryGroupIdx)
        {
            return _donateChancesByGroup.TryGetValue(mercenaryGroupIdx, out var list) ? list : null;
        }

        public DonateRewardRow GetDonateReward(int rewardGroupIdx)
        {
            _donateRewardByGroup.TryGetValue(rewardGroupIdx, out var row);
            return row;
        }

        public float GetDonateSuccessRatePercent(int mercenaryGroupIdx)
        {
            if (!_donateChancesByGroup.TryGetValue(mercenaryGroupIdx, out var rows) || rows.Count == 0)
                return 0f;

            int total = 0;
            int success = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].chance <= 0) continue;
                total += rows[i].chance;
                if (rows[i].successType >= 2)
                    success += rows[i].chance;
            }
            return total > 0 ? (success * 100f / total) : 0f;
        }

        public void GetDonateSuccessRewardRange(int mercenaryGroupIdx, out int minGold, out int maxGold)
        {
            minGold = int.MaxValue;
            maxGold = 0;

            if (_donateChancesByGroup.TryGetValue(mercenaryGroupIdx, out var rows))
            {
                for (int i = 0; i < rows.Count; i++)
                {
                    if (rows[i].successType < 2 || rows[i].chance <= 0) continue;
                    var reward = GetDonateReward(rows[i].donateRewardGroupIdx);
                    if (reward == null) continue;
                    if (reward.itemCnt < minGold) minGold = reward.itemCnt;
                    if (reward.itemCnt > maxGold) maxGold = reward.itemCnt;
                }
            }

            if (minGold == int.MaxValue) minGold = 0;
        }

        public DonateOutcome RollDonateOutcome(int mercenaryGroupIdx)
        {
            if (!_donateChancesByGroup.TryGetValue(mercenaryGroupIdx, out var rows) || rows.Count == 0)
                return new DonateOutcome { SuccessType = 1, RewardItemIdx = ItemIds.Gold, RewardItemCnt = 0 };

            int totalWeight = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].chance > 0)
                    totalWeight += rows[i].chance;
            }

            DonateChanceRow picked = rows[0];
            if (totalWeight > 0)
            {
                int roll = UnityEngine.Random.Range(0, totalWeight);
                int acc = 0;
                for (int i = 0; i < rows.Count; i++)
                {
                    if (rows[i].chance <= 0) continue;
                    acc += rows[i].chance;
                    if (roll < acc)
                    {
                        picked = rows[i];
                        break;
                    }
                }
            }

            var reward = GetDonateReward(picked.donateRewardGroupIdx);
            return new DonateOutcome
            {
                SuccessType = picked.successType,
                RewardGroupIdx = picked.donateRewardGroupIdx,
                RewardItemIdx = reward != null ? reward.itemIdx : ItemIds.Gold,
                RewardItemCnt = reward != null ? reward.itemCnt : 0
            };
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
