using BlacksmithDream.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    /// <summary>
    /// Level-Up celebration modal matching LevelUp-UI.md & Figma node 18:306.
    /// - Coalesces multi-level jumps into a single popup (Lv. old -> Lv. new).
    /// - Defers opening while Mercenary Office modal is open; opens automatically once closed.
    /// - Blocks character drag input while open, WITHOUT pausing Time.timeScale so expeditions keep running.
    /// - Level/EXP are already saved before user clicks [확인].
    /// </summary>
    public class LevelUpPopupUI : MonoBehaviour
    {
        [Header("Overlay & Modal")]
        [SerializeField] private GameObject dimOverlayRoot;
        [SerializeField] private RectTransform modalRect;

        [Header("Texts (TMP)")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private TMP_Text beforeLevelText;
        [SerializeField] private TMP_Text newLevelText;
        [SerializeField] private TMP_Text nextExpText;

        [Header("New Level Badge Visual (Blue -> Gold at MAX)")]
        [SerializeField] private Image newLevelBorderImage;
        [SerializeField] private UiVerticalGradient newLevelGradient;

        [Header("Common Confirm Button")]
        [SerializeField] private FantasyButton confirmButton;

        private static readonly Color NewLevelBlueBorder = new Color(0.725f, 0.929f, 1f, 1f);     // #B9EDFF
        private static readonly Color NewLevelBlueTop = new Color(0.318f, 0.714f, 0.969f, 1f);    // #51B6F7
        private static readonly Color NewLevelBlueBottom = new Color(0.106f, 0.416f, 0.800f, 1f); // #1B6ACC
        private static readonly Color MaxLevelGoldBorder = new Color(1f, 0.941f, 0.647f, 1f);     // #FFF0A5
        private static readonly Color MaxLevelGoldTop = new Color(1f, 0.827f, 0.369f, 1f);        // #FFD35E
        private static readonly Color MaxLevelGoldBottom = new Color(0.796f, 0.541f, 0.184f, 1f); // #CB8A2F

        private bool _subscribed;
        private bool _isOpen;
        private bool _hasQueuedLevelUp;
        private int _queuedFromLevel;
        private int _queuedToLevel;
        private float _openAnim;

        // Public inspectors for PlayMode tests
        public bool IsOpen => _isOpen && dimOverlayRoot != null && dimOverlayRoot.activeSelf;
        public bool HasQueuedLevelUp => _hasQueuedLevelUp;
        public string BeforeLevelDisplay => beforeLevelText != null ? beforeLevelText.text : string.Empty;
        public string NewLevelDisplay => newLevelText != null ? newLevelText.text : string.Empty;
        public string NextExpDisplay => nextExpText != null ? nextExpText.text : string.Empty;

        private void OnEnable()
        {
            if (confirmButton != null && confirmButton.Button != null)
                confirmButton.Button.onClick.AddListener(ConfirmClose);

            TryBindGameManager();
            SetVisible(false);
        }

        private void OnDisable()
        {
            if (confirmButton != null && confirmButton.Button != null)
                confirmButton.Button.onClick.RemoveListener(ConfirmClose);

            if (_isOpen && GameManager.Instance != null)
                GameManager.Instance.SetLevelUpModalOpen(false);
            _isOpen = false;
            UnbindGameManager();
        }

        private void Start()
        {
            TryBindGameManager();
        }

        private void TryBindGameManager()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Progression == null || _subscribed)
                return;

            gm.Progression.OnLevelUpDetailed += HandleLevelUpDetailed;
            gm.OnResetForTesting += HandleResetForTesting;
            _subscribed = true;
        }

        private void UnbindGameManager()
        {
            var gm = GameManager.Instance;
            if (gm == null || !_subscribed)
                return;

            if (gm.Progression != null)
                gm.Progression.OnLevelUpDetailed -= HandleLevelUpDetailed;
            gm.OnResetForTesting -= HandleResetForTesting;
            _subscribed = false;
        }

        private void HandleLevelUpDetailed(int previousLevel, int newLevel)
        {
            if (newLevel <= previousLevel)
                return;

            // Coalesce multiple level-ups into a single popup (keeps earliest previousLevel -> latest newLevel)
            if (_isOpen)
            {
                _queuedToLevel = Mathf.Max(_queuedToLevel, newLevel);
                PopulatePopup(_queuedFromLevel, _queuedToLevel);
                return;
            }

            if (!_hasQueuedLevelUp)
            {
                _queuedFromLevel = previousLevel;
                _queuedToLevel = newLevel;
                _hasQueuedLevelUp = true;
            }
            else
            {
                _queuedToLevel = Mathf.Max(_queuedToLevel, newLevel);
            }

            TryShowQueuedPopup();
        }

        private void HandleResetForTesting()
        {
            _hasQueuedLevelUp = false;
            _isOpen = false;
            SetVisible(false);
            GameManager.Instance?.SetLevelUpModalOpen(false);
        }

        private void Update()
        {
            if (!_subscribed)
                TryBindGameManager();

            if (_hasQueuedLevelUp && !_isOpen)
            {
                TryShowQueuedPopup();
            }

            if (_isOpen && modalRect != null && _openAnim < 1f)
            {
                _openAnim = Mathf.Min(1f, _openAnim + Time.unscaledDeltaTime * 7.5f);
                float ease = 1f - Mathf.Pow(1f - _openAnim, 3f);
                float s = Mathf.Lerp(0.88f, 1f, ease);
                modalRect.localScale = new Vector3(s, s, 1f);
            }
        }

        private void TryShowQueuedPopup()
        {
            var gm = GameManager.Instance;
            if (gm == null || !_hasQueuedLevelUp || _isOpen)
                return;

            // Per LevelUp-UI.md: never overlap with Mercenary Office Offer/Reveal/Result popup
            if (gm.IsMercenaryModalOpen)
                return;

            _hasQueuedLevelUp = false;
            _isOpen = true;
            _openAnim = 0f;
            if (modalRect != null)
                modalRect.localScale = new Vector3(0.88f, 0.88f, 1f);

            PopulatePopup(_queuedFromLevel, _queuedToLevel);
            SetVisible(true);
            gm.SetLevelUpModalOpen(true);
        }

        private void PopulatePopup(int fromLevel, int toLevel)
        {
            var prog = GameManager.Instance != null ? GameManager.Instance.Progression : null;
            bool isMax = prog != null && prog.IsMaxLevel;

            if (titleText != null)
                titleText.text = "레벨업!";

            if (subtitleText != null)
                subtitleText.text = "대장장이 레벨이 상승했습니다.";

            if (beforeLevelText != null)
                beforeLevelText.text = $"Lv. {fromLevel}";

            if (newLevelText != null)
                newLevelText.text = $"Lv. {toLevel}";

            if (newLevelBorderImage != null)
                newLevelBorderImage.color = isMax ? MaxLevelGoldBorder : NewLevelBlueBorder;

            if (newLevelGradient != null)
            {
                if (isMax)
                    newLevelGradient.SetGradient(MaxLevelGoldTop, MaxLevelGoldBottom);
                else
                    newLevelGradient.SetGradient(NewLevelBlueTop, NewLevelBlueBottom);
            }

            if (nextExpText != null)
            {
                if (isMax)
                {
                    nextExpText.text = "최대 레벨을 달성했습니다!";
                }
                else
                {
                    int remain = prog != null ? prog.RemainingExpToNextLevel : 70;
                    nextExpText.text = $"다음 레벨까지 {remain} EXP";
                }
            }
        }

        public void ConfirmClose()
        {
            if (!_isOpen)
                return;

            _isOpen = false;
            SetVisible(false);
            GameManager.Instance?.SetLevelUpModalOpen(false);
        }

        private void SetVisible(bool visible)
        {
            if (dimOverlayRoot != null && dimOverlayRoot.activeSelf != visible)
                dimOverlayRoot.SetActive(visible);
        }
    }
}
