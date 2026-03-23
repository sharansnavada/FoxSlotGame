using UnityEngine;

namespace FH
{
    public class FH_MainGameVFXController : MonoBehaviour
    {
        private FHGameController gameController;
        private bool IsGoldMode => gameController.IsGoldMode;


        private void Start()
        {
            gameController = AbstractGameController.InstanceAs<FHGameController>();
            gameController.WinlineController.OnWinlinesIntroStartedEvent += OnWinlinesIntroStartedEvent;
        }

        private void OnWinlinesIntroStartedEvent(AbstractWinlinesController<FHWinlineModuleBase<FH_GridSlotBase, FH_GridSlotSymbol>, FH_GridSlotBase, FH_WinlineControllerData> wlController)
        {
            if (wlController.Data.bonusTriggering) return;
        }
    }
}
