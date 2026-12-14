using System;
using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.World
{
    public enum MercenaryPhase
    {
        Idle,
        OfferOpen,
        Running,
        Ready,
        Revealing,
        ResultOpen,
        Cooldown
    }

    /// <summary>
    /// 3 o'clock Mercenary Office (용병 사무소).
    /// Implements the 6-state flow from MercenaryOffice-Prototype.md & GEMINI_HANDOFF.md:
    /// Idle -> OfferOpen (pause) -> Running (5s radial pad gauge + HUD) -> Ready (green blink, no auto popup)
    /// -> re-enter pad -> Revealing (3s black box shake, unscaledDeltaTime) -> ResultOpen (claim once)
    /// -> Cooldown (3s from expedition completion) -> Idle.
    /// </summary>
    public class MercenaryOfficeStation : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WorkPad workPad;
        [SerializeField] private Image padRadialFillImage;
        [SerializeField] private Image padRadialBgImage;
        [SerializeField] private TMP_Text padWorldStatusText;

        [Header("Pad Visual Colors")]
        [SerializeField] private Color runningGaugeColor = new Color(0.91f, 0.74f, 0.29f, 1f);
        [SerializeField] private Color readyBlinkBrightColor = new Color(0.42f, 1.0f, 0.46f, 1f);
        [SerializeField] private Color readyBlinkDimColor = new Color(0.18f, 0.56f, 0.22f, 1f);
        [SerializeField] private Color cooldownRingColor = new Color(0.55f, 0.58f, 0.62f, 1f);

        public WorkPad Pad => workPad;
        public MercenaryPhase Phase { get; private set; } = MercenaryPhase.Idle;
        public DonateListRow ActiveParty { get; private set; }
        public DonateOutcome PendingOutcome { get; private set; }
        public bool HasPendingOutcome { get; private set; }

        public float ExpeditionDuration { get; private set; } = 5f;
        public float ExpeditionElapsed { get; private set; }
        public float ExpeditionProgress01 => ExpeditionDuration > 0f ? Mathf.Clamp01(ExpeditionElapsed / ExpeditionDuration) : 0f;
        public float ExpeditionRemainingSeconds => Mathf.Max(0f, ExpeditionDuration - ExpeditionElapsed);

        public float RevealDuration { get; private set; } = 3f;
        public float RevealElapsed { get; private set; }
        public float RevealProgress01 => RevealDuration > 0f ? Mathf.Clamp01(RevealElapsed / RevealDuration) : 1f;

        public float CooldownRemainingSeconds => Mathf.Max(0f, _cooldownEndUnscaledTime - Time.unscaledTime);

        public event Action<MercenaryPhase> OnPhaseChanged;
        public event Action<DonateOutcome> OnRewardClaimed;

        private float _cooldownEndUnscaledTime;
        private bool _sponsorCommitted;
        private bool _rewardClaimed;
        private bool _subscribedReset;

        private void OnEnable()
        {
            if (workPad != null)
            {
                workPad.OnEntered += HandlePadEntered;
                workPad.OnExited += HandlePadExited;
            }
            TrySubscribeGameManager();
        }

        private void OnDisable()
        {
            if (workPad != null)
            {
                workPad.OnEntered -= HandlePadEntered;
                workPad.OnExited -= HandlePadExited;
            }
            UnsubscribeGameManager();

            if (Phase == MercenaryPhase.OfferOpen || Phase == MercenaryPhase.Revealing || Phase == MercenaryPhase.ResultOpen)
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.SetModalUiOpen(false);
            }
        }

        private void Start()
        {
            TrySubscribeGameManager();
            RefreshActiveParty();
            UpdatePadVisuals();
        }

        private void TrySubscribeGameManager()
        {
            var gm = GameManager.Instance;
            if (gm == null || _subscribedReset) return;
            gm.OnResetForTesting += ResetStateForTesting;
            _subscribedReset = true;
        }

        private void UnsubscribeGameManager()
        {
            var gm = GameManager.Instance;
            if (gm == null || !_subscribedReset) return;
            gm.OnResetForTesting -= ResetStateForTesting;
            _subscribedReset = false;
        }

        private void RefreshActiveParty()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.DataRepo != null)
            {
                var list = gm.DataRepo.GetDonateList();
                if (list != null && list.Count > 0)
                    ActiveParty = list[0];
            }

            if (ActiveParty == null)
            {
                ActiveParty = new DonateListRow
                {
                    key = 1,
                    mercenaryGroupIdx = 1001,
                    mercenaryName = "보통 용병단",
                    needItemIdx = ItemIds.IronCrate,
                    needItemCnt = 5
                };
            }
        }

        /// <summary>
        /// Entry-only trigger: UI ONLY opens when the blacksmith newly enters the pad.
        /// Closing the UI or finishing an expedition while already standing on the pad
        /// will never auto-open; the player must step off and re-enter.
        /// </summary>
        private void HandlePadEntered(BlacksmithController player)
        {
            RefreshActiveParty();

            if (Phase == MercenaryPhase.Idle)
            {
                OpenOfferUi();
            }
            else if (Phase == MercenaryPhase.Ready && HasPendingOutcome)
            {
                StartResultReveal();
            }
        }

        private void HandlePadExited(BlacksmithController player)
        {
            // Leaving pad during Running/Ready preserves expedition & pending outcome safely.
        }

        public bool CanAffordActiveParty()
        {
            RefreshActiveParty();
            var gm = GameManager.Instance;
            if (gm == null || gm.Inventory == null || ActiveParty == null)
                return false;
            return gm.Inventory.GetCount(ActiveParty.needItemIdx) >= ActiveParty.needItemCnt;
        }

        public int GetOwnedRequiredItemCount()
        {
            RefreshActiveParty();
            var gm = GameManager.Instance;
            if (gm == null || gm.Inventory == null || ActiveParty == null)
                return 0;
            return gm.Inventory.GetCount(ActiveParty.needItemIdx);
        }

        public float GetActivePartySuccessRatePercent()
        {
            RefreshActiveParty();
            var gm = GameManager.Instance;
            if (gm == null || gm.DataRepo == null || ActiveParty == null)
                return 90f;
            return gm.DataRepo.GetDonateSuccessRatePercent(ActiveParty.mercenaryGroupIdx);
        }

        public void GetActivePartyRewardRange(out int minGold, out int maxGold)
        {
            RefreshActiveParty();
            var gm = GameManager.Instance;
            if (gm != null && gm.DataRepo != null && ActiveParty != null)
            {
                gm.DataRepo.GetDonateSuccessRewardRange(ActiveParty.mercenaryGroupIdx, out minGold, out maxGold);
            }
            else
            {
                minGold = 100;
                maxGold = 1000;
            }
        }

        private void OpenOfferUi()
        {
            if (Phase != MercenaryPhase.Idle) return;
            _sponsorCommitted = false;
            SetPhase(MercenaryPhase.OfferOpen);
            GameManager.Instance?.SetModalUiOpen(true);
        }

        public void CloseOfferUi()
        {
            if (Phase != MercenaryPhase.OfferOpen) return;
            GameManager.Instance?.SetModalUiOpen(false);
            SetPhase(MercenaryPhase.Idle);
        }

        /// <summary>
        /// Atomically deducts required crates (5 Iron Crates), grants Donate EXP (+10),
        /// closes Offer UI, resumes game time, and starts the 5s expedition.
        /// Spam-proof against double-clicks.
        /// </summary>
        public bool TrySponsor()
        {
            if (Phase != MercenaryPhase.OfferOpen || _sponsorCommitted)
                return false;

            RefreshActiveParty();
            var gm = GameManager.Instance;
            if (gm == null || gm.Inventory == null || ActiveParty == null)
                return false;

            if (!gm.Inventory.TryConsumeItem(ActiveParty.needItemIdx, ActiveParty.needItemCnt))
                return false;

            _sponsorCommitted = true;
            HasPendingOutcome = false;
            _rewardClaimed = false;

            // Grant Donate EXP (+10 from BlackSmith.ActionConfig)
            gm.Progression?.AddActionExp("Donate");

            ExpeditionDuration = gm.GetEffectiveExpeditionSeconds();
            ExpeditionElapsed = 0f;

            gm.SetModalUiOpen(false);
            SetPhase(MercenaryPhase.Running);
            return true;
        }

        private void StartResultReveal()
        {
            if (Phase != MercenaryPhase.Ready || !HasPendingOutcome)
                return;

            var gm = GameManager.Instance;
            RevealDuration = gm != null ? gm.GetEffectiveRevealShakeSeconds() : 3f;
            RevealElapsed = 0f;
            _rewardClaimed = false;

            gm?.SetModalUiOpen(true);
            SetPhase(MercenaryPhase.Revealing);
        }

        /// <summary>
        /// Claims the already-determined expedition reward exactly once and closes Result UI.
        /// Transitions to Idle if 3s cooldown from expedition completion already elapsed, else Cooldown.
        /// </summary>
        public bool ConfirmAndClaimResult()
        {
            if (Phase != MercenaryPhase.ResultOpen || _rewardClaimed || !HasPendingOutcome)
                return false;

            _rewardClaimed = true;
            DonateOutcome claimed = PendingOutcome;
            HasPendingOutcome = false;

            var gm = GameManager.Instance;
            if (gm != null && claimed.RewardItemCnt > 0 && claimed.RewardItemIdx == ItemIds.Gold)
            {
                gm.Inventory?.AddGold(claimed.RewardItemCnt);
            }

            OnRewardClaimed?.Invoke(claimed);
            gm?.SetModalUiOpen(false);

            if (Time.unscaledTime >= _cooldownEndUnscaledTime)
                SetPhase(MercenaryPhase.Idle);
            else
                SetPhase(MercenaryPhase.Cooldown);

            return true;
        }

        public void ResetStateForTesting()
        {
            _sponsorCommitted = false;
            _rewardClaimed = false;
            HasPendingOutcome = false;
            PendingOutcome = default;
            ExpeditionElapsed = 0f;
            RevealElapsed = 0f;
            _cooldownEndUnscaledTime = 0f;
            GameManager.Instance?.SetModalUiOpen(false);
            SetPhase(MercenaryPhase.Idle);
        }

        private void Update()
        {
            if (!_subscribedReset)
                TrySubscribeGameManager();

            switch (Phase)
            {
                case MercenaryPhase.Running:
                    ExpeditionElapsed += Time.deltaTime;
                    if (ExpeditionElapsed >= ExpeditionDuration)
                    {
                        CompleteExpeditionAndDetermineOutcome();
                    }
                    break;

                case MercenaryPhase.Revealing:
                    // Uses unscaledDeltaTime so the 3-second shake runs cleanly while Time.timeScale == 0
                    RevealElapsed += Time.unscaledDeltaTime;
                    if (RevealElapsed >= RevealDuration)
                    {
                        RevealElapsed = RevealDuration;
                        SetPhase(MercenaryPhase.ResultOpen);
                    }
                    break;

                case MercenaryPhase.Cooldown:
                    if (Time.unscaledTime >= _cooldownEndUnscaledTime)
                    {
                        SetPhase(MercenaryPhase.Idle);
                    }
                    break;
            }

            UpdatePadVisuals();
        }

        private void CompleteExpeditionAndDetermineOutcome()
        {
            RefreshActiveParty();
            var gm = GameManager.Instance;
            PendingOutcome = gm != null && gm.DataRepo != null
                ? gm.DataRepo.RollDonateOutcome(ActiveParty.mercenaryGroupIdx)
                : new DonateOutcome { SuccessType = 2, RewardGroupIdx = 1001002, RewardItemIdx = ItemIds.Gold, RewardItemCnt = 100 };

            HasPendingOutcome = true;
            float coolSec = gm != null ? gm.GetEffectiveExpeditionCooldownSeconds() : 3f;
            _cooldownEndUnscaledTime = Time.unscaledTime + coolSec;

            // Do NOT auto-open result popup; enter Ready and blink pad green until re-entry
            SetPhase(MercenaryPhase.Ready);
        }

        private void SetPhase(MercenaryPhase next)
        {
            if (Phase == next) return;
            Phase = next;
            UpdatePadVisuals();
            OnPhaseChanged?.Invoke(Phase);
        }

        private void UpdatePadVisuals()
        {
            if (workPad != null)
            {
                if (Phase == MercenaryPhase.Ready)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
                    Color c = Color.Lerp(readyBlinkDimColor, readyBlinkBrightColor, pulse);
                    workPad.SetCustomRingVisual(true, c, c * (0.4f + 0.8f * pulse));
                }
                else if (Phase == MercenaryPhase.Running)
                {
                    workPad.SetCustomRingVisual(true, runningGaugeColor * 0.85f, runningGaugeColor * 0.35f);
                }
                else if (Phase == MercenaryPhase.Cooldown)
                {
                    workPad.SetCustomRingVisual(true, cooldownRingColor, Color.black);
                }
                else
                {
                    workPad.SetCustomRingVisual(false, Color.white, Color.black);
                }
            }

            if (padRadialBgImage != null)
            {
                bool showGauge = Phase == MercenaryPhase.Running || Phase == MercenaryPhase.Ready;
                if (padRadialBgImage.gameObject.activeSelf != showGauge)
                    padRadialBgImage.gameObject.SetActive(showGauge);
            }

            if (padRadialFillImage != null)
            {
                if (Phase == MercenaryPhase.Running)
                {
                    padRadialFillImage.fillAmount = ExpeditionProgress01;
                    padRadialFillImage.color = runningGaugeColor;
                }
                else if (Phase == MercenaryPhase.Ready)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
                    padRadialFillImage.fillAmount = 1f;
                    padRadialFillImage.color = Color.Lerp(readyBlinkDimColor, readyBlinkBrightColor, pulse);
                }
                else
                {
                    padRadialFillImage.fillAmount = 0f;
                }
            }

            if (padWorldStatusText != null)
            {
                switch (Phase)
                {
                    case MercenaryPhase.Running:
                        padWorldStatusText.text = $"{ExpeditionRemainingSeconds:F1}초";
                        padWorldStatusText.color = new Color(1f, 0.92f, 0.62f, 1f);
                        break;
                    case MercenaryPhase.Ready:
                        padWorldStatusText.text = "결과 확인!";
                        padWorldStatusText.color = new Color(0.48f, 1f, 0.54f, 1f);
                        break;
                    case MercenaryPhase.Cooldown:
                        padWorldStatusText.text = $"대기 {CooldownRemainingSeconds:F1}초";
                        padWorldStatusText.color = new Color(0.82f, 0.85f, 0.88f, 1f);
                        break;
                    default:
                        padWorldStatusText.text = "후원";
                        padWorldStatusText.color = Color.white;
                        break;
                }
            }
        }

        public static string GetResultTitle(int successType)
        {
            switch (successType)
            {
                case 2: return "소박";
                case 3: return "중박";
                case 4: return "대박";
                default: return "원정 실패";
            }
        }

        public static Color GetResultColor(int successType)
        {
            switch (successType)
            {
                case 2: return new Color(0.65f, 0.86f, 0.96f, 1f); // #A7DAF4
                case 3: return new Color(0.77f, 0.65f, 1.00f, 1f); // #C5A7FF
                case 4: return new Color(1.00f, 0.84f, 0.37f, 1f); // #FFD75E
                default: return new Color(0.76f, 0.76f, 0.80f, 1f); // #C1C3CB
            }
        }
    }
}
