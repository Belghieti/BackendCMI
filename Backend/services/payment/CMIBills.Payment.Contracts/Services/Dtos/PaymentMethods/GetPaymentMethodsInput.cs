using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.Payment.PaymentMethods
{
    public abstract class GetPaymentMethodsInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public string? Name { get; set; }
        public string? Code { get; set; }
        public string? Description { get; set; }
        public string? Provider { get; set; }
        public bool? IsActive { get; set; }
        public decimal? MinAmountMin { get; set; }
        public decimal? MinAmountMax { get; set; }
        public decimal? MaxAmountMin { get; set; }
        public decimal? MaxAmountMax { get; set; }
        public decimal? TransactionFeeMin { get; set; }
        public decimal? TransactionFeeMax { get; set; }
        public string? SupportedCurrencies { get; set; }
        public string? RequiredFields { get; set; }
        public string? Configuration { get; set; }
        public string? ApiEndpoint { get; set; }
        public bool? TestMode { get; set; }
        public int? PriorityMin { get; set; }
        public int? PriorityMax { get; set; }
        public string? IconUrl { get; set; }

        public GetPaymentMethodsInputBase()
        {

        }
    }
}