using System.Collections.Generic;
using ScriptsSharedByGames.Utils;

namespace FH
{
    public class FH_FreeplaysData : FreeplaysData
    {
        public int[] awards;
        public List<List<List<int>>> prizes;
        public int rawPlayPrize;


		public override string ToString() => $"{base.ToString()}\nrawPlayPrize: {rawPlayPrize}\nawards: {awards.Print("\n")}\nprizes: {prizes.Print("\n")}";
	}
}
