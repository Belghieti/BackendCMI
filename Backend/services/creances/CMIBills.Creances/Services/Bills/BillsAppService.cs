using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq.Dynamic.Core;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using CMIBills.Creances.Permissions;
using CMIBills.Creances.Bills;

namespace CMIBills.Creances.Bills
{

    [Authorize(CreancesPermissions.Bills.Default)]
    public abstract class BillsAppServiceBase : ApplicationService
    {

        protected IBillRepository _billRepository;
        protected BillManager _billManager;

        public BillsAppServiceBase(IBillRepository billRepository, BillManager billManager)
        {

            _billRepository = billRepository;
            _billManager = billManager;

        }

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

        public virtual async Task<BillDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<Bill, BillDto>(await _billRepository.GetAsync(id));
        }

        [Authorize(CreancesPermissions.Bills.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _billRepository.DeleteAsync(id);
        }

        [Authorize(CreancesPermissions.Bills.Create)]
        public virtual async Task<BillDto> CreateAsync(BillCreateDto input)
        {

            var bill = await _billManager.CreateAsync(
            input.BillerId, input.Reference, input.ExternalReference, input.Name, input.Description, input.Category, input.Currency, input.Priority, input.Status, input.FtouratiId, input.SyncDate, input.IsActive, input.Notes
            );

            return ObjectMapper.Map<Bill, BillDto>(bill);
        }

        [Authorize(CreancesPermissions.Bills.Edit)]
        public virtual async Task<BillDto> UpdateAsync(Guid id, BillUpdateDto input)
        {

            var bill = await _billManager.UpdateAsync(
            id,
            input.BillerId, input.Reference, input.ExternalReference, input.Name, input.Description, input.Category, input.Currency, input.Priority, input.Status, input.FtouratiId, input.SyncDate, input.IsActive, input.Notes
            );

            return ObjectMapper.Map<Bill, BillDto>(bill);
        }
    }
}