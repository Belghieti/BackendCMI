using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Bills
{
    public abstract class BillCreateDtoBase
    {
        public Guid BillerId { get; set; }
        [Required]
        public string Reference { get; set; } = null!;
        [Required]
        public string ExternalReference { get; set; } = null!;
        [Required]
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public string? Category { get; set; }
        public string? Currency { get; set; }
        public string? Priority { get; set; }
        public string? Status { get; set; }
        public string? FtouratiId { get; set; }
        public DateTime SyncDate { get; set; }
        public bool IsActive { get; set; }
        public string? Notes { get; set; }
    }
}