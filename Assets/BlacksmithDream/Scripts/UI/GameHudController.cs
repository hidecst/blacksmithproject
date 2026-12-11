using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.World;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    public class GameHudController : MonoBehaviour
    {
        [Header("Top-Left Level & XP")]
        [SerializeField] private Text levelNumberText;
        [SerializeField] private Image expFillImage;
        [SerializeField] private Text expLabelText;

        [Header("Top-Right Gold")]
        [SerializeField] private Text goldAmountText;

        [Header("Inventory & Stage 1 Goal")]
        [SerializeField] private Text oreCountText;
        [SerializeField] private Text crateCountText;
        [SerializeField] private Text goalStatusText;
        [SerializeField] private Image goalBannerBg;

        [Header("Debug / Test Controls")]
        [SerializeField] private Button resetTestButton;

        [Header("World References")]
        [SerializeField] private MineStation mineStation;
        [SerializeField] private ForgeStation forgeStation;

        private bool _subscribed;

        private void Start()
        {
            if (resetTestButton != null)
                resetTestButton.onClick.AddListener(HandleResetClicked);

            TryBindGameManager();
            RefreshAll();
        }

        private void OnDestroy()
        {
            if (resetTestButton != null)
                resetTestButton.onClick.RemoveListener(HandleResetClicked);

            UnbindGameManager();
        }

        private void Update()
        {
            if (!_subscribed)
            {
                TryBindGameManager();
                if (_subscribed)
                    RefreshAll();
            }
        }

        private void TryBindGameManager()
        {
            var gm = GameManager.Instance;
            if (gm == null || _subscribed) return;

            gm.Inventory.OnInventoryChanged += RefreshAll;
            gm.Inventory.OnGoldChanged += _ => RefreshAll();
            gm.Progression.OnProgressionChanged += RefreshAll;
            _subscribed = true;
        }

        private void UnbindGameManager()
        {
            var gm = GameManager.Instance;
            if (gm == null || !_subscribed) return;

            if (gm.Inventory != null)
                gm.Inventory.OnInventoryChanged -= RefreshAll;
            if (gm.Progression != null)
                gm.Progression.OnProgressionChanged -= RefreshAll;
            _subscribed = false;
        }

        private void HandleResetClicked()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.ResetAllProgressForTesting();
            if (forgeStation != null)
                forgeStation.ClearVisualCrates();
            RefreshAll();
        }

        public void RefreshAll()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Inventory == null || gm.Progression == null)
                return;

            // Level & EXP
            var prog = gm.Progression;
            if (levelNumberText != null)
                levelNumberText.text = prog.CurrentLevel.ToString();

            if (expFillImage != null)
                expFillImage.fillAmount = prog.LevelProgress01;

            if (expLabelText != null)
                expLabelText.text = prog.IsMaxLevel
                    ? "Max"
                    : $"EXP {prog.CurrentLevelExp} / {prog.CurrentLevelNeedExp}";

            // Gold
            if (goldAmountText != null)
                goldAmountText.text = gm.Inventory.Gold.ToString("N0");

            // Ore bag & Crates
            int totalOre = gm.Inventory.GetTotalOreCount();
            int bagCap = gm.Inventory.OreBagCapacity;
            int ironCrates = gm.Inventory.GetCount(ItemIds.IronCrate);
            int totalCrates = gm.Inventory.GetTotalCrateCount();

            if (oreCountText != null)
            {
                string fullTag = gm.Inventory.IsOreBagFull ? " (FULL)" : "";
                oreCountText.text = $"광석 주머니: {totalOre} / {bagCap}{fullTag}";
                oreCountText.color = gm.Inventory.IsOreBagFull
                    ? new Color(1f, 0.78f, 0.25f, 1f)
                    : Color.white;
            }

            if (crateCountText != null)
                crateCountText.text = $"철제 장비 상자: {ironCrates} (전체 {totalCrates})";

            // Stage 1 Goal tracker
            int goalCount = gm.Config != null ? gm.Config.stage1GoalIronCrateCount : 5;
            bool reached = ironCrates >= goalCount;

            if (goalStatusText != null)
            {
                goalStatusText.text = reached
                    ? $"1단계 목표 달성! (철제 상자 {ironCrates}/{goalCount})"
                    : $"1단계 목표: 광산(12시) 채광 → 대장간(9시) 상자 {ironCrates}/{goalCount}";
            }

            if (goalBannerBg != null)
            {
                goalBannerBg.color = reached
                    ? new Color(0.14f, 0.52f, 0.25f, 0.88f)
                    : new Color(0.12f, 0.16f, 0.24f, 0.82f);
            }
        }
    }
}
