using System;

namespace BlacksmithDream.MiningV2
{
    [Serializable]
    public sealed class MiningYieldRow
    {
        public const int ChanceTotal = 100000;

        public int Key;
        public int LevelIdx;
        public int OreCapacity;
        public int OneOreChance;
        public int TwoOreChance;
        public int ThreeOreChance;
        public int FourOreChance;

        public void Validate()
        {
            long total = (long)OneOreChance + TwoOreChance + ThreeOreChance + FourOreChance;
            if (LevelIdx < 1 || LevelIdx > 10 || OreCapacity < 1 ||
                OneOreChance < 0 || TwoOreChance < 0 ||
                ThreeOreChance < 0 || FourOreChance < 0 || total != ChanceTotal)
            {
                throw new InvalidOperationException($"Invalid mining yield row at level {LevelIdx}.");
            }
        }

        public bool CanMine(int totalOre)
        {
            return totalOre >= 0 && totalOre < OreCapacity;
        }

        // Use Random.Range(0, ChanceTotal) with the integer overload.
        // After CanMine succeeds, credit the entire result as one inventory change.
        public int ResolveOreCount(int roll)
        {
            if (roll < 0 || roll >= ChanceTotal)
                throw new ArgumentOutOfRangeException(nameof(roll));

            int cutoff = OneOreChance;
            if (roll < cutoff) return 1;
            cutoff += TwoOreChance;
            if (roll < cutoff) return 2;
            cutoff += ThreeOreChance;
            return roll < cutoff ? 3 : 4;
        }
    }
}
