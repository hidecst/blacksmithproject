using System.Text;
using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.MiningV2;
using BlacksmithDream.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    /// <summary>
    /// Casual Fantasy Modal Popup for upgrading the Mine facility (Lv.1 ~ Lv.10 MAX).
    /// Triggered entry-only from the shared UpgradePad (facilityId == "Mine").
    /// Displays current -> next level, mining speed, ore bag capacity, all 5 ore drop probabilities,
    /// gold cost vs owned gold, and atomic upgrade/close controls.
    /// </summary>
    public class MineUpgradePopupUI : MonoBehaviour
    {
        [Header("Modal Root & Dimmed Overlay")]
        [SerializeField] private GameObject dimOverlayRoot;
        [SerializeField] private RectTransform modalRect;

        [Header("Level Header Cards")]
        [SerializeField] private TMP_Text currentLevelText;
        [SerializeField] private TMP_Text arrowText;
        [SerializeField] private TMP_Text nextLevelText;
        [SerializeField] private Image nextLevelBorderImage;
        [SerializeField] private UiVerticalGradient nextLevelGradient;

        [Header("Core Stat Comparison Rows")]
        [SerializeField] private TMP_Text speedValueText;
        [SerializeField] private TMP_Text capacityValueText;

        [Header("5-Ore Drop Probability Rows (Iron, Copper, Silver, Gold, Mythril)")]
        [SerializeField] private TMP_Text[] oreNameTexts;
        [SerializeField] private TMP_Text[] oreChanceTexts;

        [Header("Cost & Action Buttons")]
        [SerializeField] private TMP_Text costStatusText;
        [SerializeField] private FantasyButton upgradeButton;
        [SerializeField] private FantasyButton closeButton;

        private static readonly int[] OrderedOreIds =
        {
            ItemIds.IronOre,
            ItemIds.CopperOre,
            ItemIds.SilverOre,
            ItemIds.GoldOre,
            ItemIds.MythrilOre
        };

        private static readonly string[] FallbackOreNames =
        {
            "철광석",
            "구리 광석",
            "은광석",
            "금광석",
            "미스릴 광석"
        };

        private static readonly Color NextBlueBorder = new Color(0.725f, 0.929f, 1f, 1f);        // #B9EDFF
        private static readonly Color NextBlueTop = new Color(0.318f, 0.714f, 0.969f, 1f);       // #51B6F7
        private static readonly Color NextBlueBottom = new Color(0.106f, 0.416f, 0.800f, 1f);    // #1B6ACC

        private static readonly Color NextGoldBorder = new Color(1f, 0.941f, 0.631f, 1f);        // #FFF0A1
        private static readonly Color NextGoldTop = new Color(1f, 0.855f, 0.416f, 1f);           // #FFDA6A
        private static readonly Color NextGoldBottom = new Color(0.816f, 0.541f, 0.141f, 1f);    // #D08A24

        private static readonly Color ChanceGainColor = new Color(0.45f, 0.96f, 0.58f, 1f);
        private static readonly Color ChanceUnlockColor = new Color(1f, 0.88f, 0.42f, 1f);
        private static readonly Color ChanceNormalColor = new Color(0.90f, 0.95f, 1f, 1f);
        private static readonly Color ChanceZeroColor = new Color(0.56f, 0.65f, 0.75f, 1f);

        private static readonly Color CostAffordableColor = new Color(1f, 0.90f, 0.48f, 1f);
        private static readonly Color CostShortColor = new Color(1f, 0.48f, 0.46f, 1f);
        private static readonly Color CostMaxColor = new Color(1f, 0.87f, 0.45f, 1f);

        private bool _isOpen;
        private bool _subscribedGameManager;
        private bool _processingUpgrade;

        // Public inspectors for automated verification
        public bool IsOpen => _isOpen && dimOverlayRoot != null && dimOverlayRoot.activeSelf;
        public bool IsUpgradeButtonInteractable => upgradeButton != null && upgradeButton.Button != null && upgradeButton.Button.interactable;
        public string CurrentLevelDisplay => currentLevelText != null ? currentLevelText.text : string.Empty;
        public string NextLevelDisplay => nextLevelText != null ? nextLevelText.text : string.Empty;
        public string SpeedDisplay => speedValueText != null ? speedValueText.text : string.Empty;
        public string YieldChanceDisplay => speedValueText != null ? speedValueText.text : string.Empty;
        public string CapacityDisplay => capacityValueText != null ? capacityValueText.text : string.Empty;
        public string CostDisplay => costStatusText != null ? costStatusText.text : string.Empty;

        public string GetOreChanceDisplay(int index)
        {
            if (oreChanceTexts == null || index < 0 || index >= oreChanceTexts.Length || oreChanceTexts[index] == null)
                return string.Empty;
            return oreChanceTexts[index].text;
        }

        private void OnEnable()
        {
            FacilityUpgradePad.OnAnyFacilityUpgradeRequested += HandleFacilityUpgradeRequested;

            if (upgradeButton != null && upgradeButton.Button != null)
                upgradeButton.Button.onClick.AddListener(HandleUpgradeClicked);
            if (closeButton != null && closeButton.Button != null)
                closeButton.Button.onClick.AddListener(ClosePopup);

            TryBindGameManager();
        }

        private void OnDisable()
        {
            FacilityUpgradePad.OnAnyFacilityUpgradeRequested -= HandleFacilityUpgradeRequested;

            if (upgradeButton != null && upgradeButton.Button != null)
                upgradeButton.Button.onClick.RemoveListener(HandleUpgradeClicked);
            if (closeButton != null && closeButton.Button != null)
                closeButton.Button.onClick.RemoveListener(ClosePopup);

            UnbindGameManager();
        }

        private void Start()
        {
            TryBindGameManager();
            SetOverlayVisible(false);
        }

        private void Update()
        {
            if (!_subscribedGameManager)
                TryBindGameManager();
        }

        private void TryBindGameManager()
        {
            var gm = GameManager.Instance;
            if (gm == null || _subscribedGameManager)
                return;

            gm.OnResetForTesting += HandleReset;
            if (gm.MineLevelData != null)
                gm.MineLevelData.OnMineLevelChanged += HandleMineLevelChanged;
            if (gm.Inventory != null)
                gm.Inventory.OnGoldChanged += HandleGoldChanged;

            _subscribedGameManager = true;
        }

        private void UnbindGameManager()
        {
            var gm = GameManager.Instance;
            if (gm == null || !_subscribedGameManager)
                return;

            gm.OnResetForTesting -= HandleReset;
            if (gm.MineLevelData != null)
                gm.MineLevelData.OnMineLevelChanged -= HandleMineLevelChanged;
            if (gm.Inventory != null)
                gm.Inventory.OnGoldChanged -= HandleGoldChanged;

            _subscribedGameManager = false;
        }

        private void HandleFacilityUpgradeRequested(string facilityId, FacilityUpgradePad pad)
        {
            if (!string.Equals(facilityId, "Mine", System.StringComparison.OrdinalIgnoreCase))
                return;

            var gm = GameManager.Instance;
            if (gm == null || gm.IsMercenaryModalOpen || _isOpen)
                return;

            OpenPopup();
        }

        private void HandleMineLevelChanged(int _)
        {
            if (_isOpen)
                RefreshView();
        }

        private void HandleGoldChanged(int _)
        {
            if (_isOpen)
                RefreshView();
        }

        private void HandleReset()
        {
            _isOpen = false;
            SetOverlayVisible(false);
        }

        public void OpenPopup()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.MineLevelData == null || gm.Inventory == null)
                return;

            _isOpen = true;
            SetOverlayVisible(true);
            gm.SetUpgradeModalOpen(true);
            RefreshView();
        }

        public void ClosePopup()
        {
            if (!_isOpen && (dimOverlayRoot == null || !dimOverlayRoot.activeSelf))
                return;

            _isOpen = false;
            SetOverlayVisible(false);
            if (GameManager.Instance != null)
                GameManager.Instance.SetUpgradeModalOpen(false);
        }

        public bool TryUpgradeFromUi()
        {
            if (!_isOpen || _processingUpgrade)
                return false;

            var gm = GameManager.Instance;
            if (gm == null)
                return false;

            _processingUpgrade = true;
            try
            {
                bool upgraded = gm.TryUpgradeMine();
                RefreshView();
                return upgraded;
            }
            finally
            {
                _processingUpgrade = false;
            }
        }

        private void HandleUpgradeClicked()
        {
            TryUpgradeFromUi();
        }

        public void RefreshView()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.MineLevelData == null || gm.Inventory == null)
                return;

            var mine = gm.MineLevelData;
            var inv = gm.Inventory;
            var repo = gm.DataRepo;
            bool isMax = mine.IsMaxLevel;
            var nextRow = mine.NextRow;

            // 1) Level Transition Cards
            if (currentLevelText != null)
                currentLevelText.text = $"Lv. {mine.CurrentLevel}";

            if (arrowText != null)
                arrowText.text = isMax ? "★" : "→";

            if (nextLevelText != null)
                nextLevelText.text = isMax ? "MAX" : $"Lv. {nextRow.levelIdx}";

            if (nextLevelBorderImage != null)
                nextLevelBorderImage.color = isMax ? NextGoldBorder : NextBlueBorder;

            if (nextLevelGradient != null)
            {
                if (isMax)
                    nextLevelGradient.SetGradient(NextGoldTop, NextGoldBottom);
                else
                    nextLevelGradient.SetGradient(NextBlueTop, NextBlueBottom);
            }

            // 2) Core Stat Comparison Rows (Ore Capacity & Yield Quantity Probability Change — Mining V2)
            var curYield = mine.CurrentYieldRow;
            var nextYield = mine.NextYieldRow;

            if (capacityValueText != null)
            {
                int curCap = mine.CurrentOreCapacity;
                if (isMax || nextRow == null)
                {
                    capacityValueText.text = $"{curCap}개 (최대)";
                }
                else
                {
                    int nextCap = nextYield != null ? nextYield.OreCapacity : nextRow.oreCapacity;
                    int deltaCap = nextCap - curCap;
                    capacityValueText.text = deltaCap > 0
                        ? $"{curCap}개 → {nextCap}개 (+{deltaCap})"
                        : $"{curCap}개 → {nextCap}개";
                }
            }

            if (speedValueText != null)
            {
                if (curYield != null)
                {
                    string curSummary = FormatYieldSummary(curYield);
                    if (isMax || nextYield == null)
                        speedValueText.text = $"{curSummary} (최대)";
                    else
                        speedValueText.text = $"{curSummary} → {FormatYieldSummary(nextYield)}";
                }
                else
                {
                    speedValueText.text = $"{mine.CurrentTickSeconds:0.00}초 고정";
                }
            }

            // 3) 5-Ore Drop Probabilities from Mining Table (Current Group -> Next Group)
            int curGroup = mine.CurrentLevelGroupIdx;
            int nextGroup = (!isMax && nextRow != null) ? nextRow.levelGroupIdx : curGroup;

            for (int i = 0; i < OrderedOreIds.Length; i++)
            {
                int oreId = OrderedOreIds[i];
                string oreName = repo != null ? repo.GetItemName(oreId) : FallbackOreNames[i];
                if (string.IsNullOrEmpty(oreName) || oreName.StartsWith("Item("))
                    oreName = FallbackOreNames[i];

                if (oreNameTexts != null && i < oreNameTexts.Length && oreNameTexts[i] != null)
                    oreNameTexts[i].text = oreName;

                if (oreChanceTexts != null && i < oreChanceTexts.Length && oreChanceTexts[i] != null)
                {
                    float curPct = repo != null ? repo.GetOreDropPercent(curGroup, oreId) : 0f;
                    float nxtPct = repo != null ? repo.GetOreDropPercent(nextGroup, oreId) : curPct;
                    string curStr = FormatPercent(curPct);
                    string nxtStr = FormatPercent(nxtPct);

                    if (isMax)
                    {
                        oreChanceTexts[i].text = curStr;
                        oreChanceTexts[i].color = curPct > 0.01f ? ChanceNormalColor : ChanceZeroColor;
                    }
                    else if (curPct <= 0.01f && nxtPct <= 0.01f)
                    {
                        oreChanceTexts[i].text = "0%";
                        oreChanceTexts[i].color = ChanceZeroColor;
                    }
                    else if (curPct <= 0.01f && nxtPct > 0.01f)
                    {
                        oreChanceTexts[i].text = $"0% → {nxtStr} (해금)";
                        oreChanceTexts[i].color = ChanceUnlockColor;
                    }
                    else if (nxtPct > curPct + 0.05f)
                    {
                        oreChanceTexts[i].text = $"{curStr} → {nxtStr}";
                        oreChanceTexts[i].color = ChanceGainColor;
                    }
                    else
                    {
                        oreChanceTexts[i].text = $"{curStr} → {nxtStr}";
                        oreChanceTexts[i].color = ChanceNormalColor;
                    }
                }
            }

            // 4) Cost Line & Upgrade Button State
            bool canUpgrade = mine.CanUpgrade(inv);
            int cost = mine.UpgradeCostGold;

            if (costStatusText != null)
            {
                if (isMax)
                {
                    costStatusText.text = $"최대 레벨 도달 (Lv.{mine.MaxLevel} MAX)";
                    costStatusText.color = CostMaxColor;
                }
                else if (canUpgrade)
                {
                    costStatusText.text = $"비용: {cost:N0} G  ·  보유: {inv.Gold:N0} G";
                    costStatusText.color = CostAffordableColor;
                }
                else
                {
                    int shortage = Mathf.Max(0, cost - inv.Gold);
                    costStatusText.text = $"비용: {cost:N0} G  ·  골드 부족 (-{shortage:N0} G)";
                    costStatusText.color = CostShortColor;
                }
            }

            if (upgradeButton != null)
            {
                upgradeButton.SetLabel(isMax ? "최대 레벨" : "업그레이드");
                upgradeButton.SetInteractable(canUpgrade);
            }
        }

        private static string FormatYieldSummary(MiningYieldRow row)
        {
            if (row == null) return string.Empty;
            int p1 = Mathf.RoundToInt(row.OneOreChance * 100f / MiningYieldRow.ChanceTotal);
            int p2 = Mathf.RoundToInt(row.TwoOreChance * 100f / MiningYieldRow.ChanceTotal);
            int p3 = Mathf.RoundToInt(row.ThreeOreChance * 100f / MiningYieldRow.ChanceTotal);
            int p4 = Mathf.RoundToInt(row.FourOreChance * 100f / MiningYieldRow.ChanceTotal);
            return $"{p1}/{p2}/{p3}/{p4}%";
        }

        private static string FormatPercent(float pct)
        {
            float rounded = Mathf.Round(pct);
            if (Mathf.Abs(pct - rounded) < 0.05f)
                return $"{Mathf.RoundToInt(rounded)}%";
            return $"{pct:0.0}%";
        }

        private void SetOverlayVisible(bool visible)
        {
            if (dimOverlayRoot != null && dimOverlayRoot.activeSelf != visible)
                dimOverlayRoot.SetActive(visible);
        }
    }
}
