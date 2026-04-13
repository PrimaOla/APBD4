using System;
using LegacyRenewalApp;
using Xunit;

namespace LegacyRenewalApp.Tests
{
    public class SubscriptionRenewalServiceTests
    {
        private readonly SubscriptionRenewalService _service = new();

        [Fact]
        public void CreateRenewalInvoice_ShouldThrow_WhenCustomerIdIsNotPositive()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                _service.CreateRenewalInvoice(0, "PRO", 5, "CARD", false, false));

            Assert.Equal("Customer id must be positive", ex.Message);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldThrow_WhenPlanCodeIsEmpty()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                _service.CreateRenewalInvoice(1, "   ", 5, "CARD", false, false));

            Assert.Equal("Plan code is required", ex.Message);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldThrow_WhenSeatCountIsNotPositive()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                _service.CreateRenewalInvoice(1, "PRO", 0, "CARD", false, false));

            Assert.Equal("Seat count must be positive", ex.Message);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldThrow_WhenPaymentMethodIsEmpty()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                _service.CreateRenewalInvoice(1, "PRO", 5, "   ", false, false));

            Assert.Equal("Payment method is required", ex.Message);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldThrow_WhenPaymentMethodIsUnsupported()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                _service.CreateRenewalInvoice(1, "PRO", 5, "BLIK", false, false));

            Assert.Equal("Unsupported payment method", ex.Message);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldThrow_WhenCustomerDoesNotExist()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                _service.CreateRenewalInvoice(999, "PRO", 5, "CARD", false, false));

            Assert.Equal("Customer with id 999 does not exist", ex.Message);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldThrow_WhenPlanDoesNotExist()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                _service.CreateRenewalInvoice(1, "ULTRA", 5, "CARD", false, false));

            Assert.Equal("Plan with code ULTRA does not exist", ex.Message);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldThrow_WhenCustomerIsInactive()
        {
            CustomerRepository.Database[99] = new Customer
            {
                Id = 99,
                FullName = "Inactive Customer",
                Email = "inactive@example.com",
                Segment = "Standard",
                Country = "Poland",
                YearsWithCompany = 1,
                LoyaltyPoints = 0,
                IsActive = false
            };

            var ex = Assert.Throws<InvalidOperationException>(() =>
                _service.CreateRenewalInvoice(99, "PRO", 5, "CARD", false, false));

            Assert.Equal("Inactive customers cannot renew subscriptions", ex.Message);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldCreateExpectedInvoice_ForConsumerScenario()
        {
            var invoice = _service.CreateRenewalInvoice(
                customerId: 3,
                planCode: "PRO",
                seatCount: 18,
                paymentMethod: "CARD",
                includePremiumSupport: true,
                useLoyaltyPoints: true);

            Assert.Equal("John Smith", invoice.CustomerName);
            Assert.Equal("PRO", invoice.PlanCode);
            Assert.Equal("CARD", invoice.PaymentMethod);
            Assert.Equal(18, invoice.SeatCount);

            Assert.Equal(19404.00m, invoice.BaseAmount);
            Assert.Equal(5245.04m, invoice.DiscountAmount);
            Assert.Equal(400.00m, invoice.SupportFee);
            Assert.Equal(291.18m, invoice.PaymentFee);
            Assert.Equal(2821.53m, invoice.TaxAmount);
            Assert.Equal(17671.67m, invoice.FinalAmount);

            Assert.Contains("platinum discount;", invoice.Notes);
            Assert.Contains("long-term loyalty discount;", invoice.Notes);
            Assert.Contains("small team discount;", invoice.Notes);
            Assert.Contains("loyalty points used: 200;", invoice.Notes);
            Assert.Contains("premium support included;", invoice.Notes);
            Assert.Contains("card payment fee;", invoice.Notes);

            Assert.StartsWith("INV-", invoice.InvoiceNumber);
            Assert.Contains("-3-PRO", invoice.InvoiceNumber);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldNormalizePlanCodeAndPaymentMethod()
        {
            var invoice = _service.CreateRenewalInvoice(
                customerId: 1,
                planCode: " pro ",
                seatCount: 2,
                paymentMethod: " invoice ",
                includePremiumSupport: false,
                useLoyaltyPoints: false);

            Assert.Equal("PRO", invoice.PlanCode);
            Assert.Equal("INVOICE", invoice.PaymentMethod);
            Assert.Contains("invoice payment;", invoice.Notes);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldApplyEducationDiscount_WhenPlanIsEligible()
        {
            var invoice = _service.CreateRenewalInvoice(
                customerId: 4,
                planCode: "PRO",
                seatCount: 5,
                paymentMethod: "INVOICE",
                includePremiumSupport: false,
                useLoyaltyPoints: false);

            Assert.Equal(5520.00m, invoice.BaseAmount);
            Assert.Equal(1269.60m, invoice.DiscountAmount);
            Assert.Contains("education discount;", invoice.Notes);
            Assert.Contains("basic loyalty discount;", invoice.Notes);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldApplySilverDiscount_AndBasicLoyaltyDiscount()
        {
            var invoice = _service.CreateRenewalInvoice(
                customerId: 5,
                planCode: "START",
                seatCount: 5,
                paymentMethod: "INVOICE",
                includePremiumSupport: false,
                useLoyaltyPoints: false);

            Assert.Equal(3060.00m, invoice.BaseAmount);
            Assert.Equal(244.80m, invoice.DiscountAmount);
            Assert.Contains("silver discount;", invoice.Notes);
            Assert.Contains("basic loyalty discount;", invoice.Notes);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldApplyGoldDiscount_AndMediumTeamDiscount_AndLoyaltyPoints()
        {
            var invoice = _service.CreateRenewalInvoice(
                customerId: 2,
                planCode: "PRO",
                seatCount: 20,
                paymentMethod: "BANK_TRANSFER",
                includePremiumSupport: false,
                useLoyaltyPoints: true);

            Assert.Equal(21540.00m, invoice.BaseAmount);
            Assert.Equal(4663.40m, invoice.DiscountAmount);
            Assert.Equal(168.77m, invoice.PaymentFee);
            Assert.Equal(3920.43m, invoice.TaxAmount);
            Assert.Equal(20965.80m, invoice.FinalAmount);

            Assert.Contains("gold discount;", invoice.Notes);
            Assert.Contains("basic loyalty discount;", invoice.Notes);
            Assert.Contains("medium team discount;", invoice.Notes);
            Assert.Contains("loyalty points used: 140;", invoice.Notes);
            Assert.Contains("bank transfer fee;", invoice.Notes);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldApplyLargeTeamDiscount()
        {
            var invoice = _service.CreateRenewalInvoice(
                customerId: 1,
                planCode: "START",
                seatCount: 50,
                paymentMethod: "INVOICE",
                includePremiumSupport: false,
                useLoyaltyPoints: false);

            Assert.Equal(29520.00m, invoice.BaseAmount);
            Assert.Equal(3542.40m, invoice.DiscountAmount);
            Assert.Contains("large team discount;", invoice.Notes);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldCapLoyaltyPointsAt200()
        {
            var invoice = _service.CreateRenewalInvoice(
                customerId: 3,
                planCode: "START",
                seatCount: 1,
                paymentMethod: "INVOICE",
                includePremiumSupport: false,
                useLoyaltyPoints: true);

            Assert.Contains("loyalty points used: 200;", invoice.Notes);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldApplyMinimumDiscountedSubtotal_WhenDiscountsGoTooLow()
        {
            var invoice = _service.CreateRenewalInvoice(
                customerId: 3,
                planCode: "START",
                seatCount: 1,
                paymentMethod: "INVOICE",
                includePremiumSupport: false,
                useLoyaltyPoints: true);

            Assert.Equal(708.00m, invoice.BaseAmount);
            Assert.Equal(355.76m, invoice.DiscountAmount);
            Assert.Equal(66.93m, invoice.TaxAmount);
            Assert.Equal(500.00m, invoice.FinalAmount);

            Assert.DoesNotContain("minimum discounted subtotal applied;", invoice.Notes);
            Assert.Contains("minimum invoice amount applied;", invoice.Notes);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldApplyPremiumSupportFee_ForStartPlan()
        {
            var invoice = _service.CreateRenewalInvoice(
                customerId: 1,
                planCode: "START",
                seatCount: 2,
                paymentMethod: "INVOICE",
                includePremiumSupport: true,
                useLoyaltyPoints: false);

            Assert.Equal(250.00m, invoice.SupportFee);
            Assert.Contains("premium support included;", invoice.Notes);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldApplyPremiumSupportFee_ForProPlan()
        {
            var invoice = _service.CreateRenewalInvoice(
                customerId: 1,
                planCode: "PRO",
                seatCount: 2,
                paymentMethod: "INVOICE",
                includePremiumSupport: true,
                useLoyaltyPoints: false);

            Assert.Equal(400.00m, invoice.SupportFee);
            Assert.Contains("premium support included;", invoice.Notes);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldApplyPremiumSupportFee_ForEnterprisePlan()
        {
            var invoice = _service.CreateRenewalInvoice(
                customerId: 1,
                planCode: "ENTERPRISE",
                seatCount: 2,
                paymentMethod: "INVOICE",
                includePremiumSupport: true,
                useLoyaltyPoints: false);

            Assert.Equal(700.00m, invoice.SupportFee);
            Assert.Contains("premium support included;", invoice.Notes);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldApplyPolandTaxRate()
        {
            var invoice = _service.CreateRenewalInvoice(
                customerId: 1,
                planCode: "START",
                seatCount: 2,
                paymentMethod: "INVOICE",
                includePremiumSupport: false,
                useLoyaltyPoints: false);

            Assert.Equal(298.08m, invoice.TaxAmount);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldApplyGermanyTaxRate()
        {
            var invoice = _service.CreateRenewalInvoice(
                customerId: 3,
                planCode: "START",
                seatCount: 2,
                paymentMethod: "INVOICE",
                includePremiumSupport: false,
                useLoyaltyPoints: false);

            Assert.Equal(192.07m, invoice.TaxAmount);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldApplyCzechRepublicTaxRate()
        {
            var invoice = _service.CreateRenewalInvoice(
                customerId: 4,
                planCode: "START",
                seatCount: 2,
                paymentMethod: "INVOICE",
                includePremiumSupport: false,
                useLoyaltyPoints: false);

            Assert.Equal(264.00m, invoice.TaxAmount);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldApplyNorwayTaxRate()
        {
            var invoice = _service.CreateRenewalInvoice(
                customerId: 5,
                planCode: "START",
                seatCount: 2,
                paymentMethod: "INVOICE",
                includePremiumSupport: false,
                useLoyaltyPoints: false);

            Assert.Equal(298.08m, invoice.TaxAmount);
        }

        [Fact]
        public void CreateRenewalInvoice_ShouldApplyDefaultTaxRate_ForUnknownCountry()
        {
            CustomerRepository.Database[100] = new Customer
            {
                Id = 100,
                FullName = "Default Tax Customer",
                Email = "defaulttax@example.com",
                Segment = "Standard",
                Country = "Spain",
                YearsWithCompany = 1,
                LoyaltyPoints = 0,
                IsActive = true
            };

            var invoice = _service.CreateRenewalInvoice(
                customerId: 100,
                planCode: "START",
                seatCount: 2,
                paymentMethod: "INVOICE",
                includePremiumSupport: false,
                useLoyaltyPoints: false);

            Assert.Equal(259.20m, invoice.TaxAmount);
        }
    }
}