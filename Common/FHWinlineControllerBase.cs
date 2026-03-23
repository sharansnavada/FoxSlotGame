using System.Collections.Generic;

namespace FH
{
    using _Core._Scripts.Utility;
    using System;
    using System.Collections;
    using System.Linq;
    using TMPro;
    using UnityEngine;
    using UnityEngine.Playables;

    public abstract class FHWinlineControllerBase<GRIDSLOT, GRIDSLOTSYMBOL> : AbstractWinlinesController<FHWinlineModuleBase<GRIDSLOT, GRIDSLOTSYMBOL>, GRIDSLOT, FH_WinlineControllerData>
    where GRIDSLOT : FH_GridSlotBase
    where GRIDSLOTSYMBOL : FH_GridSlotSymbolBase
    {
        [SerializeField] protected PlayableDirector prizeDirector;
        [SerializeField] protected TMP_Text prizeText;
        protected WaitWhile waitPrizeDirector;

        protected const string defaultLayer = "Default";

        protected override void Awake()
        {
            base.Awake();
            waitPrizeDirector = new WaitWhile(() => prizeDirector.state == PlayState.Playing);
            prizeText.gameObject.SetActive(false);
        }

        protected override void OnShowWinlines()
        {
            base.OnShowWinlines();

            for (int i = 0; i < AllWinlineSlots.Count; i++)
            {
                AllWinlineSlots[i].SetFocused(true, false);
                AllWinlineSlots[i].TriggerAnimation();
            }

            if (Data.bonusTriggering)
                prizeText.gameObject.SetActive(false);
            else
            {
                prizeText.gameObject.SetActive(true);
                prizeText.text = PulltabsUtility.FormatCash(TotalPrize);
                prizeDirector.Play();
            }
        }

        protected override IEnumerator BeforeShowIntroWinlinesRoutine()
        {
            for (int i = 0; i < NonWinlineSlots.Count; i++)
            {
                NonWinlineSlots[i].SetFocused(false, true);
            }

            yield break;
        }

        protected override bool IntroIsRunning()
        {
            if (Data.bonusTriggering) return base.IntroIsRunning();
            return prizeDirector.time <= prizeDirector.duration - 0.2;
        }

        protected override IEnumerator AfterShowIntroWinlinesRoutine()
        {
            for (int i = 0; i < NonWinlineSlots.Count; i++)
            {
                NonWinlineSlots[i].SetFocused(true, true);
                NonWinlineSlots[i].SetLayer(defaultLayer);
            }

            prizeText.gameObject.SetActive(false);
            yield return null;
        }

        protected override IEnumerator SingleWinlineLoopRoutine(FHWinlineModuleBase<GRIDSLOT, GRIDSLOTSYMBOL> winlineModule)
        {
            for (int i = 0; i < NonWinlineSlots.Count; i++)
            {
                NonWinlineSlots[i].SetFocused(false, true);
            }

            for (int i = 0; i < Winlines.Count; i++)
            {
                if (Winlines[i] == winlineModule) continue;

                for (int j = 0; j < Winlines[i].WinlineSlots.Count; j++)
                {
                    Winlines[i].WinlineSlots[j].SetFocused(false, true);
                }
            }

            yield return base.SingleWinlineLoopRoutine(winlineModule);

            for (int i = 0; i < NonWinlineSlots.Count; i++)
            {
                NonWinlineSlots[i].SetFocused(true, true);
                NonWinlineSlots[i].SetLayer(defaultLayer);
            }

            for (int i = 0; i < Winlines.Count; i++)
            {
                if (Winlines[i] == winlineModule) continue;

                for (int j = 0; j < Winlines[i].WinlineSlots.Count; j++)
                {
                    Winlines[i].WinlineSlots[j].SetFocused(true, true);
                    Winlines[i].WinlineSlots[j].SetLayer(defaultLayer);
                }
            }
        }

        protected override IEnumerator BeforeLoopRoutine()
        {
            yield return WaitForSecondsCustom.Get(0.5f);
        }

        protected override void OnEndWinlinesStarted()
        {
            base.OnEndWinlinesStarted();

            for (int i = 0; i < AllWinlineSlots.Count; i++)
                AllWinlineSlots[i].SetFocused(true, false);
        }

        protected override void OnEndWinlinesFinished()
        {
            base.OnEndWinlinesFinished();

            for (int i = 0; i < AllWinlineSlots.Count; i++)
                AllWinlineSlots[i].SetFocused(true, false);
        }

        List<FH_GridSlotBase> framesSlotList = new List<FH_GridSlotBase>();

        protected override void OnWinlinesBuilded()
        {
            base.OnWinlinesBuilded();

            framesSlotList.Clear();

            for (int i = 0; i < Winlines.Count; i++)
            {

                List<FH_FrameGridSlotBehaviour> framesList = Winlines[i].slotFrames;

                for (int j = 0; j < framesList.Count; j++)
                {
                    FH_FrameGridSlotBehaviour frame = framesList[j];

                    if (framesSlotList.Contains(frame.slotRef))
                    {
                        frame.gameObject.SetActive(false);
                    }
                    else
                    {
                        framesSlotList.Add(frame.slotRef);
                    }
                }
            }
        }

        protected override IEnumerator PauseWinlinesRoutine(bool animated)
        {
            foreach (var winline in Winlines)
            {
                winline.slotFrames.ForEach(slotFrame => slotFrame.SetVisible(false));
            }

            yield break;
        }
    }

}
