using BlacksmithDream.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    /// <summary>
    /// Casual Fantasy Modal UI controller for the 3 o'clock Mercenary Office (용병 사무소),
    /// styled after UI-Art-Guide.md & Figma node 12:42 (01 Sponsor / 04 3s Black Box Reveal / 05-08 Tier Results).
    /// Preserves all state rules, unscaled 3s shake, spam-proof sponsorship/claiming, and test hooks.
    /// </summary>
    public class MercenaryOfficeUI : MonoBehaviour
    {
        [Header("Station Reference")]
        [SerializeField] private MercenaryOfficeStation station;

        [Header("Dimmed Overlay (#070E20 66%)")]
        [SerializeField] private GameObject dimOverlayRoot;

        [Header("01 - Sponsor Offer Panel (Figma 12:85)")]
        [SerializeField] private GameObject offerPanelRoot;
        [SerializeField] private TMP_Text partyTitleText;
        [SerializeField] private TMP_Text successRateValueText;
        [SerializeField] private TMP_Text requiredCrateValueText;
        [SerializeField] private TMP_Text helperNoteText;
        [SerializeField] private FantasyButton sponsorButton;
        [SerializeField] private FantasyButton closeButton;

        [Header("04 - 3s Shake Reveal Black Box (Figma 12:198)")]
        [SerializeField] private GameObject revealBoxRoot;
        [SerializeField] private RectTransform revealBoxRect;

        [Header("05~08 - Confirmed Result Modal (Figma 12:228..12:347)")]
        [SerializeField] private GameObject resultPanelRoot;
        [SerializeField] private Image resultInnerBorderImage;
        [SerializeField] private UiVerticalGradient resultRibbonGradient;
        [SerializeField] private Image resultDividerImage;
        [SerializeField] private TMP_Text resultTitleText;
        [SerializeField] private TMP_Text resultGoldText;
        [SerializeField] private FantasyButton confirmButton;

        [Header("Shake Settings")]
        [SerializeField] private float shakePositionAmplitude = 7.0f;
        [SerializeField] private float shakeRotationAmplitude = 1.8f;

        // Exact Figma color tokens
        private static readonly Color CrateEnoughColor = new Color(0.580f, 0.329f, 0.114f, 1f); // #94541D
        private static readonly Color CrateShortColor = new Color(0.761f, 0.188f, 0.188f, 1f);  // #C23030

        private static readonly Color FailTop = new Color(0.678f, 0.725f, 0.796f, 1f);          // #ADB9CB
        private static readonly Color FailBottom = new Color(0.392f, 0.467f, 0.553f, 1f);       // #64778D
        private static readonly Color FailTitle = new Color(0.851f, 0.890f, 0.937f, 1f);        // #D9E3EF

        private static readonly Color SmallTop = new Color(0.412f, 0.835f, 0.961f, 1f);         // #69D5F5
        private static readonly Color SmallBottom = new Color(0.129f, 0.533f, 0.765f, 1f);      // #2188C3
        private static readonly Color SmallTitle = new Color(0.835f, 0.965f, 1f, 1f);           // #D5F6FF

        private static readonly Color MidTop = new Color(0.741f, 0.576f, 0.980f, 1f);           // #BD93FA
        private static readonly Color MidBottom = new Color(0.439f, 0.278f, 0.745f, 1f);        // #7047BE
        private static readonly Color MidTitle = new Color(0.941f, 0.875f, 1f, 1f);             // #F0DFFF

        private static readonly Color BigTop = new Color(1f, 0.878f, 0.427f, 1f);               // #FFE06D
        private static readonly Color BigBottom = new Color(0.765f, 0.525f, 0.129f, 1f);        // #C38621
        private static readonly Color BigTitle = new Color(1f, 0.945f, 0.694f, 1f);             // #FFF1B1

        private Vector2 _revealBoxBaseAnchoredPos;
        private bool _basePosCaptured;
        private bool _subscribed;

        // Public state inspectors preserved for automated PlayMode tests
        public bool IsOverlayVisible => dimOverlayRoot != null && dimOverlayRoot.activeSelf;
        public bool IsOfferPanelVisible => offerPanelRoot != null && offerPanelRoot.activeSelf;
        public bool IsResultPanelVisible => (revealBoxRoot != null && revealBoxRoot.activeSelf) || (resultPanelRoot != null && resultPanelRoot.activeSelf);
        public bool IsResultContentVisible => resultPanelRoot != null && resultPanelRoot.activeSelf;
        public bool IsConfirmButtonVisible => confirmButton != null && confirmButton.gameObject.activeInHierarchy && confirmButton.Button != null && confirmButton.Button.interactable;
        public bool IsSponsorButtonInteractable => sponsorButton != null && sponsorButton.Button != null && sponsorButton.Button.interactable;
        public string OfferPartyTitle => partyTitleText != null ? partyTitleText.text : string.Empty;
        public string OfferRewardRangeText => helperNoteText != null ? helperNoteText.text : string.Empty;
        public string ResultTitle => resultTitleText != null ? resultTitleText.text : string.Empty;
        public string ResultGoldDisplay => resultGoldText != null ? resultGoldText.text : string.Empty;

        private void Awake()
        {
            if (revealBoxRect != null)
            {
                _revealBoxBaseAnchoredPos = revealBoxRect.anchoredPosition;
                _basePosCaptured = true;
            }
        }

        private void OnEnable()
        {
            if (sponsorButton != null && sponsorButton.Button != null)
                sponsorButton.Button.onClick.AddListener(HandleSponsorClicked);
            if (closeButton != null && closeButton.Button != null)
                closeButton.Button.onClick.AddListener(HandleCloseClicked);
            if (confirmButton != null && confirmButton.Button != null)
                confirmButton.Button.onClick.AddListener(HandleConfirmClicked);

            TryBindStation();
            RefreshView();
        }

        private void OnDisable()
        {
            if (sponsorButton != null && sponsorButton.Button != null)
                sponsorButton.Button.onClick.RemoveListener(HandleSponsorClicked);
            if (closeButton != null && closeButton.Button != null)
                closeButton.Button.onClick.RemoveListener(HandleCloseClicked);
            if (confirmButton != null && confirmButton.Button != null)
                confirmButton.Button.onClick.RemoveListener(HandleConfirmClicked);

            UnbindStation();
        }

        private void Start()
        {
            TryBindStation();
            RefreshView();
        }

        private void TryBindStation()
        {
            if (station == null)
                station = FindAnyObjectByType<MercenaryOfficeStation>();
            if (station == null || _subscribed)
                return;

            station.OnPhaseChanged += HandlePhaseChanged;
            _subscribed = true;
        }

        private void UnbindStation()
        {
            if (station == null || !_subscribed)
                return;

            station.OnPhaseChanged -= HandlePhaseChanged;
            _subscribed = false;
        }

        private void HandlePhaseChanged(MercenaryPhase _) => RefreshView();
        private void HandleSponsorClicked() => station?.TrySponsor();
        private void HandleCloseClicked() => station?.CloseOfferUi();
        private void HandleConfirmClicked() => station?.ConfirmAndClaimResult();

        private void Update()
        {
            if (!_subscribed)
            {
                TryBindStation();
                if (_subscribed)
                    RefreshView();
            }

            if (station == null || revealBoxRect == null)
                return;

            if (station.Phase == MercenaryPhase.Revealing)
            {
                if (!_basePosCaptured)
                {
                    _revealBoxBaseAnchoredPos = revealBoxRect.anchoredPosition;
                    _basePosCaptured = true;
                }

                // Rapid 3-second shake driven by Time.unscaledTime so Time.timeScale == 0 never freezes it
                float t = Time.unscaledTime * 44f;
                float ox = Mathf.Sin(t * 1.13f) * shakePositionAmplitude;
                float oy = Mathf.Cos(t * 1.47f) * (shakePositionAmplitude * 0.55f);
                float rotZ = Mathf.Sin(t * 0.95f) * shakeRotationAmplitude;

                revealBoxRect.anchoredPosition = _revealBoxBaseAnchoredPos + new Vector2(ox, oy);
                revealBoxRect.localRotation = Quaternion.Euler(0f, 0f, rotZ);
            }
            else if (_basePosCaptured)
            {
                if (revealBoxRect.anchoredPosition != _revealBoxBaseAnchoredPos)
                    revealBoxRect.anchoredPosition = _revealBoxBaseAnchoredPos;
                if (revealBoxRect.localRotation != Quaternion.identity)
                    revealBoxRect.localRotation = Quaternion.identity;
            }
        }

        public void RefreshView()
        {
            if (station == null)
            {
                SetActiveSafe(dimOverlayRoot, false);
                SetActiveSafe(offerPanelRoot, false);
                SetActiveSafe(revealBoxRoot, false);
                SetActiveSafe(resultPanelRoot, false);
                return;
            }

            MercenaryPhase phase = station.Phase;
            bool showOverlay = phase == MercenaryPhase.OfferOpen
                            || phase == MercenaryPhase.Revealing
                            || phase == MercenaryPhase.ResultOpen;

            SetActiveSafe(dimOverlayRoot, showOverlay);
            SetActiveSafe(offerPanelRoot, phase == MercenaryPhase.OfferOpen);
            SetActiveSafe(revealBoxRoot, phase == MercenaryPhase.Revealing);
            SetActiveSafe(resultPanelRoot, phase == MercenaryPhase.ResultOpen);

            if (phase == MercenaryPhase.OfferOpen)
            {
                PopulateOfferPanel();
            }
            else if (phase == MercenaryPhase.Revealing)
            {
                // Strictly hide confirmed result modal & confirm button during the 3-second black box shake
                if (confirmButton != null)
                    confirmButton.SetInteractable(false);
            }
            else if (phase == MercenaryPhase.ResultOpen)
            {
                if (_basePosCaptured && revealBoxRect != null)
                {
                    revealBoxRect.anchoredPosition = _revealBoxBaseAnchoredPos;
                    revealBoxRect.localRotation = Quaternion.identity;
                }
                PopulateResultPanel();
            }
        }

        private void PopulateOfferPanel()
        {
            var party = station.ActiveParty;
            string partyName = party != null && !string.IsNullOrEmpty(party.mercenaryName)
                ? party.mercenaryName
                : "보통 용병단";
            int needCount = party != null ? party.needItemCnt : 5;
            int ownedCount = station.GetOwnedRequiredItemCount();
            bool canAfford = station.CanAffordActiveParty();
            float successRate = station.GetActivePartySuccessRatePercent();
            station.GetActivePartyRewardRange(out int minGold, out int maxGold);

            if (partyTitleText != null)
                partyTitleText.text = partyName;

            if (successRateValueText != null)
                successRateValueText.text = $"{Mathf.RoundToInt(successRate)}%";

            if (requiredCrateValueText != null)
            {
                requiredCrateValueText.text = $"{ownedCount} / {needCount}";
                requiredCrateValueText.color = canAfford ? CrateEnoughColor : CrateShortColor;
            }

            if (helperNoteText != null)
                helperNoteText.text = $"철제 장비 상자 {needCount}개 필요 · 성공 시 {minGold:N0}~{maxGold:N0} G";

            if (sponsorButton != null)
                sponsorButton.SetInteractable(canAfford);
        }

        private void PopulateResultPanel()
        {
            var outcome = station.PendingOutcome;

            Color tierTop;
            Color tierBottom;
            Color titleColor;
            switch (outcome.SuccessType)
            {
                case 2: // 소박
                    tierTop = SmallTop;
                    tierBottom = SmallBottom;
                    titleColor = SmallTitle;
                    break;
                case 3: // 중박
                    tierTop = MidTop;
                    tierBottom = MidBottom;
                    titleColor = MidTitle;
                    break;
                case 4: // 대박
                    tierTop = BigTop;
                    tierBottom = BigBottom;
                    titleColor = BigTitle;
                    break;
                default: // 원정 실패
                    tierTop = FailTop;
                    tierBottom = FailBottom;
                    titleColor = FailTitle;
                    break;
            }

            if (resultInnerBorderImage != null)
                resultInnerBorderImage.color = tierTop;

            if (resultRibbonGradient != null)
                resultRibbonGradient.SetGradient(tierTop, tierBottom);

            if (resultDividerImage != null)
                resultDividerImage.color = new Color(tierTop.r, tierTop.g, tierTop.b, 0.72f);

            if (resultTitleText != null)
            {
                resultTitleText.text = MercenaryOfficeStation.GetResultTitle(outcome.SuccessType);
                resultTitleText.color = titleColor;
            }

            if (resultGoldText != null)
                resultGoldText.text = $"{outcome.RewardItemCnt:N0} G";

            if (confirmButton != null)
                confirmButton.SetInteractable(true);
        }

        private static void SetActiveSafe(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active)
                go.SetActive(active);
        }
    }
}
