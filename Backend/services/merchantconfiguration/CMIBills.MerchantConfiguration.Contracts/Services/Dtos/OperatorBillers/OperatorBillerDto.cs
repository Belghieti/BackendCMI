using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.OperatorBillers
{
    public abstract class OperatorBillerDtoBase : AuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public Guid OperatorId { get; set; }
        public Guid BillerId { get; set; }
        public string RelationshipType { get; set; } = null!;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;

    }
}