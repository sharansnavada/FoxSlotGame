using _Core._Scripts.Utility;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using JazzDev.Pool;
using System.Linq;
using Spine.Unity;

namespace FH
{
    public class FH_GridBase<GRIDSLOT> : AbstractGrid
    where GRIDSLOT : FH_GridSlotBase
    {
        [field: SerializeField] public List<GRIDSLOT> slotsList { get; protected set; } = new();
        [SerializeField] protected FH_RevealInSlotAnimationBehaviour revealInAnimationBehaviour;
        [SerializeField] protected FH_RevealOutSlotAnimationBehaviour revealOutAnimationBehaviour;

        [Header("Blur Reel Settings")]
        [SerializeField] protected FH_Reel[] CT_Reels;
        [SerializeField] protected float startDelay = 0.2f;       //8
        [SerializeField] protected float spinSpeed;       //8
        [SerializeField] protected float reelDelay;       //0.08

        [SerializeField] private List<SymbolType> expectationSymbols;
        [SerializeField] private List<SymbolType> removedSymbolsForScatterExpectations;
        public override List<SymbolType> ExpectationSymbols => expectationSymbols;
        public override List<SymbolType> RemovedSymbolsForScatterExpectations => removedSymbolsForScatterExpectations;

        protected WaitWhile waitSymbolsAppearing;
        protected WaitWhile waitSymbolsTriggering;
        protected WaitWhile waitSymbolsHiding;
        protected WaitWhile waitSymbolsExpecting;

        public Func<IEnumerator> BeforeRevealInRoutine;
        public Func<IEnumerator> AfterRevealInRoutine;
        public Func<IEnumerator> BeforeRevealOutRoutine;

        public event Action<int> OnColumnRevealInEnded;
        public event Action<int> OnColumnRevealInBegin;
        public event Action<int> OnRevealAppearStepStarted;

        [Header("SFX")]
        [HideInInspector] public AudioPoolObject m_AudioPool;
        [SerializeField] public CustomAudioClip m_reelSpinSFX;
        [SerializeField] protected List<CustomAudioClip> m_reelStopCustomAudioClipSFX;

        [Header("Base Game Excitment")]
        [SerializeField] protected SkeletonAnimation baseGameHNRExcitement_Spine;
        [SerializeField] protected AnimationReferenceAsset baseGameHNRExcitement_AnimRef;
        [SerializeField] protected CustomAudioClip baseGameHNRExcitement_SFX;
        [SerializeField] protected SkeletonAnimation baseGameHNRExcitement_Spine2;
        [SerializeField] protected AnimationReferenceAsset baseGameHNRExcitement_AnimRef2;
        [SerializeField] protected CustomAudioClip baseGameHNRExcitement_SFX2;
        [SerializeField] protected SkeletonAnimation baseGameHNRExcitement_Spine3;
        [SerializeField] protected AnimationReferenceAsset baseGameHNRExcitement_AnimRef3;
        [SerializeField] protected CustomAudioClip baseGameHNRExcitement_SFX3;


        protected virtual int[][] defaultRevealSlotSteps { get; } = new int[][]
        {
            new int[]{0,5,10},
            new int[]{1,6,11},
            new int[]{2,7,12},
            new int[]{3,8,13},
            new int[]{4,9,14}
        };


        protected virtual void Start()
        {
            waitSymbolsAppearing = new WaitWhile(() =>
            {
                for (int i = 0; i < slots.Count; i++)
                    if (slots[i].isAppearing) return true;
                return false;
            });
            waitSymbolsTriggering = new WaitWhile(() =>
            {
                for (int i = 0; i < slots.Count; i++)
                    if (slots[i].isTriggering) return true;
                return false;
            });
            waitSymbolsHiding = new WaitWhile(() =>
            {
                for (int i = 0; i < slots.Count; i++)
                    if (slots[i].isHiding) return true;
                return false;
            });
            waitSymbolsExpecting = new WaitWhile(() =>
            {
                for (int i = 0; i < slots.Count; i++)
                    if (slots[i].isExpecting) return true;
                return false;
            });

            this.GetGridSlot<GRIDSLOT>(0, 0).OnSymbolAppearEndsEvent += onSymbolColumnRevealInEnded;
            this.GetGridSlot<GRIDSLOT>(1, 0).OnSymbolAppearEndsEvent += onSymbolColumnRevealInEnded;
            this.GetGridSlot<GRIDSLOT>(2, 0).OnSymbolAppearEndsEvent += onSymbolColumnRevealInEnded;
            this.GetGridSlot<GRIDSLOT>(3, 0).OnSymbolAppearEndsEvent += onSymbolColumnRevealInEnded;
            this.GetGridSlot<GRIDSLOT>(4, 0).OnSymbolAppearEndsEvent += onSymbolColumnRevealInEnded;

            this.GetGridSlot<GRIDSLOT>(0, 0).OnSymbolAppearBeginsEvent += onSymbolColumnRevealInBegin;
            this.GetGridSlot<GRIDSLOT>(1, 0).OnSymbolAppearBeginsEvent += onSymbolColumnRevealInBegin;
            this.GetGridSlot<GRIDSLOT>(2, 0).OnSymbolAppearBeginsEvent += onSymbolColumnRevealInBegin;
            this.GetGridSlot<GRIDSLOT>(3, 0).OnSymbolAppearBeginsEvent += onSymbolColumnRevealInBegin;
            this.GetGridSlot<GRIDSLOT>(4, 0).OnSymbolAppearBeginsEvent += onSymbolColumnRevealInBegin;

            void onSymbolColumnRevealInEnded(AbstractGridSlot slot)
            {
                OnColumnRevealInEnded?.Invoke(slot.GetCoords().x);
            }
            void onSymbolColumnRevealInBegin(AbstractGridSlot slot)
            {
                OnColumnRevealInBegin?.Invoke(slot.GetCoords().x);
            }
            FHGameController.OnServerTicketFail += StopReel;
        }

        private void OnDestroy()
        {
            FHGameController.OnServerTicketFail -= StopReel;
        }

        private void StopReel()
        {
            for (int i = 0; i < CT_Reels.Length; i++)
            {
                CT_Reels[i].SetLoopStatus(false);
            }
        }

        protected override void PlayReveal()
        {
            if ((AbstractGameController.Instance as FHGameController).SelectedInputMode == InputMode.Server)
            {
                StartCoroutine(RevealEndRoutineForServer());
            }
            else
            {
                base.PlayReveal();
            }
        }

        protected void PlayRevealAbstarct()
        {
            base.PlayReveal();
        }

        protected IEnumerator RevealEndRoutineForServer()
        {
            SetSymbols(currentData.symbols);
            yield return BeforeRevealInRoutine?.Invoke();
            yield return RevealIn_Routine();
            SoundManager.Instance.StopSource(m_AudioPool);
            yield return AfterRevealInRoutine?.Invoke();
            yield return WaitForSecondsCustom.Get(AbstractGameController.GetFloatSetting("Grid", "RevealEndDelay"));
            //EndReveal();
        }

        protected override void AssembleSlots()
        {
            for (int i = 0; i < slotsList.Count; i++) //Assigning slots ids
            {
                var slot = slotsList[i];
                slot.SetCoords(GridExtensions.OneToBiDimensionalIterator(bounds, i));
                slots.Add(slot);
            }
        }
        protected override void EndReveal()
        {
            base.EndReveal();
            InvokeRevealFinishedEvent();
        }
        public void RevealRoutine()
        {
            StartCoroutine(Reveal_Routine());
        }
        protected override IEnumerator Reveal_Routine()
        {
            yield return BeforeRevealOutRoutine?.Invoke();
            m_AudioPool = SoundManager.Instance.PlayTimeline(m_reelSpinSFX);
            yield return RevealOut_Routine();
           if ((AbstractGameController.Instance as FHGameController).SelectedInputMode != InputMode.Server)
            {
                if(currentData!=null)
                {
                    SetSymbols(currentData.symbols);

                    yield return BeforeRevealInRoutine?.Invoke();
                    yield return RevealIn_Routine();
                    SoundManager.Instance.StopSource(m_AudioPool);
                    yield return AfterRevealInRoutine?.Invoke();
                    yield return WaitForSecondsCustom.Get(AbstractGameController.GetFloatSetting("Grid", "RevealEndDelay"));
                    EndReveal();
                }

            }
        }

        public override void SetSymbols(SymbolType[] symbols)
        {
            for (int i = 0; i < Slots.Count; i++)
            {
                if (i > symbols.Length - 1) break;
                FH_GridSlotBase slot = Slots[i] as FH_GridSlotBase;
                slot.SetSymbol(symbols[i]);
            }
        }

        protected virtual IEnumerator RevealIn_Routine()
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
            }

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
                    GRIDSLOT slot = slots[slotIndex] as GRIDSLOT;
                    slot.GetSlotSymbol<FH_GridSlotSymbolBase>().revealInAnimationBehaviour = GetSlotAnimationInBehaviour();
                    slot.Appear();
                }

                OnRevealInStep(revealStep, currentStep);
                m_reelStopCustomAudioClipSFX[revealStep]?.Play();
                yield return WaitForSecondsCustom.Get(GetRevealInColumnInterval());
                for (int i = 0; i < currentStep.Length; i++)
                {
                    int slotIndex = currentStep[i];
                    GRIDSLOT slot = slots[slotIndex] as GRIDSLOT;
                    slot.GetSlotSymbol<FH_GridSlotSymbol>().SetSpriteMask(false);
                }
            }

            yield return waitSymbolsAppearing;

            InvokeRevealSymbolsInEndedEvent();
        }

        protected virtual float GetRevealInColumnInterval()
        {
            return AbstractGameController.GetFloatSetting("Grid", "RevealInColumnInterval");
        }

        protected virtual bool WaitForRevealStep(int currentStep, int[][] revealSteps)
        {
            return currentStep != revealSteps.Length - 1;
        }

        protected virtual IEnumerator RevealOut_Routine()
        {
            InvokeRevealSymbolsOutStartedEvent();

            int revealSteps = defaultRevealSlotSteps.Length;

            for (int revealStep = 0; revealStep < revealSteps; revealStep++)
            {
                int[] currentStep = defaultRevealSlotSteps[revealStep];

                for (int i = 0; i < currentStep.Length; i++)
                {
                    int slotIndex = currentStep[i];
                    GRIDSLOT slot = slots[slotIndex] as GRIDSLOT;
                    slot.GetSlotSymbol<FH_GridSlotSymbolBase>().revealOutAnimationBehaviour = revealOutAnimationBehaviour;
                    slot.Hide();
                }
                CT_Reels[revealStep].SetLoopStatus(true);
                CT_Reels[revealStep]?.StartSpining(spinSpeed, startDelay);

                OnRevealOutStep(revealStep, currentStep);
            }

            yield return waitSymbolsHiding;

            yield return WaitForSecondsCustom.Get(AbstractGameController.GetFloatSetting("Grid", "RevealOutEndDelay"));

            InvokeRevealSymbolsOutEndedEvent();
        }
        protected void InvokeOnStepRevealStarted(int step)
        {
            OnRevealAppearStepStarted?.Invoke(step);
        }

        protected virtual void OnRevealInStep(int stepsIndex, int[] steps) { }
        protected virtual void OnRevealOutStep(int stepsIndex, int[] steps) { }

        protected virtual SlotSymbolAnimationBehaviour GetSlotAnimationInBehaviour()
        {
            return revealInAnimationBehaviour;
        }
    }
}
