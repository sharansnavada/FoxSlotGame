using _Core._Scripts.Utility;
using com.pilotgames.common.log;
using FH;
using JazzDev.Easing;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;

namespace FH
{
    [RequireComponent(typeof(PlayableDirector),typeof(LineRenderer))]
    public abstract class FHWinlineModuleBase<GRIDSLOT, GRIDSLOTSYMBOL> : AbstractWinlineModule<FHWinlineModuleBase<GRIDSLOT, GRIDSLOTSYMBOL>, GRIDSLOT, FH_WinlineControllerData>
        where GRIDSLOT : FH_GridSlotBase
        where GRIDSLOTSYMBOL : FH_GridSlotSymbolBase
    {
        protected static readonly ILog logger = LoggerFactory.getLogger(typeof(FHWinlineModuleBase<GRIDSLOT, GRIDSLOTSYMBOL>));
        protected WaitWhile waitSymbolsTriggering;

        [SerializeField] protected TMP_Text prizeText;
        [SerializeField] protected float introAnimationEndDelay = 0.5f;
        [SerializeField] protected float loopAnimationEndDelay = 0.5f;
        
        [SerializeField] private Vector3 lineEndCapOffset = new Vector3(5f, 0, 0);
        protected List<GRIDSLOT> lineSlots = new List<GRIDSLOT>(5);
       
        protected WaitWhile WaitWhilePlaying;
        protected const string defaultLayer = "Default";
        private PlayableDirector pDirector;
        private LineRenderer lineRender;

        // Static set to track which grid slots already have visible frames during intro
        private static HashSet<GRIDSLOT> slotsWithVisibleFrames = new HashSet<GRIDSLOT>();
       
        [field: SerializeField] public List<FH_FrameGridSlotBehaviour> slotFrames { get; private set; } = new();
        
        protected override void Awake()
        {
            base.Awake();

            waitSymbolsTriggering = new WaitWhile(() =>
            {
                for (int i = 0; i < winlineSlots.Count; i++)
                {
                    if (winlineSlots[i].isTriggering) return true;
                }
                return false;
            });

            prizeText.gameObject.SetActive(false);

            pDirector = GetComponent<PlayableDirector>();
            pDirector.timeUpdateMode = DirectorUpdateMode.GameTime;
            pDirector.extrapolationMode = DirectorWrapMode.None;

            lineRender = GetComponent<LineRenderer>();
            lineRender.useWorldSpace = true;
            WaitWhilePlaying = new WaitWhile(PlayingCheck);
            
        }

        protected virtual bool PlayingCheck()
        {
            return  pDirector.state == PlayState.Playing;
        }

        public override void Build(List<GRIDSLOT> allSlots, WinlineData winlineData, Action onBeforeBuild = null, FH_WinlineControllerData data = default)
        {
            base.Build(allSlots, winlineData, onBeforeBuild, data);
            prizeText.text = PulltabsUtility.FormatCash(winlineData.prize);

            // Clear the static tracking set at the start of a new winline presentation
            // This will be cleared once per ShowWinlines call by the first module to build
            if (slotsWithVisibleFrames == null)
            {
                slotsWithVisibleFrames = new HashSet<GRIDSLOT>();
            }

            // Don't deactivate frames - just make them invisible
            // This avoids GameObject activation overhead and works with OnWinlinesBuilded()
            for (int i = 0; i < slotFrames.Count; i++)
            {
                slotFrames[i].SetVisible(false);
            }

            // Setup frames for all winline slots - keep GameObjects active
            for (int i = 0; i < winlineSlots.Count; i++)
            {
                // Ensure GameObject is active (in case it was deactivated previously)
                if (!slotFrames[i].gameObject.activeSelf)
                {
                    slotFrames[i].gameObject.SetActive(true);
                }
                slotFrames[i].Setup(winlineSlots[i]);
            }

            if (winlineData.IsScatter)
            {
                StopAnimation();
            }
            else
            {
                lineSlots.Clear();

                if (winlineData.line < data.lineMatchPattern.Count)
                {
                    PaytableValues.Logic.LineMatchPattern matchPattern = data.lineMatchPattern[winlineData.line];

                    for (int i = 0; i < data.lineMatchPattern[winlineData.line].coordsList.Count; i++)
                    {
                        Vector2Int matchCoord = matchPattern.coordsList[i];

                        for (int j = 0; j < allSlots.Count; j++)
                        {
                            GRIDSLOT slot = allSlots[j];

                            if (slot.GetCoords() == matchCoord)
                            {
                                lineSlots.Add(slot);
                                break;
                            }
                        }
                    }

                    // Reset animation for ALL winline slots
                    for (int i = 0; i < winlineSlots.Count; i++)
                    {
                        winlineSlots[i].ResetAnimation();
                    }

                    if (lineSlots.Count != matchPattern.coordsList.Count)
                    {
                        logger.PLAYER_ERROR(GameLogCategory.GRID, "No Winline Match Pattern found for line:", winlineData.line);
                    }
                    else
                    {
                        int lineCount = lineSlots.Count + 2;

                        lineRender.positionCount = lineCount;
                        lineRender.SetPosition(0, lineSlots[lineSlots.Count - 1].SlotSymbol.position + lineEndCapOffset);
                        lineRender.SetPosition(lineCount - 1, lineSlots[0].SlotSymbol.position - lineEndCapOffset);

                        int slotsCount = lineSlots.Count;

                        for (int i = 0; i < slotsCount; i++)
                        {
                            GRIDSLOT slot = lineSlots[(slotsCount - 1) - i];
                            lineRender.SetPosition(i + 1, slot.SlotSymbol.position);
                        }
                    }
                }
                else
                {
                    logger.ERROR(LogCategory.GAMEPLAY, "Winline Line index is out of range");
                }
            }
        }
        
        protected override IEnumerator InternalIntroAnimation()
        {
            float gridFrameInterval = AbstractGameController.GetFloatSetting("Grid", "FrameTriggerInterval");

            for (int j = 0; j < winlineSlots.Count; j++)
            {
                winlineSlots[j].SetFocused(true, false);
                winlineSlots[j].OffsetSortingOrder(2);
                winlineSlots[j].SetLayer(defaultLayer);
            }

            if (winlineData.IsScatter == false) PlayAnimation();

            // Only show frames for slots that don't already have a visible frame
            for (int i = 0; i < winlineSlots.Count; i++)
            {
                if (i < slotFrames.Count)
                {
                    GRIDSLOT currentSlot = winlineSlots[i];
                    
                    // Check if this slot position already has a visible frame from another winline
                    if (!slotsWithVisibleFrames.Contains(currentSlot))
                    {
                        // Force enable the frame GameObject if needed
                        if (!slotFrames[i].gameObject.activeSelf)
                        {
                            slotFrames[i].gameObject.SetActive(true);
                        }
                        slotFrames[i].SetVisible(true);
                        
                        // Mark this slot as having a visible frame
                        slotsWithVisibleFrames.Add(currentSlot);
                    }
                }
                
                // Always trigger animation for slots that aren't already animating
                if (!winlineSlots[i].isTriggering)
                {
                    winlineSlots[i].TriggerAnimation();
                }
            }

            yield return waitSymbolsTriggering;
            yield return WaitWhilePlaying;

            for (int j = 0; j < winlineSlots.Count; j++)
            {
                winlineSlots[j].OffsetSortingOrder(0);
            }

            yield return WaitForSecondsCustom.Get(introAnimationEndDelay);
        }
        
        protected override IEnumerator InternalLoopAnimation()
        {
            for (int i = 0; i < winlineSlots.Count; i++)
            {
                slotFrames[i].gameObject.SetActive(true);
                slotFrames[i].SetVisible(true);
                winlineSlots[i].SetFocused(true, true);
                winlineSlots[i].OffsetSortingOrder(2);
                winlineSlots[i].SetLayer(defaultLayer);
            }

            if (winlineData.IsScatter == false) PlayAnimation();

            for (int i = 0; i < winlineSlots.Count; i++)
            {
                WinlineSlots[i].TriggerAnimation();
            }

            prizeText.gameObject.SetActive(true);
            GameController.InstanceAs<FHGameController>().lineInfo.ShowSingleLineText(winlineData.line + 1 , winlineData.prize);

            yield return waitSymbolsTriggering;

            prizeText.gameObject.SetActive(false);

            yield return WaitWhilePlaying;
            GameController.InstanceAs<FHGameController>().lineInfo.ClearLineText();

            for (int j = 0; j < winlineSlots.Count; j++)
            {
                winlineSlots[j].ResetSortingOrder();
            }

            yield return WaitForSecondsCustom.Get(loopAnimationEndDelay);
        }
        
        protected override IEnumerator InternalEndAnimation()
        {
            for (int i = 0; i < winlineSlots.Count; i++)
            {
                winlineSlots[i].ResetAnimation();
                winlineSlots[i].OffsetSortingOrder(0);
                if (slotFrames[i].gameObject.activeSelf) slotFrames[i].SetVisible(false);
            }

            prizeText.gameObject.SetActive(false);

            yield break;
        }
        
        protected override void InternalKill()
        {
            for (int i = 0; i < winlineSlots.Count; i++)
            {
                winlineSlots[i].ResetAnimation();
                winlineSlots[i].OffsetSortingOrder(0);
                if (slotFrames[i].gameObject.activeSelf) slotFrames[i].SetVisible(false);
            }

            // Clear the tracking set when killing winlines
            slotsWithVisibleFrames.Clear();

            prizeText.gameObject.SetActive(false);
            StopAnimation();
        }

        public virtual void PlayAnimation()
        {
            StopAnimation();
            pDirector.Play();
            pDirector.SetSpeed(1f);
        }
        
        public virtual void StopAnimation()
        {
            pDirector.time = 0;
            pDirector.Evaluate();
            pDirector.Stop();
        }
    }
}
