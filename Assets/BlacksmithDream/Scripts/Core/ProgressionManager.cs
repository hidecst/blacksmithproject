using System;
using BlacksmithDream.Data;

namespace BlacksmithDream.Core
{
    public class ProgressionManager
    {
        private readonly GameDataRepository _repo;

        public int CurrentLevel { get; private set; } = 1;
        public int TotalExp { get; private set; }
        public int CurrentLevelExp { get; private set; }
        public int CurrentLevelNeedExp { get; private set; }
        public bool IsMaxLevel { get; private set; }

        public float LevelProgress01 => IsMaxLevel
            ? 1f
            : (CurrentLevelNeedExp > 0 ? (float)CurrentLevelExp / CurrentLevelNeedExp : 1f);

        public int RemainingExpToNextLevel => IsMaxLevel
            ? 0
            : Math.Max(0, CurrentLevelNeedExp - CurrentLevelExp);

        public event Action OnProgressionChanged;
        public event Action<int> OnLevelUp;
        public event Action<int, int> OnLevelUpDetailed;

        public ProgressionManager(GameDataRepository repo, int initialTotalExp)
        {
            _repo = repo;
            SetTotalExpInternal(Math.Max(0, initialTotalExp), fireLevelUp: false);
        }

        public bool AddActionExp(string actionKey)
        {
            if (IsMaxLevel)
                return false;

            int exp = _repo.GetActionExp(actionKey);
            if (exp <= 0)
                return false;

            return AddExp(exp);
        }

        public bool AddExp(int amount)
        {
            if (amount <= 0 || IsMaxLevel)
                return false;

            int previousLevel = CurrentLevel;
            SetTotalExpInternal(TotalExp + amount, fireLevelUp: true);

            if (CurrentLevel > previousLevel)
            {
                OnLevelUp?.Invoke(CurrentLevel);
                OnLevelUpDetailed?.Invoke(previousLevel, CurrentLevel);
            }

            OnProgressionChanged?.Invoke();
            return true;
        }

        public void ResetExp()
        {
            SetTotalExpInternal(0, fireLevelUp: false);
            OnProgressionChanged?.Invoke();
        }

        private void SetTotalExpInternal(int targetTotalExp, bool fireLevelUp)
        {
            var levels = _repo.GetAllLevels();
            if (levels == null || levels.Count == 0)
            {
                CurrentLevel = 1;
                TotalExp = targetTotalExp;
                CurrentLevelExp = targetTotalExp;
                CurrentLevelNeedExp = 30;
                IsMaxLevel = false;
                return;
            }

            LevelRow activeRow = levels[0];
            for (int i = 0; i < levels.Count; i++)
            {
                var row = levels[i];
                if (targetTotalExp >= row.cumulativeExp)
                {
                    activeRow = row;
                }
                else
                {
                    break;
                }
            }

            CurrentLevel = activeRow.levelIdx;
            IsMaxLevel = activeRow.nextLevel == -1;

            if (IsMaxLevel)
            {
                // Cap total EXP at max level entry threshold so EXP acquisition stops cleanly.
                TotalExp = activeRow.cumulativeExp;
                CurrentLevelExp = activeRow.needExp;
                CurrentLevelNeedExp = activeRow.needExp;
            }
            else
            {
                TotalExp = targetTotalExp;
                CurrentLevelExp = Math.Max(0, TotalExp - activeRow.cumulativeExp);
                CurrentLevelNeedExp = Math.Max(1, activeRow.needExp);
            }
        }
    }
}
