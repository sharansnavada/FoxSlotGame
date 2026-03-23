using _Core._Scripts.Utility;
using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace FH
{
    public class FH_FreeSpinGrid : FH_Grid
    {
        private const int FRONT_LAYER_ORDER = 50;
        private const int DEAFULT_LAYER_ORDER = 5;
        private const float REVEAL_STEP_WAIT = 0f;
       
        protected override IEnumerator RevealIn_Routine()
        {
            InvokeRevealSymbolsInStartedEvent();

            int revealSteps = defaultRevealSlotSteps.Length;

            for (int revealStep = 0; revealStep < revealSteps; revealStep++)
            {
                int[] currentStep = defaultRevealSlotSteps[revealStep];
                CT_Reels[revealStep].SetLoopStatus(false);

                for (int i = 0; i < currentStep.Length; i++)
                {
                    int slotIndex = currentStep[i];
                    FH_GridSlot slot = slots[slotIndex] as FH_GridSlot;
                    slot.GetSlotSymbol<FH_GridSlotSymbolBase>().revealInAnimationBehaviour = GetSlotAnimationInBehaviour();

                    slot.Appear();
                    slot.SetSortingOrder(DEAFULT_LAYER_ORDER);
                }

                if(revealStep ==0)
                  m_reelStopCustomAudioClipSFX[revealStep]?.Play();
                OnRevealInStep(revealStep, currentStep);

                if (WaitForRevealStep(revealStep, defaultRevealSlotSteps))
                    yield return WaitForSecondsCustom.Get(REVEAL_STEP_WAIT);
            }

            yield return waitSymbolsAppearing;
            foreach(var slot in slots)
            {
                if(slot.Symbol == SymbolType.wild)
                {
                    (slot as FH_GridSlot).GetSlotSymbol<FH_GridSlotSymbol>().SetSpriteMask(false);
                    slot.SetSortingOrder(FRONT_LAYER_ORDER + 1);
                }
            }

            InvokeRevealSymbolsInEndedEvent();
        }

        protected override void PlayReveal()
        {
            PlayRevealAbstarct();
        }

        protected override IEnumerator RevealOut_Routine()
        {
            InvokeRevealSymbolsOutStartedEvent();

            int revealSteps = defaultRevealSlotSteps.Length;

            foreach(var slot in slots)
            {
                (slot as FH_GridSlot).GetSlotSymbol<FH_GridSlotSymbol>().SetSpriteMask(true);
            }

            for (int revealStep = 0; revealStep < revealSteps; revealStep++)
            {
                int[] currentStep = defaultRevealSlotSteps[revealStep];

                for (int i = 0; i < currentStep.Length; i++)
                {
                    int slotIndex = currentStep[i];
                    FH_GridSlot slot = slots[slotIndex] as FH_GridSlot;
                    slot.GetSlotSymbol<FH_GridSlotSymbolBase>().revealOutAnimationBehaviour = revealOutAnimationBehaviour;
                    slot.Hide();
                    slot.ShowPrize(0);
                    slot.SetSortingOrder(DEAFULT_LAYER_ORDER);
                }
                CT_Reels[revealStep].SetLoopStatus(true);
                CT_Reels[revealStep]?.StartSpining(spinSpeed, startDelay);

                OnRevealOutStep(revealStep, currentStep);
            }

            yield return waitSymbolsHiding;

            yield return WaitForSecondsCustom.Get(AbstractGameController.GetFloatSetting("Grid", "RevealOutEndDelay"));

            InvokeRevealSymbolsOutEndedEvent();
        }
        
        protected override void SetSymbolValues()
        {
            return;
        }

        protected override IEnumerator Reveal_Routine()
        {
            yield return BeforeRevealOutRoutine?.Invoke();
            m_AudioPool = SoundManager.Instance.PlayTimeline(m_reelSpinSFX);
            yield return RevealOut_Routine();

            if (currentData != null)
            {
                SetSymbols(currentData.symbols);
                yield return WaitForSecondsCustom.Get(0.65f);
                yield return BeforeRevealInRoutine?.Invoke();
                yield return RevealIn_Routine();
                SoundManager.Instance.StopSource(m_AudioPool);
                yield return AfterRevealInRoutine?.Invoke();
                yield return WaitForSecondsCustom.Get(AbstractGameController.GetFloatSetting("Grid", "RevealEndDelay"));
                EndReveal();
            }
        }

        public override void SetSymbols(SymbolType[] symbols)
        {
            for (int i = 0; i < Slots.Count; i++)
            {
                if (i > symbols.Length - 1) break;
                FH_GridSlotBase slot = Slots[i] as FH_GridSlotBase;
                //if(HnRController.StickyCoins.Contains(slot))
                //    continue;
                slot.SetSymbol(symbols[i]);
            }
        }

        public void SetHnRToLastPlay(SymbolType[] symbols,int[] values, Action onEndReveal)
        {
            if (revealRoutine != null)
            {
                StopCoroutine(revealRoutine);
                EndReveal();
            }
            SoundManager.Instance.StopSource(m_AudioPool);
            for (int stepsIndex = 0; stepsIndex < defaultRevealSlotSteps.Length; stepsIndex++)
            {
                int[] steps = defaultRevealSlotSteps[stepsIndex];

                for (int k = 0; k < steps.Length; k++)
                {
                    int index = steps[k];
                    int value = values[index];
                    SymbolType symb = symbols[index];
                    slotsList[index].SetSymbol(symb);
                    
                    //if (HnRController.JackpotSymbols.Contains(symb))
                    //    value = 0;

                    (slotsList[index] as FH_GridSlot).HighlightSlot(value);
                    slotsList[index].GetSlotSymbol<FH_GridSlotSymbol>().SetSpriteMask(true);
                    slotsList[index].AppearRaw();
                }
            }
        }

        public void StopReel()
        {
            foreach (var reel in CT_Reels)
            {
                reel.SetLoopStatus(false);
            }
            for (var i = 0; i < slots.Count; i++)
            {
                slots[i].SetSymbol(startingSymbols[i]);
                (slots[i] as FH_GridSlot).ShowPrize(0);
            }
        }
    }
}
