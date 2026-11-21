using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.Billers
{
    public abstract class BillerDtoBase : FullAuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public Guid ActorId { get; set; }
        public string BusinessType { get; set; } = null!;
        public string VatNumber { get; set; } = null!;
        public string BankAccountNumber { get; set; } = null!;
        public string BankName { get; set; } = null!;
        public string Iban { get; set; } = null!;
        public string Swift { get; set; } = null!;
        public decimal CreditLimit { get; set; }
        public int PaymentTerms { get; set; }
        public DateTime ContractStartDate { get; set; }
        public DateTime ContractEndDate { get; set; }
        public decimal CommissionRate { get; set; }
        public string RiskLevel { get; set; } = null!;
        public string KycStatus { get; set; } = null!;
        public string FatouratiId { get; set; } = null!;
        public Guid ParentActorId { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;

    }
}