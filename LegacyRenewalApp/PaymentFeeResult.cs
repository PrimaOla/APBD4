namespace LegacyRenewalApp
{
    public class PaymentFeeResult
    {
        public decimal PaymentFee { get; }
        public string Notes { get; }

        public PaymentFeeResult(decimal paymentFee, string notes)
        {
            PaymentFee = paymentFee;
            Notes = notes;
        }
    }
}