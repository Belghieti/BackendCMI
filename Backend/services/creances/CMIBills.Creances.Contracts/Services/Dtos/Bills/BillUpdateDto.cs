using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.Creances.Bills
{
    public abstract class BillUpdateDtoBase
    {
        public Guid BillerId { get; set; }
        [Required]
        [StringLength(BillConsts.ReferenceMaxLength)]
        public string Reference { get; set; } = null!;
        [Required]
        [StringLength(BillConsts.ExternalReferenceMaxLength)]
        public string ExternalReference { get; set; } = null!;
        [Required]
        [StringLength(BillConsts.NameMaxLength)]
        public string Name { get; set; } = null!;
        [Required]
        public string Description { get; set; } = null!;
        [Required]
        [StringLength(BillConsts.CategoryMaxLength)]
        public string Category { get; set; } = null!;
        [Required]
        [StringLength(BillConsts.CurrencyMaxLength)]
        public string Currency { get; set; } = null!;
        [Required]
        [StringLength(BillConsts.PriorityMaxLength)]
        public string Priority { get; set; } = null!;
        [Required]
        [StringLength(BillConsts.StatusMaxLength)]
        public string Status { get; set; } = null!;
        [Required]
        [StringLength(BillConsts.FtouratiIdMaxLength)]
        public string FtouratiId { get; set; } = null!;
        [Required]
        public DateTime SyncDate { get; set; }
        [Required]
        public bool IsActive { get; set; }
        [Required]
        public string Notes { get; set; } = null!;

    }
}