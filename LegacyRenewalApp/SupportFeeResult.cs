namespace LegacyRenewalApp
{
    public class SupportFeeResult
    {
        public decimal SupportFee { get; }
        public string Notes { get; }

        public SupportFeeResult(decimal supportFee, string notes)
        {
            SupportFee = supportFee;
            Notes = notes;
        }
    }
}