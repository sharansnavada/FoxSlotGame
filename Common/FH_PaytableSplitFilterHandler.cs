namespace FH
{
    public class FH_PaytableSplitFilterHandler : FH_PaytableFilterHandlerBase<PaytableSplitValues>
    {
        public FH_PaytableSplitFilterHandler(string formIDFilter): base(formIDFilter){}
        protected override bool PaytableValidation(PaytableSplitValues paytable)
        {
            return paytable.FormId.Contains(formIDFilter);
        }
    }
}
