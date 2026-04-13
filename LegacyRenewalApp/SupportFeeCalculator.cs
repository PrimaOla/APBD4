namespace LegacyRenewalApp
{
    public class SupportFeeCalculator
    {
        public SupportFeeResult Calculate(string normalizedPlanCode, bool includePremiumSupport)
        {
            if (!includePremiumSupport)
            {
                return new SupportFeeResult(0m, string.Empty);
            }

            decimal supportFee = 0m;

            if (normalizedPlanCode == "START")
            {
                supportFee = 250m;
            }
            else if (normalizedPlanCode == "PRO")
            {
                supportFee = 400m;
            }
            else if (normalizedPlanCode == "ENTERPRISE")
            {
                supportFee = 700m;
            }

            return new SupportFeeResult(supportFee, "premium support included; ");
        }
    }
}