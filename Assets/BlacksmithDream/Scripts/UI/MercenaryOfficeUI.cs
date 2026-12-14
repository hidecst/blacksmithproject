using BlacksmithDream.Core;
using BlacksmithDream.World;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    /// <summary>
    /// Modal UI controller for the 3 o'clock Mercenary Office (용병 사무소).
    /// Handles:
    /// 1) Dimmed fullscreen overlay + Offer panel (party name, success rate, iron crate count, reward range, [후원하기]/[닫기])
    /// 2) 3-second black-box shake reveal using Time.unscaledTime (hides result & confirm button until reveal ends)
    /// 3) Confirmed result display (tier title + color, gold coin & amount, [확인] claim-once button)
    /// </summary>
    public class MercenaryOfficeUI : MonoBehaviour
    {
        [Header("Station Reference")]
        [SerializeField] private MercenaryOfficeStation station;

        [Header("Dimmed Overlay")]
        [SerializeField] private GameObject dimOverlayRoot;

        [Header("Offer Panel")]
        [SerializeField] private GameObject offerPanelRoot;
        [SerializeField] private Text partyTitleText;
        [SerializeField] private Text successRateValueText;
        [SerializeField] private Text requiredCrateValueText;
        [SerializeField] private Text rewardRangeValueText;
        [SerializeField] private Button sponsorButton;
        [SerializeField] private Image sponsorButtonImage;
        [SerializeField] private Text sponsorButtonText;
        [SerializeField] private Button closeButton;

        [Header("Result / Reveal Black Box Panel")]
        [SerializeField] private GameObject resultPanelRoot;
        [SerializeField] private RectTransform resultBoxRect;
        [SerializeField] private GameObject resultContentGroup;
        [SerializeField] private Text resultTitleText;
        [SerializeField] private GameObject resultGoldRow;
        [SerializeField] private Text resultGoldText;
        [SerializeField] private Button confirmButton;

        [Header("Shake Settings")]
        [SerializeField] private float shakePositionAmplitude = 6.5f;
        [SerializeField] private float shakeRotationAmplitude = 1.6f;

        private static readonly Color SponsorEnabledBg = new Color(0.757f, 0.604f, 0.298f, 1f);  // #C19A4C
        private static readonly Color SponsorDisabledBg = new Color(0.757f, 0.604f, 0.298f, 0.36f);
        private static readonly Color SponsorEnabledText = new Color(0.090f, 0.086f, 0.059f, 1f); // #17160F
        private static readonly Color SponsorDisabledText = new Color(0.70f, 0.68f, 0.64f, 0.72f);
        private static readonly Color CrateEnoughColor = Color.white;
        private static readonly Color CrateShortColor = new Color(1f, 0.48f, 0.48f, 1f);

        private Vector2 _resultBoxBaseAnchoredPos;
        private bool _basePosCaptured;
        private bool _subscribed;

        // Public state inspectors for automated PlayMode tests
        public bool IsOverlayVisible => dimOverlayRoot != null && dimOverlayRoot.activeSelf;
        public bool IsOfferPanelVisible => offerPanelRoot != null && offerPanelRoot.activeSelf;
        public bool IsResultPanelVisible => resultPanelRoot != null && resultPanelRoot.activeSelf;
        public bool IsResultContentVisible => resultContentGroup != null && resultContentGroup.activeSelf;
        public bool IsConfirmButtonVisible => confirmButton != null && confirmButton.gameObject.activeInHierarchy && confirmButton.interactable;
        public bool IsSponsorButtonInteractable => sponsorButton != null && sponsorButton.interactable;
        public string OfferPartyTitle => partyTitleText != null ? partyTitleText.text : string.Empty;
        public string OfferRewardRangeText => rewardRangeValueText != null ? rewardRangeValueText.text : string.Empty;
        public string ResultTitle => resultTitleText != null ? resultTitleText.text : string.Empty;
        public string ResultGoldDisplay => resultGoldText != null ? resultGoldText.text : string.Empty;

        private void Awake()
        {
            if (resultBoxRect != null)
            {
                _resultBoxBaseAnchoredPos = resultBoxRect.anchoredPosition;
                _basePosCaptured = true;
            }
        }

        private void OnEnable()
        {
            if (sponsorButton != null)
                sponsorButton.onClick.AddListener(HandleSponsorClicked);
            if (closeButton != null)
                closeButton.onClick.AddListener(HandleCloseClicked);
            if (confirmButton != null)
                confirmButton.onClick.AddListener(HandleConfirmClicked);

            TryBindStation();
            RefreshView();
        }

        private void OnDisable()
        {
            if (sponsorButton != null)
                sponsorButton.onClick.RemoveListener(HandleSponsorClicked);
            if (closeButton != null)
                closeButton.onClick.RemoveListener(HandleCloseClicked);
            if (confirmButton != null)
                confirmButton.onClick.RemoveListener(HandleConfirmClicked);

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

        private void HandlePhaseChanged(MercenaryPhase _)
        {
            RefreshView();
        }

        private void HandleSponsorClicked()
        {
            station?.TrySponsor();
        }

        private void HandleCloseClicked()
        {
            station?.CloseOfferUi();
        }

        private void HandleConfirmClicked()
        {
            station?.ConfirmAndClaimResult();
        }

        private void Update()
        {
            if (!_subscribed)
            {
                TryBindStation();
                if (_subscribed)
                    RefreshView();
            }

            if (station == null || resultBoxRect == null)
                return;

            if (station.Phase == MercenaryPhase.Revealing)
            {
                if (!_basePosCaptured)
                {
                    _resultBoxBaseAnchoredPos = resultBoxRect.anchoredPosition;
                    _basePosCaptured = true;
                }

                // Rapid 0.14s-style box shake driven by unscaled time so Time.timeScale == 0 never freezes it
                float t = Time.unscaledTime * 44f;
                float ox = Mathf.Sin(t * 1.13f) * shakePositionAmplitude;
                float oy = Mathf.Cos(t * 1.47f) * (shakePositionAmplitude * 0.55f);
                float rotZ = Mathf.Sin(t * 0.95f) * shakeRotationAmplitude;

                resultBoxRect.anchoredPosition = _resultBoxBaseAnchoredPos + new Vector2(ox, oy);
                resultBoxRect.localRotation = Quaternion.Euler(0f, 0f, rotZ);
            }
            else if (_basePosCaptured)
            {
                if (resultBoxRect.anchoredPosition != _resultBoxBaseAnchoredPos)
                    resultBoxRect.anchoredPosition = _resultBoxBaseAnchoredPos;
                if (resultBoxRect.localRotation != Quaternion.identity)
                    resultBoxRect.localRotation = Quaternion.identity;
            }
        }

        public void RefreshView()
        {
            if (station == null)
            {
                SetActiveSafe(dimOverlayRoot, false);
                SetActiveSafe(offerPanelRoot, false);
                SetActiveSafe(resultPanelRoot, false);
                return;
            }

            MercenaryPhase phase = station.Phase;
            bool showOverlay = phase == MercenaryPhase.OfferOpen
                            || phase == MercenaryPhase.Revealing
                            || phase == MercenaryPhase.ResultOpen;

            SetActiveSafe(dimOverlayRoot, showOverlay);
            SetActiveSafe(offerPanelRoot, phase == MercenaryPhase.OfferOpen);
            SetActiveSafe(resultPanelRoot, phase == MercenaryPhase.Revealing || phase == MercenaryPhase.ResultOpen);

            if (phase == MercenaryPhase.OfferOpen)
            {
                PopulateOfferPanel();
            }
            else if (phase == MercenaryPhase.Revealing)
            {
                // Strictly hide outcome title, gold amount, and [확인] button during the 3-second shake
                SetActiveSafe(resultContentGroup, false);
                SetActiveSafe(resultGoldRow, false);
                if (confirmButton != null)
                {
                    confirmButton.interactable = false;
                    confirmButton.gameObject.SetActive(false);
                }
            }
            else if (phase == MercenaryPhase.ResultOpen)
            {
                if (_basePosCaptured && resultBoxRect != null)
                {
                    resultBoxRect.anchoredPosition = _resultBoxBaseAnchoredPos;
                    resultBoxRect.localRotation = Quaternion.identity;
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
                requiredCrateValueText.text = $"철제 상자 {ownedCount} / {needCount}";
                requiredCrateValueText.color = canAfford ? CrateEnoughColor : CrateShortColor;
            }

            if (rewardRangeValueText != null)
                rewardRangeValueText.text = $"성공 시 {minGold:N0}~{maxGold:N0} G";

            if (sponsorButton != null)
                sponsorButton.interactable = canAfford;

            if (sponsorButtonImage != null)
                sponsorButtonImage.color = canAfford ? SponsorEnabledBg : SponsorDisabledBg;

            if (sponsorButtonText != null)
                sponsorButtonText.color = canAfford ? SponsorEnabledText : SponsorDisabledText;
        }

        private void PopulateResultPanel()
        {
            var outcome = station.PendingOutcome;

            SetActiveSafe(resultContentGroup, true);
            SetActiveSafe(resultGoldRow, true);

            if (resultTitleText != null)
            {
                resultTitleText.text = MercenaryOfficeStation.GetResultTitle(outcome.SuccessType);
                resultTitleText.color = MercenaryOfficeStation.GetResultColor(outcome.SuccessType);
            }

            if (resultGoldText != null)
                resultGoldText.text = $"{outcome.RewardItemCnt:N0} G";

            if (confirmButton != null)
            {
                confirmButton.gameObject.SetActive(true);
                confirmButton.interactable = true;
            }
        }

        private static void SetActiveSafe(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active)
                go.SetActive(active);
        }
    }
}
