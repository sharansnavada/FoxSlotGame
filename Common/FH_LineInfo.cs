using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace FH
{
    public class FH_LineInfo : MonoBehaviour
    {
        [SerializeField] TextMeshPro lineInfoText;
        [SerializeField] TextMeshPro lineInfoText2;

        private const string GOOD_LUCK = "Boa Sorte!";
        private const string LINE = "Linha: ";
        private const string WIN = " Ganhos: ";
        private const string TOTAL_WIN = "Ganho Total : ";
        private const string WAYS_WIN = "Ganhos por Combinação : ";

        public void ShowGoodLuck()
        {
            lineInfoText.text = GOOD_LUCK;
            lineInfoText2.text = GOOD_LUCK;
        }

        public void ShowSingleLineText(int lineId, int lineWin)
        {
            lineInfoText.text = LINE + lineId + WIN + PulltabsUtility.FormatCash(lineWin);
            lineInfoText2.text = LINE + lineId + WIN + PulltabsUtility.FormatCash(lineWin);
        }

        public void ShowTotalWin(int wayscount, string totalWin)
        {
            lineInfoText.text = WAYS_WIN /*+ wayscount + WIN*/ + totalWin;
            lineInfoText2.text = WAYS_WIN /*+ wayscount + WIN*/ + totalWin;
        }

        public void ShowWayWin(int totalWayWin)
        {
            lineInfoText.text = TOTAL_WIN + PulltabsUtility.FormatCash(totalWayWin);
            lineInfoText2.text = TOTAL_WIN + PulltabsUtility.FormatCash(totalWayWin);
        }

        public void ClearLineText()
        {
            lineInfoText.text = string.Empty;
            lineInfoText2.text = string.Empty;
        }

    }
}

