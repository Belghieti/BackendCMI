using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq.Dynamic.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using CMIBills.MerchantConfiguration.Permissions;
using CMIBills.MerchantConfiguration.Bills;
using CMIBills.MerchantConfiguration.Services.Authorization;

namespace CMIBills.MerchantConfiguration.Bills
{

    [IgnoreAntiforgeryToken]
    public abstract class BillsAppServiceBase : ApplicationService
    {

        protected IBillRepository _billRepository;
        protected BillManager _billManager;

        public BillsAppServiceBase(IBillRepository billRepository, BillManager billManager)
        {

            _billRepository = billRepository;
            _billManager = billManager;

        }
        [Authorize(MerchantConfigurationPermissions.Bills.Default)]

        public virtual async Task<PagedResultDto<BillDto>> GetListAsync(GetBillsInput input)
        {
            var totalCount = await _billRepository.GetCountAsync(input.FilterText, input.BillerId, input.Reference, input.ExternalReference, input.Name, input.Description, input.Category, input.Currency, input.Priority, input.Status, input.FtouratiId, input.SyncDateMin, input.SyncDateMax, input.IsActive, input.Notes);
            var items = await _billRepository.GetListAsync(input.FilterText, input.BillerId, input.Reference, input.ExternalReference, input.Name, input.Description, input.Category, input.Currency, input.Priority, input.Status, input.FtouratiId, input.SyncDateMin, input.SyncDateMax, input.IsActive, input.Notes, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<BillDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<Bill>, List<BillDto>>(items)
            };
        }
        [Authorize(MerchantConfigurationPermissions.Bills.Default)]

        public virtual async Task<BillDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<Bill, BillDto>(await _billRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.Bills.Delete)]
        [IgnoreAntiforgeryToken]
        // F-17: the READ of this entity was gated and the WRITE was not (sweep rows 7 and 13).
        [RequireActorAccess(EntityKind = ActorEntityKind.Bill)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _billRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.Bills.Create)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<BillDto> CreateAsync(BillCreateDto input)
        {

            var bill = await _billManager.CreateAsync(
            input.BillerId, input.Reference, input.ExternalReference, input.Name, input.SyncDate, input.IsActive, input.Description, input.Category, input.Currency, input.Priority, input.Status, input.FtouratiId, input.Notes
            );

            return ObjectMapper.Map<Bill, BillDto>(bill);
        }

        [Authorize(MerchantConfigurationPermissions.Bills.Edit)]
        [IgnoreAntiforgeryToken]
        // F-17: the READ of this entity was gated and the WRITE was not (sweep rows 7 and 13).
        [RequireActorAccess(EntityKind = ActorEntityKind.Bill)]
        public virtual async Task<BillDto> UpdateAsync(Guid id, BillUpdateDto input)
        {

            var bill = await _billManager.UpdateAsync(
            id,
            input.BillerId, input.Reference, input.ExternalReference, input.Name, input.SyncDate, input.IsActive, input.Description, input.Category, input.Currency, input.Priority, input.Status, input.FtouratiId, input.Notes, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<Bill, BillDto>(bill);
        }
    }
}