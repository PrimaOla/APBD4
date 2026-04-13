namespace LegacyRenewalApp
{
    public static class RenewalInputNormalizer
    {
        public static string NormalizePlanCode(string planCode)
        {
            return planCode.Trim().ToUpperInvariant();
        }

        public static string NormalizePaymentMethod(string paymentMethod)
        {
            return paymentMethod.Trim().ToUpperInvariant();
        }
    }
}