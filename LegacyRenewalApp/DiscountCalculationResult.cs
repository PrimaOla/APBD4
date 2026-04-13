namespace LegacyRenewalApp
{
    public class DiscountCalculationResult
    {
        public decimal DiscountAmount { get; }
        public string Notes { get; }

        public DiscountCalculationResult(decimal discountAmount, string notes)
        {
            DiscountAmount = discountAmount;
            Notes = notes;
        }
    }
}