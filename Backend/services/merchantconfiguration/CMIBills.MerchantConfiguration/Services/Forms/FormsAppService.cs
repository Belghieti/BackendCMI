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
using CMIBills.MerchantConfiguration.Forms;
using MiniExcelLibs;
using Volo.Abp.Content;
using Volo.Abp.Authorization;
using Volo.Abp.Caching;
using Microsoft.Extensions.Caching.Distributed;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.Forms
{

    [IgnoreAntiforgeryToken]
    public abstract class FormsAppServiceBase : ApplicationService
    {
        protected IDistributedCache<FormDownloadTokenCacheItem, string> _downloadTokenCache;
        protected IFormRepository _formRepository;
        protected FormManager _formManager;

        public FormsAppServiceBase(IFormRepository formRepository, FormManager formManager, IDistributedCache<FormDownloadTokenCacheItem, string> downloadTokenCache)
        {
            _downloadTokenCache = downloadTokenCache;
            _formRepository = formRepository;
            _formManager = formManager;

        }
        [Authorize(MerchantConfigurationPermissions.Forms.Default)]
        public virtual async Task<PagedResultDto<FormDto>> GetListAsync(GetFormsInput input)
        {
            var totalCount = await _formRepository.GetCountAsync(input.FilterText, input.Name, input.Code, input.Title, input.Description, input.BillId, input.FormType, input.VersionMin, input.VersionMax, input.IsActive, input.Layout, input.SubmitButtonText, input.CancelButtonText, input.ShowProgressBar, input.SubmissionLimit);
            var items = await _formRepository.GetListAsync(input.FilterText, input.Name, input.Code, input.Title, input.Description, input.BillId, input.FormType, input.VersionMin, input.VersionMax, input.IsActive, input.Layout, input.SubmitButtonText, input.CancelButtonText, input.ShowProgressBar, input.SubmissionLimit, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<FormDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<Form>, List<FormDto>>(items)
            };
        }

        [Authorize(MerchantConfigurationPermissions.Forms.Default)]
        public virtual async Task<FormDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<Form, FormDto>(await _formRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.Forms.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _formRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.Forms.Create)]
        public virtual async Task<FormDto> CreateAsync(FormCreateDto input)
        {

            var form = await _formManager.CreateAsync(
            input.Name, input.Code, input.Version, input.IsActive, input.ShowProgressBar, input.Title, input.Description, input.BillId, input.FormType, input.Layout, input.SubmitButtonText, input.CancelButtonText, input.SubmissionLimit
            );

            return ObjectMapper.Map<Form, FormDto>(form);
        }

        [Authorize(MerchantConfigurationPermissions.Forms.Edit)]
        public virtual async Task<FormDto> UpdateAsync(Guid id, FormUpdateDto input)
        {

            var form = await _formManager.UpdateAsync(
            id,
            input.Name, input.Code, input.Version, input.IsActive, input.ShowProgressBar, input.Title, input.Description, input.BillId, input.FormType, input.Layout, input.SubmitButtonText, input.CancelButtonText, input.SubmissionLimit, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<Form, FormDto>(form);
        }

        [AllowAnonymous]
        public virtual async Task<IRemoteStreamContent> GetListAsExcelFileAsync(FormExcelDownloadDto input)
        {
            var downloadToken = await _downloadTokenCache.GetAsync(input.DownloadToken);
            if (downloadToken == null || input.DownloadToken != downloadToken.Token)
            {
                throw new AbpAuthorizationException("Invalid download token: " + input.DownloadToken);
            }

            var items = await _formRepository.GetListAsync(input.FilterText, input.Name, input.Code, input.Title, input.Description, input.BillId, input.FormType, input.VersionMin, input.VersionMax, input.IsActive, input.Layout, input.SubmitButtonText, input.CancelButtonText, input.ShowProgressBar, input.SubmissionLimit);

            var memoryStream = new MemoryStream();
            await memoryStream.SaveAsAsync(ObjectMapper.Map<List<Form>, List<FormExcelDto>>(items));
            memoryStream.Seek(0, SeekOrigin.Begin);

            return new RemoteStreamContent(memoryStream, "Forms.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        }

        [Authorize(MerchantConfigurationPermissions.Forms.Delete)]
        public virtual async Task DeleteByIdsAsync(List<Guid> formIds)
        {
            await _formRepository.DeleteManyAsync(formIds);
        }

        [Authorize(MerchantConfigurationPermissions.Forms.Delete)]
        public virtual async Task DeleteAllAsync(GetFormsInput input)
        {
            await _formRepository.DeleteAllAsync(input.FilterText, input.Name, input.Code, input.Title, input.Description, input.BillId, input.FormType, input.VersionMin, input.VersionMax, input.IsActive, input.Layout, input.SubmitButtonText, input.CancelButtonText, input.ShowProgressBar, input.SubmissionLimit);
        }

        [Authorize(MerchantConfigurationPermissions.Forms.Default)]
        public virtual async Task<CMIBills.MerchantConfiguration.Shared.DownloadTokenResultDto> GetDownloadTokenAsync()
        {
            var token = Guid.NewGuid().ToString("N");

            await _downloadTokenCache.SetAsync(
                token,
                new FormDownloadTokenCacheItem { Token = token },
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