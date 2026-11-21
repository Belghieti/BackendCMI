using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.MenuLines
{
    public abstract class MenuLineUpdateDtoBase : IHasConcurrencyStamp
    {
        [Required]
        public string Name { get; set; } = null!;
        [Required]
        public string Code { get; set; } = null!;
        [Required]
        public string DisplayName { get; set; } = null!;
        public string? Icon { get; set; }
        public int Order { get; set; }
        public string? Route { get; set; }
        public string? PermissionName { get; set; }
        public bool IsActive { get; set; }
        public bool IsGroup { get; set; }
        public int? ParentId { get; set; }

        /// <summary>
        /// Optional payment-mode gate (TPE_PUSH / EXTRACTIVE / DECLARATIVE). NULL = not mode-gated.
        /// Validated on write against <see cref="MenuLinePaymentModeCodes"/>.
        /// </summary>
        public string? PaymentModeCode { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}