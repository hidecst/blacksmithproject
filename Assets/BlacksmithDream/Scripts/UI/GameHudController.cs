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
            {
                int crateCap = gm.Inventory.CrateCapacity;
                if (crateCap > 0)
                {
                    bool crateFull = totalCrates >= crateCap;
                    string crateFullTag = crateFull ? " (FULL)" : "";
                    crateCountText.text = $"장비 상자: {totalCrates} / {crateCap}{crateFullTag}";
                    crateCountText.color = crateFull
                        ? new Color(1f, 0.78f, 0.25f, 1f)
                        : new Color(0.88f, 0.94f, 1f, 1f);
                }
                else
                {
                    crateCountText.text = $"장비 상자: {totalCrates}";
                    crateCountText.color = new Color(0.88f, 0.94f, 1f, 1f);
                }
            }

            // Stage 1-2 Goal tracker (supports all 5 ore/crate grades & shows live MineLevel)
            int goalCount = gm.Config != null ? gm.Config.stage1GoalIronCrateCount : 5;
            bool reached = totalCrates >= goalCount;

            if (goalStatusText != null)
            {
                if (ironCrates >= 5)
                {
                    goalStatusText.text = $"광산 Lv.{gm.MineLevel} · 용병소(3시) 후원 가능! · 판매소(6시) 판매 ({totalCrates}개)";
                }
                else if (totalCrates > 0)
                {
                    goalStatusText.text = $"광산 Lv.{gm.MineLevel} · 판매소(6시) 판매 / 용병소(3시) 후원 (철제 {ironCrates}/5)";
                }
                else if (gm.Inventory.Gold > 0)
                {
                    goalStatusText.text = $"광산 Lv.{gm.MineLevel} · 광산(12시) → 대장간(9시) → 용병소(3시) · 판매소(6시)";
                }
                else
                {
                    goalStatusText.text = $"광산 Lv.{gm.MineLevel} · 광산(12시) → 대장간(9시) → 용병소(3시) ({ironCrates}/5)";
                }
            }

            if (goalBannerBg != null)
            {
                goalBannerBg.color = (reached || gm.Inventory.Gold > 0)
                    ? new Color(0.14f, 0.52f, 0.25f, 0.88f)
                    : new Color(0.12f, 0.16f, 0.24f, 0.82f);
            }
        }
    }
}
