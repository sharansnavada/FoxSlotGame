using System;
using System.Collections;
using System.Collections.Generic;
using com.pilotgames.common.log;
using _Core._Scripts;
using _Core._Scripts.Utility;
using UnityEngine;

namespace FH
{
    [Serializable]
    public class CollectableState
    {
        public int CollectCount;
    }
    public class FH_CollectorController : FH_AbstractCollectorController<CollectableState>
    {
        private static readonly ILog log = LoggerFactory.getLogger(typeof(FH_CollectorController));

        [SerializeField] protected FH_Grid modularGrid;
        [SerializeField] protected FH_CollectorVisualController visualCollectorController;
        [SerializeField] protected FH_CollectablesManager persistenceManager;
        [SerializeField] protected float collectInterval;

        [SerializeField] protected SymbolType collectorSymbolType;

        public SymbolType CollectorSymbolType => collectorSymbolType;

        public event Action EvtUpdateFinished;
        private readonly List<Vector2Int> coordinatesToCollect = new(5);

        protected override void Start()
        {
            //base.Start();
            //visualCollectorController.EvtCollectFinished += OnVisualCollectFinished;
            //visualCollectorController.OnCollectFinished += SaveProgress;
        }

        protected override void OnDestroy()
        {
            //base.OnDestroy();
            //visualCollectorController.EvtCollectFinished -= OnVisualCollectFinished;
            //visualCollectorController.OnCollectFinished -= SaveProgress;
        }
        private void SaveProgress()
        {
            persistenceManager.SaveCollector(CollectorSymbolType, visualCollectorController.ChestData.ChestFillIndex);
        }
        protected override void OnStateChanged(CollectableState state)
        {
            log.DEBUG(GameLogCategory.GAME_FEATURE, $"OnStateChanged Collector count:{state.CollectCount}");

        }

        protected override void OnSceneLoaded()
        {
            UpdateCollector(0);
        }


        public override int GetProgress(Vector2Int position)
        {
            return 0;
        }

        public override void SetProgress(Vector2Int position, int value)
        {
            if (value > 0)
                coordinatesToCollect.Add(position);

            SaveCollectorsState();
            InvokeProgressUpdatedEvent();
        }

        public IEnumerator StartCollect(SymbolType symbolToCheck)
        {
            int collectingCount = 0;
            for (int index = 0; index < modularGrid.Slots.Count; index++)
            {
                var slot = (FH_GridSlot)modularGrid.Slots[index];
                if (slot.Symbol == symbolToCheck)
                {
                    Vector2Int coordinate = GetCoord(index);
                    collectingCount++;
                    visualCollectorController.CollectSlot(slot, coordinate, collectingCount - 1);
                    yield return YieldInstructionUtility.RequestWaitForSeconds(collectInterval);
                }
            }
            persistenceManager.SaveCollector(CollectorSymbolType, visualCollectorController.ChestData.ChestFillIndex);
            yield return null;
        }
        protected int GetIndex(Vector2Int coords, int horizontalBounds)
        {
            return coords.x + (coords.y * horizontalBounds);
        }
        protected Vector2Int GetCoord(int index)
        {
            return new Vector2Int(index % 5, index / 5);
        }

        private void OnVisualCollectFinished(Vector2Int coordinates)
        {
            coordinatesToCollect.Remove(coordinates);

            if (coordinatesToCollect.Count > 0)
                return;
            EvtUpdateFinished?.Invoke();
        }

        public void ResetCollector()
        {
            SetProgress(Vector2Int.zero, 0);

            EvtUpdateFinished?.Invoke();
        }
        public void UpdateCollector(int wager)
        {
            int chestLevel = persistenceManager.GetCollector(CollectorSymbolType);
            visualCollectorController.UpdateCollectorState(chestLevel);
        }
    }
}

