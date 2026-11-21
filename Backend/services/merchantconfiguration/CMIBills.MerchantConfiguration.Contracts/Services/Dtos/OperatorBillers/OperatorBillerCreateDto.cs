using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.OperatorBillers
{
    public abstract class OperatorBillerCreateDtoBase
    {
        public Guid OperatorId { get; set; }
        public Guid BillerId { get; set; }
        [Required]
        [StringLength(OperatorBillerConsts.RelationshipTypeMaxLength)]
        public string RelationshipType { get; set; } = null!;
        [Required]
        public DateTime StartDate { get; set; }
        [Required]
        public DateTime EndDate { get; set; }
        [Required]
        public bool IsActive { get; set; }
    }
}