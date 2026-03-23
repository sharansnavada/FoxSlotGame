using System.Collections.Generic;

namespace FH
{
    [System.Serializable]
    public struct FH_WinlineControllerData
    {
        public List<PaytableValues.Logic.LineMatchPattern> lineMatchPattern;
        public bool bonusTriggering;
        //public bool introOnly;
    }
}
