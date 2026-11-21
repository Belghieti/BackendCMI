using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.Payment.PaymentMethods
{
    public abstract class PaymentMethodUpdateDtoBase
    {
        [Required]
        [StringLength(PaymentMethodConsts.NameMaxLength)]
        public string Name { get; set; } = null!;
        [Required]
        [StringLength(PaymentMethodConsts.CodeMaxLength)]
        public string Code { get; set; } = null!;
        [Required]
        public string Description { get; set; } = null!;
        [Required]
        [StringLength(PaymentMethodConsts.ProviderMaxLength)]
        public string Provider { get; set; } = null!;
        [Required]
        public bool IsActive { get; set; }
        [Required]
        public decimal MinAmount { get; set; }
        [Required]
        public decimal MaxAmount { get; set; }
        [Required]
        public decimal TransactionFee { get; set; }
        [Required]
        public string SupportedCurrencies { get; set; } = null!;
        [Required]
        public string RequiredFields { get; set; } = null!;
        [Required]
        public string Configuration { get; set; } = null!;
        [Required]
        [StringLength(PaymentMethodConsts.ApiEndpointMaxLength)]
        public string ApiEndpoint { get; set; } = null!;
        [Required]
        public bool TestMode { get; set; }
        [Required]
        public int Priority { get; set; }
        [Required]
        [StringLength(PaymentMethodConsts.IconUrlMaxLength)]
        public string IconUrl { get; set; } = null!;

    }
}