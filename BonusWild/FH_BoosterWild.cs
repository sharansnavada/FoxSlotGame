using _Core._Scripts.Utility;
using com.pilotgames.cabinet.context;
using DG.Tweening;
using Spine.Unity;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

namespace FH
{
    public class FH_BoosterWild : FH_BonusBase
    {
        [Header("Configuration")]
        public BoosterWildConfigData config;
        [SerializeField] private List<TextMeshPro> boosterWildCashboostTextRef = new();
        [SerializeField] private List<TextMeshPro> boosterWildMultiplierTextRef = new();
        [SerializeField] private FH_Grid grid;
        private FH_GridData m_GridData;
        [SerializeField] GameObject Zap;

        [Header("Jackpot Configuration")]
        [SerializeField] private List<TextMeshPro> jackpotMiniTextRef = new();
        [SerializeField] private List<TextMeshPro> jackpotMinorTextRef = new();
        [SerializeField] private List<TextMeshPro> jackpotMajorTextRef = new();

        // Maps:
        // - cash: tier index -> (base value, optional TextMeshPro reference)
        // - multiplier: tier index -> (base value, optional TextMeshPro reference)
        private readonly Dictionary<int, (int value, TextMeshPro textRef)> boosterCashMap = new();
        private readonly Dictionary<int, (int value, TextMeshPro textRef)> boosterMultiplierMap = new();
        // Reverse lookup: prize value -> TextMeshPro reference (for O(1) lookup during animations)
        private readonly Dictionary<int, TextMeshPro> boosterCashValueToTextRef = new();
        private readonly Dictionary<int, TextMeshPro> boosterMultiplierValueToTextRef = new();

        // Jackpot tier structure: jackpot prize value -> (tier type, TextMeshPro reference)
        public enum JackpotTierType
        {
            Mini,    // 2 instances
            Minor,   // 2 instances
            Major    // 1 instance
        }
        
        private readonly Dictionary<int, (JackpotTierType tierType, TextMeshPro textRef)> jackpotMap = new();
        // Reverse lookup: jackpot prize value -> list of TextMeshPro references (for random selection)
        private readonly Dictionary<int, List<TextMeshPro>> jackpotValueToTextRefList = new();

        private static string FormatCashForUI(int value) => PulltabsUtility.FormatCash(value).Replace(" ", "\n");

        #region UNITY LIFECYCLE
        protected override void Start()
        {
            base.Start();
            SetupBaseBoosterWildValues();
            SetupJackpotValues();
            gameController.OnWagerChangeEvent += SetupBaseBoosterWildValues;
            OnBonusTransitionInPointReachEvent += OnBonusTransitionInPointReach;
            OnBonusTransitionOutPointReachEvent += OnBonusTransitionOutPointReach;
        }

        private void SetupBaseBoosterWildValues(int obj)
        {
            SetupBaseBoosterWildValues();
            SetupJackpotValues();
        }
        #endregion

        #region TRANSITIONS
        protected override IEnumerator TransitionInRoutineInternal()
        {
            SetBonusRendering(true);
            InvokeOnBonusTransitionInPointReach();
            yield return null;
            GameTerminal.Instance.hardwareControl.contextEnter(ControlContext.BONUS_SELECT_PLAY_BUTTONS, OnHardwareControlEvent);
        }

        protected override IEnumerator TransitionOutRoutineInternal()
        {
            SetBonusRendering(false);
            InvokeOnBonusTransitionOutPointReach();
            gameController.Layout.PlayDefaultSoundtrack();
            yield return null;
        }
        #endregion

        #region SETUP
        public override void Setup()
        {
           base.Setup();
            m_GridData = GameController.Instance.currentData as FH_GridData;
        }
        #endregion

        protected override IEnumerator MainRoutine()
        {
            GameTerminal.Instance.hardwareControl.contextExit(
                ControlContext.BONUS_SELECT_PLAY_BUTTONS);

            yield return YieldInstructionUtility.RequestWaitForSeconds(0.25f);

            // 1️⃣ Sum all winline prizes
            int runningPrize = m_GridData.winlinesData?.Sum(w => w.prize) ?? 0;

            // 2️⃣ Find wild index safely (avoid ToList allocations)
            int wildIndex = -1;
            if (m_GridData?.symbols != null)
            {
                wildIndex = Array.IndexOf(m_GridData.symbols, SymbolType.wild);
            }

            if (wildIndex == -1)
                yield break;

            FH_GridSlot slot = grid.Slots[wildIndex] as FH_GridSlot;
            var slotTransform = slot.transform;
            Vector3 originalScale = slotTransform.localScale;

            slot.TriggerAnimation();
            slot.SetText(FormatCashForUI(runningPrize));

            yield return YieldInstructionUtility.RequestWaitForSeconds(1.0f);


            for (int i = 0; i < m_GridData.linked_prizes.Count; i++)
            {
                slotTransform
                    .DOScale(slotTransform.localScale * 1.1f, 0.5f)
                    .SetEase(Ease.OutBack);

                var prizeData = m_GridData.linked_prizes[i];
                int previousValue = runningPrize;

                // Choose the source TextMeshPro based on prize kind and value (use O(1) lookup)
                TextMeshPro source = null;
                if (prizeData.kind == "CASH_WIN")
                {
                    boosterCashValueToTextRef.TryGetValue(prizeData.prize, out source);
                    // Fallback to first cash UI reference if exact value not found
                    if (source == null && boosterWildCashboostTextRef.Count > 0)
                        source = boosterWildCashboostTextRef[0];
                }
                else if (prizeData.kind == "JACKPOT")
                {
                    // Get random text ref from list for this jackpot value
                    if (jackpotValueToTextRefList.TryGetValue(prizeData.prize, out var textRefList) && textRefList.Count > 0)
                    {
                        source = textRefList[Random.Range(0, textRefList.Count)];
                    }
                    else if (jackpotMajorTextRef.Count > 0)
                    {
                        source = jackpotMajorTextRef[Random.Range(0, jackpotMajorTextRef.Count)];
                    }
                }
                else // treat as MULTIPLIER (or other kinds mapped to multiplier UI)
                {
                    boosterMultiplierValueToTextRef.TryGetValue(prizeData.prize, out source);
                    // Fallback to first multiplier UI reference if exact value not found
                    if (source == null && boosterWildMultiplierTextRef.Count > 0)
                        source = boosterWildMultiplierTextRef[0];
                }

                // Animate from chosen text ref (AnimateBoosterVisualToWild handles null source safely)
                yield return StartCoroutine(AnimateBoosterVisualToWild(source, slot.PrizeTextPosition));

                yield return YieldInstructionUtility.RequestWaitForSeconds(0.5f);

                if (prizeData.kind == "CASH_WIN")
                {
                    runningPrize += prizeData.prize;

                    slot.SetText(
                        $"{FormatCashForUI(previousValue)} + {FormatCashForUI(prizeData.prize)}"
                    );
                }
                else if (prizeData.kind == "JACKPOT")
                {
                    runningPrize += prizeData.prize;

                    slot.SetText(
                        $"{FormatCashForUI(previousValue)} + {FormatCashForUI(prizeData.prize)}"
                    );
                }
                else // MULTIPLIER
                {
                    runningPrize *= prizeData.prize;

                    slot.SetText(
                        $"{FormatCashForUI(previousValue)} x {prizeData.prize}"
                    );
                }

                if (Debug.isDebugBuild)
                    Debug.Log($"Prize Step {i}: {runningPrize}");

                yield return YieldInstructionUtility.RequestWaitForSeconds(0.5f);
                slot.SetText(FormatCashForUI(runningPrize));
                yield return YieldInstructionUtility.RequestWaitForSeconds(0.3f);
            }

            isSkipped = true;

            yield return YieldInstructionUtility.RequestWaitForSeconds(0.25f);

            slotTransform.localScale = originalScale;

            // 4️⃣ End bonus
            yield return EndRoutine();
            bonusMainCoroutine = null;
        }

        private IEnumerator AnimateBoosterVisualToWild(TextMeshPro source, Vector3 targetWorldPosition)
        {
            if (source == null)
                yield break;
            if (Zap == null)
                yield break;

            // Place clone at source world position and move to target
            Zap.SetActive(true);
            var zapTransform = Zap.transform;
            zapTransform.position = source.transform.position;
            zapTransform.SetAsLastSibling();

            const float moveDuration = 0.5f;
            zapTransform.DOMove(targetWorldPosition, moveDuration).SetEase(Ease.InOutCubic);

            yield return YieldInstructionUtility.RequestWaitForSeconds(moveDuration);

            // Play Zap effect at the target position
            zapTransform.position = targetWorldPosition;
            zapTransform.localScale = Vector3.one * 0.6f;
            zapTransform.DOScale(Vector3.one, 0.18f).SetEase(Ease.OutBack);

            yield return YieldInstructionUtility.RequestWaitForSeconds(0.25f);

            Zap.SetActive(false);
        }

        protected override IEnumerator EndRoutine()
        {
            InvokeOnTransitionOutStartEvent();
            yield return m_EndPopup.ShowEndPopup(MoneyFormatter.formatWithoutSpace(prize));
            InvokeOnBonusEndedEvent();
            yield return new WaitForSeconds(5);

            logger.PLAYER_DEBUG(GameLogCategory.GAME_FEATURE, "Start OUT Transition");
            yield return TransitionOutRoutineInternal();

            InvokeOnTransitionOutEndEvent();

            bonusParentScene.SetActive(false);
            yield return m_EndPopup.HidePopup();
            isPlaying = false;
        }

        private void SetupBaseBoosterWildValues()
        {
            if (config == null)
                return;

            // Rebuild mappings:
            boosterCashMap.Clear();
            boosterMultiplierMap.Clear();
            boosterCashValueToTextRef.Clear();
            boosterMultiplierValueToTextRef.Clear();

            int cashIndex = 0;
            int multiplierIndex = 0;
            int wager = gameController != null ? gameController.CurrentWager : 1;

            // Iterate through configured tiers in order and populate the corresponding UI lists and dictionaries.
            for (int i = 0; i < config.Tiers.Count; i++)
            {
                var tier = config.Tiers[i];
                if (tier == null)
                    continue;

                if (tier.type == BoosterWildConfigData.BoosterType.CashBoost)
                {
                    // Determine associated TextMeshPro ref if available (may be null)
                    TextMeshPro textRef = cashIndex < boosterWildCashboostTextRef.Count
                        ? boosterWildCashboostTextRef[cashIndex]
                        : null;

                    // Store base value + textRef together
                    boosterCashMap[i] = (tier.value, textRef);
                    if (textRef != null)
                        boosterCashValueToTextRef[tier.value] = textRef;

                    // Update displayed value if we have a ref
                    if (textRef != null)
                        textRef.text = PulltabsUtility.FormatCash(tier.value * wager).Replace(" ", "\n");

                    cashIndex++;
                }
                else if (tier.type == BoosterWildConfigData.BoosterType.Multiplier)
                {
                    TextMeshPro textRef = multiplierIndex < boosterWildMultiplierTextRef.Count
                        ? boosterWildMultiplierTextRef[multiplierIndex]
                        : null;

                    boosterMultiplierMap[i] = (tier.value, textRef);
                    if (textRef != null)
                        boosterMultiplierValueToTextRef[tier.value] = textRef;

                    if (textRef != null)
                        textRef.text = $"x{tier.value}";

                    multiplierIndex++;
                }
            }
        }

        /// <summary>
        /// Setup jackpot values with tier mapping:
        /// - Multiple Mini jackpots
        /// - Multiple Minor jackpots
        /// - Multiple Major jackpots
        /// </summary>
        private void SetupJackpotValues()
        {
            PaytableValues paytable = GameController.Instance.ServerData.GetCurrentPaytable();
            if (paytable == null)
            {
                if (Debug.isDebugBuild)
                    Debug.LogWarning("SetupJackpotValues: Paytable is null");
                return;
            }

            int mini = paytable.GetPaytableElement(SymbolType.p11, true).prize;
            int minor = paytable.GetPaytableElement(SymbolType.p12, true).prize;
            int major = paytable.GetPaytableElement(SymbolType.p13, true).prize;

            // Rebuild mappings:
            jackpotMap.Clear();
            jackpotValueToTextRefList.Clear();

            // Setup Mini Jackpots (iterate without count limit)
            for (int i = 0; i < jackpotMiniTextRef.Count; i++)
            {
                TextMeshPro textRef = jackpotMiniTextRef[i];
                if (textRef == null)
                    continue;

                int jackpotValue = mini + (i * 1000); // Offset each mini jackpot slightly
                jackpotMap[jackpotValue] = (JackpotTierType.Mini, textRef);
                
                if (!jackpotValueToTextRefList.ContainsKey(jackpotValue))
                    jackpotValueToTextRefList[jackpotValue] = new List<TextMeshPro>();
                jackpotValueToTextRefList[jackpotValue].Add(textRef);
                
                //textRef.text = FormatCashForUI(jackpotValue);
            }

            // Setup Minor Jackpots (iterate without count limit)
            for (int i = 0; i < jackpotMinorTextRef.Count; i++)
            {
                TextMeshPro textRef = jackpotMinorTextRef[i];
                if (textRef == null)
                    continue;

                int jackpotValue = minor + (i * 5000); // Offset each minor jackpot
                jackpotMap[jackpotValue] = (JackpotTierType.Minor, textRef);
                
                if (!jackpotValueToTextRefList.ContainsKey(jackpotValue))
                    jackpotValueToTextRefList[jackpotValue] = new List<TextMeshPro>();
                jackpotValueToTextRefList[jackpotValue].Add(textRef);
                
                //textRef.text = FormatCashForUI(jackpotValue);
            }

            // Setup Major Jackpot (iterate without count limit)
            for (int i = 0; i < jackpotMajorTextRef.Count; i++)
            {
                TextMeshPro textRef = jackpotMajorTextRef[i];
                if (textRef == null)
                    continue;

                int jackpotValue = major;
                jackpotMap[jackpotValue] = (JackpotTierType.Major, textRef);
                
                if (!jackpotValueToTextRefList.ContainsKey(jackpotValue))
                    jackpotValueToTextRefList[jackpotValue] = new List<TextMeshPro>();
                jackpotValueToTextRefList[jackpotValue].Add(textRef);
                
                //textRef.text = FormatCashForUI(jackpotValue);
            }
        }
    }
}

