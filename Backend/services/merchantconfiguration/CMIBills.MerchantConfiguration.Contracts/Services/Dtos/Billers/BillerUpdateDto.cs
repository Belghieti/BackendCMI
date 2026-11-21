using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.Billers
{
    public abstract class BillerUpdateDtoBase : IHasConcurrencyStamp
    {
        public Guid ActorId { get; set; }
        [Required]
        [StringLength(BillerConsts.BusinessTypeMaxLength)]
        public string BusinessType { get; set; } = null!;
        [Required]
        [StringLength(BillerConsts.VatNumberMaxLength)]
        public string VatNumber { get; set; } = null!;
        [Required]
        [StringLength(BillerConsts.BankAccountNumberMaxLength)]
        public string BankAccountNumber { get; set; } = null!;
        [Required]
        [StringLength(BillerConsts.BankNameMaxLength)]
        public string BankName { get; set; } = null!;
        [Required]
        [StringLength(BillerConsts.IbanMaxLength)]
        public string Iban { get; set; } = null!;
        [Required]
        [StringLength(BillerConsts.SwiftMaxLength)]
        public string Swift { get; set; } = null!;
        [Required]
        public decimal CreditLimit { get; set; }
        [Required]
        public int PaymentTerms { get; set; }
        [Required]
        public DateTime ContractStartDate { get; set; }
        [Required]
        public DateTime ContractEndDate { get; set; }
        [Required]
        public decimal CommissionRate { get; set; }
        [Required]
        [StringLength(BillerConsts.RiskLevelMaxLength)]
        public string RiskLevel { get; set; } = null!;
        [Required]
        [StringLength(BillerConsts.KycStatusMaxLength)]
        public string KycStatus { get; set; } = null!;
        [Required]
        [StringLength(BillerConsts.FatouratiIdMaxLength)]
        public string FatouratiId { get; set; } = null!;
        public Guid ParentActorId { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}