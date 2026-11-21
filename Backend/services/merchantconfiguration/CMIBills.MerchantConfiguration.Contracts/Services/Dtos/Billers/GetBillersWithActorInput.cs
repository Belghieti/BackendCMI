using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

namespace CMIBills.MerchantConfiguration.Services.Dtos.Billers
{
    public class GetBillersWithActorInput : PagedAndSortedResultRequestDto
    {
        // Actor filters
        public string? FilterText { get; set; }
        public string? Name { get; set; }
        public string? Code { get; set; }
        public string? Description { get; set; }
        public bool? IsActive { get; set; }

        // Biller-specific filters
        public string? BusinessType { get; set; }
        public string? VatNumber { get; set; }
        public string? BankAccountNumber { get; set; }
        public string? BankName { get; set; }
        public string? Iban { get; set; }
        public string? Swift { get; set; }
        public decimal? CreditLimitMin { get; set; }
        public decimal? CreditLimitMax { get; set; }
        public int? PaymentTermsMin { get; set; }
        public int? PaymentTermsMax { get; set; }
        public DateTime? ContractStartDateMin { get; set; }
        public DateTime? ContractStartDateMax { get; set; }
        public DateTime? ContractEndDateMin { get; set; }
        public DateTime? ContractEndDateMax { get; set; }
        public decimal? CommissionRateMin { get; set; }
        public decimal? CommissionRateMax { get; set; }
        public string? RiskLevel { get; set; }
        public string? KycStatus { get; set; }
        public string? FatouratiId { get; set; }
        public Guid? ParentActorId { get; set; }
    }
}
