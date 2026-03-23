using _Core._Scripts.Utility;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace FH
{
    public sealed class FHWinlineController : FHWinlineControllerBase<FH_GridSlotBase, FH_GridSlotSymbol>
    {
        [Header("Animation Timing")]
        [SerializeField] private float singleWinlineLoopEndDelay = 0.15f;

        protected override void OnEndWinlinesStarted()
        {
            base.OnEndWinlinesStarted();
            coroutineHandler.StopCoroutine(showWinlinesCoroutine);
            if (prizeDirector.state == UnityEngine.Playables.PlayState.Playing)
            {
                prizeDirector.time = prizeDirector.duration;
                prizeDirector.Evaluate();
                prizeDirector.Stop();
            }
        }

        protected override IEnumerator SingleWinlineLoopRoutine(FHWinlineModuleBase<FH_GridSlotBase, FH_GridSlotSymbol> winlineModule)
        {
            yield return base.SingleWinlineLoopRoutine(winlineModule);
            yield return WaitForSecondsCustom.Get(singleWinlineLoopEndDelay);
        }

        protected override IEnumerator BeforeShowIntroWinlinesRoutine()
        {
            yield return base.BeforeShowIntroWinlinesRoutine();
        }

        protected override IEnumerator AfterShowIntroWinlinesRoutine()
        {
            yield return base.AfterShowIntroWinlinesRoutine();
            if (!Data.bonusTriggering)
                yield return waitPrizeDirector;
        }
    }
}
