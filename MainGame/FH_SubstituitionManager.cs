using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FH
{
    public class FH_SubstituitionManager : MonoBehaviour
    {
        protected static FHGameController gameController => GameController.InstanceAs<FHGameController>();
        [SerializeField] private int requiredBonusCount = 3; // dynamic (3,4,5)

        private readonly int[][] columnSteps = new int[][]
        {
            new int[]{0,5,10},
            new int[]{1,6,11},
            new int[]{2,7,12},
            new int[]{3,8,13},
            new int[]{4,9,14}
        };

        public FH_GridData ModifyGridData(FH_GridData gridData, bool isBonus)
        {
            if (gridData == null || gridData.symbols == null)
                return gridData;

            if (!isBonus)
            {
                foreach (SymbolType bonus in new SymbolType[] { SymbolType.bonus1, SymbolType.bonus2, SymbolType.bonus3 })
                {

                    int totalBonus = gridData.symbols.Count(s => s == bonus);

                    if (totalBonus >= requiredBonusCount)
                    {
                        int toRemove = totalBonus - (requiredBonusCount - 1);

                        for (int i = 0; i < gridData.symbols.Length && toRemove > 0; i++)
                        {
                            if (gridData.symbols[i] == bonus)
                            {
                                int col = GetColumnOfIndex(i);
                                bool avoidColumn0 = (col == 1);

                                gridData.symbols[i] = GetReplacementSymbol(i, gridData, avoidColumn0);
                                toRemove--;
                            }
                        }
                    }
                }
            }
            else
            {
                SymbolType triggeredBonus = DetectTriggeredBonus(gridData);

                int width = gameController.Grid.Bounds.x;
                int height = gameController.Grid.Bounds.y;

                if (triggeredBonus == SymbolType.bonus)
                    return gridData;

                if (gridData.symbols.Count(s => s == triggeredBonus) == requiredBonusCount)
                    return gridData;

                // Step 1: Normalize per-column
                List<int> validColumns = new List<int>();
                foreach (var colArr in columnSteps)
                {
                    var bonusPositions = colArr
                        .Where(i => gridData.symbols[i] == triggeredBonus)
                        .ToList();

                    if (bonusPositions.Count > 1)
                    {
                        foreach (int idx in bonusPositions.Skip(1))
                            gridData.symbols[idx] = GetReplacementSymbol(idx, gridData, avoidColumn0: colArr == columnSteps[1]);
                    }

                    if (bonusPositions.Count >= 1)
                        validColumns.Add(Array.IndexOf(columnSteps, colArr));
                }

                // Step 2: Count how many bonus we have
                int currentBonusCount = gridData.symbols.Count(s => s == triggeredBonus);


                // Step 3: Add bonuses until requiredBonusCount
                if (currentBonusCount < requiredBonusCount)
                {
                    //  For dynamic count: pick random column order
                    var randomColumns = columnSteps.OrderBy(x => UnityEngine.Random.value).ToList();

                    foreach (var colArr in randomColumns)
                    {
                        if (currentBonusCount >= requiredBonusCount)
                            break;

                        if (!colArr.Any(i => gridData.symbols[i] == triggeredBonus))
                        {
                            int placePos = colArr[UnityEngine.Random.Range(0, colArr.Length)];
                            gridData.symbols[placePos] = triggeredBonus;
                            currentBonusCount++;
                        }
                    }
                }

                // Step 4: If too many bonuses (> requiredBonusCount), remove extras
                if (currentBonusCount > requiredBonusCount) // replaced 5
                {
                    int toRemove = currentBonusCount - requiredBonusCount; // replaced 5

                    foreach (int idx in Enumerable.Range(0, gridData.symbols.Length))
                    {
                        if (toRemove == 0) break;

                        if (gridData.symbols[idx] == triggeredBonus)
                        {
                            var col = GetColumnOfIndex(idx);
                            int colBonusCount = columnSteps[col].Count(i => gridData.symbols[i] == triggeredBonus);

                            //if (colBonusCount > 1)
                            {
                                gridData.symbols[idx] = GetReplacementSymbol(idx, gridData, avoidColumn0: col == 1);
                                toRemove--;
                            }
                        }
                    }
                } 
            }

            return gridData;
        }

        private SymbolType DetectTriggeredBonus(FH_GridData gd)
        {
            if (gd.symbols.Contains(SymbolType.bonus1)) return SymbolType.bonus1;
            if (gd.symbols.Contains(SymbolType.bonus2)) return SymbolType.bonus2;
            if (gd.symbols.Contains(SymbolType.bonus3)) return SymbolType.bonus3;
            return SymbolType.bonus;
        }

        private int GetColumnOfIndex(int idx)
        {
            for (int c = 0; c < columnSteps.Length; c++)
                if (columnSteps[c].Contains(idx))
                    return c;
            return -1;
        }

        private SymbolType GetReplacementSymbol(int index, FH_GridData gd, bool avoidColumn0)
        {
            List<SymbolType> basicSymbols = new()
            {
                SymbolType.p1, SymbolType.p2, SymbolType.p3, SymbolType.p4, SymbolType.p5
            };

            if (avoidColumn0)
            {
                var col0Symbols = columnSteps[0]
                    .Select(i => gd.symbols[i])
                    .Where(s => !IsBonus(s))
                    .ToHashSet();

                basicSymbols = basicSymbols.Where(s => !col0Symbols.Contains(s)).ToList();
            }

            return basicSymbols[UnityEngine.Random.Range(0, basicSymbols.Count)];
        }

        private bool IsBonus(SymbolType s) =>
            s == SymbolType.bonus1 || s == SymbolType.bonus2 || s == SymbolType.bonus3;
    }
}

