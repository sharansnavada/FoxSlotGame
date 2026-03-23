using core.models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace FH
{
    public class FH_GridData : AbstractGridData
    {
		public override string ToString() =>
            Newtonsoft.Json.JsonConvert.SerializeObject(this);

		public bool hasAnticipation { get; private set; }

        public bool HasCollectorFeature { get; private set; }

        private bool isFreeplays = false;

        private int pickMultiplier;

        public int PickMultiplier => pickMultiplier;
        public SampleTicketModel currentTicket { get; private set; }

        public List<LinkedPrize> linked_prizes = new List<LinkedPrize>();

        /// <summary>
        /// Exclusive for Bonus2 (Eagle Fishing) Bonus:
        /// Converts the number of winline symbols into picks count
        /// </summary>
        public int PotPicks
        {
            get
            {
                if (winlinesData.Length == 0) return 0;
                int maxPicks = winlinesData[0].slotIndexes.Count - 2;
                int minPicks = 1;
                return Mathf.Max(maxPicks, minPicks);
            }
        }

        public FH_GridData(bool isFreeplays, PaytableValues paytableValues)
        {

            this.isFreeplays = isFreeplays;
            this.paytableValues = paytableValues;
        }

        public FH_GridData(string json, Vector2Int revealDirection, bool includeTopSymbols, bool useScatter, bool columnReveal,
            List<SymbolType> expectationSymbols, List<SymbolType> removedSymbolsForScatterExpectations = null, PaytableValues paytableValues = null)
            : base(json, revealDirection, includeTopSymbols, useScatter, columnReveal,
             expectationSymbols, removedSymbolsForScatterExpectations, paytableValues)
        {
            currentTicket = PulltabsUtility.Deserialize<SampleTicketModel>(json);
            hasAnticipation = gameplayRawData != null && gameplayRawData.ContainsKey("anticipation") ? ParseToBool(gameplayRawData["anticipation"]) : false;

            linked_prizes.Clear();
            linked_prizes = GetLinkedPrizes(json);
            
        }

        protected override void ConfigGridData(string json, Vector2Int revealDirection, bool includeTopSymbols, bool useScatter, bool columnReveal,
            List<SymbolType> expectationSymbols, List<SymbolType> removedSymbolsForScatterExpectations, PaytableValues paytableValues)
        {
            base.ConfigGridData(json, revealDirection, includeTopSymbols, useScatter, columnReveal, expectationSymbols, removedSymbolsForScatterExpectations, paytableValues);

            expectationsData = expectationsData.Where(expec => expec.scatterExpectation).ToArray();
        }
        protected override ExpectationData[] GetScatterExpectations_Vertical(List<SymbolType> removedSymbols)
        {
            List<ExpectationData> output = new List<ExpectationData>();
            List<SymbolType> expectationSymbols = GetScatterExpectationsSymbols();

            if (removedSymbols != null)
            {
                for (int i = 0; i < removedSymbols.Count; i++)
                {
                    expectationSymbols.Remove(removedSymbols[i]);
                }
            }

            int index;
            int counter;
            SymbolType symbol;
            List<int> indexes;
            int expectationMin = 2;

            for (int i = 0; i < expectationSymbols.Count; i++)
            {
                counter = 0;
                indexes = new List<int>();

                for (int x = 0; x < bounds.x; x++)
                {
                    if (x + 1 == bounds.x && counter < 2) break;

                    for (int y = 0; y < bounds.y; y++)
                    {
                        index = GetIndex(new Vector2Int(x, y));
                        symbol = symbols[index];
                        if (symbol == expectationSymbols[i])
                        {
                            indexes.Add(index);
                            counter++;
                            break;
                        }
                    }
                }

                if (counter >= expectationMin)
                {
                    ManageExpectationIndexes(ref indexes, expectationMin, expectationSymbols[i]);

                    ExpectationData data = CreateScatterExpectationData(indexes, expectationSymbols[i], counter > expectationMin);
                    output.Add(data);
                }
            }

            FilterExpectationOutput(output);
            return output.ToArray();
        }
        protected override void ParseInstantWin(Dictionary<string, object> play)
        {
            base.ParseInstantWin(play);

            if (hasInstantWin && !isFreeplays)
            {
                if (play.ContainsKey("bonus"))
                {
                    bonusIndex = ParseBonus(play["bonus"]);
                    bonusName = play["bonus"].ToString();
                }
                if (play.ContainsKey("prizes"))
                    winlinesData = ParsePrizes(play["prizes"], substitutionData != null ? substitutionData.prizeSymbols : symbols);

                ParseAdditionalPlayFeatures(play);
            }
        }

        protected override WinlineData[] ParsePrizes(object serialized, SymbolType[] symbols)
        {
            WinlineData[] winlineData = base.ParsePrizes(serialized, symbols);

            winlineData = winlineData.
                  OrderBy(w =>
                  {
                      //Orders by:
                      //Horizontal lines first
                      if (w.direction.x != 0 && w.direction.y == 0) return 0;
                      //Vertical lines follow
                      if (w.direction.x == 0 && w.direction.y != 0) return 1;
                      //Downwards diagonals then, upwards diagonals last
                      return w.direction.y < 0 ? 2 : 3;
                  }).
                  ThenBy(w => GetCoords(w.slotIndexes[0]).x).
                  ToArray();

            Array.Sort(winlineData, (winlineA, winlineB) =>
            {
                bool upperWinline = GridExtensions.OneToBiDimensionalIterator(bounds, winlineA.slotIndexes[0]).y < GridExtensions.OneToBiDimensionalIterator(bounds, winlineB.slotIndexes[0]).y;
                bool bottomWinline = GridExtensions.OneToBiDimensionalIterator(bounds, winlineA.slotIndexes[0]).y > GridExtensions.OneToBiDimensionalIterator(bounds, winlineB.slotIndexes[0]).y;
                if (upperWinline)
                    return -1;
                else if (bottomWinline)
                    return 1;
                else
                    return 0;
            });

            return winlineData;
        }

        protected override void SetFreePlaysValues(AbstractGridData gridDataPlay, Dictionary<string, object> fpPlay)
        {
            gridDataPlay.SetPlayValues(fpPlay, forceInternalSymbolParse: true, bypassDefaultInstantWinParsing: true);
        }

        protected override AbstractGridData[] CreateFreeplaysPlaysGridData(int plays)
        {
            FH_GridData[] freeplaysPlays = new FH_GridData[plays];

            for (int i = 0; i < freeplaysPlays.Length; i++)
                freeplaysPlays[i] = new FH_GridData(true, paytableValues);

            return freeplaysPlays;
        }

        public int[] GetCountersDataFromPlay(int playId)
        {
            if (playId != 0)
                return ParseIntArray(freeplaysData.plays[playId].gameplayRawData["counters"]);
            else
                return ParseIntArray(GameController.Instance.currentData.gameplayRawData["counters"]);
        }

        public int GetInitialFreeplaysCount()
        {
            return ParseToInt(gameplayRawData["freeplays_initial_count"]);
        }

        protected override void ParseFreeplaysValues(Dictionary<string, object> play)
        {
            if (play.ContainsKey("freeplay_multiplier"))
            {
                pickMultiplier = ParseToInt(play["freeplay_multiplier"]);
            }
            
            if (play.ContainsKey("freeplays") == false) return;
			List<object> freeplays = play["freeplays"] as List<object>;
			int totalPrize;
			int playsCount = freeplays.Count;
			freeplaysData = new FH_FreeplaysData
            {
				plays = CreateFreeplaysPlaysGridData(playsCount),
				resetValues = new int[playsCount],
				bounds = new Vector2Int[playsCount],
				multipliers = new int[playsCount]
			};
			(freeplaysData as FH_FreeplaysData).awards = new int[playsCount];

			freeplaysData.initialPlays = -1;

			if (play.ContainsKey("gameplay"))
			{
				Dictionary<string, object> gp = play["gameplay"] as Dictionary<string, object>;

				if (gp.ContainsKey("freeplays_initial_count"))
					freeplaysData.initialPlays = ParseToInt(gp["freeplays_initial_count"]);
			}

			(freeplaysData as FH_FreeplaysData).prizes = new();
			for (int playIndex = 0; playIndex < playsCount; playIndex++)
			{
				Dictionary<string, object> currentFp = freeplays[playIndex] as Dictionary<string, object>;
				Dictionary<string, object> fpPlay = currentFp["play"] as Dictionary<string, object>;
				AbstractGridData gridDataPlay = freeplaysData.plays[playIndex];
				SetFreePlaysValues(gridDataPlay, fpPlay);
				gridDataPlay.expectationsData = new ExpectationData[0];

				totalPrize = 0;

				if (gridDataPlay.winlinesData == null) gridDataPlay.winlinesData = new WinlineData[0];

				for (int j = 0; j < gridDataPlay.winlinesData.Length; j++)
				{
					WinlineData currentWinlineData = gridDataPlay.winlinesData[j];
					totalPrize += currentWinlineData.prize;
				}

				gridDataPlay.totalPrize = totalPrize;

				if (fpPlay.ContainsKey("gameplay"))
				{
					Dictionary<string, object> gp = fpPlay["gameplay"] as Dictionary<string, object>;
					if (gp.ContainsKey("freeplays_reset"))
						freeplaysData.resetValues[playIndex] = ParseToInt(gp["freeplays_reset"]);
					if (gp.ContainsKey("columns") && gp.ContainsKey("rows"))
						freeplaysData.bounds[playIndex] = new Vector2Int(ParseToInt(gp["columns"]), ParseToInt(gp["rows"]));
					if (gp.ContainsKey("multiplier"))
						freeplaysData.multipliers[playIndex] = ParseToInt(gp["multiplier"]);

					if (gp.ContainsKey("freeplays_award"))
						(freeplaysData as FH_FreeplaysData).awards[playIndex] = ParseToInt(gp["freeplays_award"]);
				}


				var prizes = new List<List<int>>() {
						new() { 0, 0, 0, 0, 0 },
						new() { 0, 0, 0, 0, 0 },
						new() { 0, 0, 0, 0, 0 },
						new() { 0, 0, 0, 0, 0 },
						new() { 0, 0, 0, 0, 0 },
					};

				if (fpPlay.ContainsKey("linked_prizes"))
				{
					var deFreePlay = freeplaysData as FH_FreeplaysData;

                    if(fpPlay.ContainsKey("freeplays_raw_play_prize"))
					    deFreePlay.rawPlayPrize = (int)(double)fpPlay["freeplays_raw_play_prize"];
                    
                    var linkedPrizes = fpPlay["linked_prizes"] as List<object>;
                    for (var i = 0; i < linkedPrizes.Count; i++)
					{
						var prize = 0;
                        var dict = linkedPrizes[i] as Dictionary<string, object>;
                        
						if (dict.ContainsKey("prize"))
							prize = (int)(double)dict["prize"];
						if (dict.ContainsKey("symbols"))
                            prizes = ParseBoolArray(dict["symbols"], prizes, prize);
                    }
                }

				(freeplaysData as FH_FreeplaysData).prizes.Add(prizes);
			}
		}

		public List<List<int>>  ParseBoolArray(object serialized, List<List<int>> originalList, int prize)
		{
            //var list = (List<List<object>>)serialized;
            var list = (List<object>)serialized;


            for (var i = 0; i < list.Count; i++)
            {
                var listOflist = (List<object>)list[i];

				for (var j = 0; j < listOflist.Count; j++)
                    if (ParseToBool(listOflist[j]))
                        originalList[i][j] = prize;
            }

            return originalList;
		}

		protected override void ParseAdditionalGameplayFeatures(Dictionary<string, object> gamePlay, ref bool customSymbolOrder)
        {
            base.ParseAdditionalGameplayFeatures(gamePlay, ref customSymbolOrder);

            if (gamePlay.ContainsKey("bonus"))
                HasCollectorFeature = (gamePlay["bonus"] as string) == "collect";
        }

        private List<List<T>> UnflattenList<T>(List<T> flatList, int x, int y) {
			var unflattenedList = new List<List<T>>();
			for (var i = 0; i < x; i++)
            {
                var list1 = new List<T>();
                for (var j = 0; j < y; j++)
                    list1.Add(flatList[i * y + j]);
				unflattenedList.Add(list1);
            }
            return unflattenedList;
		}

		private List<T> FlattenList<T>(List<List<T>> unflattenedList)
		{
			var flatList = new List<T>();
			for (var i = 0; i < unflattenedList.Count; i++)
				flatList.AddRange(unflattenedList[i]);
			return flatList;
		}

        private List<SymbolType> bonus2SymbolList = new() { SymbolType.bonus2, SymbolType.wild, SymbolType.bonus1, SymbolType.bonus, SymbolType.freeplays };
        private List<SymbolType> bonus3SymbolList = new() { SymbolType.bonus3, SymbolType.wild, SymbolType.bonus1, SymbolType.bonus, SymbolType.freeplays };

        protected override List<int> ParseSymbolIndexes(object serialized)
        {
            var symbolColumns = (List<object>)serialized;
            var grid = new List<object>[symbolColumns.Count];
            for (int i = 0; i < symbolColumns.Count; i++)
            {
                grid[i] = (List<object>)symbolColumns[i];
            }

            var output = new List<int>();
            int height = grid.Length > 0 ? grid[0].Count : 0;

            for (int x = 0; x < grid.Length; x++)
                for (int y = 0; y < height; y++)
                    if (ParseToBool(grid[x][y]))
                        output.Add(x + (y * grid.Length));
            return output;
        }

        protected override void ParseWinlineDataGroupType(PaytableValues paytableValues, SymbolType[] symbols, ref WinlineData winlineData)
        {
            PaytableValues.Logic.Group group = default;

            if (bonusIndex == 2) //Extended plays bonus logic
                group = paytableValues.BonusesLogic[0].groups[0];
            else //MainGame logic
                group = paytableValues.MainLogic.groups[0];

            if (group.values.Contains(winlineData.symbol.ToString())) //Group check logic. 
                winlineData.symbol = SymbolTypeMapper.GetTypeFromName(group.key);
        }


        #region Additional Classes for Linked Prizes Parsing in FH
        public struct LinkedPrize
        {
            public int prize;
            public string kind;
        }

        private class Root
        {
            public Play play;
        }

        private class Play
        {
            public List<LinkedPrize> linked_prizes;
        }

        public static List<LinkedPrize> GetLinkedPrizes(string json)
        {
            var result = new List<LinkedPrize>();

            var root = JObject.Parse(json);

            // Navigate directly using keys
            var linkedPrizesToken =
                root["play"]?["freeplays"]?[0]?["play"]?["linked_prizes"];

            if (linkedPrizesToken == null)
                return result;

            foreach (var item in linkedPrizesToken)
            {
                result.Add(new LinkedPrize
                {
                    prize = item["prize"]?.Value<int>() ?? 0,
                    kind = item["kind"]?.Value<string>()
                });
            }

            return result;
        }
        #endregion
    }
}
