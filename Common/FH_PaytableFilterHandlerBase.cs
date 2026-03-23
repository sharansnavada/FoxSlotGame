using System.Collections.Generic;

namespace FH
{
    using System;

    public abstract class FH_PaytableFilterHandlerBase<PAYTABLE> where PAYTABLE: class
    {
        protected string formIDFilter;
        private List<PAYTABLE> paytableValuesAuxList = new List<PAYTABLE>();
        private PAYTABLE[] paytableValues;
        public PAYTABLE[] PaytableValues=> paytableValues;
        public FH_PaytableFilterHandlerBase(string formIDFilter)
        {
            this.formIDFilter = formIDFilter;
        }

        public void Update(PAYTABLE[] paytable)
        {
            int count = 0;
            paytableValuesAuxList.Clear();

            for (int i = 0; i < paytable.Length; i++)
            {
                if(PaytableValidation(paytable[i]))
                {
                    paytableValuesAuxList.Add(paytable[i]);
                    count++;
                }
            }

            if(paytableValues == null) paytableValues = new PAYTABLE[count];
            else if(paytableValues.Length != count) Array.Resize(ref paytableValues, count);

            for (int i = 0; i < count; i++)
            {
                paytableValues[i] = paytableValuesAuxList[i];
            }
        }
        protected abstract bool PaytableValidation(PAYTABLE paytable);
    }
}
