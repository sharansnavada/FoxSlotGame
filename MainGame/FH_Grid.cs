#define SKIP_ANTICIPATION
using System;
using System.Collections;
using System.Collections.Generic;
using _Core._Scripts.Utility;
using UnityEngine;

namespace FH
{
    public class FH_Grid : FH_GridBase<FH_GridSlotBase>
    {
        public event Action<List<int>> OnExpectationStartEvent;
        public event Action<bool> OnExpectationEndEvent;

        public event Action<int> OnColumnExpectationStartEvent;
        public event Action<int> OnColumnExpectationEndEvent;

        public event Action<float> OnAnticipationStartEvent;
        public event Action OnAnticipationEndEvent;

        [SerializeField] private FH_ExpectationAnimationBehaviour expectationAnimationBehaviour;
        [SerializeField] private AnimationCurve collectorCoinRevealOutAnimationCurve;
        [SerializeField] private float gridResetDelay;

        public List<SymbolType> startingSymbols = new List<SymbolType>();
        public bool bypassAnticipation = false;
        public bool bypassExpectation = false;

        private float baseGameRevealInAnimationBounceTime;
        private AnimationCurve baseGameRevealOutAnimationCurve;
        private bool IsExpecting;       //Expectation
        private Coroutine gridResetRoutine;

        int revealedSoaringWildsSlots = 0;

        protected override void Start()
        {
            base.Start();
            OnRevealSymbolsOutStartedEvent += PlayRevealOutSfx;
            OnRevealSymbolsInStartedEvent += SetSymbolValues;
            ResetGridSymbols();

            baseGameRevealInAnimationBounceTime = revealInAnimationBehaviour.OverShootDuration;
            baseGameRevealOutAnimationCurve = revealOutAnimationBehaviour.Curve;
        }

        private void OnEnable()
        {
            FHGameController.OnServerTicketFail += SetInitSymbol;
        }

        private void OnDisable()
        {
            FHGameController.OnServerTicketFail -= SetInitSymbol;
        }

        private void SetInitSymbol()
        {
            if (gridResetRoutine != null)
                StopCoroutine(gridResetRoutine);
            gridResetRoutine = StartCoroutine(GridResetRoutine());

            IEnumerator GridResetRoutine()
            {
                yield return new WaitForSeconds(gridResetDelay);
                for (var i = 0; i < slots.Count; i++)
                {
                    slots[i].SetSymbol(startingSymbols[i]);
                    (slots[i] as FH_GridSlot).ResetAnimation();
                    slots[i].SlotSymbol.transform.localPosition = Vector3.zero;
                    (slots[i] as FH_GridSlot).ShowPrize(0);
                }
                yield return new WaitForSeconds(gridResetDelay);

                MainButtonBar.instance.ToggleButtons(true);
                yield break;
            }
        }
        protected virtual void SetSymbolValues()
        {
            if (currentData.hasSymbolValues)
            {
                for (int i = 0; i < slotsList.Count; i++)
                {
                    (slotsList[i] as FH_GridSlot).HighlightSlot(currentData.symbolValues[i]);
                }
            }
            else
            {
                for (int i = 0; i < slotsList.Count; i++)
                {
                    (slotsList[i] as FH_GridSlot).ShowPrize(0);
                }
            }
        }
        public void SetFocusedReset()
        {
            for (int i = 0; i < slotsList.Count; i++)
            {
                (slotsList[i] as FH_GridSlot).SetFocused(true, false);
            }
        }
        public void ResetSortingOrder()
        {
            AssembleSlots();
        }
        protected override void AssembleSlots()
        {
            slots.Clear();
            base.AssembleSlots();
        }
        /// <summary>
        /// Enable or disable the bounce for base and HnR respectively
        /// </summary>
        /// <param name="enableBaseGameCurve"></param>
        public virtual void ChangeRevealCurves(bool enableBaseGameCurve)
        {
            if (enableBaseGameCurve)
            {
                revealInAnimationBehaviour.OverShootDuration = baseGameRevealInAnimationBounceTime;
                revealOutAnimationBehaviour.Curve = baseGameRevealOutAnimationCurve;
            }
            else
            {
                revealInAnimationBehaviour.OverShootDuration = 0f;
                revealOutAnimationBehaviour.Curve = collectorCoinRevealOutAnimationCurve;
            }
        }

        protected override IEnumerator RevealIn_Routine()
        {
            Debug.Log("RevealIn_Routine");
            var currentData = this.GetCurrentData<FH_GridData>();
            bool hasAnticipation = currentData.hasAnticipation;
            bool hasExpectation = currentData.hasExpectation;

#if UNITY_EDITOR
            hasAnticipation = hasAnticipation && bypassAnticipation == false;
            hasExpectation = hasExpectation && bypassExpectation == false;
#endif

#if SKIP_ANTICIPATION
            hasAnticipation = false;
#endif
            for (int i = 0; i < slots.Count; i++)
            {
                FH_GridSlotSymbol slotSymbol = slots[i].GetSlotSymbol<FH_GridSlotSymbol>();
                slotSymbol.expectationAnimationBehaviour = expectationAnimationBehaviour;
                slotSymbol.revealInAnimationBehaviour = revealInAnimationBehaviour;
                slotSymbol.revealOutAnimationBehaviour = revealOutAnimationBehaviour;
            }

            if (hasExpectation && !hasAnticipation)
                yield return RevealInExpectation_Routine();
            else if (hasAnticipation)
                yield return RevealInAnticipation_Routine();

            if ((AbstractGameController.Instance as FHGameController).SelectedInputMode != InputMode.Server)
                yield return base.RevealIn_Routine();
        }

        private IEnumerator RevealInExpectation_Routine()
        {
            IsExpecting = false;
            revealedSoaringWildsSlots = 0;
            int revealSteps = defaultRevealSlotSteps.Length;
            List<int> expectationValidColumns = GetExpectationColumnIndexes();
            List<ExpectationData> activeExpectations = new List<ExpectationData>();

            InvokeRevealSymbolsInStartedEvent();

            for (int revealStep = 0; revealStep < revealSteps; revealStep++)
            {
                int[] currentStep = defaultRevealSlotSteps[revealStep];
                CT_Reels[revealStep].SetLoopStatus(false);
                slotsToStopExpectation.Clear();

                if (expectationValidColumns[0] == revealStep)
                {
                    OnExpectationStartEvent(expectationValidColumns);
                    StartCoroutine(UpdateExpectationStatus(revealStep, activeExpectations));
                    IsExpecting = true;
                    float firstExpectationEndDelay = AbstractGameController.GetFloatSetting("Grid", "FirstExpectationEndDelay");
                    yield return WaitForSecondsCustom.Get(firstExpectationEndDelay);
                }
                else if (revealStep > expectationValidColumns[0])
                {
                    StartCoroutine(UpdateExpectationStatus(revealStep, activeExpectations));
                }

                for (int i = 0; i < currentStep.Length; i++)
                {
                    int slotIndex = currentStep[i];
                    FH_GridSlotBase slot = slots[slotIndex] as FH_GridSlotBase;
                    revealedSoaringWildsSlots += slot.Symbol == SymbolType.bonus3 ? 1 : 0;
                }

                if (IsExpecting)
                {
                    StartCoroutine(ColumnExpectation_Routine(revealStep, currentStep, expectationValidColumns,
                        activeExpectations));

                    if (currentData.IsBonus)
                    {
                        float expectationRevealInterval = AbstractGameController.GetFloatSetting("Grid", "ExpectationColumnInterval");
                        yield return WaitForSecondsCustom.Get(expectationRevealInterval); // interval between expectation columns
                    }
                }
                else
                {
                    for (int i = 0; i < currentStep.Length; i++)
                    {
                        int slotIndex = currentStep[i];
                        FH_GridSlotBase slot = slots[slotIndex] as FH_GridSlotBase;
                        slot.Appear();
                    }

                    OnRevealInStep(revealStep, currentStep);

                    //if (expectationValidColumns[0] != revealStep + 1)
                    //    yield return WaitForSecondsCustom.Get(AbstractGameController.GetFloatSetting("Grid", "RevealInColumnInterval"));
                }
            }
            yield return waitSymbolsAppearing;

            OnExpectationEndEvent?.Invoke(currentData.IsBonus);

            yield return WaitForSecondsCustom.Get(
                AbstractGameController.GetFloatSetting("Grid", "ExpectationRevealEndDelay"));

            for (int i = 0; i < slotsList.Count; i++)
                (slotsList[i] as FH_GridSlot).StopExpect();

            IsExpecting = false;
            GameLayout.Instance.cabinetLightController.Play("BaseGame_Idle");

            InvokeRevealSymbolsInEndedEvent();
        }

        private IEnumerator ColumnExpectation_Routine(int columnStepIndex, int[] columnSteps,
            List<int> expectationValidColumns, List<ExpectationData> activeExpectations)
        {
            OnColumnExpectationStartEvent?.Invoke(columnStepIndex);

            float expectationDuration = AbstractGameController.GetFloatSetting("Grid", "ExpectationDuration");
            float expectationSymbolRevealInDelay =
                AbstractGameController.GetFloatSetting("Grid", "ExpectationSymbolRevealInDelay");

            yield return WaitForSecondsCustom.Get(expectationSymbolRevealInDelay);

            for (int i = 0; i < columnSteps.Length; i++)
            {
                int slotIndex = columnSteps[i];
                FH_GridSlotBase slot = slots[slotIndex] as FH_GridSlotBase;
                slot.AppearRaw();
                slot.SetFocused(false, false);
                OnRevealInStep(i, columnSteps);
            }

            //Updating Soaring wilds expectation symbols
            for (int i = 0; i < activeExpectations.Count; i++)
            {
                ExpectationData activeExpec = activeExpectations[i];

                var activeExpectationSymbol = activeExpec.symbol;

                foreach (FH_GridSlot slot in this.GetColumnSlots<FH_GridSlot>(columnStepIndex))
                {
                    if (slot.isExpecting == false && slot.Symbol == activeExpectationSymbol)
                        slot.Expect();
                }
            }

            foreach (FH_GridSlot slot in slotsToStopExpectation)
            {
                slot.StopExpect();
                slot.SetFocused(false);
            }

            yield return WaitForSecondsCustom.Get(expectationDuration - expectationSymbolRevealInDelay);

            //Updating Soaring wilds expectation symbols
            for (int i = 0; i < activeExpectations.Count; i++)
            {
                ExpectationData activeExpec = activeExpectations[i];

                var activeExpectationSymbol = activeExpec.symbol;

                foreach (FH_GridSlot slot in this.GetColumnSlots<FH_GridSlot>(columnStepIndex))
                {
                    if (slot.Symbol == SymbolType.bonus3)
                        slot.StopSoaringWildExpectationScale();
                }
            }

            OnColumnExpectationEndEvent?.Invoke(columnStepIndex);
        }

        internal void OnTicketArrival(AbstractGridData data)
        {
            this.currentData = data;
            SetSymbols(currentData.symbols);
            SetFocusedReset();
            IEnumerator routine()
            {
                if (currentData != null)
                {
                    if (currentData.IsBonus && currentData.bonusIndex == 1)
                    {
                        baseGameHNRExcitement_Spine.AnimationState.SetAnimation(0, baseGameHNRExcitement_AnimRef, false);
                        baseGameHNRExcitement_SFX?.Play();
                        yield return new WaitForSeconds(3.0f);
                        baseGameHNRExcitement_Spine.AnimationState.SetEmptyAnimations(0);
                    }
                    else if (currentData.IsBonus && currentData.bonusIndex == 2)
                    {
                        baseGameHNRExcitement_Spine3?.AnimationState.SetAnimation(0, baseGameHNRExcitement_AnimRef3, false);
                        baseGameHNRExcitement_SFX3?.Play();
                        yield return new WaitForSeconds(3.0f);
                        baseGameHNRExcitement_Spine3?.AnimationState.SetEmptyAnimations(0);
                    }
                    else if (currentData.IsBonus && currentData.bonusIndex == 3)
                    {
                        baseGameHNRExcitement_Spine2?.AnimationState.SetAnimation(0, baseGameHNRExcitement_AnimRef2, false);
                        baseGameHNRExcitement_SFX2?.Play();
                        yield return new WaitForSeconds(3.0f);
                        baseGameHNRExcitement_Spine2?.AnimationState.SetEmptyAnimations(0);
                    }

                    //SetSymbols(currentData.symbols);

                    // yield return BeforeRevealInRoutine?.Invoke();
                    //StartCoroutine(RevealIn_Routine());
                    //yield return AfterRevealInRoutine?.Invoke();
                    //StartCoroutine(AfterRevealInRoutine?.Invoke());

                    //yield return WaitForSecondsCustom.Get(0.1f);
                    //foreach (var reel in fg2_Reels)
                    //{
                    //    reel.SetLoopStatus(false);
                    //}
                    yield return WaitForSecondsCustom.Get(0.1f);

                    for (int i = 0; i < slots.Count; i++)
                    {
                        FH_GridSlotBase slot = slots[i] as FH_GridSlotBase;
                        FH_GridSlotSymbol slotSymbol = slots[i].GetSlotSymbol<FH_GridSlotSymbol>();

                        slotSymbol.revealInAnimationBehaviour = revealInAnimationBehaviour;

                        //slotSymbol.transform.localPosition = Vector3.zero;
                        //  slotSymbol.Appear(true);
                    }

                    for (int stepsIndex = 0; stepsIndex < defaultRevealSlotSteps.Length; stepsIndex++)
                    {
                        int[] steps = defaultRevealSlotSteps[stepsIndex];
                        CT_Reels[stepsIndex].SetLoopStatus(false);
                        yield return new WaitForSeconds(reelDelay);

                        for (int k = 0; k < steps.Length; k++)
                        {
                            int index = steps[k];
                            slotsList[index].Appear(true);
                            SetSymbolValues();
                        }
                        yield return WaitForSecondsCustom.Get(.1f);
                        m_reelStopCustomAudioClipSFX[stepsIndex]?.Play();
                        for (int i = 0; i < steps.Length; i++)
                        {
                            int slotIndex = steps[i];
                            FH_GridSlot slot = slots[slotIndex] as FH_GridSlot;
                            slot.GetSlotSymbol<FH_GridSlotSymbol>().SetSpriteMask(false);
                        }
                    }

                    //yield return WaitForSecondsCustom.Get(AbstractGameController.GetFloatSetting("Grid", "RevealEndDelay"));
                    yield return WaitForSecondsCustom.Get(1f);
                    EndReveal();
                }
            }
            StartCoroutine(routine());


        }

        private IEnumerator UpdateExpectationStatus(int columnStepIndex, List<ExpectationData> activeExpectations)
        {
            ExpectationData[] expects = GetColumnExpectations(currentData.expectationsData, columnStepIndex);

            if (expects is { Length: > 0 })
            {
                for (int i = 0; i < expects.Length; i++)
                {
                    ExpectationData expec = expects[i];
                    if (activeExpectations.Contains((expec))) continue;
                    activeExpectations.Add(expec);
                }
            }

            for (int i = 0; i < activeExpectations.Count; i++)
            {
                var activeExpec = activeExpectations[i];

                if (activeExpec.symbol == SymbolType.bonus2 && revealedSoaringWildsSlots >= 6)
                {
                    foreach (FH_GridSlot slot in this.GetGridSlots<FH_GridSlot>(activeExpec.slotIndexes[..^1]))
                    {
                        slotsToStopExpectation.Add(slot);
                    }

                    activeExpectations.Remove(activeExpec);
                }
            }

            yield return WaitForSecondsCustom.Get(AbstractGameController.GetFloatSetting("Grid", "UpdateExpectationStatusDelay"));

            for (int i = 0; i < activeExpectations.Count; i++)
            {
                foreach (FH_GridSlot slot in this.GetGridSlots<FH_GridSlot>(activeExpectations[i].slotIndexes[..^1]))
                {
                    if (slot.isExpecting) continue;
                    slot.Expect();
                    GameLayout.Instance.cabinetLightController.Play("Expectation");
                }
            }
            foreach (FH_GridSlotBase slot in slotsList)
            {
                if (slot.isExpecting == false)
                    slot.SetFocused(false);
            }
        }

        List<int> GetExpectationColumnIndexes()
        {
            List<int> columns = new List<int>();

            for (int i = 0; i < currentData.expectationsData.Length; i++)
            {
                int expectStartSymbolIndex = currentData.expectationsData[i].LastIndex;

                int startColumn = this.GetSlotColumnRow(expectStartSymbolIndex).column;

                for (int index = startColumn; index < 5; index++)
                {
                    if (columns.Contains(index)) continue;
                    columns.Add(index);
                }
            }
            columns.Sort();

            return columns;
        }

        private List<FH_GridSlot> slotsToStopExpectation = new List<FH_GridSlot>();
        private IEnumerator RevealInAnticipation_Routine()
        {
            yield return WaitForSecondsCustom.Get(AbstractGameController.GetFloatSetting("Grid", "AnticipationStartDelay"));
            float duration = AbstractGameController.GetFloatSetting("Grid", "AnticipationDuration");
            OnAnticipationStartEvent?.Invoke(duration);
            GameLayout.Instance.cabinetLightController.Play("Anticipation");
            yield return WaitForSecondsCustom.Get(duration);
            OnAnticipationEndEvent?.Invoke();
            yield return WaitForSecondsCustom.Get(AbstractGameController.GetFloatSetting("Grid", "AnticipationEndDelay"));
            GameLayout.Instance.cabinetLightController.Play("BaseGame_Idle");
            InvokeRevealSymbolsInStartedEvent();
            int revealSteps = defaultRevealSlotSteps.Length;

            for (int revealStep = 0; revealStep < revealSteps; revealStep++)
            {
                int[] currentStep = defaultRevealSlotSteps[revealStep];
                CT_Reels[revealStep].SetLoopStatus(false);
                yield return new WaitForSeconds(reelDelay);

                for (int i = 0; i < currentStep.Length; i++)
                {
                    int slotIndex = currentStep[i];
                    FH_GridSlot slot = slots[slotIndex] as FH_GridSlot;
                    slot.GetSlotSymbol<FH_GridSlotSymbolBase>().revealInAnimationBehaviour = revealInAnimationBehaviour;
                    slot.Appear();
                }

                OnRevealInStep(revealStep, currentStep);
                if (WaitForRevealStep(revealStep, defaultRevealSlotSteps)) yield return WaitForSecondsCustom.Get(AbstractGameController.GetFloatSetting("Grid", "RevealInColumnInterval"));
            }

            yield return waitSymbolsAppearing;

            if (currentData.totalPrize > 0 || currentData.hasCollectable)
                yield return WaitForSecondsCustom.Get(AbstractGameController.GetFloatSetting("Grid", "RevealInEndDelay"));

            InvokeRevealSymbolsInEndedEvent();
        }

        protected override void OnRevealInStep(int stepsIndex, int[] steps)
        {
            base.OnRevealInStep(stepsIndex, steps);
            SoundManager.Instance.PlaySingle("SFX_DE_reveal_in");
        }

        private void PlayRevealOutSfx() => SoundManager.Instance.PlaySingle("SFX_DE_reveal_out");

        public void ResetGridSymbols()
        {
            for (int i = 0; i < slots.Count; i++)
                slots[i].SetSymbol(startingSymbols[i]);
        }

        private FH_GridSlot lastIdleBreakerPlayedSymbol;

        public void PlayIdleBreaker()
        {
            FH_GridSlot randomSlot = slots.GetRandom() as FH_GridSlot;

            bool hasIdleBreakerAnimation = randomSlot.SymbolHasIdleAnimationBreaker();

            int maxIterations = 50;

            while ((hasIdleBreakerAnimation == false || lastIdleBreakerPlayedSymbol == randomSlot) && maxIterations > 0)
            {
                maxIterations--;
                randomSlot = slots.GetRandom() as FH_GridSlot;
                hasIdleBreakerAnimation = randomSlot.SymbolHasIdleAnimationBreaker();
            }

            lastIdleBreakerPlayedSymbol = randomSlot;

            randomSlot.PlayIdleBreaker();
        }
        public void PlayIdleBreakerForAll()
        {
            foreach (FH_GridSlot slot in slots)
            {
                slot.PlayIdleBreaker();
            }
        }
        public override void SetRevealToEndState(SymbolType[] symbols, Action onEndReveal)
        {
            base.SetRevealToEndState(symbols, onEndReveal);

            for (int stepsIndex = 0; stepsIndex < defaultRevealSlotSteps.Length; stepsIndex++)
            {
                int[] steps = defaultRevealSlotSteps[stepsIndex];

                for (int k = 0; k < steps.Length; k++)
                {
                    int index = steps[k];
                    SymbolType symb = symbols[index];
                    slotsList[index].SetSymbol(symb);
                    slotsList[index].AppearRaw();
                }
            }
        }
    }
}
