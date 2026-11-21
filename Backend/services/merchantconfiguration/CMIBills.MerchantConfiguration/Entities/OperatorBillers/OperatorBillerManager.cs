using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.OperatorBillers
{
    public abstract class OperatorBillerManagerBase : DomainService
    {
        protected IOperatorBillerRepository _operatorBillerRepository;

        public OperatorBillerManagerBase(IOperatorBillerRepository operatorBillerRepository)
        {
            _operatorBillerRepository = operatorBillerRepository;
        }

        public virtual async Task<OperatorBiller> CreateAsync(
        Guid operatorId, Guid billerId, string relationshipType, DateTime startDate, DateTime endDate, bool isActive)
        {
            Check.NotNullOrWhiteSpace(relationshipType, nameof(relationshipType));
            Check.Length(relationshipType, nameof(relationshipType), OperatorBillerConsts.RelationshipTypeMaxLength);
            Check.NotNull(startDate, nameof(startDate));
            Check.NotNull(endDate, nameof(endDate));

            var operatorBiller = new OperatorBiller(
             GuidGenerator.Create(),
             operatorId, billerId, relationshipType, startDate, endDate, isActive
             );

            return await _operatorBillerRepository.InsertAsync(operatorBiller);
        }

        public virtual async Task<OperatorBiller> UpdateAsync(
            Guid id,
            Guid operatorId, Guid billerId, string relationshipType, DateTime startDate, DateTime endDate, bool isActive, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(relationshipType, nameof(relationshipType));
            Check.Length(relationshipType, nameof(relationshipType), OperatorBillerConsts.RelationshipTypeMaxLength);
            Check.NotNull(startDate, nameof(startDate));
            Check.NotNull(endDate, nameof(endDate));

            var operatorBiller = await _operatorBillerRepository.GetAsync(id);

            operatorBiller.OperatorId = operatorId;
            operatorBiller.BillerId = billerId;
            operatorBiller.RelationshipType = relationshipType;
            operatorBiller.StartDate = startDate;
            operatorBiller.EndDate = endDate;
            operatorBiller.IsActive = isActive;

            operatorBiller.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _operatorBillerRepository.UpdateAsync(operatorBiller);
        }

    }
}