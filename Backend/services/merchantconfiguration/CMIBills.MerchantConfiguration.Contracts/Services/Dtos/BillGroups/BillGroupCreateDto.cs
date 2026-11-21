using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.BillGroups
{
    public abstract class BillGroupCreateDtoBase
    {
        [Required]
        public string Code { get; set; } = null!;
        public Guid BillId { get; set; }
        public string? BillCode { get; set; }
        public string? BillerCode { get; set; }
        public string? Name { get; set; }
        public bool IsActive { get; set; } = true;
    }
}