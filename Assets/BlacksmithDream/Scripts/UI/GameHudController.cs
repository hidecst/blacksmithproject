using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    /// <summary>
    /// Top HUD controller (2026-12-14 Mine Upgrade architecture):
    /// Blacksmith character Level & EXP HUD are removed.
    /// Displays Top-Left Mine Level & Bag Inventory panel, Top-Right Gold counter,
    /// and a compact live loop/upgrade guide strip.
    /// </summary>
    public class GameHudController : MonoBehaviour
    {
        [Header("Top-Left Mine & Inventory Status")]
        [SerializeField] private TMP_Text mineLevelNumberText;
        [SerializeField] private Image mineBadgeBorderImage;
        [SerializeField] private UiVerticalGradient mineBadgeGradient;
        [SerializeField] private TMP_Text oreCountText;
        [SerializeField] private TMP_Text crateCountText;

        [Header("Top-Right Gold")]
        [SerializeField] private RectTransform goldPanelRect;
        [SerializeField] private TMP_Text goldAmountText;

        [Header("Compact Live Hint Strip")]
        [SerializeField] private TMP_Text goalStatusText;
        [SerializeField] private Image goalBannerBg;

        [Header("Debug / Test Controls")]
        [SerializeField] private Button resetTestButton;

        [Header("World References")]
        [SerializeField] private MineStation mineStation;
        [SerializeField] private ForgeStation forgeStation;

        private static readonly Color BadgeBlueBorder = new Color(0.608f, 0.871f, 1f, 1f);        // #9BDEFF
        private static readonly Color BadgeBlueTop = new Color(0.294f, 0.655f, 0.941f, 1f);       // #4BA7F0
        private static readonly Color BadgeBlueBottom = new Color(0.094f, 0.400f, 0.737f, 1f);    // #1866BC

        private static readonly Color BadgeGoldBorder = new Color(1f, 0.941f, 0.647f, 1f);        // #FFF0A5
        private static readonly Color BadgeGoldTop = new Color(1f, 0.827f, 0.369f, 1f);           // #FFD35E
        private static readonly Color BadgeGoldBottom = new Color(0.796f, 0.541f, 0.184f, 1f);    // #CB8A2F

        private bool _subscribed;
        private float _goldPopTimer;
        private float _goldPopDuration = 0.18f;
        private float _goldPopPeakScale = 1.12f;

        // Public test inspectors
        public RectTransform GoldPanelRect => goldPanelRect;
        public int GoldPopCount { get; private set; }
        public string DisplayedMineLevelText => mineLevelNumberText != null ? mineLevelNumberText.text : string.Empty;
        public string DisplayedGoldText => goldAmountText != null ? goldAmountText.text : string.Empty;
        public string DisplayedOreText => oreCountText != null ? oreCountText.text : string.Empty;
        public string DisplayedCrateText => crateCountText != null ? crateCountText.text : string.Empty;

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

            if (_goldPopTimer > 0f && goldPanelRect != null)
            {
                _goldPopTimer = Mathf.Max(0f, _goldPopTimer - Time.unscaledDeltaTime);
                float u = 1f - (_goldPopTimer / Mathf.Max(0.01f, _goldPopDuration));
                float s = Mathf.Lerp(_goldPopPeakScale, 1.0f, 1f - (1f - u) * (1f - u));
                goldPanelRect.localScale = _goldPopTimer > 0f ? new Vector3(s, s, 1f) : Vector3.one;
            }
        }

        public void TriggerGoldPop(float peakScale = 1.12f, float duration = 0.18f)
        {
            if (goldPanelRect == null) return;
            _goldPopPeakScale = Mathf.Clamp(peakScale, 1.01f, 1.25f);
            _goldPopDuration = Mathf.Clamp(duration, 0.06f, 0.40f);
            _goldPopTimer = _goldPopDuration;
            goldPanelRect.localScale = new Vector3(_goldPopPeakScale, _goldPopPeakScale, 1f);
            GoldPopCount++;
        }

        public void ResetGoldPop()
        {
            _goldPopTimer = 0f;
            GoldPopCount = 0;
            if (goldPanelRect != null)
                goldPanelRect.localScale = Vector3.one;
        }

        private void TryBindGameManager()
        {
            var gm = GameManager.Instance;
            if (gm == null || _subscribed) return;

            if (gm.Inventory != null)
            {
                gm.Inventory.OnInventoryChanged += HandleDataChanged;
                gm.Inventory.OnGoldChanged += HandleGoldChanged;
            }
            if (gm.MineLevelData != null)
                gm.MineLevelData.OnMineLevelChanged += HandleMineLevelChanged;
            gm.OnResetForTesting += HandleReset;
            _subscribed = true;
        }

        private void UnbindGameManager()
        {
            var gm = GameManager.Instance;
            if (gm == null || !_subscribed) return;

            if (gm.Inventory != null)
            {
                gm.Inventory.OnInventoryChanged -= HandleDataChanged;
                gm.Inventory.OnGoldChanged -= HandleGoldChanged;
            }
            if (gm.MineLevelData != null)
                gm.MineLevelData.OnMineLevelChanged -= HandleMineLevelChanged;
            gm.OnResetForTesting -= HandleReset;
            _subscribed = false;
        }

        private void HandleDataChanged() => RefreshAll();
        private void HandleGoldChanged(int _) => RefreshAll();
        private void HandleMineLevelChanged(int _) => RefreshAll();
        private void HandleReset()
        {
            ResetGoldPop();
            RefreshAll();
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
            if (gm == null || gm.Inventory == null || gm.MineLevelData == null)
                return;

            var mine = gm.MineLevelData;
            bool isMax = mine.IsMaxLevel;

            // 1) Top-Left Mine Level Badge (Normal Blue -> Gold at Lv.10 MAX)
            if (mineLevelNumberText != null)
                mineLevelNumberText.text = isMax ? "MAX" : $"Lv.{mine.CurrentLevel}";

            if (mineBadgeBorderImage != null)
                mineBadgeBorderImage.color = isMax ? BadgeGoldBorder : BadgeBlueBorder;

            if (mineBadgeGradient != null)
            {
                if (isMax)
                    mineBadgeGradient.SetGradient(BadgeGoldTop, BadgeGoldBottom);
                else
                    mineBadgeGradient.SetGradient(BadgeBlueTop, BadgeBlueBottom);
            }

            // 2) Gold Counter (Figma: "75 G")
            if (goldAmountText != null)
                goldAmountText.text = $"{gm.Inventory.Gold:N0} G";

            // 3) Ore Bag & Equipment Crates
            int totalOre = gm.Inventory.GetTotalOreCount();
            int bagCap = gm.Inventory.OreBagCapacity;
            int ironCrates = gm.Inventory.GetCount(ItemIds.IronCrate);
            int totalCrates = gm.Inventory.GetTotalCrateCount();

            if (oreCountText != null)
            {
                string fullTag = gm.Inventory.IsOreBagFull ? " FULL" : "";
                oreCountText.text = $"광석 주머니: {totalOre} / {bagCap}{fullTag}";
                oreCountText.color = gm.Inventory.IsOreBagFull
                    ? new Color(1f, 0.85f, 0.42f, 1f)
                    : Color.white;
            }

            if (crateCountText != null)
            {
                int crateCap = gm.Inventory.CrateCapacity;
                bool crateFull = crateCap > 0 && totalCrates >= crateCap;
                string crateFullTag = crateFull ? " FULL" : "";
                crateCountText.text = crateCap > 0
                    ? $"장비 상자: {totalCrates} / {crateCap}{crateFullTag}"
                    : $"장비 상자: {totalCrates}";
                crateCountText.color = crateFull
                    ? new Color(1f, 0.85f, 0.42f, 1f)
                    : new Color(0.90f, 0.95f, 1f, 1f);
            }

            // 4) Compact Live Status Hint
            bool canUpgradeMine = mine.CanUpgrade(gm.Inventory);
            if (goalStatusText != null)
            {
                if (canUpgradeMine)
                    goalStatusText.text = $"광산 업그레이드 가능! ({mine.UpgradeCostGold:N0} G) · 12시 업그레이드 발판";
                else if (ironCrates >= 5)
                    goalStatusText.text = $"광산 Lv.{mine.CurrentLevel} ({mine.CurrentTickSeconds:0.00}초) · 용병소(3시) 후원 / 판매소(6시) 판매";
                else if (totalCrates > 0)
                    goalStatusText.text = $"광산 Lv.{mine.CurrentLevel} ({mine.CurrentTickSeconds:0.00}초) · 판매소(6시) 판매 · 용병소(3시) {ironCrates}/5";
                else
                    goalStatusText.text = $"광산 Lv.{mine.CurrentLevel} ({mine.CurrentTickSeconds:0.00}초) · 채광(12시) → 대장간(9시) → 판매/후원";
            }

            if (goalBannerBg != null)
            {
                goalBannerBg.color = canUpgradeMine
                    ? new Color(0.11f, 0.36f, 0.24f, 0.88f)
                    : new Color(0.08f, 0.17f, 0.28f, 0.84f);
            }
        }
    }
}
