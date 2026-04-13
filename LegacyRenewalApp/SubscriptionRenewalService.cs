using System;

namespace LegacyRenewalApp
{
    public class SubscriptionRenewalService
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly ISubscriptionPlanRepository _planRepository;
        private readonly IBillingGateway _billingGateway;
        private readonly RenewalRequestValidator _requestValidator;
        private readonly DiscountCalculator _discountCalculator;
        private readonly SupportFeeCalculator _supportFeeCalculator;
        private readonly PaymentFeeCalculator _paymentFeeCalculator;
        private readonly TaxCalculator _taxCalculator;

            public SubscriptionRenewalService()
                : this(
                    new CustomerRepository(),
                    new SubscriptionPlanRepository(),
                    new LegacyBillingGatewayAdapter(),
                    new RenewalRequestValidator(),
                    new DiscountCalculator(),
                    new SupportFeeCalculator(), 
                    new PaymentFeeCalculator(), 
                    new TaxCalculator())
            {
            }

            public SubscriptionRenewalService(
                ICustomerRepository customerRepository,
                ISubscriptionPlanRepository planRepository,
                IBillingGateway billingGateway, 
                RenewalRequestValidator requestValidator, 
                DiscountCalculator discountCalculator,
                SupportFeeCalculator supportFeeCalculator, 
                PaymentFeeCalculator paymentFeeCalculator, 
                TaxCalculator taxCalculator)
            {
                _customerRepository = customerRepository;
                _planRepository = planRepository;
                _billingGateway = billingGateway;
                _requestValidator = requestValidator;
                _discountCalculator = discountCalculator;
                _supportFeeCalculator = supportFeeCalculator;
                _paymentFeeCalculator = paymentFeeCalculator;
                _taxCalculator = taxCalculator;
            }

        public RenewalInvoice CreateRenewalInvoice(
            int customerId,
            string planCode,
            int seatCount,
            string paymentMethod,
            bool includePremiumSupport,
            bool useLoyaltyPoints)
        {
            var request = new RenewalRequest(
                customerId,
                planCode, 
                seatCount, 
                paymentMethod, 
                includePremiumSupport, 
                useLoyaltyPoints
            );

            _requestValidator.Validate(request); 

            var normalizedPlanCode = RenewalInputNormalizer.NormalizePlanCode(request.PlanCode);
            var normalizedPaymentMethod = RenewalInputNormalizer.NormalizePaymentMethod(request.PaymentMethod);

            var customer = _customerRepository.GetById(customerId);
            if (customer == null)
            throw new ArgumentException($"Customer with id {customerId} does not exist");

            if (!customer.IsActive)
            throw new InvalidOperationException("Inactive customers cannot renew subscriptions");

            var plan = _planRepository.GetByCode(normalizedPlanCode);
            if (plan == null)
            throw new ArgumentException($"Plan with code {normalizedPlanCode} does not exist");


            decimal baseAmount = (plan.MonthlyPricePerSeat * seatCount * 12m) + plan.SetupFee;

            var discountResult = _discountCalculator.Calculate(
                customer,
                plan,
                seatCount,
                baseAmount,
                useLoyaltyPoints);

            decimal discountAmount = discountResult.DiscountAmount;
            string notes = discountResult.Notes;

            decimal subtotalAfterDiscount = baseAmount - discountAmount;
            if (subtotalAfterDiscount < 300m)
            {
                subtotalAfterDiscount = 300m;
                notes += "minimum discounted subtotal applied; ";
            }

            var supportFeeResult = _supportFeeCalculator.Calculate(normalizedPlanCode, includePremiumSupport);
            decimal supportFee = supportFeeResult.SupportFee;
            notes += supportFeeResult.Notes;

            var paymentFeeResult = _paymentFeeCalculator.Calculate(
            normalizedPaymentMethod,
            subtotalAfterDiscount,
            supportFee);

            decimal paymentFee = paymentFeeResult.PaymentFee;
            notes += paymentFeeResult.Notes;

            decimal taxAmount = _taxCalculator.Calculate(
                subtotalAfterDiscount,
                supportFee,
                paymentFee,
                customer.Country);

            decimal taxBase = subtotalAfterDiscount + supportFee + paymentFee;
            decimal finalAmount = taxBase + taxAmount;

            if (finalAmount < 500m)
            {
                finalAmount = 500m;
                notes += "minimum invoice amount applied; ";
            }

            var invoice = new RenewalInvoice
            {
                InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{customerId}-{normalizedPlanCode}",
                CustomerName = customer.FullName,
                PlanCode = normalizedPlanCode,
                PaymentMethod = normalizedPaymentMethod,
                SeatCount = seatCount,
                BaseAmount = Math.Round(baseAmount, 2, MidpointRounding.AwayFromZero),
                DiscountAmount = Math.Round(discountAmount, 2, MidpointRounding.AwayFromZero),
                SupportFee = Math.Round(supportFee, 2, MidpointRounding.AwayFromZero),
                PaymentFee = Math.Round(paymentFee, 2, MidpointRounding.AwayFromZero),
                TaxAmount = Math.Round(taxAmount, 2, MidpointRounding.AwayFromZero),
                FinalAmount = Math.Round(finalAmount, 2, MidpointRounding.AwayFromZero),
                Notes = notes.Trim(),
                GeneratedAt = DateTime.UtcNow
            };

            _billingGateway.SaveInvoice(invoice);

            if (!string.IsNullOrWhiteSpace(customer.Email))
            {
                string subject = "Subscription renewal invoice";
                string body =
                    $"Hello {customer.FullName}, your renewal for plan {normalizedPlanCode} " +
                    $"has been prepared. Final amount: {invoice.FinalAmount:F2}.";

                _billingGateway.SendEmail(customer.Email, subject, body);
            }

            return invoice;
        }
    }
}
