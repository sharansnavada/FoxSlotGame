namespace FH
{
    public class FH_PaytableFilterHandler : FH_PaytableFilterHandlerBase<PaytableValues>
    {
        public FH_PaytableFilterHandler(string formIDFilter): base(formIDFilter){}
        protected override bool PaytableValidation(PaytableValues paytable)
        {
            return paytable.FormId.Contains(formIDFilter);
        }
    }
}
