using System;
using System.Collections.Generic;
using BlacksmithDream.MiningV2;

namespace BlacksmithDream.Data
{
    public static class ItemIds
    {
        public const int IronOre = 101001001;
        public const int CopperOre = 101002001;
        public const int SilverOre = 101003001;
        public const int GoldOre = 101004001;
        public const int MythrilOre = 101005001;

        public const int IronCrate = 201001001;
        public const int CopperCrate = 201002001;
        public const int SilverCrate = 201003001;
        public const int GoldCrate = 201004001;
        public const int MythrilCrate = 201005001;

        public const int Gold = 301001001;

        public static bool IsOre(int itemIdx) => itemIdx >= 101000000 && itemIdx < 200000000;
        public static bool IsCrate(int itemIdx) => itemIdx >= 201000000 && itemIdx < 300000000;
    }

    [Serializable]
    public class GameTablesRoot
    {
        public List<ItemRow> itemList = new List<ItemRow>();
        public MiningConfigRow miningConfig = new MiningConfigRow();
        public List<MineLevelRow> mineLevelRows = new List<MineLevelRow>();
        public List<MiningYieldRow> miningYieldRows = new List<MiningYieldRow>();
        public List<MiningRow> miningRows = new List<MiningRow>();
        public List<LevelRow> levelRows = new List<LevelRow>();
        public List<ActionConfigRow> actionConfigs = new List<ActionConfigRow>();
        public List<CraftRow> craftRows = new List<CraftRow>();
        public DonateConfigRow donateConfig = new DonateConfigRow();
        public List<DonateListRow> donateList = new List<DonateListRow>();
        public List<DonateChanceRow> donateChances = new List<DonateChanceRow>();
        public List<DonateRewardRow> donateRewards = new List<DonateRewardRow>();
        public List<SellPriceRow> sellPrices = new List<SellPriceRow>();
    }

    [Serializable]
    public class ItemRow
    {
        public int key;
        public int itemIdx;
        public string itemName;
        public int itemGrade;
        public string itemIcon;
        public string itemDsc;
    }

    [Serializable]
    public class MiningConfigRow
    {
        public int key;
        public float tickCnt = 0.5f;
    }

    [Serializable]
    public class MineLevelRow
    {
        public int key;
        public int levelIdx;
        public int nextLevel;
        public int needGold;
        public float tickCnt = 0.5f;
        public int oreCapacity = 10;
        public int levelGroupIdx = 1;
    }

    [Serializable]
    public class MiningRow
    {
        public int key;
        public int levelGroupIdx;
        public int itemIdx;
        public int chance;
        public int cnt;
    }

    [Serializable]
    public class LevelRow
    {
        public int key;
        public int levelIdx;
        public int nextLevel;
        public int needExp;
        public int cumulativeExp;
    }

    [Serializable]
    public class ActionConfigRow
    {
        public string key;
        public int expCnt;
    }

    [Serializable]
    public class CraftRow
    {
        public int key;
        public int needItemIdx;
        public int needItemCnt;
        public int resultItemIdx;
        public int resultItemCnt;
    }

    [Serializable]
    public class DonateConfigRow
    {
        public int key;
        public int comeBackTime = 5;
        public int coolTime = 3;
    }

    [Serializable]
    public class DonateListRow
    {
        public int key;
        public int mercenaryGroupIdx;
        public string mercenaryName;
        public int needItemIdx;
        public int needItemCnt;
    }

    [Serializable]
    public class DonateChanceRow
    {
        public int key;
        public int mercenaryGroupIdx;
        public int successType;
        public int chance;
        public int donateRewardGroupIdx;
    }

    [Serializable]
    public class DonateRewardRow
    {
        public int key;
        public int donateRewardGroupIdx;
        public int itemIdx;
        public int itemCnt;
    }

    [Serializable]
    public class SellPriceRow
    {
        public int key;
        public int itemIdx;
        public int goldCnt;
    }
}
