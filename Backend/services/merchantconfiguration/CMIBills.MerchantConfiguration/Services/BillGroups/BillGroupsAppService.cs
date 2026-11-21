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
using CMIBills.MerchantConfiguration.BillGroups;
using MiniExcelLibs;
using Volo.Abp.Content;
using Volo.Abp.Authorization;
using Volo.Abp.Caching;
using Microsoft.Extensions.Caching.Distributed;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.BillGroups
{

    [IgnoreAntiforgeryToken]
    public abstract class BillGroupsAppServiceBase : ApplicationService
    {
        protected IDistributedCache<BillGroupDownloadTokenCacheItem, string> _downloadTokenCache;
        protected IBillGroupRepository _billGroupRepository;
        protected BillGroupManager _billGroupManager;

        public BillGroupsAppServiceBase(IBillGroupRepository billGroupRepository, BillGroupManager billGroupManager, IDistributedCache<BillGroupDownloadTokenCacheItem, string> downloadTokenCache)
        {
            _downloadTokenCache = downloadTokenCache;
            _billGroupRepository = billGroupRepository;
            _billGroupManager = billGroupManager;

        }

        [Authorize(MerchantConfigurationPermissions.BillGroups.Default)]
        public virtual async Task<PagedResultDto<BillGroupDto>> GetListAsync(GetBillGroupsInput input)
        {
            var totalCount = await _billGroupRepository.GetCountAsync(input.FilterText, input.Code, input.BillId, input.BillCode, input.BillerCode, input.Name, input.IsActive);
            var items = await _billGroupRepository.GetListAsync(input.FilterText, input.Code, input.BillId, input.BillCode, input.BillerCode, input.Name, input.IsActive, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<BillGroupDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<BillGroup>, List<BillGroupDto>>(items)
            };
        }

        [Authorize(MerchantConfigurationPermissions.BillGroups.Default)]
        public virtual async Task<BillGroupDto> GetAsync(int id)
        {
            return ObjectMapper.Map<BillGroup, BillGroupDto>(await _billGroupRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.BillGroups.Delete)]
        public virtual async Task DeleteAsync(int id)
        {
            await _billGroupRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.BillGroups.Create)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<BillGroupDto> CreateAsync(BillGroupCreateDto input)
        {

            var billGroup = await _billGroupManager.CreateAsync(
            input.Code, input.BillId, input.IsActive, input.BillCode, input.BillerCode, input.Name
            );

            return ObjectMapper.Map<BillGroup, BillGroupDto>(billGroup);
        }

        [Authorize(MerchantConfigurationPermissions.BillGroups.Edit)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<BillGroupDto> UpdateAsync(int id, BillGroupUpdateDto input)
        {

            var billGroup = await _billGroupManager.UpdateAsync(
            id,
            input.Code, input.BillId, input.IsActive, input.BillCode, input.BillerCode, input.Name, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<BillGroup, BillGroupDto>(billGroup);
        }

        [AllowAnonymous]
        public virtual async Task<IRemoteStreamContent> GetListAsExcelFileAsync(BillGroupExcelDownloadDto input)
        {
            var downloadToken = await _downloadTokenCache.GetAsync(input.DownloadToken);
            if (downloadToken == null || input.DownloadToken != downloadToken.Token)
            {
                throw new AbpAuthorizationException("Invalid download token: " + input.DownloadToken);
            }

            var items = await _billGroupRepository.GetListAsync(input.FilterText, input.Code, input.BillId, input.BillCode, input.BillerCode, input.Name, input.IsActive);

            var memoryStream = new MemoryStream();
            await memoryStream.SaveAsAsync(ObjectMapper.Map<List<BillGroup>, List<BillGroupExcelDto>>(items));
            memoryStream.Seek(0, SeekOrigin.Begin);

            return new RemoteStreamContent(memoryStream, "BillGroups.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        }

        [Authorize(MerchantConfigurationPermissions.BillGroups.Delete)]
        [IgnoreAntiforgeryToken]
        public virtual async Task DeleteByIdsAsync(List<int> billgroupIds)
        {
            await _billGroupRepository.DeleteManyAsync(billgroupIds);
        }

        [Authorize(MerchantConfigurationPermissions.BillGroups.Delete)]
        [IgnoreAntiforgeryToken]
        public virtual async Task DeleteAllAsync(GetBillGroupsInput input)
        {
            await _billGroupRepository.DeleteAllAsync(input.FilterText, input.Code, input.BillId, input.BillCode, input.BillerCode, input.Name, input.IsActive);
        }

        [Authorize(MerchantConfigurationPermissions.BillGroups.Default)]
        public virtual async Task<CMIBills.MerchantConfiguration.Shared.DownloadTokenResultDto> GetDownloadTokenAsync()
        {
            var token = Guid.NewGuid().ToString("N");

            await _downloadTokenCache.SetAsync(
                token,
                new BillGroupDownloadTokenCacheItem { Token = token },
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
                });

            return new CMIBills.MerchantConfiguration.Shared.DownloadTokenResultDto
            {
                Token = token
            };
        }
    }
}