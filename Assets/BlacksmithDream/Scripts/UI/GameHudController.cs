using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    /// <summary>
    /// Top HUD controller matching Figma node 18:219 (HUD/Progress), 18:227 (HUD/Max), and 18:266 (Gold).
    /// Features smooth EXP fill interpolation, Blue->Gold MAX transition, and TextMeshPro outline labels.
    /// </summary>
    public class GameHudController : MonoBehaviour
    {
        [Header("Top-Left Level & XP (Figma HUD/Progress & HUD/Max)")]
        [SerializeField] private TMP_Text levelNumberText;
        [SerializeField] private TMP_Text expTitleText;
        [SerializeField] private Image expFillImage;
        [SerializeField] private RectTransform expFillRect;
        [SerializeField] private TMP_Text expLabelText;
        [SerializeField] private Image levelBadgeBorderImage;
        [SerializeField] private UiVerticalGradient levelBadgeGradient;
        [SerializeField] private Image expFillBorderImage;
        [SerializeField] private UiVerticalGradient expFillGradient;

        [Header("Top-Right Gold")]
        [SerializeField] private TMP_Text goldAmountText;

        [Header("Inventory & Stage Goal Strip")]
        [SerializeField] private TMP_Text oreCountText;
        [SerializeField] private TMP_Text crateCountText;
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

        private static readonly Color ExpCyanBorder = new Color(0.635f, 0.929f, 1f, 1f);          // #A2EDFF
        private static readonly Color ExpCyanTop = new Color(0.404f, 0.894f, 1f, 1f);             // #67E4FF
        private static readonly Color ExpCyanBottom = new Color(0.094f, 0.584f, 0.871f, 1f);      // #1895DE

        private static readonly Color ExpGoldBorder = new Color(1f, 0.929f, 0.678f, 1f);          // #FFEDAD
        private static readonly Color ExpGoldTop = new Color(1f, 0.882f, 0.478f, 1f);             // #FFE17A
        private static readonly Color ExpGoldBottom = new Color(0.843f, 0.604f, 0.188f, 1f);      // #D79A30

        private bool _subscribed;
        private float _displayedExpFill01;
        private float _targetExpFill01;
        private int _lastLevel = -1;
        private bool _initializedFill;

        // Public test inspectors
        public string DisplayedLevelText => levelNumberText != null ? levelNumberText.text : string.Empty;
        public string DisplayedExpLabel => expLabelText != null ? expLabelText.text : string.Empty;
        public string DisplayedGoldText => goldAmountText != null ? goldAmountText.text : string.Empty;
        public float DisplayedExpFill01 => _displayedExpFill01;

        private void Start()
        {
            if (resetTestButton != null)
                resetTestButton.onClick.AddListener(HandleResetClicked);

            TryBindGameManager();
            RefreshAll(snapExpFill: true);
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
                    RefreshAll(snapExpFill: true);
            }

            // Smooth short interpolation animation on EXP bar whenever EXP increases (per LevelUp-UI.md)
            if (!Mathf.Approximately(_displayedExpFill01, _targetExpFill01))
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                _displayedExpFill01 = Mathf.MoveTowards(_displayedExpFill01, _targetExpFill01, dt * 2.8f);
                ApplyExpBarFill(_displayedExpFill01);
            }
        }

        private void TryBindGameManager()
        {
            var gm = GameManager.Instance;
            if (gm == null || _subscribed) return;

            gm.Inventory.OnInventoryChanged += HandleDataChanged;
            gm.Inventory.OnGoldChanged += HandleGoldChanged;
            gm.Progression.OnProgressionChanged += HandleDataChanged;
            gm.OnResetForTesting += HandleResetSnap;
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
            if (gm.Progression != null)
                gm.Progression.OnProgressionChanged -= HandleDataChanged;
            gm.OnResetForTesting -= HandleResetSnap;
            _subscribed = false;
        }

        private void HandleDataChanged() => RefreshAll(snapExpFill: false);
        private void HandleGoldChanged(int _) => RefreshAll(snapExpFill: false);
        private void HandleResetSnap() => RefreshAll(snapExpFill: true);

        private void HandleResetClicked()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.ResetAllProgressForTesting();
            if (forgeStation != null)
                forgeStation.ClearVisualCrates();
            RefreshAll(snapExpFill: true);
        }

        public void RefreshAll() => RefreshAll(snapExpFill: false);

        public void RefreshAll(bool snapExpFill)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Inventory == null || gm.Progression == null)
                return;

            // 1) Level Badge & EXP Track (Normal Blue/Cyan vs MAX Gold)
            var prog = gm.Progression;
            bool isMax = prog.IsMaxLevel;

            if (levelNumberText != null)
                levelNumberText.text = prog.CurrentLevel.ToString();

            if (expTitleText != null)
                expTitleText.text = isMax ? "최대 레벨" : "경험치";

            if (expLabelText != null)
                expLabelText.text = isMax
                    ? "MAX"
                    : $"{prog.CurrentLevelExp} / {prog.CurrentLevelNeedExp}";

            if (levelBadgeBorderImage != null)
                levelBadgeBorderImage.color = isMax ? BadgeGoldBorder : BadgeBlueBorder;

            if (levelBadgeGradient != null)
            {
                if (isMax)
                    levelBadgeGradient.SetGradient(BadgeGoldTop, BadgeGoldBottom);
                else
                    levelBadgeGradient.SetGradient(BadgeBlueTop, BadgeBlueBottom);
            }

            if (expFillBorderImage != null)
                expFillBorderImage.color = isMax ? ExpGoldBorder : ExpCyanBorder;

            if (expFillGradient != null)
            {
                if (isMax)
                    expFillGradient.SetGradient(ExpGoldTop, ExpGoldBottom);
                else
                    expFillGradient.SetGradient(ExpCyanTop, ExpCyanBottom);
            }

            _targetExpFill01 = isMax ? 1f : prog.LevelProgress01;
            bool leveledUp = _lastLevel > 0 && prog.CurrentLevel != _lastLevel;
            _lastLevel = prog.CurrentLevel;

            if (snapExpFill || !_initializedFill || leveledUp)
            {
                _displayedExpFill01 = _targetExpFill01;
                _initializedFill = true;
                ApplyExpBarFill(_displayedExpFill01);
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
                string fullTag = gm.Inventory.IsOreBagFull ? " (FULL)" : "";
                oreCountText.text = $"광석 주머니: {totalOre} / {bagCap}{fullTag}";
                oreCountText.color = gm.Inventory.IsOreBagFull
                    ? new Color(1f, 0.85f, 0.42f, 1f)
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
                        ? new Color(1f, 0.85f, 0.42f, 1f)
                        : new Color(0.90f, 0.95f, 1f, 1f);
                }
                else
                {
                    crateCountText.text = $"장비 상자: {totalCrates}";
                    crateCountText.color = new Color(0.90f, 0.95f, 1f, 1f);
                }
            }

            // 4) Status hint
            int goalCount = gm.Config != null ? gm.Config.stage1GoalIronCrateCount : 5;
            bool reached = totalCrates >= goalCount;

            if (goalStatusText != null)
            {
                if (ironCrates >= 5)
                    goalStatusText.text = $"광산 Lv.{gm.MineLevel} · 용병소(3시) 후원 가능! · 판매소(6시) 판매 ({totalCrates}개)";
                else if (totalCrates > 0)
                    goalStatusText.text = $"광산 Lv.{gm.MineLevel} · 판매소(6시) 판매 / 용병소(3시) 후원 (철제 {ironCrates}/5)";
                else if (gm.Inventory.Gold > 0)
                    goalStatusText.text = $"광산 Lv.{gm.MineLevel} · 광산(12시) → 대장간(9시) → 용병소(3시) · 판매소(6시)";
                else
                    goalStatusText.text = $"광산 Lv.{gm.MineLevel} · 광산(12시) → 대장간(9시) → 용병소(3시) ({ironCrates}/5)";
            }

            if (goalBannerBg != null)
            {
                goalBannerBg.color = (reached || gm.Inventory.Gold > 0)
                    ? new Color(0.10f, 0.34f, 0.24f, 0.86f)
                    : new Color(0.08f, 0.17f, 0.28f, 0.84f);
            }
        }

        private void ApplyExpBarFill(float fill01)
        {
            float clamped = Mathf.Clamp01(fill01);
            if (expFillRect != null)
            {
                bool showFill = clamped > 0.002f;
                if (expFillRect.gameObject.activeSelf != showFill)
                    expFillRect.gameObject.SetActive(showFill);
                expFillRect.anchorMin = new Vector2(0f, 0f);
                expFillRect.anchorMax = new Vector2(Mathf.Max(0.04f, clamped), 1f);
                expFillRect.offsetMin = new Vector2(3f, 3f);
                expFillRect.offsetMax = new Vector2(-3f, -3f);
            }
            else if (expFillImage != null)
            {
                expFillImage.fillAmount = clamped;
            }
        }
    }
}
