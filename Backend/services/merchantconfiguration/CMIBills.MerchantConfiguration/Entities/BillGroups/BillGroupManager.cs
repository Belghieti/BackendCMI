using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.BillGroups
{
    public abstract class BillGroupManagerBase : DomainService
    {
        protected IBillGroupRepository _billGroupRepository;

        public BillGroupManagerBase(IBillGroupRepository billGroupRepository)
        {
            _billGroupRepository = billGroupRepository;
        }

        public virtual async Task<BillGroup> CreateAsync(
        string code, Guid billId, bool isActive, string? billCode = null, string? billerCode = null, string? name = null)
        {
            Check.NotNullOrWhiteSpace(code, nameof(code));

            var billGroup = new BillGroup(

             code, billId, isActive, billCode, billerCode, name
             );

            return await _billGroupRepository.InsertAsync(billGroup);
        }

        public virtual async Task<BillGroup> UpdateAsync(
            int id,
            string code, Guid billId, bool isActive, string? billCode = null, string? billerCode = null, string? name = null, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(code, nameof(code));

            var billGroup = await _billGroupRepository.GetAsync(id);

            billGroup.Code = code;
            billGroup.BillId = billId;
            billGroup.IsActive = isActive;
            billGroup.BillCode = billCode;
            billGroup.BillerCode = billerCode;
            billGroup.Name = name;

            billGroup.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _billGroupRepository.UpdateAsync(billGroup);
        }

    }
}