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
using CMIBills.MerchantConfiguration.MenuLines;
using MiniExcelLibs;
using Volo.Abp.Content;
using Volo.Abp.Authorization;
using Volo.Abp.Caching;
using Microsoft.Extensions.Caching.Distributed;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.MenuLines
{

    [Authorize(MerchantConfigurationPermissions.MenuLines.Default)]
    [IgnoreAntiforgeryToken]
    public abstract class MenuLinesAppServiceBase : ApplicationService
    {
        protected IDistributedCache<MenuLineDownloadTokenCacheItem, string> _downloadTokenCache;
        protected IMenuLineRepository _menuLineRepository;
        protected MenuLineManager _menuLineManager;

        public MenuLinesAppServiceBase(IMenuLineRepository menuLineRepository, MenuLineManager menuLineManager, IDistributedCache<MenuLineDownloadTokenCacheItem, string> downloadTokenCache)
        {
            _downloadTokenCache = downloadTokenCache;
            _menuLineRepository = menuLineRepository;
            _menuLineManager = menuLineManager;

        }

        public virtual async Task<PagedResultDto<MenuLineDto>> GetListAsync(GetMenuLinesInput input)
        {
            var totalCount = await _menuLineRepository.GetCountAsync(input.FilterText, input.Name, input.Code, input.DisplayName, input.Icon, input.OrderMin, input.OrderMax, input.Route, input.PermissionName, input.IsActive, input.IsGroup, input.ParentIdMin, input.ParentIdMax);
            var items = await _menuLineRepository.GetListAsync(input.FilterText, input.Name, input.Code, input.DisplayName, input.Icon, input.OrderMin, input.OrderMax, input.Route, input.PermissionName, input.IsActive, input.IsGroup, input.ParentIdMin, input.ParentIdMax, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<MenuLineDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<MenuLine>, List<MenuLineDto>>(items)
            };
        }

        public virtual async Task<MenuLineDto> GetAsync(int id)
        {
            return ObjectMapper.Map<MenuLine, MenuLineDto>(await _menuLineRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.MenuLines.Delete)]
        [IgnoreAntiforgeryToken]
        public virtual async Task DeleteAsync(int id)
        {
            await _menuLineRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.MenuLines.Create)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<MenuLineDto> CreateAsync(MenuLineCreateDto input)
        {

            var menuLine = await _menuLineManager.CreateAsync(
            input.Name, input.Code, input.DisplayName, input.Order, input.IsActive, input.IsGroup, input.Icon, input.Route, input.PermissionName, input.ParentId, input.PaymentModeCode
            );

            return ObjectMapper.Map<MenuLine, MenuLineDto>(menuLine);
        }

        [Authorize(MerchantConfigurationPermissions.MenuLines.Edit)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<MenuLineDto> UpdateAsync(int id, MenuLineUpdateDto input)
        {

            var menuLine = await _menuLineManager.UpdateAsync(
            id,
            input.Name, input.Code, input.DisplayName, input.Order, input.IsActive, input.IsGroup, input.Icon, input.Route, input.PermissionName, input.ParentId, input.ConcurrencyStamp, input.PaymentModeCode
            );

            return ObjectMapper.Map<MenuLine, MenuLineDto>(menuLine);
        }

        [AllowAnonymous]
        public virtual async Task<IRemoteStreamContent> GetListAsExcelFileAsync(MenuLineExcelDownloadDto input)
        {
            var downloadToken = await _downloadTokenCache.GetAsync(input.DownloadToken);
            if (downloadToken == null || input.DownloadToken != downloadToken.Token)
            {
                throw new AbpAuthorizationException("Invalid download token: " + input.DownloadToken);
            }

            var items = await _menuLineRepository.GetListAsync(input.FilterText, input.Name, input.Code, input.DisplayName, input.Icon, input.OrderMin, input.OrderMax, input.Route, input.PermissionName, input.IsActive, input.IsGroup, input.ParentIdMin, input.ParentIdMax);

            var memoryStream = new MemoryStream();
            await memoryStream.SaveAsAsync(ObjectMapper.Map<List<MenuLine>, List<MenuLineExcelDto>>(items));
            memoryStream.Seek(0, SeekOrigin.Begin);

            return new RemoteStreamContent(memoryStream, "MenuLines.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        }

        [Authorize(MerchantConfigurationPermissions.MenuLines.Delete)]
        [IgnoreAntiforgeryToken]
        public virtual async Task DeleteByIdsAsync(List<int> menulineIds)
        {
            await _menuLineRepository.DeleteManyAsync(menulineIds);
        }

        [Authorize(MerchantConfigurationPermissions.MenuLines.Delete)]
        [IgnoreAntiforgeryToken]
        public virtual async Task DeleteAllAsync(GetMenuLinesInput input)
        {
            await _menuLineRepository.DeleteAllAsync(input.FilterText, input.Name, input.Code, input.DisplayName, input.Icon, input.OrderMin, input.OrderMax, input.Route, input.PermissionName, input.IsActive, input.IsGroup, input.ParentIdMin, input.ParentIdMax);
        }
        public virtual async Task<CMIBills.MerchantConfiguration.Shared.DownloadTokenResultDto> GetDownloadTokenAsync()
        {
            var token = Guid.NewGuid().ToString("N");

            await _downloadTokenCache.SetAsync(
                token,
                new MenuLineDownloadTokenCacheItem { Token = token },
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