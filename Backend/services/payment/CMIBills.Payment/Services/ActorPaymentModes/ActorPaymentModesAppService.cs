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
using CMIBills.Payment.Permissions;
using CMIBills.Payment.ActorPaymentModes;
using MiniExcelLibs;
using Volo.Abp.Content;
using Volo.Abp.Authorization;
using Volo.Abp.Caching;
using Microsoft.Extensions.Caching.Distributed;
using CMIBills.Payment.Shared;

namespace CMIBills.Payment.ActorPaymentModes
{

    [Authorize(PaymentPermissions.ActorPaymentModes.Default)]
    [IgnoreAntiforgeryToken]
    public abstract class ActorPaymentModesAppServiceBase : ApplicationService
    {
        protected IDistributedCache<ActorPaymentModeDownloadTokenCacheItem, string> _downloadTokenCache;
        protected IActorPaymentModeRepository _actorPaymentModeRepository;
        protected ActorPaymentModeManager _actorPaymentModeManager;

        public ActorPaymentModesAppServiceBase(IActorPaymentModeRepository actorPaymentModeRepository, ActorPaymentModeManager actorPaymentModeManager, IDistributedCache<ActorPaymentModeDownloadTokenCacheItem, string> downloadTokenCache)
        {
            _downloadTokenCache = downloadTokenCache;
            _actorPaymentModeRepository = actorPaymentModeRepository;
            _actorPaymentModeManager = actorPaymentModeManager;

        }

        public virtual async Task<PagedResultDto<ActorPaymentModeDto>> GetListAsync(GetActorPaymentModesInput input)
        {
            var totalCount = await _actorPaymentModeRepository.GetCountAsync(input.FilterText, input.ActorId, input.PaymentModeIdMin, input.PaymentModeIdMax, input.IsEnabled, input.ActorType, input.ActorTypeId);
            var items = await _actorPaymentModeRepository.GetListAsync(input.FilterText, input.ActorId, input.PaymentModeIdMin, input.PaymentModeIdMax, input.IsEnabled, input.ActorType, input.ActorTypeId, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<ActorPaymentModeDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<ActorPaymentMode>, List<ActorPaymentModeDto>>(items)
            };
        }

        public virtual async Task<ActorPaymentModeDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<ActorPaymentMode, ActorPaymentModeDto>(await _actorPaymentModeRepository.GetAsync(id));
        }

        [Authorize(PaymentPermissions.ActorPaymentModes.Delete)]
        [IgnoreAntiforgeryToken]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _actorPaymentModeRepository.DeleteAsync(id);
        }

        [Authorize(PaymentPermissions.ActorPaymentModes.Create)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<ActorPaymentModeDto> CreateAsync(ActorPaymentModeCreateDto input)
        {

            var actorPaymentMode = await _actorPaymentModeManager.CreateAsync(
            input.ActorId, input.PaymentModeId, input.IsEnabled, input.ActorType, input.ActorTypeId
            );

            return ObjectMapper.Map<ActorPaymentMode, ActorPaymentModeDto>(actorPaymentMode);
        }

        [Authorize(PaymentPermissions.ActorPaymentModes.Edit)]
        public virtual async Task<ActorPaymentModeDto> UpdateAsync(Guid id, ActorPaymentModeUpdateDto input)
        {

            var actorPaymentMode = await _actorPaymentModeManager.UpdateAsync(
            id,
            input.ActorId, input.PaymentModeId, input.IsEnabled, input.ActorType, input.ActorTypeId, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<ActorPaymentMode, ActorPaymentModeDto>(actorPaymentMode);
        }

        [AllowAnonymous]
        public virtual async Task<IRemoteStreamContent> GetListAsExcelFileAsync(ActorPaymentModeExcelDownloadDto input)
        {
            var downloadToken = await _downloadTokenCache.GetAsync(input.DownloadToken);
            if (downloadToken == null || input.DownloadToken != downloadToken.Token)
            {
                throw new AbpAuthorizationException("Invalid download token: " + input.DownloadToken);
            }

            var items = await _actorPaymentModeRepository.GetListAsync(input.FilterText, input.ActorId, input.PaymentModeIdMin, input.PaymentModeIdMax, input.IsEnabled, input.ActorType, input.ActorTypeId);

            var memoryStream = new MemoryStream();
            await memoryStream.SaveAsAsync(ObjectMapper.Map<List<ActorPaymentMode>, List<ActorPaymentModeExcelDto>>(items));
            memoryStream.Seek(0, SeekOrigin.Begin);

            return new RemoteStreamContent(memoryStream, "ActorPaymentModes.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        }

        [Authorize(PaymentPermissions.ActorPaymentModes.Delete)]
        public virtual async Task DeleteByIdsAsync(List<Guid> actorpaymentmodeIds)
        {
            await _actorPaymentModeRepository.DeleteManyAsync(actorpaymentmodeIds);
        }

        [Authorize(PaymentPermissions.ActorPaymentModes.Delete)]
        public virtual async Task DeleteAllAsync(GetActorPaymentModesInput input)
        {
            await _actorPaymentModeRepository.DeleteAllAsync(input.FilterText, input.ActorId, input.PaymentModeIdMin, input.PaymentModeIdMax, input.IsEnabled, input.ActorType, input.ActorTypeId);
        }
        public virtual async Task<CMIBills.Payment.Shared.DownloadTokenResultDto> GetDownloadTokenAsync()
        {
            var token = Guid.NewGuid().ToString("N");

            await _downloadTokenCache.SetAsync(
                token,
                new ActorPaymentModeDownloadTokenCacheItem { Token = token },
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
                });

            return new CMIBills.Payment.Shared.DownloadTokenResultDto
            {
                Token = token
            };
        }
    }
}