using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using Volo.Abp;

namespace CMIBills.Reconciliation.Reconciliations
{
    public abstract class ReconciliationBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; protected set; }

        // ?? External system or partner (CMI, FATOURATI, BANK, etc.)
        public string SourceSystem { get; protected set; }

        // ?? Unique batch code or reference
        public string BatchCode { get; protected set; }

        // ?? Date of reconciliation
        public DateTime ReconciliationDate { get; protected set; }

        // ?? Aggregated totals
        public decimal TotalInternalAmount { get; protected set; }
        public decimal TotalExternalAmount { get; protected set; }

        // ?? Summary counts
        public int MatchedCount { get; protected set; }
        public int UnmatchedCount { get; protected set; }

        // ?? Current status: PENDING / COMPLETED / FAILED
        public string Status { get; protected set; }


        protected ReconciliationBase()
        {
        }

        protected ReconciliationBase(
            Guid id,
            string sourceSystem,
            string batchCode,
            DateTime reconciliationDate,
            decimal totalInternalAmount,
            decimal totalExternalAmount,
            int matchedCount,
            int unmatchedCount,
            string status)
            : base(id)
        {
            SourceSystem = sourceSystem;
            BatchCode = batchCode;
            ReconciliationDate = reconciliationDate;
            TotalInternalAmount = totalInternalAmount;
            TotalExternalAmount = totalExternalAmount;
            MatchedCount = matchedCount;
            UnmatchedCount = unmatchedCount;
            Status = status;
        }


    }
}