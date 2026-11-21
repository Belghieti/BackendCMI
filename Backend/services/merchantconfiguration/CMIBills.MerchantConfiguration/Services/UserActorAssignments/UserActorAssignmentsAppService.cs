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
using CMIBills.MerchantConfiguration.UserActorAssignments;
using MiniExcelLibs;
using Volo.Abp.Content;
using Volo.Abp.Authorization;
using Volo.Abp.Caching;
using Microsoft.Extensions.Caching.Distributed;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.UserActorAssignments
{

    [Authorize(MerchantConfigurationPermissions.UserActorAssignments.Default)]
    [IgnoreAntiforgeryToken]
    public abstract class UserActorAssignmentsAppServiceBase : ApplicationService
    {
        protected IDistributedCache<UserActorAssignmentDownloadTokenCacheItem, string> _downloadTokenCache;
        protected IUserActorAssignmentRepository _userActorAssignmentRepository;
        protected UserActorAssignmentManager _userActorAssignmentManager;

        public UserActorAssignmentsAppServiceBase(IUserActorAssignmentRepository userActorAssignmentRepository, UserActorAssignmentManager userActorAssignmentManager, IDistributedCache<UserActorAssignmentDownloadTokenCacheItem, string> downloadTokenCache)
        {
            _downloadTokenCache = downloadTokenCache;
            _userActorAssignmentRepository = userActorAssignmentRepository;
            _userActorAssignmentManager = userActorAssignmentManager;

        }

        public virtual async Task<PagedResultDto<UserActorAssignmentDto>> GetListAsync(GetUserActorAssignmentsInput input)
        {
            var totalCount = await _userActorAssignmentRepository.GetCountAsync(input.FilterText, input.UserId, input.ActorId, input.AssignedActorType, input.IsActive, input.AssignedBy, input.ExpiresAtMin, input.ExpiresAtMax, input.Reason);
            var items = await _userActorAssignmentRepository.GetListAsync(input.FilterText, input.UserId, input.ActorId, input.AssignedActorType, input.IsActive, input.AssignedBy, input.ExpiresAtMin, input.ExpiresAtMax, input.Reason, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<UserActorAssignmentDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<UserActorAssignment>, List<UserActorAssignmentDto>>(items)
            };
        }

        public virtual async Task<UserActorAssignmentDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<UserActorAssignment, UserActorAssignmentDto>(await _userActorAssignmentRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.UserActorAssignments.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _userActorAssignmentRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.UserActorAssignments.Create)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<UserActorAssignmentDto> CreateAsync(UserActorAssignmentCreateDto input)
        {

            var userActorAssignment = await _userActorAssignmentManager.CreateAsync(
            input.UserId, input.ActorId, input.AssignedActorType, input.IsActive, input.AssignedBy, input.ExpiresAt, input.Reason
            );

            return ObjectMapper.Map<UserActorAssignment, UserActorAssignmentDto>(userActorAssignment);
        }

        [Authorize(MerchantConfigurationPermissions.UserActorAssignments.Edit)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<UserActorAssignmentDto> UpdateAsync(Guid id, UserActorAssignmentUpdateDto input)
        {

            var userActorAssignment = await _userActorAssignmentManager.UpdateAsync(
            id,
            input.UserId, input.ActorId, input.AssignedActorType, input.IsActive, input.AssignedBy, input.ExpiresAt, input.Reason, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<UserActorAssignment, UserActorAssignmentDto>(userActorAssignment);
        }

        [AllowAnonymous]
        public virtual async Task<IRemoteStreamContent> GetListAsExcelFileAsync(UserActorAssignmentExcelDownloadDto input)
        {
            var downloadToken = await _downloadTokenCache.GetAsync(input.DownloadToken);
            if (downloadToken == null || input.DownloadToken != downloadToken.Token)
            {
                throw new AbpAuthorizationException("Invalid download token: " + input.DownloadToken);
            }

            var items = await _userActorAssignmentRepository.GetListAsync(input.FilterText, input.UserId, input.ActorId, input.AssignedActorType, input.IsActive, input.AssignedBy, input.ExpiresAtMin, input.ExpiresAtMax, input.Reason);

            var memoryStream = new MemoryStream();
            await memoryStream.SaveAsAsync(ObjectMapper.Map<List<UserActorAssignment>, List<UserActorAssignmentExcelDto>>(items));
            memoryStream.Seek(0, SeekOrigin.Begin);

            return new RemoteStreamContent(memoryStream, "UserActorAssignments.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        }

        [Authorize(MerchantConfigurationPermissions.UserActorAssignments.Delete)]
        public virtual async Task DeleteByIdsAsync(List<Guid> useractorassignmentIds)
        {
            await _userActorAssignmentRepository.DeleteManyAsync(useractorassignmentIds);
        }

        [Authorize(MerchantConfigurationPermissions.UserActorAssignments.Delete)]
        public virtual async Task DeleteAllAsync(GetUserActorAssignmentsInput input)
        {
            await _userActorAssignmentRepository.DeleteAllAsync(input.FilterText, input.UserId, input.ActorId, input.AssignedActorType, input.IsActive, input.AssignedBy, input.ExpiresAtMin, input.ExpiresAtMax, input.Reason);
        }
        public virtual async Task<CMIBills.MerchantConfiguration.Shared.DownloadTokenResultDto> GetDownloadTokenAsync()
        {
            var token = Guid.NewGuid().ToString("N");

            await _downloadTokenCache.SetAsync(
                token,
                new UserActorAssignmentDownloadTokenCacheItem { Token = token },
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