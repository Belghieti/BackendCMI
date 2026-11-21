using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;

namespace CMIBills.Payment.PaymentMethods
{
    public abstract class PaymentMethodDtoBase : FullAuditedEntityDto<Guid>
    {
        public string Name { get; set; } = null!;
        public string Code { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string Provider { get; set; } = null!;
        public bool IsActive { get; set; }
        public decimal MinAmount { get; set; }
        public decimal MaxAmount { get; set; }
        public decimal TransactionFee { get; set; }
        public string SupportedCurrencies { get; set; } = null!;
        public string RequiredFields { get; set; } = null!;
        public string Configuration { get; set; } = null!;
        public string ApiEndpoint { get; set; } = null!;
        public bool TestMode { get; set; }
        public int Priority { get; set; }
        public string IconUrl { get; set; } = null!;

    }
}