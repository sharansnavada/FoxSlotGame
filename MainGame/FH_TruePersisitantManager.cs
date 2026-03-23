using _Core._Scripts.Utility;
using Spine.Unity;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace FH
{
    public class FH_TruePersisitantManager : MonoBehaviour
    {
        [SerializeField] private SymbolType collectorSymbolType;
        [SerializeField] private FHGameController gameController;
        [SerializeField] protected float collectInterval = 1.0f;
        [SerializeField] protected FH_Grid modularGrid;
        [SerializeField] private bool resetCollectorOnStart = false;
        private Action EventCollectFinished;

        private string BinaryString = "00000";
        private const string baseCollectionKey = "FH_baseGameGridCollector";
        private int currentWager;
        private InputMode currentInputMode;

        [SerializeField] private List<SkeletonAnimation> collectorSlotSpines;
        [SerializeField] private List<AnimationReferenceAsset> collectorSlotAnimationBasedOnRow;
        [SerializeField] private List<FH_GridSlot> collectorSlotSymbols;


        private bool[] collectorGrid = new bool[] { false, false, false, false, false };
        public bool[] CollectorGrid => collectorGrid;
        private const int DEFAULT_LAYER_ORDER = 0;
        private const int FORWARD_LAYER_ORDER = 5;
        private const int TRIGGERED_LAYER_ORDER = 15;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                ResetAllAnimationsToStatic();
            }
        }
        private void Start()
        {
            //gameController.OnWagerChangeEvent += HandleWeagerUpdate;
            //gameController.OnWagerChangeEvent += UpdateCollector;
            //ResetRowIfTriggered();
            //gameController.OnInputModeChangedEvent += HandleInputUpdate;
            //if (resetCollectorOnStart)
            //{
            //    ResetPlayerPrefs();
            //}
        }
        private void OnDestroy()
        {
            //gameController.OnWagerChangeEvent -= HandleWeagerUpdate;
            //gameController.OnInputModeChangedEvent -= HandleInputUpdate;
        }
        public void ConvertGridToBinary(bool emptyGrid = false)
        {
            var sb = new StringBuilder(collectorGrid.Length);

            if (emptyGrid)
            {
                sb.Append('0', collectorGrid.Length);
            }
            else
            {
                for (int i = 0; i < collectorGrid.Length; i++)
                {
                    sb.Append(collectorGrid[i] ? '1' : '0');
                }
            }

            BinaryString = sb.ToString();
        }

        private void ConvertBinaryToGrid()
        {
            // Defensive: ensure BinaryString is not null and matches expected length.
            string str = BinaryString ?? new string('0', collectorGrid.Length);

            if (str.Length != collectorGrid.Length)
            {
                if (str.Length < collectorGrid.Length) str = str.PadRight(collectorGrid.Length, '0');
                else str = str.Substring(0, collectorGrid.Length);
            }

            collectorGrid = str.Select(c => c == '1').ToArray();

        }
      
        private void ResetAllAnimationsToStatic()
        {
            for (int row = 0; row < collectorGrid.Length; row++)
            {
                collectorGrid[row] = false;
            }
            for (int i = 0; i < collectorSlotSpines.Count; i++)
            {
                if (collectorSlotSpines[i] != null)
                {
                    collectorSlotSpines[i].ClearState();
                }
            }
            for (int idx = 0; idx < collectorGrid.Length; idx++)
            {
                collectorSlotSymbols[idx].Appear();
                collectorSlotSymbols[idx].Darken(true, false);
            }
            SaveCollector(true);
        }
        private void SetAnimation()
        {
            for (int index = 0; index < collectorGrid.Length; index++)
            {
                collectorSlotSymbols[index].SetSymbol(collectorSymbolType);
                collectorSlotSymbols[index].AppearRaw();
                collectorSlotSymbols[index].Darken(!collectorGrid[index], false);
                Debug.Log($"Set Animation for collector slot {index} to collected state: {collectorGrid[index]}");
            }
        }
        public void ProcessCollect(Action onFinishedCollection, FH_Grid grid, bool inFeature = false)
        {
            EventCollectFinished = () => onFinishedCollection?.Invoke();
            StartCoroutine(StartCollection(inFeature, grid));
        }
        public void ResetPlayerPrefs() => SaveCollector(true);
       
        private IEnumerator StartCollection(bool inFeature, FH_Grid grid)
        {
            // If grid doesn't contain the collector symbol, nothing to do.
            if (grid == null || !grid.currentData.symbols.Contains(collectorSymbolType))
            {
                EventCollectFinished?.Invoke();
                yield break;
            }

            var collectedCoords = new List<Vector2Int>(5);

            // Trigger all matching slots immediately and mark as collected.
            for (int index = 0; index < modularGrid.Slots.Count; index++)
            {
                var slot = modularGrid.Slots[index] as FH_GridSlot;
                if (slot == null) continue;

                if (slot.Symbol == collectorSymbolType)
                {
                    slot.Trigger();
                    slot.TriggerAnimation();

                    Vector2Int coordinate = GetCoord(index);
                    // mark collected for this column (x)
                    if (coordinate.x >= 0 && coordinate.x < collectorGrid.Length)
                    {
                        collectorGrid[coordinate.x] = true;
                    }

                    collectedCoords.Add(coordinate);
                }
            }

            if (collectedCoords.Count == 0)
            {
                EventCollectFinished?.Invoke();
                yield break;
            }

            // Play the collector lights sequence once for the whole batch.
            GameLayout.Instance.cabinetLightController.PlaySequence("Feeder_Collector", inFeature ? "HnR" : "BaseGame_Idle", 1f);

            // Wait a single interval so the collection feels simultaneous.
            yield return YieldInstructionUtility.RequestWaitForSeconds(collectInterval);

            // Start all spine animations for the collected columns and compute max duration.
            float maxAnimDuration = 0f;
            foreach (var coord in collectedCoords)
            {
                int col = coord.x;
                int row = coord.y;

                if (col < 0 || col >= collectorSlotSpines.Count) continue;

                var spine = collectorSlotSpines[col];
                if (spine == null) continue;

                spine.ClearState();

                // Defensive: ensure the row index maps into the animation list
                if (row >= 0 && row < collectorSlotAnimationBasedOnRow.Count)
                {
                    var animRef = collectorSlotAnimationBasedOnRow[row];
                    spine.AnimationState.SetAnimation(0, animRef, false);

                    float dur = 0f;
                    if (animRef != null && animRef.Animation != null)
                    {
                        dur = (float)animRef.Animation.Duration;
                    }
                    if (dur > maxAnimDuration) maxAnimDuration = dur;
                }
            }

            // Wait for the longest animation to finish (if any)
            if (maxAnimDuration > 0f)
            {
                yield return YieldInstructionUtility.RequestWaitForSeconds(maxAnimDuration);
            }

            // Finalize visuals for each collected column.
            foreach (var coord in collectedCoords)
            {
                int col = coord.x;
                if (col < 0 || col >= collectorSlotSymbols.Count) continue;

                collectorSlotSymbols[col].Darken(false, false);
                collectorSlotSymbols[col].AppearRaw();
            }

            // Persist and finish.
            SaveCollector();
            EventCollectFinished?.Invoke();

            yield return null;
        }
        public static Vector2Int GetCoord(int index) => new Vector2Int(index % 5, index / 5);
        public void ResetTriggeredCollectors()
        {
            for (int colIdx = 0; colIdx < collectorGrid.Length; colIdx++)
            {
                collectorGrid[colIdx] = false;
            }
            SaveCollector();
            SetAnimation();
        }

        public bool HasEnoughCollected()
        {
            return collectorGrid.All(b => b);
        }
        public void HandleInputUpdate(InputMode input)
        {
            currentInputMode = input;
            GetCollector();
        }
        public void SaveCollector(bool resetCollectorGrid = false)
        {
            string rowOneKey = baseCollectionKey + "_" + currentInputMode + "_" + collectorSymbolType;
            ConvertGridToBinary(resetCollectorGrid);
            PlayerPrefs.SetString(rowOneKey, BinaryString);
        }
        public void GetCollector()
        {
            string rowOneKey = baseCollectionKey + "_" + currentInputMode + "_" + collectorSymbolType;
            string valueRowOne = PlayerPrefs.GetString(rowOneKey, "00000");
            if(valueRowOne == "11111")
            {
                valueRowOne = "00000";
            }
            BinaryString = valueRowOne;

            ConvertBinaryToGrid();
            SetAnimation();
        }

       
    }
}

