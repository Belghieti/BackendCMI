using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.OperatorBillers
{
    public abstract class OperatorBillerUpdateDtoBase : IHasConcurrencyStamp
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

        public string ConcurrencyStamp { get; set; } = null!;
    }
}